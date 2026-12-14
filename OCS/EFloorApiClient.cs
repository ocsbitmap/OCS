using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OCS
{
    /// <summary>Result of one API call: HTTP status, parsed JSON body and the raw body.</summary>
    public class ApiResult
    {
        /// <summary>HTTP status code; 0 means network error / timeout / no answer.</summary>
        public int StatusCode { get; init; }
        public string StatusText { get; init; } = "";
        public string RawBody { get; init; } = "";
        public JsonNode? Json { get; init; }
        public string? TransportError { get; init; }

        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;
        public bool IsNetworkError => StatusCode == 0;

        public string StatusLine => IsNetworkError
            ? $"NETWORK ERROR: {TransportError}"
            : $"HTTP {StatusCode} {StatusText}";

        /// <summary>The operator-readable "message" field that every error body carries.</summary>
        public string? Message =>
            Json is JsonObject o && o.TryGetPropertyValue("message", out var m)
            && m != null && m.GetValueKind() == JsonValueKind.String
                ? m.GetValue<string>()
                : null;

        public static ApiResult NetworkError(string message) =>
            new() { StatusCode = 0, StatusText = "Network error", TransportError = message };
    }

    /// <summary>
    /// Client for the eFloor Online Cartoning API (see "Online Cartoning API – integration guide").
    /// Handles the bearer token (60 min expiry) and, per the guide, repeats a call once
    /// with a fresh token when any call returns 401.
    /// </summary>
    public class EFloorApiClient : IDisposable
    {
        private static readonly JsonSerializerOptions PrettyOptions = new() { WriteIndented = true };

        private readonly HttpClient _http;
        private string? _accessToken;
        private DateTime _tokenExpiresUtc = DateTime.MinValue;

        public string BaseUrl { get; set; }
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }

        /// <summary>Progress/diagnostic messages for the UI log.</summary>
        public event Action<string>? Log;

        public EFloorApiClient(string baseUrl, string clientId, string clientSecret)
        {
            BaseUrl = baseUrl.Trim().TrimEnd('/');
            ClientId = clientId;
            ClientSecret = clientSecret;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) }; // guide: suggested timeout 30 s
        }

        public bool HasValidToken => _accessToken != null && DateTime.UtcNow < _tokenExpiresUtc;

        public string TokenStatus => _accessToken == null
            ? "no token"
            : HasValidToken
                ? $"token OK, expires in {(_tokenExpiresUtc - DateTime.UtcNow).ToString(@"mm\:ss")}"
                : "token expired";

        /// <summary>
        /// Plant local time (Malaysia, UTC+8) in ISO 8601 without time zone, to milliseconds,
        /// e.g. 2026-12-10T12:37:25.245. Must be new for every request.
        /// </summary>
        public static string NewRequestDateTime() =>
            DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture);

        public static string PrettyPrint(JsonNode? node) =>
            node == null ? "" : node.ToJsonString(PrettyOptions);

        // ---- Endpoints -------------------------------------------------------

        /// <summary>POST /Auth/token – get a bearer token (valid expiresIn seconds).</summary>
        public async Task<ApiResult> GetTokenAsync()
        {
            var payload = new JsonObject
            {
                ["clientId"] = ClientId,
                ["clientSecret"] = ClientSecret
            };
            var result = await SendAsync(HttpMethod.Post, "/Auth/token", payload, useToken: false);
            if (result.IsSuccess)
            {
                _accessToken = result.Json?["accessToken"]?.GetValue<string>();
                var expiresIn = 3600;
                if (result.Json?["expiresIn"] is JsonNode e && int.TryParse(e.ToJsonString(), out var s))
                    expiresIn = s;
                // Request a new one a few minutes before it expires (guide).
                _tokenExpiresUtc = DateTime.UtcNow.AddSeconds(Math.Max(expiresIn - 120, 10));
                Log?.Invoke($"Token received (expiresIn {expiresIn}s).");
            }
            else
            {
                _accessToken = null;
            }
            return result;
        }

        /// <summary>GET /OnlineCartoning/ping – health check.</summary>
        public Task<ApiResult> PingAsync() =>
            CallWithTokenAsync(HttpMethod.Get, "/OnlineCartoning/ping", null);

        /// <summary>GET /OnlineCartoning/so-details – current SO of a tier (read-only).</summary>
        public Task<ApiResult> GetSoDetailsAsync(string productionLine, string tier, string requestDateTime) =>
            CallWithTokenAsync(HttpMethod.Get,
                $"/OnlineCartoning/so-details?productionLine={Uri.EscapeDataString(productionLine)}" +
                $"&tier={Uri.EscapeDataString(tier)}&requestDateTime={Uri.EscapeDataString(requestDateTime)}", null);

        /// <summary>
        /// GET /OnlineCartoning/carton-label – one call = one carton.
        /// The same line + tier + requestDateTime is never issued twice (409 with the carton already given).
        /// </summary>
        public Task<ApiResult> GetCartonLabelAsync(string productionLine, string tier, string requestDateTime) =>
            CallWithTokenAsync(HttpMethod.Get,
                $"/OnlineCartoning/carton-label?productionLine={Uri.EscapeDataString(productionLine)}" +
                $"&tier={Uri.EscapeDataString(tier)}&requestDateTime={Uri.EscapeDataString(requestDateTime)}", null);

        /// <summary>POST /OnlineCartoning/line-clearance – clear a tier with left-over inner boxes.</summary>
        public Task<ApiResult> PostLineClearanceAsync(string productionLine, string tier, string poNumber,
            string itemId, int leftOverInnerBox, string requestDateTime)
        {
            var payload = new JsonObject
            {
                ["requestDateTime"] = requestDateTime,
                ["productionLine"] = productionLine,
                ["tier"] = tier,
                ["poNumber"] = poNumber,
                ["itemId"] = itemId,
                ["leftOverInnerBox"] = leftOverInnerBox
            };
            return CallWithTokenAsync(HttpMethod.Post, "/OnlineCartoning/line-clearance", payload);
        }

        // ---- Plumbing --------------------------------------------------------

        private async Task<ApiResult> CallWithTokenAsync(HttpMethod method, string path, JsonNode? payload)
        {
            if (!HasValidToken)
            {
                var token = await GetTokenAsync();
                if (!token.IsSuccess) return token; // token failure explains the failed call
            }

            var result = await SendAsync(method, path, payload, useToken: true);
            if (result.StatusCode == 401)
            {
                // Guide: get a new token, repeat the call once.
                Log?.Invoke("401 -> getting a new token and repeating the call once.");
                var token = await GetTokenAsync();
                if (!token.IsSuccess) return token;
                result = await SendAsync(method, path, payload, useToken: true);
            }
            return result;
        }

        private async Task<ApiResult> SendAsync(HttpMethod method, string path, JsonNode? payload, bool useToken)
        {
            var url = BaseUrl + path;
            Log?.Invoke($">> {method.Method} {url}");
            try
            {
                using var request = new HttpRequestMessage(method, url);
                if (useToken && _accessToken != null)
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);
                if (payload != null)
                    request.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");

                using var response = await _http.SendAsync(request).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                JsonNode? json = null;
                try { json = JsonNode.Parse(body); } catch { /* non-JSON body */ }

                Log?.Invoke($"<< {(int)response.StatusCode} {response.ReasonPhrase}");
                return new ApiResult
                {
                    StatusCode = (int)response.StatusCode,
                    StatusText = response.ReasonPhrase ?? "",
                    RawBody = body,
                    Json = json
                };
            }
            catch (TaskCanceledException ex)
            {
                Log?.Invoke("<< timeout / no answer");
                return ApiResult.NetworkError($"Timeout or no answer: {ex.Message}");
            }
            catch (Exception ex)
            {
                Log?.Invoke($"<< error: {ex.Message}");
                return ApiResult.NetworkError(ex.Message);
            }
        }

        public void Dispose() => _http.Dispose();
    }
}

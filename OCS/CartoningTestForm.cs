using System.Text;
using System.Text.Json.Nodes;

namespace OCS
{
    /// <summary>
    /// Test screen for the eFloor Online Cartoning API (integration guide):
    /// token, so-details, carton-label and line-clearance, with a request/response log.
    /// </summary>
    public partial class CartoningTestForm : Form
    {
        private EFloorApiClient? _client;
        private JsonNode? _lastCarton;          // last successful carton-label response
        private (string Line, string Tier, string RequestDateTime)? _lastCartonRequest;
        private bool _busy;

        public CartoningTestForm()
        {
            InitializeComponent();
            cmbTier.Items.AddRange(new object[] { "LT", "LB", "RT", "RB" });
            cmbTier.SelectedItem = "RB";
            txtBaseUrl.Text = "http://192.168.143.106:8081"; // UAT (NGC-APPUAT06-V), verified 2026-12-22
            txtClientId.Text = "dev-client";                 // UAT dev account (dev only - not production credentials)
            txtClientSecret.Text = "dev-secret";
            RefreshReqTime();
            chkAutoTime.CheckedChanged += (_, _) => RefreshReqTime();

            // Embed the Omron PLC comm test screen as an extra tab
            var plcTab = new TabPage("Omron PLC");
            var plcForm = new Form_OmronPLCComm
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            plcTab.Controls.Add(plcForm);
            plcForm.Show();
            tabMain.TabPages.Add(plcTab);
        }

        // ---- Client ----------------------------------------------------------

        /// <summary>Returns the API client, rebuilt when the connection fields changed.</summary>
        private EFloorApiClient GetClient()
        {
            if (_client == null ||
                _client.BaseUrl != txtBaseUrl.Text.Trim().TrimEnd('/') ||
                _client.ClientId != txtClientId.Text ||
                _client.ClientSecret != txtClientSecret.Text)
            {
                _client?.Dispose();
                _client = new EFloorApiClient(txtBaseUrl.Text, txtClientId.Text, txtClientSecret.Text);
                _client.Log += Log;
                lblTokenStatus.Text = "(no token)";
            }
            return _client;
        }

        private string RequestTime()
        {
            if (chkAutoTime.Checked)
            {
                var now = EFloorApiClient.NewRequestDateTime();
                txtReqTime.Text = now;
                return now;
            }
            return txtReqTime.Text.Trim();
        }

        private void RefreshReqTime()
        {
            if (chkAutoTime.Checked)
                txtReqTime.Text = EFloorApiClient.NewRequestDateTime();
        }

        // ---- Calls (numbered as in the guide's call sequence) ----------------

        private async void btnGetToken_Click(object sender, EventArgs e)
        {
            await RunAsync(async () =>
            {
                var client = GetClient();
                var r = await client.GetTokenAsync();
                ShowResult(txtSoResult, r); // also mirror the body into the SO tab view
                lblTokenStatus.Text = client.TokenStatus;
                if (!r.IsSuccess)
                    MessageBox.Show(this, $"{r.StatusLine}\n{r.Message ?? r.RawBody}",
                        "Token failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            });
        }

        private async void btnPing_Click(object sender, EventArgs e)
        {
            await RunAsync(async () =>
            {
                var r = await GetClient().PingAsync();
                ShowResult(txtSoResult, r);
            });
        }

        private async void btnSoDetails_Click(object sender, EventArgs e)
        {
            await RunAsync(async () =>
            {
                var r = await GetClient().GetSoDetailsAsync(txtLine.Text.Trim(), Tier(), RequestTime());
                ShowResult(txtSoResult, r);
                if (r.IsSuccess && r.Json != null)
                {
                    // Pre-fill the line-clearance tab with the Current SO (guide: must be the tier's Current SO).
                    txtLcPo.Text = r.Json["poNumber"]?.GetValue<string>() ?? "";
                    txtLcItem.Text = r.Json["itemId"]?.GetValue<string>() ?? "";
                }
            });
        }

        private async void btnCartonLabel_Click(object sender, EventArgs e)
        {
            var time = RequestTime();
            await RequestCartonLabel(txtLine.Text.Trim(), Tier(), time);
        }

        private async void btnRetrySame_Click(object sender, EventArgs e)
        {
            // Guide: on 500 / no answer, retry the SAME request (same requestDateTime):
            // if the first call went through, the retry returns 409 with that carton.
            if (_lastCartonRequest == null)
            {
                MessageBox.Show(this, "No previous carton-label request to repeat.", "Retry",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var (line, tier, time) = _lastCartonRequest.Value;
            txtLine.Text = line;
            cmbTier.SelectedItem = tier;
            txtReqTime.Text = time;
            await RequestCartonLabel(line, tier, time);
        }

        private async Task RequestCartonLabel(string line, string tier, string requestDateTime)
        {
            await RunAsync(async () =>
            {
                _lastCartonRequest = (line, tier, requestDateTime);
                var r = await GetClient().GetCartonLabelAsync(line, tier, requestDateTime);
                ShowResult(txtCartonResult, r);

                if (r.IsSuccess && r.Json != null)
                {
                    _lastCarton = r.Json;
                    txtCartonSummary.Text = BuildCartonSummary(r.Json);
                    // Pre-fill line clearance with the SO just packed.
                    txtLcPo.Text = r.Json["poNumber"]?.GetValue<string>() ?? "";
                    txtLcItem.Text = r.Json["itemId"]?.GetValue<string>() ?? "";

                    var isLast = r.Json["isLastCarton"]?.GetValue<bool>() ?? false;
                    if (isLast)
                    {
                        Log("isLastCarton = true -> finish this carton, then send line clearance.");
                        tabMain.SelectedTab = tabClearance;
                    }
                }
                else if (r.StatusCode == 409)
                {
                    // Guide: do not print again; the carton already given is in the body.
                    Log("409: this requestDateTime was already printed. Use the carton in the body; " +
                        "reprint is done in the Floor System.");
                }
                else if (r.IsNetworkError)
                {
                    Log("Network error / no answer: use 'Retry same request' (same requestDateTime) " +
                        "so a second carton is not issued.");
                }
            });
        }

        private async void btnLineClearance_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLcPo.Text) || string.IsNullOrWhiteSpace(txtLcItem.Text))
            {
                MessageBox.Show(this, "poNumber and itemId are required and must be the tier's Current SO " +
                    "(get them from SO details or the last carton label).", "Line clearance",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await RunAsync(async () =>
            {
                var r = await GetClient().PostLineClearanceAsync(
                    txtLine.Text.Trim(), Tier(), txtLcPo.Text.Trim(), txtLcItem.Text.Trim(),
                    (int)numLcLeft.Value, EFloorApiClient.NewRequestDateTime());
                ShowResult(txtLcResult, r);

                if (r.IsSuccess && r.Json != null)
                {
                    var switched = r.Json["switchedToNextSO"]?.GetValue<bool>() ?? false;
                    var next = r.Json["nextSalesOrder"];
                    Log(switched
                        ? "Switched to the Next SO. Next carton-label call prints for the new SO."
                        : next == null
                            ? "No Next SO set up: the tier waits until an SO is set up in eFloor Pre-Setup."
                            : "Could not switch to the Next SO; details returned for setup.");

                    if (next is JsonObject nextObj)
                    {
                        txtLcResult.AppendText("\n\nnextSalesOrder:\n" + EFloorApiClient.PrettyPrint(nextObj));
                        txtLcPo.Text = nextObj["poNumber"]?.GetValue<string>() ?? txtLcPo.Text;
                        txtLcItem.Text = nextObj["itemId"]?.GetValue<string>() ?? txtLcItem.Text;
                    }
                }
                else if (r.StatusCode == 409)
                {
                    Log("409: this clearance was already received.");
                }
            });
        }

        // ---- Helpers ----------------------------------------------------------

        private string Tier() => cmbTier.SelectedItem?.ToString() ?? "RB";

        private async Task RunAsync(Func<Task> action)
        {
            if (_busy) return;
            _busy = true;
            UseWaitCursor = true;
            btnGetToken.Enabled = btnPing.Enabled = btnSoDetails.Enabled = btnCartonLabel.Enabled =
                btnRetrySame.Enabled = btnLineClearance.Enabled = btnPrintArgox.Enabled = false;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                Log("Unexpected error: " + ex.Message);
            }
            finally
            {
                _busy = false;
                UseWaitCursor = false;
                btnGetToken.Enabled = btnPing.Enabled = btnSoDetails.Enabled = btnCartonLabel.Enabled =
                    btnRetrySame.Enabled = btnLineClearance.Enabled = btnPrintArgox.Enabled = true;
            }
        }

        private void ShowResult(TextBox target, ApiResult r)
        {
            var sb = new StringBuilder();
            sb.AppendLine(r.StatusLine);
            if (r.Json != null)
                sb.Append(EFloorApiClient.PrettyPrint(r.Json));
            else if (!string.IsNullOrEmpty(r.RawBody))
                sb.Append(r.RawBody);
            target.Text = sb.ToString();
        }

        /// <summary>Operator summary of a carton-label response (guide fields).</summary>
        private static string BuildCartonSummary(JsonNode j)
        {
            string S(string key) => j[key]?.GetValue<string>() ?? "-";
            string N(string key) => j[key]?.ToJsonString() ?? "-";

            var sb = new StringBuilder();
            sb.AppendLine($"SO {S("poNumber")}  item {S("itemId")}  size {S("size")} (glove {S("gloveSize")})");
            sb.AppendLine($"cartonNo {S("cartonNo")} / last {N("lastCartonNo")}   remaining {N("remainingCartons")}   isLastCarton {N("isLastCarton")}");
            sb.AppendLine($"lot {S("lotNumber")}   serial {S("serialNumber")}   batch {S("batchNumber")}");
            sb.AppendLine($"caseCapacity {N("caseCapacity")} x innerBoxCapacity {N("innerBoxCapacity")}   labelSet {S("labelSetCode")}   cartonId {N("cartonId")}");
            sb.AppendLine($"mfg {S("mfgDate")}   exp {S("expDate")}   copies {N("copies")}   isPsiCarton {N("isPsiCarton")}   labelCount {N("labelCount")}");

            if (j["commands"] is JsonArray cmds)
                sb.Append($"commands: {cmds.Count} lines (Datamax DPL)");
            if (j["psiStickerCommands"] is JsonArray psi && psi.Count > 0)
                sb.Append($"   + psiStickerCommands: {psi.Count} lines");
            if (j["nextSalesOrder"] is JsonObject next)
                sb.Append($"\nnextSalesOrder: SO {next["poNumber"]?.GetValue<string>() ?? "?"} item {next["itemId"]?.GetValue<string>() ?? "?"} size {next["size"]?.GetValue<string>() ?? "?"}");
            return sb.ToString();
        }

        private void btnSaveCommands_Click(object sender, EventArgs e)
        {
            if (_lastCarton == null)
            {
                MessageBox.Show(this, "Get a carton label first.", "Save commands",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Filter = "Printer job (*.dpl)|*.dpl|All files (*.*)|*.*",
                FileName = $"carton_{_lastCarton["cartonNo"]?.GetValue<string>() ?? "label"}.dpl"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var sb = new StringBuilder();
            if (_lastCarton["commands"] is JsonArray cmds)
                foreach (var c in cmds)
                    sb.AppendLine(c?.GetValue<string>() ?? "");
            File.WriteAllText(dlg.FileName, sb.ToString());
            Log($"Saved {Path.GetFileName(dlg.FileName)} ({sb.ToString().Split('\n').Length - 1} command lines).");

            // PSI sticker, if this was a PSI carton, goes to a second file.
            if (_lastCarton["psiStickerCommands"] is JsonArray psi && psi.Count > 0)
            {
                var psiPath = Path.ChangeExtension(dlg.FileName, null) + "_psi.dpl";
                var psiSb = new StringBuilder();
                foreach (var c in psi)
                    psiSb.AppendLine(c?.GetValue<string>() ?? "");
                File.WriteAllText(psiPath, psiSb.ToString());
                Log($"Saved {Path.GetFileName(psiPath)} (PSI sticker, {psi.Count} command lines).");
            }
        }

        private void btnClearLog_Click(object sender, EventArgs e) => txtLog.Clear();

        // ---- Argox IX4-250 USB printing ----------------------------------------

        private async void btnPrintArgox_Click(object sender, EventArgs e)
        {
            if (_lastCarton == null)
            {
                // No API label loaded (e.g. testing the printer before the API): allow a built-in test label.
                var ask = MessageBox.Show(this,
                    "No carton label loaded yet.\n\nPrint a built-in test label instead?",
                    "Print on Argox", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ask != DialogResult.Yes) return;

                await RunAsync(async () =>
                {
                    SetPrinterStatus(PrinterState.Busy, "printing...");
                    Log("Argox: printing built-in test label...");
                    var r = await ArgoxPrinter.PrintLabelAsync(TestLabel(),
                        TimeSpan.FromSeconds(ArgoxPrinter.TimeoutSeconds));
                    Log("Argox: " + r.Message);
                    SetPrinterStatus(r.Success ? PrinterState.Ok : PrinterState.Fail,
                        r.Success ? "printed OK" : "printer FAIL");
                });
                return;
            }

            var main = CommandLines(_lastCarton["commands"]);
            if (main.Count == 0)
            {
                MessageBox.Show(this, "The last carton-label response has no 'commands' to print.",
                    "Print on Argox", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var psi = CommandLines(_lastCarton["psiStickerCommands"]);

            await RunAsync(async () =>
            {
                SetPrinterStatus(PrinterState.Busy, "printing...");
                Log($"Argox: connecting and printing {main.Count} command lines...");
                var r = await ArgoxPrinter.PrintLabelAsync(main, TimeSpan.FromSeconds(ArgoxPrinter.TimeoutSeconds));
                Log("Argox: " + r.Message);

                // PSI sticker (if this was a PSI carton) goes as a second job.
                if (r.Success && psi.Count > 0)
                {
                    Log($"Argox: printing PSI sticker ({psi.Count} command lines)...");
                    var rp = await ArgoxPrinter.PrintLabelAsync(psi, TimeSpan.FromSeconds(ArgoxPrinter.TimeoutSeconds));
                    Log("Argox: " + rp.Message);
                    r = rp;
                }

                SetPrinterStatus(r.Success ? PrinterState.Ok : PrinterState.Fail,
                    r.Success ? "printed OK" : "printer FAIL");
            });
        }

        private static List<string> CommandLines(JsonNode? node)
            => node is JsonArray arr
                ? arr.Select(c => c?.GetValue<string>() ?? "").Where(s => s.Length > 0).ToList()
                : new List<string>();

        /// <summary>Built-in PPLA (ZPL-compatible) test label, used when no carton label is loaded.</summary>
        private static List<string> TestLabel() => new()
        {
            "^XA",
            "^FO40,30^ADN,36,5^FDOCS PRINTER TEST^FS",
            "^FO40,80^ADN,24,2^FDArgox iX4-250 via OCS app^FS",
            $"^FO40,120^ADN,24,2^FD{DateTime.Now:yyyy-MM-dd HH:mm:ss}^FS",
            "^FO40,160^BQN,2,6^FDMA,OCS-PRINTER-TEST^FS",
            "^P1",
            "^XZ",
        };

        private enum PrinterState { Idle, Busy, Ok, Fail }

        private void SetPrinterStatus(PrinterState state, string text)
        {
            lblPrinterStatus.ForeColor = state switch
            {
                PrinterState.Busy => Color.DarkOrange,
                PrinterState.Ok => Color.ForestGreen,
                PrinterState.Fail => Color.Firebrick,
                _ => SystemColors.GrayText,
            };
            lblPrinterStatus.Text = "\u25cf " + text;   // filled circle = Boolean indicator
        }

        private void Log(string message)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.BeginInvoke(() => Log(message));
                return;
            }
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss.fff}] {message}\r\n");
        }
    }
}

# CartoningTestForm — How the Software Works

Test screen for the **eFloor Online Cartoning API** (per the *Online Cartoning API – integration guide*).
It exercises the four API calls a cartoning line makes, shows raw JSON responses, and keeps a request/response log.

**Files involved**

| File | Role |
|---|---|
| `Program.cs` | Starts the app with `CartoningTestForm` |
| `CartoningTestForm.cs` | All button handlers and UI logic |
| `CartoningTestForm.Designer.cs` | Control layout (names below match this file) |
| `EFloorApiClient.cs` | HTTP client: token handling, the 4 endpoints, retries |
| `ArgoxPrinter.cs` | Raw USB printing to the Argox IX4-250 via the Windows spooler (15 s timeout) |
| `Form_OmronPLCComm.cs` | Embedded as the 4th tab ("Omron PLC") — see its own comments |

**Call sequence the form is built around**

```
1. Get Token ──► 2. Get SO details ──► 3. Get carton label (once per carton)
                                              │ isLastCarton = true
                                              ▼
                                       4. Send line clearance
```

---

## 1. Connection / Security token group (`grpConnection`)

| Control | Label | Code | What it does |
|---|---|---|---|
| `txtBaseUrl` | Base URL | `GetClient()` in `CartoningTestForm.cs` | Root address of the API, e.g. `http://NGC-APPUAT06-V/OnlineCartoningAPI`. Changing it rebuilds the client on the next call. |
| `txtClientId` | Client ID | `GetClient()` → `EFloorApiClient.ClientId` | API account name sent to `/Auth/token`. |
| `txtClientSecret` | Secret | `GetClient()` → `EFloorApiClient.ClientSecret` | API account secret (masked with `*`). Never stored to disk. |
| **`1. Get Token`** | button | `btnGetToken_Click` → `EFloorApiClient.GetTokenAsync()` | POSTs clientId/clientSecret to `/Auth/token`, keeps the bearer token and its expiry. Token is valid ~60 min; the client refreshes it automatically ~2 min before expiry and on any 401. |
| **`Ping`** | button | `btnPing_Click` → `PingAsync()` | GET `/OnlineCartoning/ping` — health check, useful to test connectivity before the numbered steps. |
| `lblTokenStatus` | "(no token)" | `EFloorApiClient.TokenStatus` | Shows `token OK, expires in mm:ss` or `token expired`. |

> `GetClient()` (CartoningTestForm.cs) is the gatekeeper: it reuses the current `EFloorApiClient`, but rebuilds it whenever Base URL / Client ID / Secret changed. Every call goes through it.

## 2. Line / Tier group (`grpLineTier`)

| Control | Label | Code | What it does |
|---|---|---|---|
| `txtLine` | Line | read by every call (`txtLine.Text`) | Production line code, default `L35`. |
| `cmbTier` | Tier | `Tier()` helper | Dropdown `LT / LB / RT / RB` (default RB) — the tier of the cartoner. |
| `txtReqTime` | requestDateTime | `RequestTime()` | ISO-8601 timestamp `2026-12-10T12:37:25.245`, **must be unique per carton-label request**. |
| `chkAutoTime` | new time automatically per call | `RefreshReqTime()` | When checked (default), a fresh timestamp is generated for every call. Uncheck to reuse an exact timestamp (needed to reproduce a 409 duplicate). |

## 3. Tab: SO details (`tabSo`)

| Control | Label | Code | What it does |
|---|---|---|---|
| **`2. Get SO details`** | button | `btnSoDetails_Click` → `GetSoDetailsAsync()` | GET `/OnlineCartoning/so-details` — read-only: shows the tier's **Current SO**. On success it also pre-fills poNumber/itemId on the Line clearance tab. |
| `txtSoResult` | big JSON box | `ShowResult()` | Pretty-printed response. Also mirrors token/ping results. |

## 4. Tab: Carton label (PPLA code) (`tabCarton`)

| Control | Label | Code | What it does |
|---|---|---|---|
| **`3. Get carton label`** | button | `btnCartonLabel_Click` → `RequestCartonLabel()` → `GetCartonLabelAsync()` | GET `/OnlineCartoning/carton-label` — **one call = one carton printed**. Returns SO data, serial/lot/batch numbers, label counts and the Datamax DPL printer commands. |
| **`Retry same request`** | button | `btnRetrySame_Click` | Repeats the **last** carton-label call with the *same* line/tier/requestDateTime. Per the guide: if the first call actually went through but the answer was lost, the retry returns **409 with the same carton** instead of issuing a second one. |
| **`Save commands to file`** | button | `btnSaveCommands_Click` | Saves the last response's `commands` to a `.dpl` file (and `psiStickerCommands` to `*_psi.dpl` if present) — feed these to the label printer. |
| **`Print on Argox IX4`** | button | `btnPrintArgox_Click` → `ArgoxPrinter.PrintLabelAsync()` | Sends the last carton's `commands` (PPLA/DPL) as a RAW job to the Argox IX4-250 print queue over USB: connect (OpenPrinter) → print (WritePrinter) → wait until the job leaves the queue → disconnect (ClosePrinter). **15 s timeout**: if the printer is offline/USB unplugged the job stays stuck in the queue and the call fails with a timeout message. A PSI sticker (`psiStickerCommands`) prints as a second job. |
| `● printer idle` | indicator | `SetPrinterStatus()` | Boolean status dot next to the button: **gray** idle · **orange** printing · **green** printed OK · **red** fail/timeout. |
| `txtCartonSummary` | Summary | `BuildCartonSummary()` | Operator-friendly digest: SO, item, cartonNo/last, remaining cartons, isLastCarton, lot/serial/batch, capacities, dates, command counts. |
| `txtCartonResult` | big JSON box | `ShowResult()` | Full raw JSON of the carton-label response. |

**Special responses** (handled in `RequestCartonLabel`):
- `isLastCarton = true` → log message + jumps to the Line clearance tab automatically
- `409` → "already printed" — do **not** print again; the carton is in the body (reprint happens in the Floor System)
- network error / no answer → use **Retry same request** so a second carton is not issued

## 5. Tab: Line clearance (`tabClearance`)

| Control | Label | Code | What it does |
|---|---|---|---|
| `txtLcPo` | poNumber | sent by `btnLineClearance_Click` | SO being cleared. Pre-filled by SO details / last carton label; must be the tier's **Current SO**. |
| `txtLcItem` | itemId | sent by `btnLineClearance_Click` | Item of that SO. |
| `numLcLeft` | Left-over inner boxes | sent as `leftOverInnerBox` | How many inner boxes remain on the tier. |
| **`4. Send line clearance`** | button | `btnLineClearance_Click` → `PostLineClearanceAsync()` | POST `/OnlineCartoning/line-clearance` — tells eFloor the tier is finished. Response says whether it `switchedToNextSO`; the next SO's data is appended and pre-filled for the next run. |
| `txtLcResult` | big JSON box | `ShowResult()` | Full response JSON, plus the `nextSalesOrder` block when present. |

## 6. Request / response log (`grpLog`)

| Control | Label | Code | What it does |
|---|---|---|---|
| `txtLog` | log box | `Log()` | Timestamped trail of every request (`>> GET ...`), response (`<< 200 OK`), token events and hints. Thread-safe (`BeginInvoke`). |
| **`Clear`** | button | `btnClearLog_Click` | Empties the log. |

---

## How EFloorApiClient works (`EFloorApiClient.cs`)

| Piece | Behavior |
|---|---|
| `GetTokenAsync()` | POST `/Auth/token` with clientId/clientSecret → stores `accessToken` + expiry (`expiresIn` minus a 2-minute safety margin). |
| `CallWithTokenAsync()` | Wraps every endpoint call: gets a token if missing/expired, sends the request with `Authorization: Bearer ...`, and on **401** fetches a fresh token and repeats the call **once** (per the guide). |
| `ApiResult` | One result object: HTTP status, parsed JSON, raw body, or a network-error status (code 0) with the exception message. `IsSuccess`, `IsNetworkError`, `Message` make the UI logic short. |
| `NewRequestDateTime()` | Plant-local time in the guide's format `yyyy-MM-ddTHH:mm:ss.fff`. |
| Timeout | 30 s per request (guide's suggestion). Timeouts surface as "NETWORK ERROR: Timeout or no answer". |

## General UI behavior

- **One call at a time**: `RunAsync()` disables all action buttons and shows a wait cursor while a request is in flight.
- **Nothing is stored**: credentials and responses live only in memory; the only file output is the optional `.dpl` save.
- **Omron PLC tab**: `Form_OmronPLCComm` is embedded here at runtime (constructor of `CartoningTestForm`); it talks to the PLC via libplctag/EtherNet-IP and can export tag reports (CSV/XLSX/DOCX/PDF via `ReportExporter`).

## Diagram

See `docs/CartoningTestForm_layout.drawio` (open in draw.io) for a visual map of the form and the numbered call flow.

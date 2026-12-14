using libplctag;
using libplctag.DataTypes;

/*
_partCountTag = new Tag<DintPlcMapper, int>()
{
    Name = "PartCount",
    Gateway = "192.168.250.1",
    Path = "1,0",
    PlcType = PlcType.Omron,
    Protocol = Protocol.ab_eip,
    Timeout = TimeSpan.FromSeconds(2)
};
private async void timer1_Tick(object sender, EventArgs e)
{
    if (_isBusy) return;
    _isBusy = true;

    try
    {
        // Read asynchronously so the Windows Forms UI never freezes
        await _partCountTag.ReadAsync();
        label1.Text = $"Part Count: {_partCountTag.Value}";
    }
    catch (Exception ex)
    {
        label1.Text = $"PLC Offline / Error: {ex.Message}";
    }
    finally
    {
        _isBusy = false;
    }
}
private async void button1_Click(object sender, EventArgs e)
{
    try
    {
        _targetCountTag.Value = 500;
        await _targetCountTag.WriteAsync();
        MessageBox.Show("Successfully wrote 500 to TargetCount!");
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Write failed: {ex.Message}");
    }
}
*/

namespace OCS
{
    /// <summary>
    /// Omron PLC communication test screen using libplctag over EtherNet/IP (ab_eip).
    /// Define tags in the grid exactly as published in Sysmac Studio (Network Publish),
    /// click Connect to initialize them, then read/write manually or auto-poll.
    /// The UI is built in code so this file is self-contained (no designer file).
    /// </summary>
    public class Form_OmronPLCComm : Form
    {
        // ---- Connection controls ----
        private readonly TextBox txtGateway = new() { Text = "192.168.250.1", Width = 140 };
        private readonly TextBox txtPath = new() { Text = "18,192.168.250.1", Width = 110 };
        private readonly NumericUpDown nudTimeout = new() { Minimum = 1, Maximum = 30, Value = 2, Width = 55 };
        private readonly Button btnConnect = new() { Text = "Connect / Reconnect", AutoSize = true };
        private readonly Button btnDisconnect = new() { Text = "Disconnect", AutoSize = true, Enabled = false };
        private readonly Label lblConnStatus = new() { Text = "Not connected", AutoSize = true, ForeColor = Color.Gray };

        // ---- Action controls ----
        private readonly Button btnReadAll = new() { Text = "Read All", AutoSize = true };
        private readonly Button btnWriteAll = new() { Text = "Write All", AutoSize = true };
        private readonly Button btnExport = new() { Text = "Export Report...", AutoSize = true };
        private readonly CheckBox chkPoll = new() { Text = "Auto-poll every", AutoSize = true };
        private readonly NumericUpDown nudInterval = new() { Minimum = 100, Maximum = 60000, Increment = 100, Value = 500, Width = 70 };
        private readonly Label lblMs = new() { Text = "ms", AutoSize = true };

        // ---- Tag grid ----
        private readonly DataGridView dgv = new();
        private readonly DataGridViewTextBoxColumn colTagName = new() { HeaderText = "Tag Name", Name = "colTagName", FillWeight = 24 };
        private readonly DataGridViewComboBoxColumn colType = new() { HeaderText = "Type", Name = "colType", FillWeight = 10 };
        private readonly DataGridViewComboBoxColumn colAccess = new() { HeaderText = "Access", Name = "colAccess", FillWeight = 12 };
        private readonly DataGridViewTextBoxColumn colRead = new() { HeaderText = "Read Value", Name = "colRead", ReadOnly = true, FillWeight = 14 };
        private readonly DataGridViewTextBoxColumn colWrite = new() { HeaderText = "Write Value", Name = "colWrite", FillWeight = 14 };
        private readonly DataGridViewTextBoxColumn colStatus = new() { HeaderText = "Status", Name = "colStatus", ReadOnly = true, FillWeight = 26 };

        // ---- Log ----
        private readonly TextBox txtLog = new()
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        private readonly System.Windows.Forms.Timer pollTimer = new();
        private readonly List<Tag> _tags = new();
        private bool _busy;
        private bool _connected;
        private bool _configDirty;

        private static readonly string[] TypeNames = { "DINT", "INT", "REAL", "BOOL" };
        private static readonly string[] AccessNames = { "Read", "Write", "Read/Write" };

        public Form_OmronPLCComm()
        {
            Text = "Omron PLC Comm Test (libplctag / EtherNet-IP)";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(980, 660);
            MinimumSize = new Size(760, 480);

            BuildUi();
            WireEvents();
            SeedSampleTags();
        }

        // ---- UI construction -------------------------------------------------

        private void BuildUi()
        {
            // Top: connection settings
            var pnlConn = new FlowLayoutPanel { Dock = DockStyle.Top, Padding = new Padding(8, 6, 8, 2), AutoSize = true };
            pnlConn.Controls.AddRange(new Control[]
            {
                MakeLabel("Gateway (PLC IP):"), txtGateway,
                MakeLabel("Path:"), txtPath,
                MakeLabel("Timeout (s):"), nudTimeout,
                btnConnect, btnDisconnect, lblConnStatus
            });

            // Middle: tag grid
            colType.DataSource = TypeNames;
            colAccess.DataSource = AccessNames;
            dgv.Columns.AddRange(new DataGridViewColumn[] { colTagName, colType, colAccess, colRead, colWrite, colStatus });
            dgv.Dock = DockStyle.Fill;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.AllowUserToAddRows = true;      // last empty row adds a new tag
            dgv.AllowUserToDeleteRows = true;
            dgv.RowHeadersVisible = false;
            dgv.EditMode = DataGridViewEditMode.EditOnEnter;
            dgv.SelectionMode = DataGridViewSelectionMode.CellSelect;

            // Bottom: log
            var grpLog = new GroupBox { Text = "Log", Dock = DockStyle.Bottom, Height = 150 };
            grpLog.Controls.Add(txtLog);

            // Action bar between grid and log
            var pnlActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Padding = new Padding(8, 4, 8, 4), AutoSize = true };
            pnlActions.Controls.AddRange(new Control[] { btnReadAll, btnWriteAll, btnExport, chkPoll, nudInterval, lblMs });

            // Fill order matters: Fill control must be added last
            Controls.Add(dgv);
            Controls.Add(pnlActions);
            Controls.Add(grpLog);
            Controls.Add(pnlConn);
        }

        private static Label MakeLabel(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(10, 6, 2, 0) };

        private void WireEvents()
        {
            btnConnect.Click += async (_, _) => await ConnectAsync();
            btnDisconnect.Click += (_, _) => Disconnect();
            btnReadAll.Click += async (_, _) => await ReadAllAsync(fromPoll: false);
            btnWriteAll.Click += async (_, _) => await WriteAllAsync();
            btnExport.Click += (_, _) => ExportReport();

            chkPoll.CheckedChanged += (_, _) =>
            {
                pollTimer.Interval = (int)nudInterval.Value;
                pollTimer.Enabled = chkPoll.Checked;
            };
            nudInterval.ValueChanged += (_, _) => pollTimer.Interval = (int)nudInterval.Value;
            pollTimer.Tick += async (_, _) => await ReadAllAsync(fromPoll: true);

            // Editing tag name/type/access invalidates the current connection
            dgv.CellEndEdit += (_, e) =>
            {
                if (_connected && e.ColumnIndex >= 0 &&
                    (e.ColumnIndex == colTagName.Index || e.ColumnIndex == colType.Index || e.ColumnIndex == colAccess.Index))
                {
                    _configDirty = true;
                    lblConnStatus.Text = "Config changed - click Connect";
                    lblConnStatus.ForeColor = Color.DarkOrange;
                }
            };

            // Sensible defaults for the blank "new row"
            dgv.DefaultValuesNeeded += (_, e) =>
            {
                e.Row.Cells[colType.Name].Value = "DINT";
                e.Row.Cells[colAccess.Name].Value = "Read/Write";
            };

            FormClosing += (_, _) => { pollTimer.Stop(); Disconnect(); };
        }

        private void SeedSampleTags()
        {
            // Edit these to match your Sysmac Studio Network Publish names.
            AddRow("PartCount", "DINT", "Read", "");
            AddRow("TargetCount", "DINT", "Read/Write", "500");
            AddRow("LineRunning", "BOOL", "Read/Write", "true");
            AddRow("LineSpeed", "REAL", "Read", "");
            AddRow("BatchQty", "INT", "Read/Write", "10");
            AddRow("EStopActive", "BOOL", "Read", "");
        }

        private void AddRow(string name, string type, string access, string writeValue)
            => dgv.Rows.Add(name, type, access, "", writeValue, "");

        // ---- Tag lifecycle ---------------------------------------------------

        private IEnumerable<DataGridViewRow> DataRows()
        {
            foreach (DataGridViewRow row in dgv.Rows)
                if (!row.IsNewRow)
                    yield return row;
        }

        private Tag CreateTag(string name) => new()
        {
            Name = name,
            Gateway = txtGateway.Text.Trim(),
            Path = txtPath.Text.Trim(),
            PlcType = PlcType.Omron,
            Protocol = Protocol.ab_eip,
            Timeout = TimeSpan.FromSeconds((double)nudTimeout.Value)
        };

        private async Task ConnectAsync()
        {
            if (_busy) return;
            _busy = true;
            chkPoll.Checked = false;
            Disconnect(); // drop old tags before rebuilding

            Log($"Connecting to {txtGateway.Text.Trim()} (path {txtPath.Text.Trim()})...");
            int ok = 0, failed = 0;

            try
            {
                foreach (var row in DataRows())
                {
                    var name = Convert.ToString(row.Cells[colTagName.Name].Value)?.Trim();
                    if (string.IsNullOrEmpty(name))
                    {
                        SetCell(row, colStatus, "(no tag name)");
                        continue;
                    }

                    var tag = CreateTag(name);
                    row.Tag = tag;
                    try
                    {
                        await tag.InitializeAsync();
                        _tags.Add(tag);
                        SetCell(row, colStatus, "OK");
                        ok++;
                    }
                    catch (Exception ex)
                    {
                        tag.Dispose();
                        row.Tag = null;
                        SetCell(row, colStatus, ex.Message);
                        Log($"Init '{name}' failed: {ex.Message}");
                        failed++;
                    }
                }
            }
            finally
            {
                _connected = ok > 0;
                _configDirty = false;
                _busy = false;
                btnDisconnect.Enabled = _connected;
                lblConnStatus.Text = _connected ? $"Connected ({ok} tags)" : "Not connected";
                lblConnStatus.ForeColor = _connected ? Color.Green : Color.Red;
                Log($"Connect finished: {ok} OK, {failed} failed.");
            }
        }

        private void Disconnect()
        {
            chkPoll.Checked = false;
            foreach (var tag in _tags) tag.Dispose();
            _tags.Clear();
            foreach (var row in DataRows()) row.Tag = null;
            if (_connected)
            {
                _connected = false;
                btnDisconnect.Enabled = false;
                lblConnStatus.Text = "Not connected";
                lblConnStatus.ForeColor = Color.Gray;
                Log("Disconnected.");
            }
        }

        // ---- Read / write ------------------------------------------------------

        private async Task ReadAllAsync(bool fromPoll)
        {
            if (_busy) return;
            if (!EnsureConnected(fromPoll)) return;
            _busy = true;
            try
            {
                foreach (var row in DataRows())
                {
                    if (row.Tag is not Tag tag) continue;
                    var access = Convert.ToString(row.Cells[colAccess.Name].Value) ?? "Read";
                    if (!access.Contains("Read")) continue;

                    try
                    {
                        await tag.ReadAsync();
                        SetCell(row, colRead, FormatValue(tag, GetTypeName(row)));
                        SetCell(row, colStatus, $"OK @ {DateTime.Now:HH:mm:ss}");
                    }
                    catch (Exception ex)
                    {
                        SetCell(row, colStatus, $"Read: {ex.Message}");
                        if (!fromPoll) Log($"Read failed: {ex.Message}");
                    }
                }
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task WriteAllAsync()
        {
            if (_busy) return;
            if (!EnsureConnected(fromPoll: false)) return;
            _busy = true;
            try
            {
                foreach (var row in DataRows())
                {
                    if (row.Tag is not Tag tag) continue;
                    var access = Convert.ToString(row.Cells[colAccess.Name].Value) ?? "Read";
                    if (!access.Contains("Write")) continue;

                    var raw = Convert.ToString(row.Cells[colWrite.Name].Value)?.Trim();
                    if (string.IsNullOrEmpty(raw)) continue; // nothing entered, skip

                    var type = GetTypeName(row);
                    try
                    {
                        ApplyWrite(tag, type, raw);
                        await tag.WriteAsync();
                        SetCell(row, colStatus, $"Wrote '{raw}' @ {DateTime.Now:HH:mm:ss}");
                        Log($"Wrote {type} '{raw}' to {tag.Name}");
                    }
                    catch (Exception ex)
                    {
                        SetCell(row, colStatus, $"Write: {ex.Message}");
                        Log($"Write to '{tag.Name}' failed: {ex.Message}");
                    }
                }
            }
            finally
            {
                _busy = false;
            }
        }

        private bool EnsureConnected(bool fromPoll)
        {
            if (_connected && !_configDirty) return true;
            if (!fromPoll)
                MessageBox.Show(this, _configDirty
                    ? "Tag config changed - click Connect first."
                    : "Not connected - click Connect first.",
                    "Omron PLC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // ---- Value helpers -----------------------------------------------------

        private string GetTypeName(DataGridViewRow row)
            => Convert.ToString(row.Cells[colType.Name].Value) ?? "DINT";

        private static string FormatValue(Tag tag, string type) => type switch
        {
            "INT" => tag.GetInt16(0).ToString(),
            "REAL" => tag.GetFloat32(0).ToString("0.###"),
            "BOOL" => tag.GetBit(0).ToString(),
            _ => tag.GetInt32(0).ToString(),
        };

        private static void ApplyWrite(Tag tag, string type, string raw)
        {
            switch (type)
            {
                case "INT":
                    tag.SetInt16(0, short.Parse(raw));
                    break;
                case "REAL":
                    tag.SetFloat32(0, float.Parse(raw));
                    break;
                case "BOOL":
                    bool b = raw.Equals("true", StringComparison.OrdinalIgnoreCase) || raw == "1"
                          || raw.Equals("on", StringComparison.OrdinalIgnoreCase);
                    tag.SetBit(0, b);
                    break;
                default: // DINT
                    tag.SetInt32(0, int.Parse(raw));
                    break;
            }
        }

        // ---- Report export -----------------------------------------------------

        /// <summary>Exports the current tag grid to CSV, XLSX, DOCX and PDF in a chosen folder.</summary>
        private async void ExportReport()
        {
            using var dlg = new FolderBrowserDialog { Description = "Choose a folder for the report files" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var stem = Path.Combine(dlg.SelectedPath, $"PLCReport_{stamp}");
            var headers = new[] { "Tag Name", "Type", "Access", "Read Value", "Write Value", "Status" };
            var rows = DataRows()
                .Select(r => new object?[]
                {
                    Convert.ToString(r.Cells[colTagName.Name].Value),
                    Convert.ToString(r.Cells[colType.Name].Value),
                    Convert.ToString(r.Cells[colAccess.Name].Value),
                    Convert.ToString(r.Cells[colRead.Name].Value),
                    Convert.ToString(r.Cells[colWrite.Name].Value),
                    Convert.ToString(r.Cells[colStatus.Name].Value),
                })
                .ToList();

            try
            {
                Cursor = Cursors.WaitCursor;
                await ReportExporter.ExportAll(stem + ".csv", stem + ".xlsx", stem + ".docx", stem + ".pdf",
                                               "Omron PLC Tag Report", headers, rows);
                Log($"Report exported: {stem}.csv/.xlsx/.docx/.pdf");
                MessageBox.Show(this, $"Report exported to:\n{dlg.SelectedPath}", "Export Report",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log($"Report export failed: {ex.Message}");
                MessageBox.Show(this, $"Export failed: {ex.Message}", "Export Report",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ---- Misc --------------------------------------------------------------

        private static void SetCell(DataGridViewRow row, DataGridViewColumn col, object? value)
            => row.Cells[col.Name].Value = value;

        private void Log(string message)
        {
            if (txtLog.TextLength > 30000) txtLog.Clear(); // keep the log bounded
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}");
        }
    }
}

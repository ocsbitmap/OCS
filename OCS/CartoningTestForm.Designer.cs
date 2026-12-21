namespace OCS
{
    partial class CartoningTestForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            grpConnection = new GroupBox();
            lblBaseUrl = new Label();
            txtBaseUrl = new TextBox();
            lblClientId = new Label();
            txtClientId = new TextBox();
            lblClientSecret = new Label();
            txtClientSecret = new TextBox();
            btnGetToken = new Button();
            btnPing = new Button();
            lblTokenStatus = new Label();
            grpLineTier = new GroupBox();
            lblLine = new Label();
            txtLine = new TextBox();
            lblTier = new Label();
            cmbTier = new ComboBox();
            lblReqTime = new Label();
            txtReqTime = new TextBox();
            chkAutoTime = new CheckBox();
            tabMain = new TabControl();
            tabSo = new TabPage();
            btnSoDetails = new Button();
            txtSoResult = new TextBox();
            tabCarton = new TabPage();
            btnCartonLabel = new Button();
            btnRetrySame = new Button();
            btnSaveCommands = new Button();
            btnPrintArgox = new Button();
            lblPrinterStatus = new Label();
            lblCartonSummaryCaption = new Label();
            txtCartonSummary = new TextBox();
            txtCartonResult = new TextBox();
            tabClearance = new TabPage();
            lblLcPo = new Label();
            txtLcPo = new TextBox();
            lblLcItem = new Label();
            txtLcItem = new TextBox();
            lblLcLeft = new Label();
            numLcLeft = new NumericUpDown();
            btnLineClearance = new Button();
            txtLcResult = new TextBox();
            grpLog = new GroupBox();
            btnClearLog = new Button();
            txtLog = new TextBox();
            grpConnection.SuspendLayout();
            grpLineTier.SuspendLayout();
            tabMain.SuspendLayout();
            tabSo.SuspendLayout();
            tabCarton.SuspendLayout();
            tabClearance.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numLcLeft).BeginInit();
            grpLog.SuspendLayout();
            SuspendLayout();
            // 
            // grpConnection
            // 
            grpConnection.Controls.Add(lblBaseUrl);
            grpConnection.Controls.Add(txtBaseUrl);
            grpConnection.Controls.Add(lblClientId);
            grpConnection.Controls.Add(txtClientId);
            grpConnection.Controls.Add(lblClientSecret);
            grpConnection.Controls.Add(txtClientSecret);
            grpConnection.Controls.Add(btnGetToken);
            grpConnection.Controls.Add(btnPing);
            grpConnection.Controls.Add(lblTokenStatus);
            grpConnection.Location = new Point(12, 8);
            grpConnection.Name = "grpConnection";
            grpConnection.Size = new Size(976, 92);
            grpConnection.TabIndex = 0;
            grpConnection.TabStop = false;
            grpConnection.Text = "Connection / Security token";
            // 
            // lblBaseUrl
            // 
            lblBaseUrl.AutoSize = true;
            lblBaseUrl.Location = new Point(12, 26);
            lblBaseUrl.Name = "lblBaseUrl";
            lblBaseUrl.Size = new Size(59, 15);
            lblBaseUrl.TabIndex = 0;
            lblBaseUrl.Text = "Base URL";
            // 
            // txtBaseUrl
            // 
            txtBaseUrl.Location = new Point(85, 23);
            txtBaseUrl.Name = "txtBaseUrl";
            txtBaseUrl.Size = new Size(430, 23);
            txtBaseUrl.TabIndex = 1;
            // 
            // lblClientId
            // 
            lblClientId.AutoSize = true;
            lblClientId.Location = new Point(12, 57);
            lblClientId.Name = "lblClientId";
            lblClientId.Size = new Size(54, 15);
            lblClientId.TabIndex = 2;
            lblClientId.Text = "Client ID";
            // 
            // txtClientId
            // 
            txtClientId.Location = new Point(85, 54);
            txtClientId.Name = "txtClientId";
            txtClientId.Size = new Size(150, 23);
            txtClientId.TabIndex = 3;
            // 
            // lblClientSecret
            // 
            lblClientSecret.AutoSize = true;
            lblClientSecret.Location = new Point(250, 57);
            lblClientSecret.Name = "lblClientSecret";
            lblClientSecret.Size = new Size(44, 15);
            lblClientSecret.TabIndex = 4;
            lblClientSecret.Text = "Secret";
            // 
            // txtClientSecret
            // 
            txtClientSecret.Location = new Point(310, 54);
            txtClientSecret.Name = "txtClientSecret";
            txtClientSecret.PasswordChar = '*';
            txtClientSecret.Size = new Size(205, 23);
            txtClientSecret.TabIndex = 5;
            // 
            // btnGetToken
            // 
            btnGetToken.Location = new Point(535, 21);
            btnGetToken.Name = "btnGetToken";
            btnGetToken.Size = new Size(110, 26);
            btnGetToken.TabIndex = 6;
            btnGetToken.Text = "1. Get Token";
            btnGetToken.UseVisualStyleBackColor = true;
            btnGetToken.Click += btnGetToken_Click;
            // 
            // btnPing
            // 
            btnPing.Location = new Point(651, 21);
            btnPing.Name = "btnPing";
            btnPing.Size = new Size(70, 26);
            btnPing.TabIndex = 7;
            btnPing.Text = "Ping";
            btnPing.UseVisualStyleBackColor = true;
            btnPing.Click += btnPing_Click;
            // 
            // lblTokenStatus
            // 
            lblTokenStatus.AutoSize = true;
            lblTokenStatus.Location = new Point(535, 60);
            lblTokenStatus.Name = "lblTokenStatus";
            lblTokenStatus.Size = new Size(63, 15);
            lblTokenStatus.TabIndex = 8;
            lblTokenStatus.Text = "(no token)";
            // 
            // grpLineTier
            // 
            grpLineTier.Controls.Add(lblLine);
            grpLineTier.Controls.Add(txtLine);
            grpLineTier.Controls.Add(lblTier);
            grpLineTier.Controls.Add(cmbTier);
            grpLineTier.Controls.Add(lblReqTime);
            grpLineTier.Controls.Add(txtReqTime);
            grpLineTier.Controls.Add(chkAutoTime);
            grpLineTier.Location = new Point(12, 106);
            grpLineTier.Name = "grpLineTier";
            grpLineTier.Size = new Size(976, 50);
            grpLineTier.TabIndex = 1;
            grpLineTier.TabStop = false;
            grpLineTier.Text = "Line / Tier";
            // 
            // lblLine
            // 
            lblLine.AutoSize = true;
            lblLine.Location = new Point(12, 24);
            lblLine.Name = "lblLine";
            lblLine.Size = new Size(33, 15);
            lblLine.TabIndex = 0;
            lblLine.Text = "Line";
            // 
            // txtLine
            // 
            txtLine.Location = new Point(50, 21);
            txtLine.Name = "txtLine";
            txtLine.Size = new Size(70, 23);
            txtLine.TabIndex = 1;
            txtLine.Text = "L35";
            // 
            // lblTier
            // 
            lblTier.AutoSize = true;
            lblTier.Location = new Point(140, 24);
            lblTier.Name = "lblTier";
            lblTier.Size = new Size(29, 15);
            lblTier.TabIndex = 2;
            lblTier.Text = "Tier";
            // 
            // cmbTier
            // 
            cmbTier.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTier.FormattingEnabled = true;
            cmbTier.Location = new Point(185, 20);
            cmbTier.Name = "cmbTier";
            cmbTier.Size = new Size(70, 23);
            cmbTier.TabIndex = 3;
            // 
            // lblReqTime
            // 
            lblReqTime.AutoSize = true;
            lblReqTime.Location = new Point(280, 24);
            lblReqTime.Name = "lblReqTime";
            lblReqTime.Size = new Size(104, 15);
            lblReqTime.TabIndex = 4;
            lblReqTime.Text = "requestDateTime";
            // 
            // txtReqTime
            // 
            txtReqTime.Location = new Point(390, 21);
            txtReqTime.Name = "txtReqTime";
            txtReqTime.Size = new Size(200, 23);
            txtReqTime.TabIndex = 5;
            // 
            // chkAutoTime
            // 
            chkAutoTime.AutoSize = true;
            chkAutoTime.Checked = true;
            chkAutoTime.CheckState = CheckState.Checked;
            chkAutoTime.Location = new Point(610, 23);
            chkAutoTime.Name = "chkAutoTime";
            chkAutoTime.Size = new Size(190, 19);
            chkAutoTime.TabIndex = 6;
            chkAutoTime.Text = "new time automatically per call";
            chkAutoTime.UseVisualStyleBackColor = true;
            // 
            // tabMain
            // 
            tabMain.Controls.Add(tabSo);
            tabMain.Controls.Add(tabCarton);
            tabMain.Controls.Add(tabClearance);
            tabMain.Location = new Point(12, 162);
            tabMain.Name = "tabMain";
            tabMain.SelectedIndex = 0;
            tabMain.Size = new Size(976, 420);
            tabMain.TabIndex = 2;
            // 
            // tabSo
            // 
            tabSo.Controls.Add(btnSoDetails);
            tabSo.Controls.Add(txtSoResult);
            tabSo.Location = new Point(4, 24);
            tabSo.Name = "tabSo";
            tabSo.Size = new Size(968, 392);
            tabSo.TabIndex = 0;
            tabSo.Text = "SO details";
            tabSo.UseVisualStyleBackColor = true;
            // 
            // btnSoDetails
            // 
            btnSoDetails.Location = new Point(10, 10);
            btnSoDetails.Name = "btnSoDetails";
            btnSoDetails.Size = new Size(160, 28);
            btnSoDetails.TabIndex = 0;
            btnSoDetails.Text = "2. Get SO details";
            btnSoDetails.UseVisualStyleBackColor = true;
            btnSoDetails.Click += btnSoDetails_Click;
            // 
            // txtSoResult
            // 
            txtSoResult.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtSoResult.Font = new Font("Consolas", 9F);
            txtSoResult.Location = new Point(10, 46);
            txtSoResult.Multiline = true;
            txtSoResult.Name = "txtSoResult";
            txtSoResult.ReadOnly = true;
            txtSoResult.ScrollBars = ScrollBars.Both;
            txtSoResult.Size = new Size(948, 336);
            txtSoResult.TabIndex = 1;
            // 
            // tabCarton
            // 
            tabCarton.Controls.Add(btnCartonLabel);
            tabCarton.Controls.Add(btnRetrySame);
            tabCarton.Controls.Add(btnSaveCommands);
            tabCarton.Controls.Add(btnPrintArgox);
            tabCarton.Controls.Add(lblPrinterStatus);
            tabCarton.Controls.Add(lblCartonSummaryCaption);
            tabCarton.Controls.Add(txtCartonSummary);
            tabCarton.Controls.Add(txtCartonResult);
            tabCarton.Location = new Point(4, 24);
            tabCarton.Name = "tabCarton";
            tabCarton.Size = new Size(968, 392);
            tabCarton.TabIndex = 1;
            tabCarton.Text = "Carton label (PPLA code)";
            tabCarton.UseVisualStyleBackColor = true;
            // 
            // btnCartonLabel
            // 
            btnCartonLabel.Location = new Point(10, 10);
            btnCartonLabel.Name = "btnCartonLabel";
            btnCartonLabel.Size = new Size(180, 28);
            btnCartonLabel.TabIndex = 0;
            btnCartonLabel.Text = "3. Get carton label";
            btnCartonLabel.UseVisualStyleBackColor = true;
            btnCartonLabel.Click += btnCartonLabel_Click;
            // 
            // btnRetrySame
            // 
            btnRetrySame.Location = new Point(196, 10);
            btnRetrySame.Name = "btnRetrySame";
            btnRetrySame.Size = new Size(180, 28);
            btnRetrySame.TabIndex = 1;
            btnRetrySame.Text = "Retry same request";
            btnRetrySame.UseVisualStyleBackColor = true;
            btnRetrySame.Click += btnRetrySame_Click;
            // 
            // btnSaveCommands
            // 
            btnSaveCommands.Location = new Point(382, 10);
            btnSaveCommands.Name = "btnSaveCommands";
            btnSaveCommands.Size = new Size(180, 28);
            btnSaveCommands.TabIndex = 2;
            btnSaveCommands.Text = "Save commands to file";
            btnSaveCommands.UseVisualStyleBackColor = true;
            btnSaveCommands.Click += btnSaveCommands_Click;
            // 
            // btnPrintArgox
            // 
            btnPrintArgox.Location = new Point(568, 10);
            btnPrintArgox.Name = "btnPrintArgox";
            btnPrintArgox.Size = new Size(150, 28);
            btnPrintArgox.TabIndex = 5;
            btnPrintArgox.Text = "Print on Argox IX4";
            btnPrintArgox.UseVisualStyleBackColor = true;
            btnPrintArgox.Click += btnPrintArgox_Click;
            // 
            // lblPrinterStatus
            // 
            lblPrinterStatus.AutoSize = true;
            lblPrinterStatus.ForeColor = SystemColors.GrayText;
            lblPrinterStatus.Location = new Point(724, 17);
            lblPrinterStatus.Name = "lblPrinterStatus";
            lblPrinterStatus.TabIndex = 6;
            lblPrinterStatus.Text = "\u25cf printer idle";
            // 
            // lblCartonSummaryCaption
            // 
            lblCartonSummaryCaption.AutoSize = true;
            lblCartonSummaryCaption.Location = new Point(10, 45);
            lblCartonSummaryCaption.Name = "lblCartonSummaryCaption";
            lblCartonSummaryCaption.Size = new Size(56, 15);
            lblCartonSummaryCaption.TabIndex = 3;
            lblCartonSummaryCaption.Text = "Summary";
            // 
            // txtCartonSummary
            // 
            txtCartonSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtCartonSummary.Font = new Font("Consolas", 9F);
            txtCartonSummary.Location = new Point(10, 63);
            txtCartonSummary.Multiline = true;
            txtCartonSummary.Name = "txtCartonSummary";
            txtCartonSummary.ReadOnly = true;
            txtCartonSummary.ScrollBars = ScrollBars.Vertical;
            txtCartonSummary.Size = new Size(948, 130);
            txtCartonSummary.TabIndex = 4;
            // 
            // txtCartonResult
            // 
            txtCartonResult.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtCartonResult.Font = new Font("Consolas", 9F);
            txtCartonResult.Location = new Point(10, 199);
            txtCartonResult.Multiline = true;
            txtCartonResult.Name = "txtCartonResult";
            txtCartonResult.ReadOnly = true;
            txtCartonResult.ScrollBars = ScrollBars.Both;
            txtCartonResult.Size = new Size(948, 183);
            txtCartonResult.TabIndex = 5;
            // 
            // tabClearance
            // 
            tabClearance.Controls.Add(lblLcPo);
            tabClearance.Controls.Add(txtLcPo);
            tabClearance.Controls.Add(lblLcItem);
            tabClearance.Controls.Add(txtLcItem);
            tabClearance.Controls.Add(lblLcLeft);
            tabClearance.Controls.Add(numLcLeft);
            tabClearance.Controls.Add(btnLineClearance);
            tabClearance.Controls.Add(txtLcResult);
            tabClearance.Location = new Point(4, 24);
            tabClearance.Name = "tabClearance";
            tabClearance.Size = new Size(968, 392);
            tabClearance.TabIndex = 2;
            tabClearance.Text = "Line clearance";
            tabClearance.UseVisualStyleBackColor = true;
            // 
            // lblLcPo
            // 
            lblLcPo.AutoSize = true;
            lblLcPo.Location = new Point(10, 17);
            lblLcPo.Name = "lblLcPo";
            lblLcPo.Size = new Size(55, 15);
            lblLcPo.TabIndex = 0;
            lblLcPo.Text = "poNumber";
            // 
            // txtLcPo
            // 
            txtLcPo.Location = new Point(80, 14);
            txtLcPo.Name = "txtLcPo";
            txtLcPo.Size = new Size(170, 23);
            txtLcPo.TabIndex = 1;
            // 
            // lblLcItem
            // 
            lblLcItem.AutoSize = true;
            lblLcItem.Location = new Point(266, 17);
            lblLcItem.Name = "lblLcItem";
            lblLcItem.Size = new Size(39, 15);
            lblLcItem.TabIndex = 2;
            lblLcItem.Text = "itemId";
            // 
            // txtLcItem
            // 
            txtLcItem.Location = new Point(320, 14);
            txtLcItem.Name = "txtLcItem";
            txtLcItem.Size = new Size(170, 23);
            txtLcItem.TabIndex = 3;
            // 
            // lblLcLeft
            // 
            lblLcLeft.AutoSize = true;
            lblLcLeft.Location = new Point(512, 17);
            lblLcLeft.Name = "lblLcLeft";
            lblLcLeft.Size = new Size(120, 15);
            lblLcLeft.TabIndex = 4;
            lblLcLeft.Text = "Left-over inner boxes";
            // 
            // numLcLeft
            // 
            numLcLeft.Location = new Point(640, 14);
            numLcLeft.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            numLcLeft.Name = "numLcLeft";
            numLcLeft.Size = new Size(80, 23);
            numLcLeft.TabIndex = 5;
            // 
            // btnLineClearance
            // 
            btnLineClearance.Location = new Point(740, 12);
            btnLineClearance.Name = "btnLineClearance";
            btnLineClearance.Size = new Size(200, 28);
            btnLineClearance.TabIndex = 6;
            btnLineClearance.Text = "4. Send line clearance";
            btnLineClearance.UseVisualStyleBackColor = true;
            btnLineClearance.Click += btnLineClearance_Click;
            // 
            // txtLcResult
            // 
            txtLcResult.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtLcResult.Font = new Font("Consolas", 9F);
            txtLcResult.Location = new Point(10, 48);
            txtLcResult.Multiline = true;
            txtLcResult.Name = "txtLcResult";
            txtLcResult.ReadOnly = true;
            txtLcResult.ScrollBars = ScrollBars.Both;
            txtLcResult.Size = new Size(948, 334);
            txtLcResult.TabIndex = 7;
            // 
            // grpLog
            // 
            grpLog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grpLog.Controls.Add(btnClearLog);
            grpLog.Controls.Add(txtLog);
            grpLog.Location = new Point(12, 588);
            grpLog.Name = "grpLog";
            grpLog.Size = new Size(976, 160);
            grpLog.TabIndex = 3;
            grpLog.TabStop = false;
            grpLog.Text = "Request / response log";
            // 
            // btnClearLog
            // 
            btnClearLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClearLog.Location = new Point(891, 16);
            btnClearLog.Name = "btnClearLog";
            btnClearLog.Size = new Size(75, 23);
            btnClearLog.TabIndex = 1;
            btnClearLog.Text = "Clear";
            btnClearLog.UseVisualStyleBackColor = true;
            btnClearLog.Click += btnClearLog_Click;
            // 
            // txtLog
            // 
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtLog.Font = new Font("Consolas", 8.25F);
            txtLog.Location = new Point(10, 42);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(956, 108);
            txtLog.TabIndex = 0;
            // 
            // CartoningTestForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1000, 760);
            Controls.Add(grpConnection);
            Controls.Add(grpLineTier);
            Controls.Add(tabMain);
            Controls.Add(grpLog);
            MinimumSize = new Size(900, 600);
            Name = "CartoningTestForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "OCS – eFloor Online Cartoning API test";
            grpConnection.ResumeLayout(false);
            grpConnection.PerformLayout();
            grpLineTier.ResumeLayout(false);
            grpLineTier.PerformLayout();
            tabMain.ResumeLayout(false);
            tabSo.ResumeLayout(false);
            tabSo.PerformLayout();
            tabCarton.ResumeLayout(false);
            tabCarton.PerformLayout();
            tabClearance.ResumeLayout(false);
            tabClearance.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numLcLeft).EndInit();
            grpLog.ResumeLayout(false);
            grpLog.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private GroupBox grpConnection;
        private Label lblBaseUrl;
        private TextBox txtBaseUrl;
        private Label lblClientId;
        private TextBox txtClientId;
        private Label lblClientSecret;
        private TextBox txtClientSecret;
        private Button btnGetToken;
        private Button btnPing;
        private Label lblTokenStatus;
        private GroupBox grpLineTier;
        private Label lblLine;
        private TextBox txtLine;
        private Label lblTier;
        private ComboBox cmbTier;
        private Label lblReqTime;
        private TextBox txtReqTime;
        private CheckBox chkAutoTime;
        private TabControl tabMain;
        private TabPage tabSo;
        private Button btnSoDetails;
        private TextBox txtSoResult;
        private TabPage tabCarton;
        private Button btnCartonLabel;
        private Button btnRetrySame;
        private Button btnSaveCommands;
        private Button btnPrintArgox;
        private Label lblPrinterStatus;
        private Label lblCartonSummaryCaption;
        private TextBox txtCartonSummary;
        private TextBox txtCartonResult;
        private TabPage tabClearance;
        private Label lblLcPo;
        private TextBox txtLcPo;
        private Label lblLcItem;
        private TextBox txtLcItem;
        private Label lblLcLeft;
        private NumericUpDown numLcLeft;
        private Button btnLineClearance;
        private TextBox txtLcResult;
        private GroupBox grpLog;
        private Button btnClearLog;
        private TextBox txtLog;
    }
}

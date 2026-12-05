namespace WifiStationTool
{
    partial class Form1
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
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            pnlTop = new Panel();
            tlpTop = new TableLayoutPanel();
            lblCurrentWifi = new Label();
            lblCurrentAdapter = new Label();
            lblCurrentIp = new Label();
            btnRefreshStatus = new Button();
            pnlTopDivider = new Panel();
            splitMain = new SplitContainer();
            gridConfigs = new DataGridView();
            lblEmptyGrid = new Label();
            pnlDetail = new Panel();
            lblEmpty = new Label();
            tblDetail = new TableLayoutPanel();
            label1 = new Label();
            lblDetailName = new Label();
            label3 = new Label();
            lblDetailSsid = new Label();
            label5 = new Label();
            lblDetailPassword = new Label();
            label9 = new Label();
            lblDetailIp = new Label();
            label13 = new Label();
            lblDetailDns = new Label();
            label15 = new Label();
            lblDetailRemote = new Label();
            pnlActions = new Panel();
            tlpActions = new TableLayoutPanel();
            btnApply = new Button();
            btnScan = new Button();
            btnRdp = new Button();
            btnRollback = new Button();
            pnlActionsDivider = new Panel();
            pnlDetailHeader = new Panel();
            lblDetailTitle = new Label();
            pnlDetailHeaderDivider = new Panel();
            statusStrip1 = new StatusStrip();
            lblStatus = new ToolStripStatusLabel();
            lblStatusSpring = new ToolStripStatusLabel();
            lblAppVersion = new ToolStripStatusLabel();
            pnlToolbar = new Panel();
            flpToolbar = new FlowLayoutPanel();
            btnAdd = new Button();
            btnAddCurrent = new Button();
            btnDelete = new Button();
            btnImport = new Button();
            btnExport = new Button();
            pnlToolbarDivider = new Panel();
            pnlTop.SuspendLayout();
            tlpTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridConfigs).BeginInit();
            pnlDetail.SuspendLayout();
            tblDetail.SuspendLayout();
            pnlActions.SuspendLayout();
            tlpActions.SuspendLayout();
            pnlDetailHeader.SuspendLayout();
            statusStrip1.SuspendLayout();
            pnlToolbar.SuspendLayout();
            flpToolbar.SuspendLayout();
            SuspendLayout();

            // ===== 外壳：自定义标题栏 / 页签栏 / 页面容器 =====
            pnlChrome = new Panel();
        flpChrome = new FlowLayoutPanel();
            picLogo = new PictureBox();
            lblAppTitle = new Label();
            btnSettings = new TitleIconButton();
            btnTheme = new TitleIconButton();
            btnMin = new TitleIconButton();
            btnMax = new TitleIconButton();
            btnClose = new TitleIconButton();
            pnlTabs = new Panel();
            flpTabs = new FlowLayoutPanel();
            tabStations = new PageTab();
            tabScan = new PageTab();
            pnlPage1 = new Panel();
            pnlPage2 = new Panel();

            // 标题栏
            pnlChrome.Dock = DockStyle.Top;
            pnlChrome.Height = 44;
            pnlChrome.BackColor = Theme.Chrome;
            pnlChrome.Name = "pnlChrome";

            picLogo.BackColor = Color.Transparent;
            picLogo.Location = new Point(14, 11);
            picLogo.Size = new Size(22, 22);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.Name = "picLogo";

            lblAppTitle.AutoSize = false;
            lblAppTitle.Location = new Point(46, 0);
            lblAppTitle.Size = new Size(360, 44);
            lblAppTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblAppTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblAppTitle.ForeColor = Theme.TextPrimary;
            lblAppTitle.BackColor = Color.Transparent;
            lblAppTitle.Name = "lblAppTitle";
            lblAppTitle.Text = "崔渤的妙妙工具";

            btnSettings.Glyph = "\uE713";
            btnSettings.Name = "btnSettings";
            btnTheme.Glyph = "\uE706";
            btnTheme.Name = "btnTheme";
            btnMin.Glyph = "\uE921";
            btnMin.IsCaption = true;
            btnMin.Name = "btnMin";
            btnMax.Glyph = "\uE922";
            btnMax.IsCaption = true;
            btnMax.Name = "btnMax";
            btnClose.Glyph = "\uE8BB";
            btnClose.IsCaption = true;
            btnClose.IsClose = true;
            btnClose.Name = "btnClose";

            pnlChrome.Controls.Add(picLogo);
            pnlChrome.Controls.Add(lblAppTitle);
            flpChrome.Dock = DockStyle.Right;
            flpChrome.AutoSize = true;
            flpChrome.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpChrome.FlowDirection = FlowDirection.RightToLeft;
            flpChrome.WrapContents = false;
            flpChrome.Padding = new Padding(0, 7, 8, 7);
            flpChrome.BackColor = Color.Transparent;
            flpChrome.Name = "flpChrome";

            flpChrome.Controls.Add(btnClose);
            flpChrome.Controls.Add(btnMax);
            flpChrome.Controls.Add(btnMin);
            flpChrome.Controls.Add(btnTheme);
            flpChrome.Controls.Add(btnSettings);
            pnlChrome.Controls.Add(flpChrome);

            // 页签栏
            pnlTabs.Dock = DockStyle.Top;
            pnlTabs.Height = 52;
            pnlTabs.BackColor = Theme.ChromeTab;
            pnlTabs.Name = "pnlTabs";

            flpTabs.Dock = DockStyle.Fill;
            flpTabs.FlowDirection = FlowDirection.LeftToRight;
            flpTabs.WrapContents = false;
            flpTabs.Padding = new Padding(12, 7, 12, 7);
            flpTabs.BackColor = Color.Transparent;
            flpTabs.Name = "flpTabs";

            tabStations.Glyph = "\uE8F1";
            tabStations.Text = "工位配置";
            tabStations.Selected = true;
            tabStations.Name = "tabStations";
            tabScan.Glyph = "\uE721";
            tabScan.Text = "IP 扫描";
            tabScan.Name = "tabScan";

            flpTabs.Controls.Add(tabStations);
            flpTabs.Controls.Add(tabScan);
            pnlTabs.Controls.Add(flpTabs);

            // 页面容器
            pnlPage1.Dock = DockStyle.Fill;
            pnlPage1.BackColor = Theme.AppBackground;
            pnlPage1.Name = "pnlPage1";

            pnlPage2.Dock = DockStyle.Fill;
            pnlPage2.BackColor = Theme.AppBackground;
            pnlPage2.Visible = false;
            pnlPage2.Name = "pnlPage2";

            // 
            // pnlTop
            // 
            pnlTop.BackColor = Theme.TopBar;
            pnlTop.Controls.Add(tlpTop);
            pnlTop.Controls.Add(pnlTopDivider);
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Location = new Point(0, 0);
            pnlTop.Name = "pnlTop";
            pnlTop.Size = new Size(1000, 56);
            pnlTop.TabIndex = 0;
            // 
            // tlpTop
            // 
            tlpTop.ColumnCount = 5;
            tlpTop.ColumnStyles.Add(new ColumnStyle());
            tlpTop.ColumnStyles.Add(new ColumnStyle());
            tlpTop.ColumnStyles.Add(new ColumnStyle());
            tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            tlpTop.Controls.Add(lblCurrentWifi, 0, 0);
            tlpTop.Controls.Add(lblCurrentAdapter, 1, 0);
            tlpTop.Controls.Add(lblCurrentIp, 2, 0);
            tlpTop.Controls.Add(btnRefreshStatus, 4, 0);
            tlpTop.Dock = DockStyle.Fill;
            tlpTop.Location = new Point(0, 0);
            tlpTop.Name = "tlpTop";
            tlpTop.Padding = new Padding(16, 0, 16, 0);
            tlpTop.RowCount = 1;
            tlpTop.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpTop.Size = new Size(1000, 55);
            tlpTop.TabIndex = 0;
            // 
            // lblCurrentWifi
            // 
            lblCurrentWifi.Anchor = AnchorStyles.Left;
            lblCurrentWifi.AutoSize = true;
            lblCurrentWifi.ForeColor = Theme.TextSecondary;
            lblCurrentWifi.Margin = new Padding(0, 0, 32, 0);
            lblCurrentWifi.Name = "lblCurrentWifi";
            lblCurrentWifi.Size = new Size(108, 17);
            lblCurrentWifi.TabIndex = 0;
            lblCurrentWifi.Text = "当前 WiFi：未连接";
            // 
            // lblCurrentAdapter
            // 
            lblCurrentAdapter.Anchor = AnchorStyles.Left;
            lblCurrentAdapter.AutoSize = true;
            lblCurrentAdapter.ForeColor = Theme.TextSecondary;
            lblCurrentAdapter.Margin = new Padding(0, 0, 32, 0);
            lblCurrentAdapter.Name = "lblCurrentAdapter";
            lblCurrentAdapter.Size = new Size(56, 17);
            lblCurrentAdapter.TabIndex = 1;
            lblCurrentAdapter.Text = "网口：无";
            // 
            // lblCurrentIp
            // 
            lblCurrentIp.Anchor = AnchorStyles.Left;
            lblCurrentIp.AutoSize = true;
            lblCurrentIp.ForeColor = Theme.TextSecondary;
            lblCurrentIp.Margin = new Padding(0, 0, 32, 0);
            lblCurrentIp.Name = "lblCurrentIp";
            lblCurrentIp.Size = new Size(43, 17);
            lblCurrentIp.TabIndex = 2;
            lblCurrentIp.Text = "IP：无";
            // 
            // 
            // 
            // 
            // 
            // btnRefreshStatus
            // 
            btnRefreshStatus.Anchor = AnchorStyles.Right;
            btnRefreshStatus.BackColor = Theme.Surface;
            btnRefreshStatus.FlatAppearance.BorderColor = Theme.Border;
            btnRefreshStatus.FlatStyle = FlatStyle.Flat;
            btnRefreshStatus.ForeColor = Theme.TextSecondary;
            btnRefreshStatus.Location = new Point(896, 12);
            btnRefreshStatus.Margin = new Padding(0);
            btnRefreshStatus.Name = "btnRefreshStatus";
            btnRefreshStatus.Size = new Size(88, 32);
            btnRefreshStatus.TabIndex = 3;
            btnRefreshStatus.Text = "刷新状态";
            btnRefreshStatus.UseVisualStyleBackColor = false;
            // 
            // pnlTopDivider
            // 
            pnlTopDivider.BackColor = Theme.AccentDeep;
            pnlTopDivider.Dock = DockStyle.Bottom;
            pnlTopDivider.Location = new Point(0, 55);
            pnlTopDivider.Name = "pnlTopDivider";
            pnlTopDivider.Size = new Size(1000, 1);
            pnlTopDivider.TabIndex = 1;
            // 
            // splitMain
            // 
            splitMain.BackColor = Theme.Border;
            splitMain.Dock = DockStyle.Fill;
            splitMain.Location = new Point(0, 56);
            splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            splitMain.Panel1.BackColor = Theme.Surface;
            splitMain.Panel1.Controls.Add(gridConfigs);
            splitMain.Panel1.Controls.Add(lblEmptyGrid);
            // 最小宽度不在此处设死：高 DPI 下 WinForms 缩放分隔条时若与 Panel1MinSize 冲突会抛
            // InvalidOperationException。改由代码在 SplitterMoved / DpiChanged 中夹取（见 Form1.cs）。
            splitMain.Panel1MinSize = 0;
            // 
            // splitMain.Panel2
            // 
            splitMain.Panel2.BackColor = Theme.Surface;
            splitMain.Panel2.Controls.Add(pnlDetail);
            splitMain.Panel2MinSize = 0;
            splitMain.Size = new Size(1000, 537);
            splitMain.SplitterDistance = 480;
            splitMain.SplitterWidth = 1;
            splitMain.TabIndex = 1;
            // 
            // gridConfigs
            // 
            dataGridViewCellStyle1.BackColor = Theme.SurfaceAlt;
            gridConfigs.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            gridConfigs.AllowUserToAddRows = false;
            gridConfigs.AllowUserToDeleteRows = false;
            gridConfigs.AllowUserToResizeRows = false;
            gridConfigs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridConfigs.BackgroundColor = Theme.Surface;
            gridConfigs.BorderStyle = BorderStyle.None;
            gridConfigs.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridConfigs.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = Theme.Surface;
            dataGridViewCellStyle2.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
            dataGridViewCellStyle2.ForeColor = Theme.TextSecondary;
            dataGridViewCellStyle2.Padding = new Padding(10, 0, 0, 0);
            dataGridViewCellStyle2.SelectionBackColor = Theme.Surface;
            dataGridViewCellStyle2.SelectionForeColor = Theme.TextSecondary;
            dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
            gridConfigs.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            gridConfigs.ColumnHeadersHeight = 40;
            gridConfigs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = Theme.Surface;
            dataGridViewCellStyle3.ForeColor = Theme.TextPrimary;
            dataGridViewCellStyle3.Padding = new Padding(10, 0, 0, 0);
            dataGridViewCellStyle3.SelectionBackColor = Theme.AccentSoft;
            dataGridViewCellStyle3.SelectionForeColor = Theme.TextPrimary;
            dataGridViewCellStyle3.WrapMode = DataGridViewTriState.False;
            gridConfigs.DefaultCellStyle = dataGridViewCellStyle3;
            gridConfigs.Dock = DockStyle.Fill;
            gridConfigs.EnableHeadersVisualStyles = false;
            gridConfigs.GridColor = Theme.GridLine;
            gridConfigs.Location = new Point(0, 0);
            gridConfigs.Margin = new Padding(0);
            gridConfigs.MultiSelect = true;
            gridConfigs.Name = "gridConfigs";
            gridConfigs.ReadOnly = true;
            gridConfigs.RowHeadersVisible = false;
            gridConfigs.RowTemplate.Height = 38;
            gridConfigs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridConfigs.Size = new Size(480, 537);
            gridConfigs.TabIndex = 0;
            // 
            // lblEmptyGrid
            // 
            lblEmptyGrid.BackColor = Theme.Surface;
            lblEmptyGrid.Dock = DockStyle.Fill;
            lblEmptyGrid.ForeColor = Theme.TextMuted;
            lblEmptyGrid.Location = new Point(0, 0);
            lblEmptyGrid.Name = "lblEmptyGrid";
            lblEmptyGrid.Size = new Size(480, 537);
            lblEmptyGrid.TabIndex = 1;
            lblEmptyGrid.Text = "还没有任何配置\n点击下方「新增」，或「添加当前 WiFi」快速创建";
            lblEmptyGrid.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pnlDetail
            // 
            pnlDetail.BackColor = Theme.Surface;
            pnlDetail.Controls.Add(lblEmpty);
            pnlDetail.Controls.Add(tblDetail);
            pnlDetail.Controls.Add(pnlActions);
            pnlDetail.Controls.Add(pnlDetailHeader);
            pnlDetail.Dock = DockStyle.Fill;
            pnlDetail.Location = new Point(0, 0);
            pnlDetail.Margin = new Padding(0);
            pnlDetail.Name = "pnlDetail";
            pnlDetail.Padding = new Padding(20, 16, 20, 16);
            pnlDetail.Size = new Size(519, 537);
            pnlDetail.TabIndex = 0;
            // 
            // lblEmpty
            // 
            lblEmpty.BackColor = Theme.Surface;
            lblEmpty.Dock = DockStyle.Fill;
            lblEmpty.ForeColor = Theme.TextMuted;
            lblEmpty.Location = new Point(20, 58);
            lblEmpty.Name = "lblEmpty";
            lblEmpty.Size = new Size(479, 381);
            lblEmpty.TabIndex = 4;
            lblEmpty.Text = "左侧选择一个配置，查看详情";
            lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // tblDetail
            // 
            tblDetail.ColumnCount = 2;
            tblDetail.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            tblDetail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tblDetail.Controls.Add(label1, 0, 0);
            tblDetail.Controls.Add(lblDetailName, 1, 0);
            tblDetail.Controls.Add(label3, 0, 1);
            tblDetail.Controls.Add(lblDetailSsid, 1, 1);
            tblDetail.Controls.Add(label5, 0, 2);
            tblDetail.Controls.Add(lblDetailPassword, 1, 2);
            tblDetail.Controls.Add(label9, 0, 3);
            tblDetail.Controls.Add(lblDetailIp, 1, 3);
            tblDetail.Controls.Add(label13, 0, 4);
            tblDetail.Controls.Add(lblDetailDns, 1, 4);
            tblDetail.Controls.Add(label15, 0, 5);
            tblDetail.Controls.Add(lblDetailRemote, 1, 5);
            tblDetail.Dock = DockStyle.Fill;
            tblDetail.Location = new Point(20, 58);
            tblDetail.Margin = new Padding(0);
            tblDetail.Name = "tblDetail";
            tblDetail.RowCount = 7;
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tblDetail.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tblDetail.Size = new Size(479, 381);
            tblDetail.TabIndex = 0;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Left;
            label1.AutoSize = true;
            label1.ForeColor = Theme.TextSecondary;
            label1.Margin = new Padding(0);
            label1.Name = "label1";
            label1.Size = new Size(56, 17);
            label1.TabIndex = 0;
            label1.Text = "配置名称";
            // 
            // lblDetailName
            // 
            lblDetailName.Anchor = AnchorStyles.Left;
            lblDetailName.AutoSize = true;
            lblDetailName.ForeColor = Theme.TextPrimary;
            lblDetailName.Margin = new Padding(0);
            lblDetailName.Name = "lblDetailName";
            lblDetailName.Size = new Size(90, 17);
            lblDetailName.TabIndex = 1;
            lblDetailName.Text = "lblDetailName";
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Left;
            label3.AutoSize = true;
            label3.ForeColor = Theme.TextSecondary;
            label3.Margin = new Padding(0);
            label3.Name = "label3";
            label3.Size = new Size(59, 17);
            label3.TabIndex = 2;
            label3.Text = "WiFi 名称";
            // 
            // lblDetailSsid
            // 
            lblDetailSsid.Anchor = AnchorStyles.Left;
            lblDetailSsid.AutoSize = true;
            lblDetailSsid.ForeColor = Theme.TextPrimary;
            lblDetailSsid.Margin = new Padding(0);
            lblDetailSsid.Name = "lblDetailSsid";
            lblDetailSsid.Size = new Size(79, 17);
            lblDetailSsid.TabIndex = 3;
            lblDetailSsid.Text = "lblDetailSsid";
            // 
            // label5
            // 
            label5.Anchor = AnchorStyles.Left;
            label5.AutoSize = true;
            label5.ForeColor = Theme.TextSecondary;
            label5.Margin = new Padding(0);
            label5.Name = "label5";
            label5.Size = new Size(59, 17);
            label5.TabIndex = 4;
            label5.Text = "WiFi 密码";
            // 
            // lblDetailPassword
            // 
            lblDetailPassword.Anchor = AnchorStyles.Left;
            lblDetailPassword.AutoSize = true;
            lblDetailPassword.Font = new Font("Consolas", 10.5F);
            lblDetailPassword.ForeColor = Theme.TextPrimary;
            lblDetailPassword.Margin = new Padding(0);
            lblDetailPassword.Name = "lblDetailPassword";
            lblDetailPassword.Size = new Size(98, 17);
            lblDetailPassword.TabIndex = 5;
            lblDetailPassword.Text = "lblDetailPassword";
            // 
            // label9
            // 
            label9.Anchor = AnchorStyles.Left;
            label9.AutoSize = true;
            label9.ForeColor = Theme.TextSecondary;
            label9.Margin = new Padding(0);
            label9.Name = "label9";
            label9.Size = new Size(46, 17);
            label9.TabIndex = 8;
            label9.Text = "IP 地址";
            // 
            // lblDetailIp
            // 
            lblDetailIp.Anchor = AnchorStyles.Left;
            lblDetailIp.AutoSize = true;
            lblDetailIp.Font = new Font("Consolas", 10.5F);
            lblDetailIp.ForeColor = Theme.TextPrimary;
            lblDetailIp.Margin = new Padding(0);
            lblDetailIp.Name = "lblDetailIp";
            lblDetailIp.Size = new Size(70, 17);
            lblDetailIp.TabIndex = 9;
            lblDetailIp.Text = "lblDetailIp";
            // 
            // label13
            // 
            label13.Anchor = AnchorStyles.Left;
            label13.AutoSize = true;
            label13.ForeColor = Theme.TextSecondary;
            label13.Margin = new Padding(0);
            label13.Name = "label13";
            label13.Size = new Size(35, 17);
            label13.TabIndex = 12;
            label13.Text = "DNS";
            // 
            // lblDetailDns
            // 
            lblDetailDns.Anchor = AnchorStyles.Left;
            lblDetailDns.AutoSize = true;
            lblDetailDns.Font = new Font("Consolas", 10.5F);
            lblDetailDns.ForeColor = Theme.TextPrimary;
            lblDetailDns.Margin = new Padding(0);
            lblDetailDns.Name = "lblDetailDns";
            lblDetailDns.Size = new Size(70, 17);
            lblDetailDns.TabIndex = 13;
            lblDetailDns.Text = "lblDetailDns";
            // 
            // label15
            // 
            label15.Anchor = AnchorStyles.Left;
            label15.AutoSize = true;
            label15.ForeColor = Theme.TextSecondary;
            label15.Margin = new Padding(0);
            label15.Name = "label15";
            label15.Size = new Size(49, 17);
            label15.TabIndex = 14;
            label15.Text = "远程 IP";
            // 
            // lblDetailRemote
            // 
            lblDetailRemote.Anchor = AnchorStyles.Left;
            lblDetailRemote.AutoSize = true;
            lblDetailRemote.Font = new Font("Consolas", 10.5F);
            lblDetailRemote.ForeColor = Theme.TextPrimary;
            lblDetailRemote.Margin = new Padding(0);
            lblDetailRemote.Name = "lblDetailRemote";
            lblDetailRemote.Size = new Size(98, 17);
            lblDetailRemote.TabIndex = 15;
            lblDetailRemote.Text = "lblDetailRemote";
            // 
            // pnlActions
            // 
            pnlActions.Controls.Add(tlpActions);
            pnlActions.Controls.Add(pnlActionsDivider);
            pnlActions.Dock = DockStyle.Bottom;
            pnlActions.Location = new Point(20, 461);
            pnlActions.Margin = new Padding(0);
            pnlActions.Name = "pnlActions";
            pnlActions.Padding = new Padding(0, 12, 0, 10);
            pnlActions.Size = new Size(479, 60);
            pnlActions.TabIndex = 1;
            // 
            // pnlActionsDivider
            // 
            pnlActionsDivider.BackColor = Theme.GridLine;
            pnlActionsDivider.Dock = DockStyle.Top;
            pnlActionsDivider.Location = new Point(0, 12);
            pnlActionsDivider.Margin = new Padding(0);
            pnlActionsDivider.Name = "pnlActionsDivider";
            pnlActionsDivider.Size = new Size(479, 1);
            pnlActionsDivider.TabIndex = 1;
            // 
            // tlpActions
            // 
            tlpActions.ColumnCount = 4;
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpActions.Controls.Add(btnApply, 0, 0);
            tlpActions.Controls.Add(btnScan, 1, 0);
            tlpActions.Controls.Add(btnRdp, 2, 0);
            tlpActions.Controls.Add(btnRollback, 3, 0);
            tlpActions.Dock = DockStyle.Fill;
            tlpActions.Location = new Point(0, 13);
            tlpActions.Margin = new Padding(0);
            tlpActions.Name = "tlpActions";
            tlpActions.RowCount = 1;
            tlpActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpActions.Size = new Size(479, 37);
            tlpActions.TabIndex = 0;
            // 
            // btnApply
            // 
            btnApply.BackColor = Theme.Accent;
            btnApply.Dock = DockStyle.Fill;
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.FlatStyle = FlatStyle.Flat;
            btnApply.ForeColor = Theme.OnAccent;
            btnApply.Margin = new Padding(4, 0, 4, 0);
            btnApply.Name = "btnApply";
            btnApply.Size = new Size(111, 37);
            btnApply.TabIndex = 0;
            btnApply.Font = new Font("Microsoft YaHei UI", 9F);
            btnApply.TextAlign = ContentAlignment.MiddleCenter;
            btnApply.Text = "应用配置";
            btnApply.UseVisualStyleBackColor = false;
            // 
            // btnScan
            // 
            btnScan.BackColor = Theme.Surface;
            btnScan.FlatAppearance.BorderColor = Theme.Border;
            btnScan.Dock = DockStyle.Fill;
            btnScan.FlatStyle = FlatStyle.Flat;
            btnScan.ForeColor = Theme.TextSecondary;
            btnScan.Margin = new Padding(4, 0, 4, 0);
            btnScan.Name = "btnScan";
            btnScan.Size = new Size(111, 37);
            btnScan.TabIndex = 1;
            btnScan.Font = new Font("Microsoft YaHei UI", 9F);
            btnScan.TextAlign = ContentAlignment.MiddleCenter;
            btnScan.Text = "IP 扫描";
            btnScan.UseVisualStyleBackColor = false;
            // 
            // btnRdp
            // 
            btnRdp.BackColor = Theme.Surface;
            btnRdp.FlatAppearance.BorderColor = Theme.Border;
            btnRdp.Dock = DockStyle.Fill;
            btnRdp.FlatStyle = FlatStyle.Flat;
            btnRdp.ForeColor = Theme.Accent;
            btnRdp.Margin = new Padding(4, 0, 4, 0);
            btnRdp.Name = "btnRdp";
            btnRdp.Size = new Size(111, 37);
            btnRdp.TabIndex = 2;
            btnRdp.Font = new Font("Microsoft YaHei UI", 9F);
            btnRdp.TextAlign = ContentAlignment.MiddleCenter;
            btnRdp.Text = "远程控制";
            btnRdp.UseVisualStyleBackColor = false;
            // 
            // btnRollback
            // 
            btnRollback.BackColor = Theme.Surface;
            btnRollback.FlatAppearance.BorderColor = Theme.Border;
            btnRollback.Dock = DockStyle.Fill;
            btnRollback.FlatStyle = FlatStyle.Flat;
            btnRollback.ForeColor = Theme.Warning;
            btnRollback.Margin = new Padding(0);
            btnRollback.Name = "btnRollback";
            btnRollback.Size = new Size(113, 37);
            btnRollback.TabIndex = 3;
            btnRollback.Font = new Font("Microsoft YaHei UI", 9F);
            btnRollback.TextAlign = ContentAlignment.MiddleCenter;
            btnRollback.Text = "回滚 IP";
            btnRollback.UseVisualStyleBackColor = false;
            // 
            // pnlDetailHeader
            // 
            pnlDetailHeader.Controls.Add(lblDetailTitle);
            pnlDetailHeader.Controls.Add(pnlDetailHeaderDivider);
            pnlDetailHeader.Dock = DockStyle.Top;
            pnlDetailHeader.Location = new Point(20, 16);
            pnlDetailHeader.Margin = new Padding(0);
            pnlDetailHeader.Name = "pnlDetailHeader";
            pnlDetailHeader.Size = new Size(479, 42);
            pnlDetailHeader.TabIndex = 5;
            // 
            // lblDetailTitle
            // 
            lblDetailTitle.AutoSize = true;
            lblDetailTitle.Font = new Font("Microsoft YaHei UI", 12.75F, FontStyle.Bold);
            lblDetailTitle.ForeColor = Theme.TextPrimary;
            lblDetailTitle.Location = new Point(0, 6);
            lblDetailTitle.Margin = new Padding(0);
            lblDetailTitle.Name = "lblDetailTitle";
            lblDetailTitle.Size = new Size(69, 22);
            lblDetailTitle.TabIndex = 0;
            lblDetailTitle.Text = "配置详情";
            // 
            // pnlDetailHeaderDivider
            // 
            pnlDetailHeaderDivider.BackColor = Theme.GridLine;
            pnlDetailHeaderDivider.Dock = DockStyle.Bottom;
            pnlDetailHeaderDivider.Location = new Point(0, 41);
            pnlDetailHeaderDivider.Margin = new Padding(0);
            pnlDetailHeaderDivider.Name = "pnlDetailHeaderDivider";
            pnlDetailHeaderDivider.Size = new Size(479, 1);
            pnlDetailHeaderDivider.TabIndex = 1;
            // 
            // statusStrip1
            // 
            statusStrip1.BackColor = Theme.SurfaceAlt;
            statusStrip1.ImageScalingSize = new Size(24, 24);
            statusStrip1.Items.AddRange(new ToolStripItem[] { lblStatus, lblStatusSpring, lblAppVersion });
            statusStrip1.Location = new Point(0, 589);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Padding = new Padding(16, 0, 16, 2);
            statusStrip1.Size = new Size(1000, 24);
            statusStrip1.SizingGrip = false;
            statusStrip1.TabIndex = 3;
            // 
            // lblStatus
            // 
            lblStatus.ForeColor = Theme.TextSecondary;
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(32, 17);
            lblStatus.Text = "就绪";
            // 
            // lblStatusSpring
            // 
            lblStatusSpring.Name = "lblStatusSpring";
            lblStatusSpring.Spring = true;
            lblStatusSpring.Text = "";
            // 
            // lblAppVersion
            // 
            lblAppVersion.ForeColor = Theme.TextMuted;
            lblAppVersion.Name = "lblAppVersion";
            lblAppVersion.Size = new Size(40, 17);
            lblAppVersion.Text = "v1.3.0";
            // 
            // pnlToolbar
            // 
            pnlToolbar.BackColor = Theme.SurfaceAlt;
            pnlToolbar.Controls.Add(flpToolbar);
            pnlToolbar.Controls.Add(pnlToolbarDivider);
            pnlToolbar.Dock = DockStyle.Bottom;
            pnlToolbar.Location = new Point(0, 613);
            pnlToolbar.Margin = new Padding(0);
            pnlToolbar.Name = "pnlToolbar";
            pnlToolbar.Size = new Size(1000, 60);
            pnlToolbar.TabIndex = 2;
            // 
            // flpToolbar
            // 
            flpToolbar.Controls.Add(btnAdd);
            flpToolbar.Controls.Add(btnAddCurrent);
            flpToolbar.Controls.Add(btnDelete);
            flpToolbar.Controls.Add(btnImport);
            flpToolbar.Controls.Add(btnExport);
            flpToolbar.Dock = DockStyle.Fill;
            flpToolbar.Location = new Point(0, 1);
            flpToolbar.Margin = new Padding(0);
            flpToolbar.Name = "flpToolbar";
            flpToolbar.Padding = new Padding(16, 13, 16, 0);
            flpToolbar.Size = new Size(1000, 59);
            flpToolbar.TabIndex = 0;
            flpToolbar.WrapContents = false;
            // 
            // btnAdd
            // 
            btnAdd.BackColor = Theme.Accent;
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.FlatStyle = FlatStyle.Flat;
            btnAdd.ForeColor = Theme.OnAccent;
            btnAdd.Margin = new Padding(0, 0, 8, 0);
            btnAdd.Name = "btnAdd";
            btnAdd.Size = new Size(88, 34);
            btnAdd.TabIndex = 0;
            btnAdd.Text = "新增";
            btnAdd.UseVisualStyleBackColor = false;
            // 
            // btnAddCurrent
            // 
            btnAddCurrent.BackColor = Theme.Surface;
            btnAddCurrent.FlatAppearance.BorderColor = Theme.Border;
            btnAddCurrent.FlatStyle = FlatStyle.Flat;
            btnAddCurrent.ForeColor = Theme.TextSecondary;
            btnAddCurrent.Margin = new Padding(0, 0, 8, 0);
            btnAddCurrent.Name = "btnAddCurrent";
            btnAddCurrent.Size = new Size(120, 34);
            btnAddCurrent.TabIndex = 1;
            btnAddCurrent.Text = "添加当前 WiFi";
            btnAddCurrent.UseVisualStyleBackColor = false;
            // 
            // btnDelete
            // 
            btnDelete.BackColor = Theme.Surface;
            btnDelete.FlatAppearance.BorderColor = Theme.Border;
            btnDelete.FlatStyle = FlatStyle.Flat;
            btnDelete.ForeColor = Theme.Danger;
            btnDelete.Margin = new Padding(0, 0, 24, 0);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(88, 34);
            btnDelete.TabIndex = 3;
            btnDelete.Text = "删除";
            btnDelete.UseVisualStyleBackColor = false;
            // 
            // btnImport
            // 
            btnImport.BackColor = Theme.Surface;
            btnImport.FlatAppearance.BorderColor = Theme.Border;
            btnImport.FlatStyle = FlatStyle.Flat;
            btnImport.ForeColor = Theme.TextSecondary;
            btnImport.Margin = new Padding(0, 0, 8, 0);
            btnImport.Name = "btnImport";
            btnImport.Size = new Size(88, 34);
            btnImport.TabIndex = 4;
            btnImport.Text = "导入";
            btnImport.UseVisualStyleBackColor = false;
            // 
            // btnExport
            // 
            btnExport.BackColor = Theme.Surface;
            btnExport.FlatAppearance.BorderColor = Theme.Border;
            btnExport.FlatStyle = FlatStyle.Flat;
            btnExport.ForeColor = Theme.TextSecondary;
            btnExport.Margin = new Padding(0);
            btnExport.Name = "btnExport";
            btnExport.Size = new Size(88, 34);
            btnExport.TabIndex = 5;
            btnExport.Text = "导出";
            btnExport.UseVisualStyleBackColor = false;
            // 
            // pnlToolbarDivider
            // 
            pnlToolbarDivider.BackColor = Theme.Border;
            pnlToolbarDivider.Dock = DockStyle.Top;
            pnlToolbarDivider.Location = new Point(0, 0);
            pnlToolbarDivider.Name = "pnlToolbarDivider";
            pnlToolbarDivider.Size = new Size(1000, 1);
            pnlToolbarDivider.TabIndex = 1;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Theme.AppBackground;
            FormBorderStyle = FormBorderStyle.None;
            Padding = new Padding(1);
            ClientSize = new Size(1000, 700);
            pnlPage1.Controls.Add(splitMain);
            pnlPage1.Controls.Add(pnlToolbar);
            pnlPage1.Controls.Add(pnlTop);
            Controls.Add(pnlPage1);
            Controls.Add(pnlPage2);
            Controls.Add(statusStrip1);
            Controls.Add(pnlTabs);
            Controls.Add(pnlChrome);
            Font = new Font("Microsoft YaHei UI", 10.5F);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(2);
            MinimumSize = new Size(880, 600);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "崔渤的妙妙工具";
            pnlTop.ResumeLayout(false);
            tlpTop.ResumeLayout(false);
            tlpTop.PerformLayout();
            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridConfigs).EndInit();
            pnlDetail.ResumeLayout(false);
            tblDetail.ResumeLayout(false);
            tblDetail.PerformLayout();
            pnlActions.ResumeLayout(false);
            tlpActions.ResumeLayout(false);
            pnlDetailHeader.ResumeLayout(false);
            pnlDetailHeader.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            pnlToolbar.ResumeLayout(false);
            flpToolbar.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel pnlTop;
        private TableLayoutPanel tlpTop;
        private Panel pnlTopDivider;
        private Label lblCurrentWifi;
        private Label lblCurrentAdapter;
        private Label lblCurrentIp;
        private Button btnRefreshStatus;
        private SplitContainer splitMain;
        private DataGridView gridConfigs;
        private Label lblEmptyGrid;
        private Panel pnlDetail;
        private Label lblEmpty;
        private TableLayoutPanel tblDetail;
        private Panel pnlDetailHeader;
        private Label lblDetailTitle;
        private Panel pnlDetailHeaderDivider;
        private Panel pnlActions;
        private Panel pnlActionsDivider;
        private TableLayoutPanel tlpActions;
        private Panel pnlChrome;
        private FlowLayoutPanel flpChrome;
        private PictureBox picLogo;
        private Label lblAppTitle;
        private TitleIconButton btnSettings;
        private TitleIconButton btnTheme;
        private TitleIconButton btnMin;
        private TitleIconButton btnMax;
        private TitleIconButton btnClose;
        private Panel pnlTabs;
        private FlowLayoutPanel flpTabs;
        private PageTab tabStations;
        private PageTab tabScan;
        private Panel pnlPage1;
        private Panel pnlPage2;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel lblStatus;
        private ToolStripStatusLabel lblStatusSpring;
        private ToolStripStatusLabel lblAppVersion;
        private Panel pnlToolbar;
        private FlowLayoutPanel flpToolbar;
        private Panel pnlToolbarDivider;
        private Label label1;
        private Label label3;
        private Label label5;
        private Label label9;
        private Label label13;
        private Label label15;
        private Label lblDetailName;
        private Label lblDetailSsid;
        private Label lblDetailPassword;
        private Label lblDetailIp;
        private Label lblDetailDns;
        private Label lblDetailRemote;
        private Button btnApply;
        private Button btnScan;
        private Button btnRdp;
        private Button btnRollback;
        private Button btnAdd;
        private Button btnAddCurrent;
        private Button btnDelete;
        private Button btnImport;
        private Button btnExport;
    }
}

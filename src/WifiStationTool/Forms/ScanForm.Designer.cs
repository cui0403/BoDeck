namespace WifiStationTool;

partial class ScanForm
{
    /// <summary>设计器所需的组件容器。</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>释放窗体资源。</summary>
    /// <param name="disposing">是否释放托管资源。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _cancellation?.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows 窗体设计器生成的代码

    private const int FormWidth = 920;
    private const int FormHeight = 640;
    private const int M = 24;

    /// <summary>设计器支持所需的方法——不要用代码编辑器修改此方法的内容。</summary>
    private void InitializeComponent()
    {
        pnlTop = new Panel();
        lblAdapter = new Label();
        cboAdapter = new ThemedComboBox();
        lblSubnetInfo = new Label();
        chkArp = new CheckBox();
        chkAuthorized = new CheckBox();
        progressBar = new ThemeProgressBar();
        lblProgress = new Label();
        btnStart = new Button();
        btnStop = new Button();
        gridResults = new DataGridView();
        colIp = new DataGridViewTextBoxColumn();
        colState = new DataGridViewTextBoxColumn();
        colConfidence = new DataGridViewTextBoxColumn();
        colLatency = new DataGridViewTextBoxColumn();
        colMac = new DataGridViewTextBoxColumn();
        colVendor = new DataGridViewTextBoxColumn();
        colEvidence = new DataGridViewTextBoxColumn();
        pnlBottom = new Panel();
        lblSummary = new Label();
        btnExport = new Button();
        btnClose = new Button();
        ctxMenu = new ContextMenuStrip();
        mniPing = new ToolStripMenuItem();
        pnlDivider = new Panel();

        SuspendLayout();

        // ===== 顶部参数区 =====
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Height = 176;
        pnlTop.Name = "pnlTop";

        lblAdapter.AutoSize = false;
        lblAdapter.Location = new Point(M, 18);
        lblAdapter.Size = new Size(52, 28);
        lblAdapter.TextAlign = ContentAlignment.MiddleLeft;
        lblAdapter.Name = "lblAdapter";
        lblAdapter.Text = "网卡";

        cboAdapter.Location = new Point(84, 18);
        cboAdapter.Size = new Size(440, 28);
        // 用 DropDown（可编辑样式）而不是 DropDownList：后者由系统原生绘制，深色主题下底色无法改，永远是白的`r`n        cboAdapter.DropDownStyle = ComboBoxStyle.DropDown;
        cboAdapter.Name = "cboAdapter";

        lblSubnetInfo.AutoSize = false;
        lblSubnetInfo.Location = new Point(M, 54);
        lblSubnetInfo.Size = new Size(FormWidth - M * 2, 24);
        lblSubnetInfo.TextAlign = ContentAlignment.MiddleLeft;
        lblSubnetInfo.Name = "lblSubnetInfo";
        lblSubnetInfo.Text = "扫描网段 —";

        chkArp.AutoSize = true;
        chkArp.Location = new Point(M, 86);
        chkArp.Name = "chkArp";
        chkArp.Text = "使用 ARP 查询（可发现禁 Ping 的设备，仅同网段有效）";

        chkAuthorized.AutoSize = true;
        chkAuthorized.Location = new Point(M, 114);
        chkAuthorized.Name = "chkAuthorized";
        chkAuthorized.Text = "我已获授权扫描该网段";

        progressBar.Location = new Point(M, 152);
        progressBar.Size = new Size(600, 8);
        progressBar.Name = "progressBar";

        lblProgress.AutoSize = false;
        lblProgress.Location = new Point(M + 612, 146);
        lblProgress.Size = new Size(270, 22);
        lblProgress.TextAlign = ContentAlignment.MiddleLeft;
        lblProgress.Name = "lblProgress";
        lblProgress.Text = "";

        btnStart.Text = "开始扫描";
        btnStart.Size = new Size(96, 32);
        btnStart.Location = new Point(FormWidth - M - 408 + 0, 12);
        btnStart.Name = "btnStart";

        btnStop.Text = "停止";
        btnStop.Size = new Size(96, 32);
        btnStop.Location = new Point(FormWidth - M - 408 + 104, 12);
        btnStop.Name = "btnStop";

        pnlDivider.Dock = DockStyle.Bottom;
        pnlDivider.Height = 1;
        pnlDivider.Name = "pnlDivider";

        pnlTop.Controls.Add(lblAdapter);
        pnlTop.Controls.Add(cboAdapter);
        pnlTop.Controls.Add(lblSubnetInfo);
        pnlTop.Controls.Add(chkArp);
        pnlTop.Controls.Add(chkAuthorized);
        pnlTop.Controls.Add(progressBar);
        pnlTop.Controls.Add(lblProgress);
        pnlTop.Controls.Add(pnlDivider);

        // ===== 结果表格 =====
        gridResults.Dock = DockStyle.Fill;
        gridResults.Name = "gridResults";
        gridResults.AllowUserToAddRows = false;
        gridResults.AllowUserToDeleteRows = false;
        gridResults.AllowUserToResizeRows = false;
        gridResults.ReadOnly = true;
        gridResults.MultiSelect = false;
        gridResults.RowHeadersVisible = false;
        gridResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridResults.AutoGenerateColumns = false;
        gridResults.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        gridResults.ColumnHeadersHeight = 40;

        colIp.HeaderText = "IP 地址";
        colIp.DataPropertyName = "IpAddress";
        colIp.FillWeight = 110;
        colIp.Name = "colIp";

        colState.HeaderText = "状态";
        colState.DataPropertyName = "StateText";
        colState.FillWeight = 60;
        colState.Name = "colState";

        colConfidence.HeaderText = "置信度";
        colConfidence.DataPropertyName = "Confidence";
        colConfidence.FillWeight = 50;
        colConfidence.Name = "colConfidence";

        colLatency.HeaderText = "延迟";
        colLatency.DataPropertyName = "LatencyText";
        colLatency.FillWeight = 50;
        colLatency.Name = "colLatency";

        colMac.HeaderText = "MAC";
        colMac.DataPropertyName = "Mac";
        colMac.FillWeight = 110;
        colMac.Name = "colMac";

        colVendor.HeaderText = "厂商";
        colVendor.DataPropertyName = "Vendor";
        colVendor.FillWeight = 90;
        colVendor.Name = "colVendor";

        colEvidence.HeaderText = "依据";
        colEvidence.DataPropertyName = "Evidence";
        colEvidence.FillWeight = 70;
        colEvidence.Name = "colEvidence";

        gridResults.Columns.AddRange(colIp, colState, colConfidence, colLatency, colMac, colVendor, colEvidence);
        gridResults.ContextMenuStrip = ctxMenu;

        // ===== 右键菜单（Ping）=====
        ctxMenu.Items.AddRange([mniPing]);
        mniPing.Text = "Ping 这个地址";
        mniPing.Name = "mniPing";

        // ===== 底部汇总 =====
        pnlBottom.Dock = DockStyle.Bottom;
        pnlBottom.Height = 56;
        pnlBottom.Name = "pnlBottom";

        lblSummary.AutoSize = false;
        lblSummary.Location = new Point(M, 0);
        lblSummary.Size = new Size(FormWidth - M * 2 - 420, 56);
        lblSummary.TextAlign = ContentAlignment.MiddleLeft;
        lblSummary.Name = "lblSummary";
        lblSummary.Text = "尚未扫描";

        btnExport.Text = "导出 Excel";
        btnExport.Size = new Size(96, 32);
        btnExport.Location = new Point(FormWidth - M - 408 + 208, 12);
        btnExport.Name = "btnExport";

        btnClose.Text = "关闭";
        btnClose.Size = new Size(96, 32);
        btnClose.Location = new Point(FormWidth - M - 408 + 312, 12);
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Name = "btnClose";

        pnlBottom.Controls.Add(lblSummary);
        pnlBottom.Controls.Add(btnStart);
        pnlBottom.Controls.Add(btnStop);
        pnlBottom.Controls.Add(btnExport);
        pnlBottom.Controls.Add(btnClose);

        Controls.Add(gridResults);
        Controls.Add(pnlTop);
        Controls.Add(pnlBottom);

        // ===== 窗体属性 =====
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Theme.AppBackground;
        ClientSize = new Size(FormWidth, FormHeight);
        Font = Theme.UiFont();
        MinimumSize = new Size(760, 520);
        Name = "ScanForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "IP 占用扫描";
        CancelButton = btnClose;

        ResumeLayout(false);
    }

    #endregion

    // ===== 字段声明 =====
    private Panel pnlTop;
    private Panel pnlBottom;
    private Panel pnlDivider;
    private Label lblAdapter;
    private ComboBox cboAdapter;
    private Label lblSubnetInfo;
    private CheckBox chkArp;
    private CheckBox chkAuthorized;
    private ThemeProgressBar progressBar;
    private Label lblProgress;
    private Button btnStart;
    private Button btnStop;
    private DataGridView gridResults;
    private DataGridViewTextBoxColumn colIp;
    private DataGridViewTextBoxColumn colState;
    private DataGridViewTextBoxColumn colConfidence;
    private DataGridViewTextBoxColumn colLatency;
    private DataGridViewTextBoxColumn colMac;
    private DataGridViewTextBoxColumn colVendor;
    private DataGridViewTextBoxColumn colEvidence;
    private Label lblSummary;
    private Button btnExport;
    private Button btnClose;
    private ContextMenuStrip ctxMenu;
    private ToolStripMenuItem mniPing;
}

namespace WifiStationTool;

partial class PingForm
{
    /// <summary>
    /// 设计器所需的组件容器（本窗体未使用额外组件，保持为 null 亦可）。
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// 释放窗体占用的资源。
    /// </summary>
    /// <param name="disposing">true 表示同时释放托管资源；否则为 false。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows 窗体设计器生成的代码

    // ===== 布局常量（96 DPI / 100% 缩放下的设计像素）=====
    private const int M = 20;
    private const int FormWidth = 470;
    private const int FormHeight = 462;

    /// <summary>
    /// 设计器支持所需的方法——不要用代码编辑器修改此方法的内容。
    /// </summary>
    private void InitializeComponent()
    {
        lblAddress = new Label();
        cboAddress = new ThemedComboBox();
        txtOutput = new TextBox();
        lblStats = new Label();
        btnStart = new Button();
        btnStop = new Button();
        btnClose = new Button();

        SuspendLayout();

        // ===== 地址说明标签 =====
        lblAddress.AutoSize = false;
        lblAddress.Location = new Point(M, 24);
        lblAddress.Size = new Size(52, 30);
        lblAddress.TextAlign = ContentAlignment.MiddleRight;
        lblAddress.ForeColor = Theme.TextSecondary;
        lblAddress.Name = "lblAddress";
        lblAddress.Text = "地址";

        // ===== 地址输入框（可编辑下拉框：既能从历史列表选择，也能手动输入）=====
        cboAddress.DropDownStyle = ComboBoxStyle.DropDown;
        cboAddress.Location = new Point(M + 58, 24);
        cboAddress.Size = new Size(FormWidth - M * 2 - 58, 30);
        cboAddress.Name = "cboAddress";
        cboAddress.MaxDropDownItems = 10;

        // ===== 输出区（只读多行文本，等宽字体便于对齐）=====
        txtOutput.Location = new Point(M, 66);
        txtOutput.Size = new Size(FormWidth - M * 2, 296);
        txtOutput.Multiline = true;
        txtOutput.ReadOnly = true;
        txtOutput.ScrollBars = ScrollBars.Vertical;
        txtOutput.WordWrap = false;
        txtOutput.Font = new Font("Consolas", 10F);
        txtOutput.BackColor = Theme.InputBackground;
        txtOutput.ForeColor = Theme.TextPrimary;
        txtOutput.BorderStyle = BorderStyle.FixedSingle;
        txtOutput.Name = "txtOutput";
        txtOutput.TabStop = false;

        // ===== 统计行 =====
        lblStats.AutoSize = false;
        lblStats.Location = new Point(M, 370);
        lblStats.Size = new Size(FormWidth - M * 2, 24);
        lblStats.ForeColor = Theme.TextSecondary;
        lblStats.TextAlign = ContentAlignment.MiddleLeft;
        lblStats.Name = "lblStats";
        lblStats.Text = "尚未开始";

        // ===== 开始按钮（主操作：强调色实心）=====
        btnStart.Text = "开始";
        btnStart.Size = new Size(88, 34);
        btnStart.Location = new Point(M, 406);
        btnStart.FlatStyle = FlatStyle.Flat;
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.BackColor = Theme.Accent;
        btnStart.ForeColor = Theme.OnAccent;
        btnStart.UseVisualStyleBackColor = false;
        btnStart.Cursor = Cursors.Hand;
        btnStart.Name = "btnStart";

        // ===== 停止按钮（次要操作：描边）=====
        btnStop.Text = "停止";
        btnStop.Size = new Size(88, 34);
        btnStop.Location = new Point(M + 96, 406);
        btnStop.FlatStyle = FlatStyle.Flat;
        btnStop.FlatAppearance.BorderSize = 1;
        btnStop.FlatAppearance.BorderColor = Theme.Border;
        btnStop.BackColor = Theme.Surface;
        btnStop.ForeColor = Theme.TextPrimary;
        btnStop.UseVisualStyleBackColor = false;
        btnStop.Cursor = Cursors.Hand;
        btnStop.Name = "btnStop";

        // ===== 关闭按钮 =====
        btnClose.Text = "关闭";
        btnClose.Size = new Size(88, 34);
        btnClose.Location = new Point(FormWidth - M - 88, 406);
        btnClose.FlatStyle = FlatStyle.Flat;
        btnClose.FlatAppearance.BorderSize = 1;
        btnClose.FlatAppearance.BorderColor = Theme.Border;
        btnClose.BackColor = Theme.Surface;
        btnClose.ForeColor = Theme.TextPrimary;
        btnClose.UseVisualStyleBackColor = false;
        btnClose.Cursor = Cursors.Hand;
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Name = "btnClose";

        Controls.Add(lblAddress);
        Controls.Add(cboAddress);
        Controls.Add(txtOutput);
        Controls.Add(lblStats);
        Controls.Add(btnStart);
        Controls.Add(btnStop);
        Controls.Add(btnClose);

        // ===== 窗体自身属性 =====
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Theme.Surface;
        ClientSize = new Size(FormWidth, FormHeight);
        Font = new Font("Microsoft YaHei UI", 10.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Name = "PingForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Ping 测试";
        // 回车开始、Esc 关闭
        AcceptButton = btnStart;
        CancelButton = btnClose;

        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    // ===== 字段声明（逻辑代码中需要访问的控件）=====
    private Label lblAddress;
    private ComboBox cboAddress;
    private TextBox txtOutput;
    private Label lblStats;
    private Button btnStart;
    private Button btnStop;
    private Button btnClose;
}

namespace WifiStationTool;

partial class AboutForm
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
    private const int FormWidth = 460;
    private const int FormHeight = 320;
    private const int M = 28;

    /// <summary>
    /// 设计器支持所需的方法——不要用代码编辑器修改此方法的内容。
    /// </summary>
    private void InitializeComponent()
    {
        pnlTitleBar = new Panel();
        lblTitle = new Label();
        btnClose = new Button();
        picIcon = new PictureBox();
        lblProduct = new Label();
        lblTagline = new Label();
        lblVersion = new Label();
        lblDescription = new Label();
        lblCopyright = new Label();
        lblDeveloper = new Label();
        pnlDivider = new Panel();
        btnOk = new Button();

        SuspendLayout();

        // ===== 自绘标题栏（无系统边框，切换主题时不必重建窗口）=====
        pnlTitleBar.Dock = DockStyle.Top;
        pnlTitleBar.Height = 40;
        pnlTitleBar.Location = new Point(0, 0);
        pnlTitleBar.Name = "pnlTitleBar";

        lblTitle.AutoSize = false;
        lblTitle.Location = new Point(16, 0);
        lblTitle.Size = new Size(300, 40);
        lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblTitle.Font = Theme.UiFont(Theme.UiFontSize, FontStyle.Bold);
        lblTitle.ForeColor = Theme.TextPrimary;
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "关于 崔渤的妙妙工具";
        lblTitle.Cursor = Cursors.SizeAll;

        btnClose.Location = new Point(FormWidth - 44, 8);
        btnClose.Size = new Size(32, 24);
        btnClose.Text = "✕";
        btnClose.Font = Theme.UiFont(10F);
        btnClose.FlatStyle = FlatStyle.Flat;
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.BackColor = Theme.Surface;
        btnClose.ForeColor = Theme.TextSecondary;
        btnClose.UseVisualStyleBackColor = false;
        btnClose.Cursor = Cursors.Hand;
        btnClose.TabStop = false;
        btnClose.Name = "btnClose";

        pnlTitleBar.Controls.Add(lblTitle);
        pnlTitleBar.Controls.Add(btnClose);

        // ===== 应用图标 =====
        picIcon.Location = new Point(M, 58);
        picIcon.Size = new Size(52, 52);
        picIcon.SizeMode = PictureBoxSizeMode.Zoom;
        picIcon.BackColor = Color.Transparent;
        picIcon.Name = "picIcon";

        // ===== 产品名 =====
        lblProduct.AutoSize = true;
        lblProduct.Location = new Point(96, 58);
        lblProduct.Font = Theme.UiFont(15.75F, FontStyle.Bold);
        lblProduct.ForeColor = Theme.TextPrimary;
        lblProduct.Name = "lblProduct";
        lblProduct.Text = "崔渤的妙妙工具";

        // ===== 副标题 =====
        lblTagline.AutoSize = true;
        lblTagline.Location = new Point(98, 96);
        lblTagline.ForeColor = Theme.TextSecondary;
        lblTagline.Name = "lblTagline";
        lblTagline.Text = "BoDeck · 工控现场工具集";

        // ===== 版本号 =====
        lblVersion.AutoSize = true;
        lblVersion.Location = new Point(98, 122);
        lblVersion.ForeColor = Theme.Accent;
        lblVersion.Name = "lblVersion";
        lblVersion.Text = "版本 1.3.0";

        // ===== 分隔线 =====
        pnlDivider.BackColor = Theme.Border;
        pnlDivider.Location = new Point(M, 150);
        pnlDivider.Size = new Size(FormWidth - M * 2, 1);
        pnlDivider.Name = "pnlDivider";

        // ===== 功能简介 =====
        lblDescription.AutoSize = false;
        lblDescription.Location = new Point(M, 166);
        lblDescription.Size = new Size(FormWidth - M * 2, 22);
        lblDescription.ForeColor = Theme.TextSecondary;
        lblDescription.Name = "lblDescription";
        lblDescription.Text = "工控现场的网络配置、排查与文档提取工具";

        // ===== 开发者信息 =====
        lblDeveloper.AutoSize = false;
        lblDeveloper.Location = new Point(M, 192);
        lblDeveloper.Size = new Size(FormWidth - M * 2, 22);
        lblDeveloper.ForeColor = Theme.TextSecondary;
        lblDeveloper.Name = "lblDeveloper";
        lblDeveloper.Text = "个人开发者：崔渤";

        // ===== 版权信息 =====
        lblCopyright.AutoSize = false;
        lblCopyright.Location = new Point(M, 214);
        lblCopyright.Size = new Size(FormWidth - M * 2, 22);
        lblCopyright.ForeColor = Theme.TextMuted;
        lblCopyright.Name = "lblCopyright";
        lblCopyright.Text = "Copyright © 2026 崔渤. All Rights Reserved.";

        // 主题切换已移至主窗口标题栏，这里不再提供

        // ===== 确定按钮（主操作）=====
        btnOk.Text = "确定";
        btnOk.Size = new Size(88, 34);
        btnOk.Location = new Point(FormWidth - M - 88, 258);
        btnOk.FlatStyle = FlatStyle.Flat;
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.BackColor = Theme.Accent;
        btnOk.ForeColor = Theme.OnAccent;
        btnOk.UseVisualStyleBackColor = false;
        btnOk.Cursor = Cursors.Hand;
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Name = "btnOk";

        Controls.Add(pnlTitleBar);
        Controls.Add(picIcon);
        Controls.Add(lblProduct);
        Controls.Add(lblTagline);
        Controls.Add(lblVersion);
        Controls.Add(pnlDivider);
        Controls.Add(lblDescription);
        Controls.Add(lblCopyright);
        Controls.Add(lblDeveloper);
        Controls.Add(btnOk);

        // ===== 窗体自身属性 =====
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Theme.Surface;
        ClientSize = new Size(FormWidth, FormHeight);
        // 内缩 1px：给自绘外框留出位置，否则 Dock=Top 的标题栏会把上边框盖掉
        Padding = new Padding(1);
        Font = Theme.UiFont();
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Name = "AboutForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "关于";
        AcceptButton = btnOk;
        CancelButton = btnOk;

        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    // ===== 字段声明 =====
    private Panel pnlTitleBar;
    private Label lblTitle;
    private Button btnClose;
    private PictureBox picIcon;
    private Label lblProduct;
    private Label lblTagline;
    private Label lblVersion;
    private Label lblDescription;
    private Label lblCopyright;
    private Label lblDeveloper;
    private Panel pnlDivider;
    private Button btnOk;
}

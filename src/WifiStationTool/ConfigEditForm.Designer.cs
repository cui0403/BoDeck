namespace WifiStationTool;

partial class ConfigEditForm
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
    private const int M = 24;            // 左右外边距
    private const int LabelWidth = 96;   // 说明文字宽度
    private const int InputX = 132;      // 输入控件左边界（M + LabelWidth + 12）
    private const int InputWidth = 396;  // 预留右侧滚动条宽度
    private const int ButtonWidth = 88;
    private const int ButtonHeight = 34;
    private const int ButtonBarHeight = 58;
    private const int FormWidth = 560;
    private const int ContentHeight = 690;

    /// <summary>
    /// 设计器支持所需的方法——不要用代码编辑器修改此方法的内容。
    /// </summary>
    private void InitializeComponent()
    {
        pnlContent = new Panel();
        pnlButtonBar = new Panel();
        txtName = CreateTextBox();
        txtSsid = CreateTextBox();
        txtPassword = CreateTextBox();
        txtIp = CreateTextBox();
        txtMask = CreateTextBox();
        txtGateway = CreateTextBox();
        txtDns1 = CreateTextBox();
        txtDns2 = CreateTextBox();
        txtRemoteIp = CreateTextBox();
        txtRemotePort = CreateTextBox();
        txtRemoteUser = CreateTextBox();
        cboResolution = CreateComboBox(ComboBoxStyle.DropDown);
        cboResolution.Items.AddRange(["1024x768", "1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440"]);
        txtRemark = CreateTextBox();
        txtRemark.Multiline = true;
        txtRemark.ScrollBars = ScrollBars.Vertical;
        txtRemark.Size = new Size(InputWidth, 56);
        btnOk = CreateButton("确定", primary: true);
        btnCancel = CreateButton("取消", primary: false);
        btnOk.Name = "btnOk";
        btnCancel.Name = "btnCancel";
        btnCancel.DialogResult = DialogResult.Cancel;

        SuspendLayout();

        // ===== 内容区：可滚动，保证 200% 缩放下也能看全所有字段 =====
        pnlContent.Dock = DockStyle.Fill;
        pnlContent.AutoScroll = true;
        pnlContent.BackColor = Theme.Surface;
        pnlContent.Name = "pnlContent";

        AddSection("基本信息", 18);
        PlaceField("配置名称", txtName, 50);

        AddSection("WiFi", 92);
        PlaceField("WiFi 名称", txtSsid, 124);
        PlaceField("WiFi 密码", txtPassword, 158);

        AddSection("网络", 200);
        PlaceField("IP 地址", txtIp, 232);
        PlaceField("子网掩码", txtMask, 266);
        PlaceField("网关", txtGateway, 300);
        PlaceField("首选 DNS", txtDns1, 334);
        PlaceField("备用 DNS", txtDns2, 368);

        AddSection("远程桌面", 410);
        PlaceField("远程 IP", txtRemoteIp, 442);
        PlaceField("远程端口", txtRemotePort, 476);
        PlaceField("远程用户名", txtRemoteUser, 510);
        PlaceField("分辨率", cboResolution, 544);

        AddSection("其他", 586);
        PlaceField("备注", txtRemark, 618);

        // ===== 按钮栏：固定在底部，不随内容滚动 =====
        pnlButtonBar.Dock = DockStyle.Bottom;
        pnlButtonBar.Height = ButtonBarHeight;
        pnlButtonBar.BackColor = Theme.Surface;
        pnlButtonBar.Name = "pnlButtonBar";

        var buttonDivider = new Panel
        {
            BackColor = Theme.Border,
            Dock = DockStyle.Top,
            Height = 1,
        };

        // 窗体为固定尺寸（FixedDialog），按钮直接用绝对坐标，不使用 Anchor：
        // 若在此处设 Anchor，面板尚未获得最终宽度，按钮会被反向位移到可视区之外。
        btnOk.Location = new Point(FormWidth - M - ButtonWidth * 2 - 8, 12);
        btnCancel.Location = new Point(FormWidth - M - ButtonWidth, 12);

        pnlButtonBar.Controls.Add(buttonDivider);
        pnlButtonBar.Controls.Add(btnOk);
        pnlButtonBar.Controls.Add(btnCancel);

        Controls.Add(pnlContent);
        Controls.Add(pnlButtonBar);

        // ===== 窗体自身属性 =====
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Theme.Surface;
        ClientSize = new Size(FormWidth, ContentHeight + ButtonBarHeight);
        Font = new Font("Microsoft YaHei UI", 10.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ConfigEditForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "配置编辑";
        // 回车触发"确定"、Esc 触发"取消"
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        ResumeLayout(false);
    }

    #endregion

    // ===== 字段声明（逻辑代码中需要访问的控件）=====
    /// <summary>每行"说明标签 + 输入控件"的配对，用于运行时垂直对齐。</summary>
    private readonly List<(Label Label, Control Input)> FieldRows = new();

    private Panel pnlContent;    private Panel pnlButtonBar;
    private TextBox txtName;
    private TextBox txtSsid;
    private TextBox txtPassword;
    private TextBox txtIp;
    private TextBox txtMask;
    private TextBox txtGateway;
    private TextBox txtDns1;
    private TextBox txtDns2;
    private TextBox txtRemoteIp;
    private TextBox txtRemotePort;
    private TextBox txtRemoteUser;
    private ComboBox cboResolution;
    private TextBox txtRemark;
    private Button btnOk;
    private Button btnCancel;

    // ===== 界面构建辅助方法（与主窗体保持同一套视觉风格）=====

    /// <summary>创建统一样式的单行输入框。</summary>
    private static TextBox CreateTextBox() => new()
    {
        BorderStyle = BorderStyle.FixedSingle,
        Width = InputWidth,
    };

    /// <summary>创建统一样式的下拉框。</summary>
    private static ComboBox CreateComboBox(ComboBoxStyle style) => new ThemedComboBox()
    {
        DropDownStyle = style,
        Width = InputWidth,
        Height = 30,
    };

    /// <summary>
    /// 创建按钮：主操作（蓝底白字）或次要操作（白底灰边）。
    /// </summary>
    private static Button CreateButton(string text, bool primary)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(ButtonWidth, ButtonHeight),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
        };

        if (primary)
        {
            button.BackColor = Theme.Accent;
            button.ForeColor = Theme.Surface;
            button.FlatAppearance.BorderSize = 0;
        }
        else
        {
            button.BackColor = Theme.Surface;
            button.ForeColor = Theme.TextSecondary;
            button.FlatAppearance.BorderColor = Theme.Border;
        }

        button.UseVisualStyleBackColor = false;
        return button;
    }

    /// <summary>
    /// 在内容区添加分组标题（小号加粗深色字）与下方的分隔线。
    /// </summary>
    /// <param name="title">分组名称。</param>
    /// <param name="y">分组标题的顶部位置。</param>
    private void AddSection(string title, int y)
    {
        var header = new Label
        {
            AutoSize = true,
            Text = title,
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            Location = new Point(M, y),
        };

        var divider = new Panel
        {
            BackColor = Theme.Border,
            Location = new Point(M, y + 26),
            Size = new Size(FormWidth - M * 2, 1),
        };

        pnlContent.Controls.Add(header);
        pnlContent.Controls.Add(divider);
    }

    /// <summary>
    /// 在内容区放置"说明文字 + 输入控件"一行。
    /// </summary>
    /// <param name="caption">说明文字。</param>
    /// <param name="input">输入控件。</param>
    /// <param name="y">该行顶部位置。</param>
    private void PlaceField(string caption, Control input, int y)
    {
        var label = new Label
        {
            AutoSize = false,
            Text = caption,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Theme.TextSecondary,
            Location = new Point(M, y),
            Size = new Size(LabelWidth, 28),
        };

        input.Location = new Point(InputX, y);
        input.Width = InputWidth;

        // 记录"标签 + 输入控件"配对，供加载/DPI 变化后做垂直对齐
        FieldRows.Add((label, input));

        pnlContent.Controls.Add(label);
        pnlContent.Controls.Add(input);
    }
}

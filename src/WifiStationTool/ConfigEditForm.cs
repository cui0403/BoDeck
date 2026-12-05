using System.Net;

namespace WifiStationTool;

/// <summary>
/// 配置编辑窗体：用于新增或编辑一条 WiFi 工位配置。
/// 校验通过后，通过 <see cref="ResultConfig"/> 属性向外提供填写好的配置对象。
/// </summary>
public partial class ConfigEditForm : Form
{
    // 编辑模式下传入的原始配置对象；新增模式下为 null
    private readonly StationConfig? _editing;

    /// <summary>
    /// 新增模式构造函数：创建一条全新的配置。
    /// </summary>
    public ConfigEditForm()
    {
        InitializeComponent();
        BindEvents();
        Text = "新增配置";
        ApplyTheme();
    }

    /// <summary>
    /// 编辑模式构造函数：载入已有配置用于修改。
    /// </summary>
    /// <param name="config">要编辑的配置对象。</param>
    public ConfigEditForm(StationConfig config)
    {
        InitializeComponent();
        _editing = config;
        BindEvents();
        Text = "编辑配置";
        ApplyTheme();
    }

    /// <summary>
    /// 应用深色主题：按钮悬停反馈、输入框深色底。
    /// </summary>
    private void ApplyTheme()
    {
        Theme.ApplyTheme(this, useAppBackground: false);
    }

    /// <summary>
    /// 窗口句柄创建后把标题栏切换为深色。
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <summary>
    /// 用户在窗体中填写完成后生成的配置对象。
    /// 仅在窗体以 <see cref="DialogResult.OK"/> 关闭时有效。
    /// </summary>
    public StationConfig ResultConfig { get; private set; } = new();

    /// <summary>
    /// 窗体加载时把自身尺寸夹取到当前屏幕工作区内。
    /// <para>本窗体控件较多，在 200% 缩放下按比例放大后会超过屏幕高度；
    /// 超出时压缩客户区高度，由内容区的 AutoScroll 提供滚动条，底部按钮始终可见。</para>
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // 句柄创建后再上色：可编辑下拉框的内部编辑窗口此时才存在
        Theme.ApplyInputColors(pnlContent);
        AlignFieldRows();
        ClampToWorkingArea();
    }

    /// <summary>
    /// 让每行的说明标签与输入控件垂直对齐。
    /// <para>ComboBox 的高度由系统按字体自动计算（设置 Size.Height 无效），
    /// 而标签会随 AutoScale 缩放；缩放比例不是 100% 时两者高度对不上，
    /// 看起来就是输入框"上下偏移"。</para>
    /// </summary>
    private void AlignFieldRows()
    {
        foreach ((Label label, Control input) in FieldRows)
        {
            label.Top = input.Top;
            label.Height = input.Height;
        }
    }

    /// <summary>
    /// DPI 变化后重新对齐控件。
    /// </summary>
    /// <param name="e">DPI 变化参数。</param>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        AlignFieldRows();
        ClampToWorkingArea();
    }

    /// <summary>
    /// 把窗体宽高夹取到当前显示器工作区内（预留标题栏与边框）。
    /// </summary>
    private void ClampToWorkingArea()
    {
        Rectangle workingArea = Screen.FromControl(this).WorkingArea;

        // 窗体边框 + 标题栏占用的尺寸
        int chromeHeight = Height - ClientSize.Height;
        int chromeWidth = Width - ClientSize.Width;

        int maxWidth = Math.Max(workingArea.Width - chromeWidth - 16, Dpi(360));
        int maxHeight = Math.Max(workingArea.Height - chromeHeight - 16, Dpi(320));

        ClientSize = new Size(
            Math.Min(ClientSize.Width, maxWidth),
            Math.Min(ClientSize.Height, maxHeight));
    }

    /// <summary>
    /// 把 96 DPI 下的设计像素换算成当前 DPI 对应的设备像素。
    /// </summary>
    /// <param name="designPixels">设计时（96 DPI / 100% 缩放）的像素值。</param>
    private int Dpi(int designPixels)
    {
        return (int)Math.Round(designPixels * DeviceDpi / 96.0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// 手动绑定窗体事件（与 Form1 保持一致的风格，避免设计器双击生成事件报错）。
    /// </summary>
    private void BindEvents()
    {
        Load += ConfigEditForm_Load;
        btnOk.Click += btnOk_Click;
    }

    /// <summary>
    /// 窗体加载时回填已有数据。
    /// <para>本软件只面向 WiFi 场景，网口不需要用户选择：统一使用当前无线网卡。</para>
    /// </summary>
    private void ConfigEditForm_Load(object? sender, EventArgs e)
    {
        if (_editing is not null)
        {
            txtName.Text = _editing.Name;
            txtSsid.Text = _editing.Ssid;
            txtPassword.Text = _editing.WifiPassword;
            txtIp.Text = _editing.IpAddress;
            txtMask.Text = _editing.SubnetMask;
            txtGateway.Text = _editing.Gateway;
            txtDns1.Text = _editing.Dns1;
            txtDns2.Text = _editing.Dns2;
            txtRemoteIp.Text = _editing.RemoteIp;
            txtRemotePort.Text = _editing.RemotePort.ToString();
            txtRemoteUser.Text = _editing.RemoteUser;
            cboResolution.Text = _editing.RemoteResolution;
            txtRemark.Text = _editing.Remark;
        }
        else
        {
            txtRemotePort.Text = "3389";
        }
    }

    /// <summary>
    /// 确定按钮点击：校验输入，通过后生成配置对象并关闭窗体。
    /// </summary>
    private void btnOk_Click(object? sender, EventArgs e)
    {
        // 校验各 IP 输入框（允许为空，为空表示该字段不设置）
        if (!ValidateIp(txtIp, "IP地址") ||
            !ValidateIp(txtMask, "子网掩码") ||
            !ValidateIp(txtGateway, "网关") ||
            !ValidateIp(txtDns1, "首选DNS") ||
            !ValidateIp(txtDns2, "备用DNS") ||
            !ValidateIp(txtRemoteIp, "远程IP"))
        {
            return; // 校验失败，直接返回，不关闭窗体
        }

        // 校验远程端口：必须是 1~65535 之间的整数
        if (!int.TryParse(txtRemotePort.Text.Trim(), out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("远程端口必须是 1~65535 之间的整数。", "输入有误",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtRemotePort.Focus();
            return;
        }

        // 网口不需要用户选择：本软件只面向 WiFi，统一绑定当前无线网卡。
        // 保留编辑时的原值（若它本身就是无线网卡），否则取当前无线网卡名。
        string adapterName = ResolveAdapterName();

        ResultConfig = new StationConfig
        {
            Name = txtName.Text.Trim(),
            Ssid = txtSsid.Text.Trim(),
            WifiPassword = txtPassword.Text,
            AdapterName = adapterName,
            IpAddress = txtIp.Text.Trim(),
            SubnetMask = txtMask.Text.Trim(),
            Gateway = txtGateway.Text.Trim(),
            Dns1 = txtDns1.Text.Trim(),
            Dns2 = txtDns2.Text.Trim(),
            RemoteIp = txtRemoteIp.Text.Trim(),
            RemotePort = port,
            RemoteUser = txtRemoteUser.Text.Trim(),
            RemoteResolution = cboResolution.Text.Trim(),
            Remark = txtRemark.Text.Trim(),
        };

        DialogResult = DialogResult.OK;
    }

    /// <summary>
    /// 决定这条配置绑定哪个网口：只接受无线网卡。
    /// <para>编辑时若原值本来就是无线网卡则沿用（避免网卡改名后配置失效），
    /// 否则取当前无线网卡名；取不到时留空，由应用配置时再提示。</para>
    /// </summary>
    private string ResolveAdapterName()
    {
        string wifiAdapter = NetworkManager.GetWifiAdapterName();

        if (!string.IsNullOrWhiteSpace(_editing?.AdapterName)
            && !string.IsNullOrWhiteSpace(wifiAdapter)
            && string.Equals(_editing.AdapterName, wifiAdapter, StringComparison.OrdinalIgnoreCase))
        {
            return _editing.AdapterName;
        }

        return wifiAdapter;
    }

    /// <summary>
    /// 校验指定输入框中的 IP 地址格式（允许为空）。
    /// </summary>
    /// <param name="box">要校验的输入框。</param>
    /// <param name="fieldName">字段显示名称，用于错误提示。</param>
    /// <returns>校验通过返回 true，否则返回 false。</returns>
    private static bool ValidateIp(TextBox box, string fieldName)
    {
        string text = box.Text.Trim();

        // 允许为空（空表示该字段不设置，例如备用 DNS 可留空）
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        // 使用系统提供的 IP 地址解析器校验格式
        if (IPAddress.TryParse(text, out _))
        {
            return true;
        }

        MessageBox.Show($"{fieldName} 格式不正确：{text}", "输入有误",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
        box.Focus();
        return false;
    }
}

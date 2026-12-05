using System.Reflection;

namespace WifiStationTool;

/// <summary>
/// 关于窗体：显示产品名称、版本号、功能简介与版权信息。
/// <para>所有文本均从程序集特性（csproj 中的 AssemblyTitle / Version / Description / Copyright）
/// 读取，不在代码里重复写死，避免版本升级后界面与实际不一致。</para>
/// </summary>
public partial class AboutForm : Form
{
    /// <summary>
    /// 构造函数：初始化界面并从程序集元数据填充文本。
    /// </summary>
    public AboutForm()
    {
        InitializeComponent();
        FillAssemblyInfo();
        LoadApplicationIcon();
        EnableTitleBarDrag();
        btnClose.Click += (_, _) => Close();
        Theme.ApplyTheme(this, useAppBackground: false);
        Theme.Changed += OnThemeChanged;
    }

    /// <summary>拖动自绘标题栏时的起点（屏幕坐标）。</summary>
    private Point _dragOrigin;

    /// <summary>是否正在拖动标题栏。</summary>
    private bool _dragging;

    /// <summary>
    /// 让自绘标题栏可以拖动窗体（无系统边框，需自己实现）。
    /// </summary>
    private void EnableTitleBarDrag()
    {
        void OnMouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragOrigin = Cursor.Position;
            }
        }

        void OnMouseMove(object? sender, MouseEventArgs e)
        {
            if (!_dragging)
            {
                return;
            }

            Point now = Cursor.Position;
            Location = new Point(Location.X + (now.X - _dragOrigin.X), Location.Y + (now.Y - _dragOrigin.Y));
            _dragOrigin = now;
        }

        void OnMouseUp(object? sender, MouseEventArgs e) => _dragging = false;

        pnlTitleBar.MouseDown += OnMouseDown;
        pnlTitleBar.MouseMove += OnMouseMove;
        pnlTitleBar.MouseUp += OnMouseUp;
        lblTitle.MouseDown += OnMouseDown;
        lblTitle.MouseMove += OnMouseMove;
        lblTitle.MouseUp += OnMouseUp;
    }

    /// <summary>
    /// 无系统边框时自己画一条 1px 外框，避免和背景混在一起。
    /// </summary>
    /// <param name="e">绘制参数。</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    /// <summary>
    /// 主题被其它入口改变时，同步本窗体配色（主题开关已在主窗口标题栏）。
    /// </summary>
    private void OnThemeChanged(object? sender, ThemeMode mode)
    {
        Theme.ApplyTheme(this, useAppBackground: false);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <summary>
    /// 关闭时取消事件订阅，避免窗体释放后仍被静态事件引用。
    /// </summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Theme.Changed -= OnThemeChanged;
        base.OnFormClosed(e);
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
    /// 从当前程序集的特性中读取产品名、标题、版本、简介与版权。
    /// </summary>
    private void FillAssemblyInfo()
    {
        Assembly assembly = typeof(AboutForm).Assembly;

        string product = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product
                         ?? "WifiStationTool";
        string title = assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title ?? string.Empty;
        string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                         ?? Application.ProductVersion;

        // 兼容 SDK 可能追加的 "+提交哈希" 后缀（例如 1.3.0+83d0d14a…），只显示语义化版本号
        int plusIndex = version.IndexOf('+');
        if (plusIndex > 0)
        {
            version = version[..plusIndex];
        }
        string description = assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? string.Empty;
        string copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

        lblProduct.Text = product;

        // 标题形如 "WifiStationTool - 工控网络助手"，取破折号后的部分作为副标题
        int dashIndex = title.IndexOf(" - ", StringComparison.Ordinal);
        lblTagline.Text = dashIndex >= 0 ? title[(dashIndex + 3)..].Trim() : title;

        lblVersion.Text = $"版本 {version}";
        lblDescription.Text = description;
        lblCopyright.Text = copyright;

        // 开发者信息（个人开发者，不做公司署名）
        string author = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;
        lblDeveloper.Text = string.IsNullOrWhiteSpace(author) ? "个人开发者" : $"个人开发者：{author}";

        Text = $"关于 {product}";
    }

    /// <summary>
    /// 用可执行文件自身的图标填充左上角图标；取不到时保持空白，不影响窗体使用。
    /// </summary>
    private void LoadApplicationIcon()
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                return;
            }

            using Icon? icon = Icon.ExtractAssociatedIcon(exePath);
            if (icon is not null)
            {
                picIcon.Image = icon.ToBitmap();
            }
        }
        catch
        {
            // 图标读取失败不影响"关于"窗口的功能
        }
    }
}

using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace WifiStationTool;

/// <summary>
/// 主窗体：负责配置的增删改查、网络切换、状态刷新等核心交互逻辑。
/// </summary>
public partial class Form1 : Form
{
    /// <summary>内存中的配置列表。使用 BindingList 以便增删改后自动刷新表格显示。</summary>
    private readonly BindingList<StationConfig> _configs = new();

    /// <summary>应用配置后等待网络生效、再自动验证配置的毫秒数。</summary>
    private const int VerifyDelayMs = 1000;

    /// <summary>拖拽排序时记录被拖动行的原始索引；未在拖拽时为 -1。</summary>
    private int _dragRowIndex = -1;

    /// <summary>拖拽过程中鼠标悬停的目标行索引，用于绘制插入位置指示线；无目标时为 -1。</summary>
    private int _dropTargetIndex = -1;

    /// <summary>是否正在执行拖拽排序（用于控制插入指示线是否绘制）。</summary>
    private bool _isDragging = false;

    /// <summary>拖拽排序按下左键时的起始坐标，用于判断是否超过系统拖拽阈值。</summary>
    private Point _dragStartPoint = Point.Empty;

    /// <summary>拖拽插入指示线的颜色。</summary>
    private static readonly Color DragIndicatorColor = Color.Red;

    /// <summary>拖拽插入指示线的宽度（像素）。</summary>
    private const float DragIndicatorWidth = 2f;

    /// <summary>
    /// 主窗体构造函数：初始化界面并手动绑定所有控件事件。
    /// </summary>
    public Form1()
    {
        InitializeComponent();
        BindEvents();
        // 初始无选中配置：底部四个操作按钮全部禁用（含深色主题的禁用配色）
        SetActionButtonsEnabled(false, false);

        // 应用当前主题，并在主题切换时实时重绘
        Theme.ApplyTheme(this);
        Theme.Changed += OnThemeChanged;

        // 系统网络变化（换 WiFi / DHCP 重新分配 / 插拔网卡）：自动刷新顶栏与 IP 扫描页
        _networkDebounce.Tick += (_, _) =>
        {
            _networkDebounce.Stop();
            _ = RefreshStatusAsync();
            _scanPage?.RefreshAdapters();
        };
        NetworkChange.NetworkAddressChanged += OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;

        // 进入 IP 页后再延迟刷一次，等 DHCP 落定
        _scanSettleTimer.Tick += (_, _) =>
        {
            _scanSettleTimer.Stop();
            _scanPage?.RefreshAdapters();
        };

        InitShell();
    }

    /// <summary>
    /// 系统网络变化回调：可能来自后台线程，切回 UI 线程后做防抖刷新。
    /// </summary>
    private void OnNetworkChanged(object? sender, EventArgs e)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        try
        {
            BeginInvoke(new Action(() =>
            {
                _networkDebounce.Stop();
                _networkDebounce.Start();
            }));
        }
        catch
        {
            // 窗口已销毁时忽略
        }
    }

    /// <inheritdoc/>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
        _networkDebounce.Dispose();
        _scanSettleTimer.Dispose();
        base.OnFormClosed(e);
    }

    // ===== 外壳 =====

    private ScanForm? _scanPage;
    private int _currentPage;

    /// <summary>网络变化防抖计时器：DHCP/换网会连续触发多次事件，合并成一次刷新。</summary>
    private readonly System.Windows.Forms.Timer _networkDebounce = new() { Interval = 800 };

    /// <summary>进入 IP 页后延迟再刷一次，等 DHCP 分配完（换 WiFi 后 IP 会晚几秒才变）。</summary>
    private readonly System.Windows.Forms.Timer _scanSettleTimer = new() { Interval = 2500 };

    /// <summary>设置菜单（点开一次复用同一个实例，窗体关闭时统一释放）。</summary>
    private ContextMenuStrip? _settingsMenu;

    /// <summary>
    /// 初始化外壳：标题栏图标与按钮、页签、页面容器、窗口拖拽区域。
    /// </summary>
    private void InitShell()
    {
        picLogo.Image = Icon?.ToBitmap();

        btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        btnMax.Click += (_, _) => ToggleMaximize();
        btnClose.Click += (_, _) => Close();

        btnTheme.Click += (_, _) =>
        {
            Theme.Toggle();
            UpdateThemeGlyph();
            AppLog.Info($"切换主题 -> {Theme.Mode}");
        };

        btnSettings.Click += (_, _) => ShowSettingsMenu();

        tabStations.Click += (_, _) => ShowPage(0);
        tabScan.Click += (_, _) => ShowPage(1);

        pnlChrome.MouseDown += ChromeDrag;
        lblAppTitle.MouseDown += ChromeDrag;
        picLogo.MouseDown += ChromeDrag;

        UpdateThemeGlyph();
        ShowPage(0);
    }


    /// <summary>标题栏空白处按住可拖动窗口。</summary>
    private void ChromeDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        // 交给系统处理拖动（与 HTCAPTION 等效），同时保留双击最大化的默认行为
        ReleaseCapture();
        SendMessage(Handle, WmNclButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
    }

    /// <summary>根据当前主题更新主题按钮图标（深色显示太阳，浅色显示月亮）。</summary>
    private void UpdateThemeGlyph()
    {
        btnTheme.Glyph = Theme.Mode == ThemeMode.Dark ? "\uE706" : "\uE708";
        btnTheme.Invalidate();
    }

    /// <summary>最大化/还原切换（最大化时不遮挡任务栏）。</summary>
    private void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
            btnMax.Glyph = "\uE922";
        }
        else
        {
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            WindowState = FormWindowState.Maximized;
            btnMax.Glyph = "\uE923";
        }

        btnMax.Invalidate();
    }

    /// <summary>切换到指定页面（0=工位配置，1=IP 扫描，2=IO 点表）。</summary>
    private void ShowPage(int index)
    {
        // 离开上一页时释放它占用的大块内存（扫描结果 / 提取结果）
        ReleasePageResources(_currentPage, index);

        _currentPage = index;

        pnlPage1.Visible = index == 0;
        pnlPage2.Visible = index == 1;

        tabStations.Selected = index == 0;
        tabScan.Selected = index == 1;

        if (index == 1)
        {
            EnsureScanPage();

            // 换过 WiFi / 改过 IP 后，切回本页要重新读网卡与网段（否则一直显示打开时的旧网络）
            _scanPage?.RefreshAdapters();

            // 换 WiFi 后 DHCP 往往要几秒才分配好，这里再延迟补刷一次，避免刚切过来读到旧 IP
            _scanSettleTimer.Stop();
            _scanSettleTimer.Start();
        }

        // 页签栏底色与页面区分，切换后重绘一次避免残影
        Invalidate(true);
    }

    /// <summary>切换页签时，释放上一页占用的大块内存。</summary>
    private void ReleasePageResources(int fromPage, int toPage)
    {
        if (fromPage < 0 || fromPage == toPage)
        {
            return;
        }

        Form? page = fromPage switch
        {
            1 => _scanPage,
            _ => null,
        };

        if (page is IReleasablePage releasable)
        {
            try
            {
                releasable.ReleaseResources();
            }
            catch (Exception ex)
            {
                AppLog.Exception("释放页面资源", ex);
            }
        }

        // 页签切换是低频动作，这里可以把工作集归还系统
        MemoryTrimmer.Trim();
    }

    /// <summary>创建并内嵌「IP 扫描」页（只创建一次，切换页签不丢状态）。</summary>
    private void EnsureScanPage()
    {
        if (_scanPage is not null)
        {
            return;
        }

        _scanPage = new ScanForm();
        EmbedPage(_scanPage, pnlPage2);
    }

    /// <summary>把一个窗体作为子控件嵌入到页面容器中。</summary>
    private static void EmbedPage(Form page, Control host)
    {
        page.TopLevel = false;
        page.MinimumSize = Size.Empty;
        page.FormBorderStyle = FormBorderStyle.None;
        page.Dock = DockStyle.Fill;
        page.ShowInTaskbar = false;
        host.Controls.Add(page);
        page.Show();

        // 内嵌页自带的版本号/页脚与主窗口状态栏重复，嵌入后统一隐藏（可能是嵌套在面板里的）
        HideByNames(page, "pnlIoFooter", "lblIoVersion", "lblAppVersion", "lblVersion");
    }

    /// <summary>递归隐藏指定名称的控件（用于去掉内嵌页里重复的页脚信息）。</summary>
    /// <param name="root">起始容器。</param>
    /// <param name="names">要隐藏的控件名。</param>
    private static void HideByNames(Control root, params string[] names)
    {
        foreach (Control child in root.Controls)
        {
            if (Array.IndexOf(names, child.Name) >= 0)
            {
                child.Visible = false;
                continue;
            }

            HideByNames(child, names);
        }
    }


    /// <summary>弹出「设置」菜单。</summary>
    private void ShowSettingsMenu()
    {

        var menu = new ContextMenuStrip { ShowImageMargin = false };

        var themeDark = new ToolStripMenuItem("深色主题") { Checked = Theme.Mode == ThemeMode.Dark };
        themeDark.Click += (_, _) => Theme.SetMode(ThemeMode.Dark, true);
        var themeLight = new ToolStripMenuItem("浅色主题") { Checked = Theme.Mode == ThemeMode.Light };
        themeLight.Click += (_, _) => Theme.SetMode(ThemeMode.Light, true);

        var resetWindow = new ToolStripMenuItem("重置窗口位置");
        resetWindow.Click += (_, _) => ResetWindowPlacement();

        var openFolder = new ToolStripMenuItem("打开配置文件目录");
        openFolder.Click += (_, _) => OpenConfigFolder();

        var openLogs = new ToolStripMenuItem("打开日志目录");
        openLogs.Click += (_, _) => OpenLogFolder();

        var diagnostics = new ToolStripMenuItem("环境自检…");
        diagnostics.Click += (_, _) =>
        {
            using var form = new EnvironmentCheckForm();
            form.ShowDialog(this);
        };

        var about = new ToolStripMenuItem("关于本软件");
        about.Click += (_, _) =>
        {
            using var form = new AboutForm();
            form.ShowDialog(this);
        };

        menu.Items.AddRange([
            themeDark,
            themeLight,
            new ToolStripSeparator(),
            resetWindow,
            openFolder,
            openLogs,
            new ToolStripSeparator(),
            diagnostics,
            about,
        ]);

        Theme.ApplyTo(menu);

        // 注意：不能在 Closed 里 Dispose——菜单项点击后系统还会回调
        // ToolStripDropDown.OnItemClicked，此时对象已释放会抛 ObjectDisposedException。
        // 改为保留到下一次打开或被窗体释放时再回收。
        _settingsMenu?.Dispose();
        _settingsMenu = menu;


        menu.Show(btnSettings, new Point(0, btnSettings.Height + 4));
    }

    /// <summary>
    /// 清空记忆的窗口位置，把窗口放回当前屏幕正中并限制在工作区内。
    /// </summary>
    private void ResetWindowPlacement()
    {
        // 先退出最大化，否则 Bounds 赋值会被最大化状态覆盖
        if (WindowState != FormWindowState.Normal)
        {
            WindowState = FormWindowState.Normal;
        }

        // 用主屏工作区做基准：窗口若已经被拖到屏幕外，Screen.FromControl 可能返回错的屏幕
        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromControl(this).WorkingArea;

        int maxWidth = Math.Max(area.Width - Dpi(40), MinimumSize.Width);
        int maxHeight = Math.Max(area.Height - Dpi(40), MinimumSize.Height);

        int width = Math.Min(Math.Max(Width, MinimumSize.Width), maxWidth);
        int height = Math.Min(Math.Max(Height, MinimumSize.Height), maxHeight);

        int x = area.Left + (area.Width - width) / 2;
        int y = area.Top + (area.Height - height) / 2;

        // 关键：用 SetBounds 一次性设置位置与尺寸（改 StartPosition 在窗口显示后无效）
        SetBounds(x, y, width, height, BoundsSpecified.All);

        // 清掉已保存的位置，避免下次启动又回到旧坐标
        ConfigStore.SetWindowPlacement(null);

        btnMax.Glyph = "\uE922";
        btnMax.Invalidate();

        Activate();
        BringToFront();
        AppLog.Info("重置窗口位置"); 
        lblStatus.Text = "窗口位置已重置";
    }

    /// <summary>打开日志目录（不存在则创建）。</summary>
    private void OpenLogFolder()
    {
        try
        {
            System.IO.Directory.CreateDirectory(AppLog.Directory);
            Process.Start(new ProcessStartInfo(AppLog.Directory) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Exception("打开日志目录", ex);
            MessageBox.Show("无法打开日志目录：" + ex.Message, "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>打开 config.json 所在目录并选中它。</summary>
    private void OpenConfigFolder()
    {
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "config.json");
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
            else
            {
                Process.Start(new ProcessStartInfo(AppContext.BaseDirectory) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("无法打开配置目录：" + ex.Message, "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ===== 无边框窗口的拖动与缩放 =====

    private const int WmNcHitTest = 0x0084;
    private const int WmNclButtonDown = 0x00A1;
    private const int HtCaption = 2;
    private const int HtLeft = 10;
    private const int HtRight = 11;
    private const int HtTop = 12;
    private const int HtTopLeft = 13;
    private const int HtTopRight = 14;
    private const int HtBottom = 15;
    private const int HtBottomLeft = 16;
    private const int HtBottomRight = 17;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <inheritdoc/>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmNcHitTest)
        {
            base.WndProc(ref m);

            if ((int)m.Result != 1)
            {
                return;
            }

            Point screen = new(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16)));
            Point client = PointToClient(screen);

            int grip = 6;
            bool left = client.X <= grip;
            bool right = client.X >= ClientSize.Width - grip;
            bool top = client.Y <= grip;
            bool bottom = client.Y >= ClientSize.Height - grip;

            if (WindowState != FormWindowState.Maximized)
            {
                if (top && left) { m.Result = HtTopLeft; return; }
                if (top && right) { m.Result = HtTopRight; return; }
                if (bottom && left) { m.Result = HtBottomLeft; return; }
                if (bottom && right) { m.Result = HtBottomRight; return; }
                if (left) { m.Result = HtLeft; return; }
                if (right) { m.Result = HtRight; return; }
                if (top) { m.Result = HtTop; return; }
                if (bottom) { m.Result = HtBottom; return; }
            }

            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>最大化/还原后更新按钮图标与布局。</summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (btnMax is not null)
        {
            btnMax.Glyph = WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922";
            btnMax.Invalidate();
        }
    }

    /// <summary>
    /// 窗口句柄创建后把标题栏切换为深色，与整体主题一致。
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <summary>
    /// 窗口重新获得焦点时再刷一次标题栏颜色。
    /// <para>窗口处于非激活状态（例如被模态对话框挡住）时，系统可能不重绘边框；
    /// 回到主窗口时补一次，保证看到的标题栏颜色始终正确。</para>
    /// </summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <summary>当前"应用配置 / Ping 测试 / 回滚 IP"是否可用（用于主题切换后恢复状态）。</summary>
    private bool _actionsEnabled;

    /// <summary>是否正在应用配置（按钮不再真禁用，用它拦截重复点击）。</summary>
    private bool _applying;

    /// <summary>当前"远程控制"是否可用。</summary>
    private bool _remoteEnabled;

    /// <summary>已打开的 IO 点表窗口（非模态，单例复用）。</summary>

    /// <summary>
    /// 主题切换后重新着色，并恢复按钮的启用态配色。
    /// </summary>
    private void OnThemeChanged(object? sender, ThemeMode mode)
    {
        Theme.ApplyTheme(this);
        Theme.ApplyDarkTitleBar(this);
        SetActionButtonsEnabled(_actionsEnabled, _remoteEnabled);
    }

    /// <summary>
    /// 手动绑定所有控件事件（避免设计器双击生成事件时报错）。
    /// </summary>
    private void BindEvents()
    {
        Load += Form1_Load;

        // 启动完成、界面稳定后回收一次工作集：新开的窗口通常 40–70 MB，
        // 不回收会一直挂着；延迟 1.5 秒避免影响首屏绘制。
        Shown += (_, _) =>
        {
            var settle = new System.Windows.Forms.Timer { Interval = 1500 };
            settle.Tick += (_, _) =>
            {
                settle.Stop();
                settle.Dispose();
                MemoryTrimmer.Trim(minIntervalMs: 0);
            };
            settle.Start();
        };
        btnRefreshStatus.Click += btnRefreshStatus_Click;
        btnAdd.Click += btnAdd_Click;
        btnAddCurrent.Click += btnAddCurrent_Click;
        btnDelete.Click += btnDelete_Click;
        btnImport.Click += btnImport_Click;
        btnExport.Click += btnExport_Click;
        btnApply.Click += btnApply_Click;
        btnScan.Click += BtnScan_Click;
        btnRdp.Click += btnRdp_Click;
        btnRollback.Click += btnRollback_Click;
        gridConfigs.SelectionChanged += gridConfigs_SelectionChanged;
        gridConfigs.CellDoubleClick += gridConfigs_CellDoubleClick;

        // 拖拽排序：按住左键拖动某行、显示插入指示线、松手后重排并持久化
        gridConfigs.AllowDrop = true;
        gridConfigs.MouseDown += gridConfigs_MouseDown;
        gridConfigs.MouseMove += gridConfigs_MouseMove;
        gridConfigs.DragOver += gridConfigs_DragOver;
        gridConfigs.DragDrop += gridConfigs_DragDrop;
        gridConfigs.RowPostPaint += gridConfigs_RowPostPaint;

        // 配置数量变化（新增 / 删除 / 导入）时刷新左栏空状态提示
        _configs.ListChanged += (_, _) => UpdateEmptyStates();

        // 分隔条：拖动后夹取到安全范围并记录比例，供高 DPI 重排时还原
        splitMain.SplitterMoved += splitMain_SplitterMoved;

        // 关闭时保存窗口位置与尺寸（方案 C）
        FormClosing += Form1_FormClosing;
    }

    /// <summary>
    /// 窗体加载：初始化表格列、从 config.json 加载配置并刷新顶部状态。
    /// </summary>
    private async void Form1_Load(object? sender, EventArgs e)
    {
        InitGridColumns();

        // 状态栏右侧显示当前版本号
        lblAppVersion.Text = "v" + AppInfo.Version;

        // 载入本地保存的配置（文件不存在时返回空列表）。
        // 注意：这一步同时会把 config.json 中的窗口位置/尺寸读入 ConfigStore，
        // 因此 ApplyStartupWindowBounds() 必须放在它之后调用。
        foreach (StationConfig cfg in ConfigStore.Load())
        {
            _configs.Add(cfg);
        }

        // 绑定数据源（此后增删改会自动反映到表格）
        gridConfigs.DataSource = _configs;

        // 初始空状态：无配置时隐藏表格、显示引导文字
        UpdateEmptyStates();

        // 有配置时默认选中第一行，让右侧详情与底部操作按钮立即进入可用状态；
        // 无配置时 CurrentRow 为 null，ShowDetail(null) 会显示右侧空状态提示。
        if (_configs.Count > 0 && gridConfigs.CurrentRow is null && gridConfigs.Rows.Count > 0)
        {
            gridConfigs.CurrentCell = gridConfigs.Rows[0].Cells[0];
        }
        ShowDetail(GetSelectedConfig());

        // 依据 config.json 中保存的窗口状态决定启动位置与尺寸（方案 B + C）；
        // 必须在 ConfigStore.Load() 之后执行，否则读不到刚加载的记录。
        ApplyStartupWindowBounds();

        // 表格行高 / 表头高 / 分隔条位置按当前 DPI 重算（WinForms 不会自动缩放这几项）
        ApplyDpiMetrics();

        // 保证右侧详情区宽度足够放下四个操作按钮
        ClampSplitter();

        // 记录初始分栏比例，之后 DPI 变化时按比例还原
        CaptureSplitterRatio();

        // 异步刷新顶部 WiFi / 网口 / IP 状态
        await RefreshStatusAsync();
    }

    /// <summary>
    /// DPI 变化时（把窗口拖到另一块缩放比例不同的显示器）重新应用无法自动缩放的尺寸。
    /// <para>PerMonitorV2 模式下 Windows 会通知每块屏各自的 DPI，WinForms 先按新比例自动缩放布局，
    /// 随后触发本方法补上 DataGridView 行高这类"不参与 AutoScale"的量。</para>
    /// </summary>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        // 先记录旧 DPI 下的分栏比例，避免 WinForms 缩放分隔条时把比例带偏
        CaptureSplitterRatio();
        base.OnDpiChanged(e);
        ApplyDpiMetrics();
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
    /// 重新计算不随 AutoScale 缩放的尺寸：表格行高、表头高、分隔条位置。
    /// <para>WinForms 的 AutoScale 不会缩放 <c>DataGridView.RowTemplate.Height</c> 与
    /// <c>ColumnHeadersHeight</c>，若不在此重算，125% 以上就会出现文字被行高裁掉的情况。</para>
    /// </summary>
    private void ApplyDpiMetrics()
    {
        Font cellFont = gridConfigs.DefaultCellStyle.Font ?? gridConfigs.Font;
        int textHeight = TextRenderer.MeasureText("测量ABC", cellFont).Height;

        // 行高 = 文字实测高度 + 上下留白；同时不小于设计值（38）按 DPI 换算后的高度
        gridConfigs.RowTemplate.Height = Math.Max(textHeight + Dpi(12), Dpi(38));

        // 表头高 = 文字实测高度 + 上下留白；同样不劣于设计值（40）
        gridConfigs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        gridConfigs.ColumnHeadersHeight = Math.Max(textHeight + Dpi(16), Dpi(40));

        // 分隔条按比例还原（窗口尺寸此时已由 WinForms 缩放完毕）
        ApplySplitterRatio();

        // 1px 的扁平按钮边框在高 DPI 下会细得看不清，按 DPI 加粗（主操作按钮 BorderSize=0 不处理）
        int border = Math.Max(1, Dpi(1));
        foreach (Button button in new[]
                 {
                     btnRefreshStatus, btnScan, btnRdp, btnRollback,
                     btnAddCurrent, btnDelete, btnImport, btnExport,
                 })
        {
            if (button.FlatAppearance.BorderSize >= 1 && button.FlatAppearance.BorderSize != border)
            {
                button.FlatAppearance.BorderSize = border;
            }
        }

        ClampMinimumSizeToScreen();
    }

    /// <summary>
    /// 把 MinimumSize 夹取到当前显示器工作区之内。
    /// <para>MinimumSize 自身会被 AutoScale 按 DPI 放大（如 880×600 在 200% 下变成 1760×1200），
    /// 若超过工作区高度，窗口就再也缩不进屏幕，底部按钮会被屏幕边缘切掉。</para>
    /// </summary>
    private void ClampMinimumSizeToScreen()
    {
        Rectangle workingArea = Screen.FromControl(this).WorkingArea;
        int margin = Dpi(16);

        MinimumSize = new Size(
            Math.Min(MinimumSize.Width, Math.Max(workingArea.Width - margin * 2, Dpi(640))),
            Math.Min(MinimumSize.Height, Math.Max(workingArea.Height - margin * 2, Dpi(480))));
    }

    /// <summary>左右分栏的宽度比例（0~1），用于 DPI 变化后还原分隔条位置。</summary>
    private double _splitterRatio = 0.48;

    /// <summary>记录当前分隔条在可拖动区域中的比例。</summary>
    private void CaptureSplitterRatio()
    {
        if (splitMain.Width > 0 && splitMain.SplitterDistance > 0)
        {
            _splitterRatio = (double)splitMain.SplitterDistance / splitMain.Width;
        }
    }

    /// <summary>
    /// 按记录的比例还原分隔条位置，并夹取到安全范围，防止某一侧被压成 0 宽。
    /// </summary>
    private void ApplySplitterRatio()
    {
        int width = splitMain.Width;
        if (width <= 0)
        {
            return;
        }

        int minPanel = Dpi(220);

        // 右侧详情区至少留 420：四个操作按钮（应用/扫描/远程/回滚）才能完整显示文字
        int maxPanel = width - Dpi(420) - splitMain.SplitterWidth;
        if (maxPanel <= minPanel)
        {
            // 窗口太窄，放弃比例控制，保持 WinForms 缩放后的结果
            return;
        }

        int target = (int)Math.Round(splitMain.Width * _splitterRatio);
        target = Math.Clamp(target, minPanel, maxPanel);
        splitMain.SplitterDistance = target;
    }

    /// <summary>
    /// 夹取分隔条位置：右侧详情区至少保留 420，避免操作按钮文字被裁。
    /// </summary>
    private void ClampSplitter()
    {
        if (splitMain.Width <= 0)
        {
            return;
        }

        int minLeft = Dpi(220);
        int minRight = Dpi(420);
        int maxLeft = splitMain.Width - splitMain.SplitterWidth - minRight;
        if (maxLeft < minLeft)
        {
            return;
        }

        int target = Math.Clamp(splitMain.SplitterDistance, minLeft, maxLeft);
        if (target != splitMain.SplitterDistance)
        {
            splitMain.SplitterDistance = target;
        }
    }

    /// <summary>
    /// 用户拖动分隔条后夹取到安全范围，并更新记录的比例。
    /// </summary>
    private void splitMain_SplitterMoved(object? sender, SplitterEventArgs e)
    {
        int minLeft = Dpi(220);
        int minRight = Dpi(420);

        if (splitMain.SplitterDistance < minLeft)
        {
            splitMain.SplitterDistance = minLeft;
        }
        else if (splitMain.Width - splitMain.SplitterDistance - splitMain.SplitterWidth < minRight)
        {
            splitMain.SplitterDistance =
                Math.Max(minLeft, splitMain.Width - splitMain.SplitterWidth - minRight);
        }

        CaptureSplitterRatio();
    }

    /// <summary>设计基准尺寸（96 DPI / 100% 缩放下的客户区宽高）。</summary>
    private const int DesignClientWidth = 1000;

    /// <summary>设计基准高度。</summary>
    private const int DesignClientHeight = 669;

    /// <summary>方案 B：窗口默认最多占工作区的比例。</summary>
    private const double WorkingAreaRatio = 0.85;

    /// <summary>
    /// 启动时决定窗口的位置与尺寸（方案 B + C）：
    /// <list type="number">
    /// <item>有上次保存的窗口位置/尺寸时优先还原（按保存时与当前的 DPI 比例换算，并校验仍在屏幕内）；</item>
    /// <item>没有或已失效时，取「设计尺寸」与「工作区 85%」的较小者，并在当前屏幕居中。</item>
    /// </list>
    /// </summary>
    private void ApplyStartupWindowBounds()
    {
        // 先把 MinimumSize 夹到工作区内，否则兜底时窗口反而缩不小
        ClampMinimumSizeToScreen();

        Rectangle workingArea = Screen.FromControl(this).WorkingArea;

        // ① 尝试还原上次的窗口状态（方案 C）
        if (TryRestoreWindowPlacement(workingArea))
        {
            return;
        }

        // ② 没有历史记录：按设计尺寸与工作区比例取小者（方案 B）
        int maxWidth = Math.Max(workingArea.Width - Dpi(16) * 2, MinimumSize.Width);
        int maxHeight = Math.Max(workingArea.Height - Dpi(16) * 2, MinimumSize.Height);

        int width = Math.Min(Dpi(DesignClientWidth) + (Width - ClientSize.Width), (int)(workingArea.Width * WorkingAreaRatio));
        int height = Math.Min(Dpi(DesignClientHeight) + (Height - ClientSize.Height), (int)(workingArea.Height * WorkingAreaRatio));

        width = Math.Clamp(width, MinimumSize.Width, maxWidth);
        height = Math.Clamp(height, MinimumSize.Height, maxHeight);

        Size = new Size(width, height);
        Location = new Point(
            workingArea.Left + (workingArea.Width - width) / 2,
            workingArea.Top + (workingArea.Height - height) / 2);
    }

    /// <summary>
    /// 尝试用 config.json 中保存的窗口位置与尺寸还原窗口。
    /// </summary>
    /// <param name="workingArea">当前屏幕工作区（设备像素）。</param>
    /// <returns>成功还原返回 true；无记录、数据非法或窗口会跑到屏幕外时返回 false。</returns>
    private bool TryRestoreWindowPlacement(Rectangle workingArea)
    {
        WindowPlacement? saved = ConfigStore.GetWindowPlacement();
        if (saved is null || saved.Width <= 0 || saved.Height <= 0)
        {
            return false;
        }

        // 保存时与当前的 DPI 可能不同（例如上次 100%、这次 150%），按比例换算尺寸
        int savedDpi = saved.Dpi > 0 ? saved.Dpi : 96;
        double ratio = (double)DeviceDpi / savedDpi;

        int width = (int)Math.Round(saved.Width * ratio);
        int height = (int)Math.Round(saved.Height * ratio);

        width = Math.Clamp(width, MinimumSize.Width, Math.Max(workingArea.Width, MinimumSize.Width));
        height = Math.Clamp(height, MinimumSize.Height, Math.Max(workingArea.Height, MinimumSize.Height));

        var bounds = new Rectangle(saved.Left, saved.Top, width, height);

        // 校验：窗口必须与某块屏幕有足够交集，否则视为失效（比如上次接的副屏已经拔掉）
        if (!IsMostlyOnScreen(bounds))
        {
            return false;
        }

        // 保证整个窗口落在工作区内（标题栏不能被顶到屏幕外，否则拖不动）
        bounds = ClampToWorkingArea(bounds, workingArea);

        Bounds = bounds;
        if (saved.Maximized)
        {
            WindowState = FormWindowState.Maximized;
        }
        return true;
    }

    /// <summary>
    /// 判断窗口矩形是否与任意一块屏幕有"足够大"的交集（避免还原到不存在的显示器上）。
    /// </summary>
    private static bool IsMostlyOnScreen(Rectangle bounds)
    {
        foreach (Screen screen in Screen.AllScreens)
        {
            Rectangle intersect = Rectangle.Intersect(screen.WorkingArea, bounds);
            if (intersect.Width >= 100 && intersect.Height >= 60)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 把窗口矩形夹取到指定工作区内：窗口比工作区大就缩小，位置越界就挪回来。
    /// </summary>
    private static Rectangle ClampToWorkingArea(Rectangle bounds, Rectangle workingArea)
    {
        bounds.Width = Math.Min(bounds.Width, workingArea.Width);
        bounds.Height = Math.Min(bounds.Height, workingArea.Height);
        bounds.X = Math.Clamp(bounds.X, workingArea.Left, workingArea.Right - bounds.Width);
        bounds.Y = Math.Clamp(bounds.Y, workingArea.Top, workingArea.Bottom - bounds.Height);
        return bounds;
    }

    /// <summary>
    /// 窗体关闭时记录当前窗口位置与尺寸，并连同配置一起写入 config.json（方案 C）。
    /// </summary>
    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        try
        {
            // 最大化时保存"还原后"的正常尺寸，下次取消最大化才有合理大小
            Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

            ConfigStore.SetWindowPlacement(new WindowPlacement
            {
                Left = bounds.Left,
                Top = bounds.Top,
                Width = bounds.Width,
                Height = bounds.Height,
                Maximized = WindowState == FormWindowState.Maximized,
                Dpi = DeviceDpi,
            });
            ConfigStore.Save([.. _configs]);
        }
        catch
        {
            // 关闭时写盘失败不影响退出（例如配置文件被占用）
        }
    }

    /// <summary>
    /// 初始化配置列表的列，仅展示核心字段（配置名称、WiFi 名称、IP 地址）。
    /// 网口、网关、备注等字段仍在编辑弹窗中维护，此处不展示。
    /// </summary>
    private void InitGridColumns()
    {
        gridConfigs.AutoGenerateColumns = false;
        gridConfigs.Columns.Clear();

        // 主列表仅展示三列：网口（默认 WLAN，不考虑其它接入方式）、网关、备注均已移除；
        // 网关仍在编辑弹窗中可编辑，备注由配置名称替代。
        gridConfigs.Columns.Add(CreateColumn("Name", "配置名称"));
        gridConfigs.Columns.Add(CreateColumn("Ssid", "WiFi名称"));
        gridConfigs.Columns.Add(CreateColumn("IpAddress", "IP地址"));
    }

    /// <summary>
    /// 创建一个绑定到指定属性名的文本列。
    /// </summary>
    /// <param name="propertyName">要绑定的 StationConfig 属性名。</param>
    /// <param name="header">列标题。</param>
    /// <returns>配置好的列对象。</returns>
    private static DataGridViewTextBoxColumn CreateColumn(string propertyName, string header)
    {
        return new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = header,
            Name = propertyName,
        };
    }

    /// <summary>
    /// 根据配置数量刷新左栏空状态提示：没有配置时隐藏表格、显示引导文字。
    /// </summary>
    private void UpdateEmptyStates()
    {
        bool hasConfig = _configs.Count > 0;
        gridConfigs.Visible = hasConfig;
        lblEmptyGrid.Visible = !hasConfig;
        if (!hasConfig)
        {
            lblEmptyGrid.BringToFront();
        }
    }

    /// <summary>
    /// 获取表格当前选中行对应的配置对象；无选中时返回 null。
    /// </summary>
    /// <returns>选中的配置对象，或 null。</returns>
    private StationConfig? GetSelectedConfig()
    {
        return gridConfigs.CurrentRow?.DataBoundItem as StationConfig;
    }

    /// <summary>
    /// 表格选中行变化时，把数据映射到右侧详情标签上。
    /// </summary>
    private void gridConfigs_SelectionChanged(object? sender, EventArgs e)
    {
        ShowDetail(GetSelectedConfig());
    }

    /// <summary>
    /// 双击表格某行时直接进入编辑。
    /// </summary>
    private void gridConfigs_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        // 双击表头（RowIndex 为 -1）不处理
        if (e.RowIndex >= 0)
        {
            EditSelectedConfig();
        }
    }

    /// <summary>
    /// 把配置对象的内容显示到右侧详情标签。
    /// </summary>
    /// <param name="cfg">要显示的配置；为 null 时清空所有标签。</param>
    private void ShowDetail(StationConfig? cfg)
    {
        if (cfg is null)
        {
            lblDetailName.Text = string.Empty;
            lblDetailSsid.Text = string.Empty;
            lblDetailPassword.Text = string.Empty;
            lblDetailIp.Text = string.Empty;
            lblDetailDns.Text = string.Empty;
            lblDetailRemote.Text = string.Empty;
            // 无选中配置时显示空状态提示，并禁用底部操作按钮
            lblEmpty.Visible = true;
            tblDetail.Visible = false;
            SetActionButtonsEnabled(false, false);
            return;
        }

        // 有选中配置时隐藏空状态提示，让详情表格显示出来
        lblEmpty.Visible = false;
        tblDetail.Visible = true;
        SetActionButtonsEnabled(true, !string.IsNullOrWhiteSpace(cfg.RemoteIp));

        lblDetailName.Text = cfg.Name;
        lblDetailSsid.Text = cfg.Ssid;
        lblDetailPassword.Text = cfg.WifiPassword;
        // IP 与掩码合并显示，例如 "192.168.1.100 / 255.255.255.0"
        lblDetailIp.Text = $"{cfg.IpAddress} / {cfg.SubnetMask}";
        // 有备用 DNS 时合并显示，否则只显示首选 DNS
        lblDetailDns.Text = string.IsNullOrWhiteSpace(cfg.Dns2)
            ? cfg.Dns1
            : $"{cfg.Dns1} / {cfg.Dns2}";
        lblDetailRemote.Text = $"{cfg.RemoteIp}:{cfg.RemotePort}";
    }

    /// <summary>
    /// 统一切换底部四个操作按钮的启用状态。
    /// <para>注意：这里**不使用** Enabled=false —— WinForms 会用系统固定的灰色画禁用文字，
    /// 在深色主题下几乎看不见。改为保持启用、用配色降级，并在点击时用标志位拦截。</para>
    /// </summary>
    /// <param name="enabled">是否启用"应用配置 / 回滚 IP"。</param>
    /// <param name="remoteEnabled">是否启用"远程控制"（远程 IP 为空时禁用）。</param>
    private void SetActionButtonsEnabled(bool enabled, bool remoteEnabled)
    {
        _actionsEnabled = enabled;
        _remoteEnabled = remoteEnabled;

        ApplyActionButtonState(btnApply, enabled, primary: true);
        ApplyActionButtonState(btnRollback, enabled, textColor: Theme.Warning, primary: false);
        ApplyActionButtonState(btnRdp, remoteEnabled, textColor: Theme.Accent, primary: false);
    }

    /// <summary>
    /// 按可用状态给操作按钮配色：可用时保留各自的强调色，不可用时统一用最亮的正文色，
    /// 保证深色主题下文字依然清晰可读。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="enabled">是否可用（仅影响配色与光标，不改变 Enabled）。</param>
    /// <param name="textColor">可用时的文字色（主按钮忽略此参数）。</param>
    /// <param name="primary">是否为主操作按钮（可用时为强调色实心）。</param>
    private static void ApplyActionButtonState(Button button, bool enabled, Color textColor = default, bool primary = false)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderColor = Theme.Border;
        button.FlatAppearance.MouseOverBackColor = Theme.ButtonHover;
        button.FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
        button.Cursor = enabled ? Cursors.Hand : Cursors.Default;

        if (primary)
        {
            button.FlatAppearance.BorderSize = enabled ? 0 : 1;
            button.BackColor = enabled ? Theme.Accent : Theme.Surface;
            button.ForeColor = enabled ? Theme.OnAccent : Theme.TextPrimary;
            button.FlatAppearance.MouseOverBackColor = enabled ? Theme.AccentDeep : Theme.ButtonHover;
            button.FlatAppearance.MouseDownBackColor = enabled ? Theme.AccentDeep : Theme.ButtonHover;
            return;
        }

        button.FlatAppearance.BorderSize = 1;
        button.BackColor = Theme.Surface;
        button.ForeColor = enabled ? textColor : Theme.TextPrimary;
    }

    /// <summary>
    /// 新增按钮：打开配置编辑弹窗，确认后加入列表并保存。
    /// </summary>
    private void btnAdd_Click(object? sender, EventArgs e)
    {
        using var form = new ConfigEditForm();
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _configs.Add(form.ResultConfig);
            ConfigStore.Save(_configs.ToList());
            lblStatus.Text = "已新增配置";
            // 新增后主动刷新右侧详情与远程按钮状态（新增行不会触发选中行变化事件）
            ShowDetail(form.ResultConfig);
        }
    }

    /// <summary>
    /// "添加当前WiFi"按钮：读取本机当前连接的 WiFi 名称、密码和无线网卡，
    /// 快速新建一条配置并加入列表。
    /// </summary>
    /// <param name="sender">事件源（按钮）。</param>
    /// <param name="e">事件参数。</param>
    /// <summary>「添加当前 WiFi」按钮：异常在此兜住，避免 async void 崩进程。</summary>
    private async void btnAddCurrent_Click(object? sender, EventArgs e)
    {
        try
        {
            await AddCurrentCoreAsync();
        }
        catch (Exception ex)
        {
            AppLog.Exception("添加当前 WiFi", ex);
            lblStatus.Text = "添加失败";
            MessageBox.Show("添加当前 WiFi 失败：" + ex.Message, "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task AddCurrentCoreAsync()
    {
        lblStatus.Text = "正在获取当前 WiFi...";

        // 获取当前 WiFi 名称涉及 netsh 命令，放到后台线程执行，避免阻塞界面
        string wifi = await Task.Run(NetworkManager.GetCurrentWifiName);

        if (string.IsNullOrWhiteSpace(wifi))
        {
            lblStatus.Text = "就绪";
            MessageBox.Show("当前未连接无线网络，无法添加。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 已存在相同 WiFi 名称（SSID）的配置时提示并中止，避免重复添加
        if (_configs.Any(c => string.Equals(c.Ssid, wifi, StringComparison.OrdinalIgnoreCase)))
        {
            lblStatus.Text = "就绪";
            MessageBox.Show($"已存在 WiFi 名称为「{wifi}」的配置，无需重复添加。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 读取当前 WiFi 的密码和无线网卡名称，一并写入配置（减少后续手工补充）
        string password = await Task.Run(() => NetworkManager.GetWifiPassword(wifi));
        string adapter = await Task.Run(NetworkManager.GetWifiAdapterName);

        // 以当前 WiFi 信息新建配置（配置名称、WiFi 名称、密码、网口都自动填入；IP 等稍后双击编辑补充）
        var cfg = new StationConfig
        {
            Name = wifi,
            Ssid = wifi,
            WifiPassword = password,
            AdapterName = adapter,
        };
        _configs.Add(cfg);
        ConfigStore.Save(_configs.ToList());
        lblStatus.Text = $"已添加当前 WiFi 配置：{wifi}";
        // 新增后主动刷新右侧详情与远程按钮状态（新增行不会触发选中行变化事件）
        ShowDetail(cfg);
    }

    /// <summary>
    /// 编辑当前选中的配置（由表格行双击触发）。
    /// </summary>
    private void EditSelectedConfig()
    {
        StationConfig? cfg = GetSelectedConfig();
        if (cfg is null)
        {
            MessageBox.Show("请先在左侧列表选中一条配置。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var form = new ConfigEditForm(cfg);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            // 用编辑后的结果替换列表中的旧对象（BindingList 会自动刷新表格）
            int index = _configs.IndexOf(cfg);
            if (index >= 0)
            {
                _configs[index] = form.ResultConfig;
            }

            ConfigStore.Save(_configs.ToList());
            lblStatus.Text = "已保存修改";
            // 编辑后主动刷新右侧详情与远程按钮状态（替换数据对象不触发选中行变化事件）
            ShowDetail(GetSelectedConfig());
        }
    }

    /// <summary>
    /// 删除按钮：确认后删除选中的配置（支持 Ctrl / Shift 多选批量删除）。
    /// </summary>
    private void btnDelete_Click(object? sender, EventArgs e)
    {
        List<StationConfig> targets = GetSelectedConfigs();
        if (targets.Count == 0)
        {
            MessageBox.Show("请先在左侧列表选中要删除的配置。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string message = targets.Count == 1
            ? $"确定删除配置“{targets[0].Name}”吗？"
            : $"确定删除选中的 {targets.Count} 条配置吗？\n\n{string.Join("\n", targets.Take(10).Select(c => "· " + c.Name))}" +
              (targets.Count > 10 ? $"\n…… 等共 {targets.Count} 条" : string.Empty);

        DialogResult result = MessageBox.Show(message, "确认删除",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
        {
            return;
        }

        foreach (StationConfig cfg in targets)
        {
            _configs.Remove(cfg);
        }

        ConfigStore.Save(_configs.ToList());
        lblStatus.Text = targets.Count == 1 ? "已删除配置" : $"已删除 {targets.Count} 条配置";
    }

    /// <summary>
    /// 取当前选中的全部配置（支持 Ctrl / Shift 多选）。
    /// <para>多选时按 SelectedRows 收集；未多选时退化为焦点行，行为与单选一致。</para>
    /// </summary>
    private List<StationConfig> GetSelectedConfigs()
    {
        var selected = gridConfigs.SelectedRows
            .Cast<DataGridViewRow>()
            .Select(row => row.DataBoundItem as StationConfig)
            .Where(cfg => cfg is not null)
            .Cast<StationConfig>()
            .Distinct()
            .ToList();

        if (selected.Count == 0)
        {
            StationConfig? current = GetSelectedConfig();
            if (current is not null)
            {
                selected.Add(current);
            }
        }

        return selected;
    }

    /// <summary>
    /// 导入按钮：从 Excel 文件导入配置。若名称或 WiFi 名称与现有配置相同，则替换现有配置；否则新增。
    /// </summary>
    private void btnImport_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Excel 文件 (*.xlsx)|*.xlsx|所有文件 (*.*)|*.*",
            Title = "导入配置",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            List<StationConfig> imported = ConfigStore.Import(dialog.FileName);
            int added = 0;
            int replaced = 0;

            foreach (StationConfig cfg in imported)
            {
                StationConfig? existing = _configs.FirstOrDefault(c =>
                    string.Equals(c.Name, cfg.Name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.Ssid, cfg.Ssid, StringComparison.OrdinalIgnoreCase));

                if (existing is not null)
                {
                    int index = _configs.IndexOf(existing);
                    _configs[index] = cfg;
                    replaced++;
                }
                else
                {
                    _configs.Add(cfg);
                    added++;
                }
            }

            ConfigStore.Save(_configs.ToList());
            lblStatus.Text = $"导入完成：新增 {added} 条，替换 {replaced} 条";
            MessageBox.Show($"导入完成：新增 {added} 条，替换 {replaced} 条相同名称/WiFi 的配置。",
                "导入结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lblStatus.Text = "导入失败";
            MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 导出按钮：把当前配置列表导出到用户选择的 Excel 文件。
    /// </summary>
    private void btnExport_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Excel 文件 (*.xlsx)|*.xlsx|所有文件 (*.*)|*.*",
            FileName = "wifi_configs.xlsx",
            Title = "导出配置",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ConfigStore.Export(_configs.ToList(), dialog.FileName);
            lblStatus.Text = "导出成功";
            MessageBox.Show("配置已导出到：" + dialog.FileName, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lblStatus.Text = "导出失败";
            MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 应用配置按钮：连接 WiFi 并设置静态 IP（需要管理员权限）。
    /// </summary>
    private async void btnApply_Click(object? sender, EventArgs e)
    {
        if (!_actionsEnabled || _applying)
        {
            return;
        }

        StationConfig? cfg = GetSelectedConfig();
        if (cfg is null)
        {
            MessageBox.Show("请先在左侧列表选中一条配置。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 应用配置会修改系统网络设置，执行前必须让用户明确确认（合规与防误操作）
        var confirm = new StringBuilder();
        confirm.AppendLine("将执行以下更改：");
        confirm.AppendLine($"· 连接到 WiFi：{(string.IsNullOrWhiteSpace(cfg.Ssid) ? "（未填写，跳过）" : cfg.Ssid)}");
        if (string.IsNullOrWhiteSpace(cfg.IpAddress))
        {
            confirm.AppendLine("· 将网卡 IP 改为：自动获取（DHCP）");
        }
        else
        {
            confirm.AppendLine($"· 将网卡 IP 改为：{cfg.IpAddress} / {cfg.SubnetMask}");
        }

        confirm.AppendLine();
        confirm.Append("是否继续？");

        if (MessageBox.Show(confirm.ToString(), "确认应用配置",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            lblStatus.Text = "已取消应用配置";
            return;
        }

        lblStatus.Text = "正在应用配置...";

        // 不用 Enabled=false：WinForms 会用系统固定深灰绘制禁用文字，深色主题下看不清。
        // 改为"保留可用 + 配色降级 + 点击拦截"。
        _applying = true;
        ApplyActionButtonState(btnApply, false, primary: true);
        try
        {
            // netsh 命令比较耗时，放到后台线程执行，避免界面卡死
            string applyLog = await Task.Run(() => ApplyConfig(cfg));
            lblStatus.Text = "配置应用完成";

            await RefreshStatusAsync();

            // WiFi 阶段失败时立刻把原因摆出来，不再进入"等 1 秒 + 验证弹窗"的流程
            if (applyLog.Contains("未搜索到 WiFi", StringComparison.Ordinal)
                || applyLog.Contains("连接失败", StringComparison.Ordinal)
                || applyLog.Contains("未连接 WiFi", StringComparison.Ordinal))
            {
                lblStatus.Text = "WiFi 连接未成功";
                MessageBox.Show(applyLog, "WiFi 连接未成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 应用后网络（WiFi 关联 / DHCP 或静态 IP）可能尚未立即生效，等待片刻再自动核对
            lblStatus.Text = "等待网络生效，稍后自动验证...";
            await Task.Delay(VerifyDelayMs);
            await VerifyConfigAsync(cfg);
        }
        catch (Exception ex)
        {
            lblStatus.Text = "应用失败";
            AppLog.Exception("应用配置", ex);
            MessageBox.Show("应用配置失败：" + ex.Message + "\n请确认程序已以管理员身份运行。",
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _applying = false;
            ApplyActionButtonState(btnApply, _actionsEnabled, primary: true);
        }
    }

    /// <summary>
    /// 执行一条配置的完整应用流程：先连 WiFi，再设静态 IP（在后台线程中调用）。
    /// </summary>
    /// <param name="cfg">要应用的配置。</param>
    /// <returns>各条 netsh 命令的输出合并文本。</returns>
    private static string ApplyConfig(StationConfig cfg)
    {
        var sb = new StringBuilder();

        // 连接 WiFi（SSID 为空则跳过，传入密码以支持连接从未连接过的网络）
        if (!string.IsNullOrWhiteSpace(cfg.Ssid))
        {
            sb.AppendLine("[连接 WiFi]");
            sb.AppendLine(NetworkManager.ConnectWifi(cfg.Ssid, cfg.WifiPassword));
        }

        // 网口一律取无线网卡：本软件只面向 WiFi，配置里不再由用户选择网口。
        // 老配置里若残留有线网卡名，这里会被纠正为当前无线网卡。
        string adapter = ResolveWifiAdapter(cfg);

        if (string.IsNullOrWhiteSpace(adapter))
        {
            sb.AppendLine("[设置 IP] 未找到可用的无线网卡，已跳过 IP 设置。");
            return sb.ToString().Trim();
        }

        // 设置 IP：填了 IP 则设静态 IP，否则恢复为自动获取（DHCP）
        if (!string.IsNullOrWhiteSpace(cfg.IpAddress))
        {
            sb.AppendLine("[设置静态 IP]");
            sb.AppendLine(NetworkManager.SetStaticIp(
                adapter, cfg.IpAddress, cfg.SubnetMask, cfg.Gateway, cfg.Dns1, cfg.Dns2));
        }
        else
        {
            sb.AppendLine("[IP 未填写，恢复自动获取（DHCP）]");
            sb.AppendLine(NetworkManager.SetDhcp(adapter));
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 取这条配置应当使用的网口：优先当前无线网卡名。
    /// <para>若本机暂时取不到无线网卡（例如 WiFi 被关闭），才退回配置里保存的值，
    /// 避免老配置在特殊情况下完全无法应用。</para>
    /// </summary>
    /// <param name="cfg">目标配置。</param>
    /// <returns>网卡接口名；都没有时返回空字符串。</returns>
    private static string ResolveWifiAdapter(StationConfig cfg)
    {
        string wifi = NetworkManager.GetWifiAdapterName();
        if (!string.IsNullOrWhiteSpace(wifi))
        {
            return wifi;
        }

        return cfg.AdapterName ?? string.Empty;
    }

    /// <summary>
    /// 「IP 扫描」按钮：打开扫描窗口。
    /// <para>Ping 功能在「IP 扫描」页的结果表格右键菜单中。</para>
    /// </summary>
    private void BtnScan_Click(object? sender, EventArgs e)
    {
        // IP 扫描已并入主窗口页签，这里改为切页
        ShowPage(1);
    }

    /// <summary>
    /// 核对选中配置是否已生效：当前 WiFi 是否与配置一致、配置指定网卡的本机 IP 是否已按配置设好。
    /// 由「验证配置」按钮与「应用配置」成功后的自动验证共用。
    /// </summary>
    /// <param name="cfg">要核对的配置。</param>
    private async Task VerifyConfigAsync(StationConfig cfg)
    {
        lblStatus.Text = "正在验证配置...";

        // ---- WiFi 校验 ----
        // 读取当前 WiFi 涉及 netsh 命令，放到后台线程执行，避免阻塞界面
        string currentWifi = await Task.Run(NetworkManager.GetCurrentWifiName);
        string wifiLine;
        bool wifiOk;
        if (string.IsNullOrWhiteSpace(cfg.Ssid))
        {
            // 配置未指定 WiFi，本项跳过（不计为失败）
            wifiLine = "WiFi：配置未指定，跳过";
            wifiOk = true;
        }
        else if (string.Equals(currentWifi, cfg.Ssid, StringComparison.OrdinalIgnoreCase))
        {
            wifiLine = $"WiFi：已连接「{cfg.Ssid}」";
            wifiOk = true;
        }
        else
        {
            string actual = string.IsNullOrWhiteSpace(currentWifi) ? "未连接" : currentWifi;
            wifiLine = $"WiFi：未连接「{cfg.Ssid}」（当前：{actual}）";
            wifiOk = false;
        }

        // ---- IP 校验 ----
        // 网口取无线网卡（本软件只面向 WiFi），本地读取网卡信息很快，无需放后台线程
        string verifyAdapter = ResolveWifiAdapter(cfg);
        string actualIp = NetworkManager.GetAdapterIPv4(verifyAdapter);
        string ipLine;
        bool ipOk;
        if (string.IsNullOrWhiteSpace(verifyAdapter))
        {
            ipLine = "IP：未找到可用的无线网卡，无法核对";
            ipOk = false;
        }
        else if (string.IsNullOrWhiteSpace(actualIp))
        {
            // 网卡名无效，或该网卡尚未分配到有效 IPv4
            ipLine = $"IP：网卡「{verifyAdapter}」未找到或未分配 IP";
            ipOk = false;
        }
        else if (string.IsNullOrWhiteSpace(cfg.IpAddress))
        {
            // 配置未填 IP 表示期望自动获取（DHCP），只要拿到了 IP 即算通过
            ipLine = $"IP：已自动获取 {actualIp}（网卡 {verifyAdapter}）";
            ipOk = true;
        }
        else if (string.Equals(actualIp, cfg.IpAddress, StringComparison.OrdinalIgnoreCase))
        {
            ipLine = $"IP：已设置 {cfg.IpAddress}（网卡 {verifyAdapter}）";
            ipOk = true;
        }
        else
        {
            ipLine = $"IP：不一致，期望 {cfg.IpAddress}，实际 {actualIp}（网卡 {verifyAdapter}）";
            ipOk = false;
        }

        // ---- 汇总三态 ----
        bool allOk = wifiOk && ipOk;
        lblStatus.Text = allOk ? "验证通过" : "验证未通过";
        MessageBox.Show(wifiLine + Environment.NewLine + ipLine, "验证配置",
            MessageBoxButtons.OK, allOk ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    /// <summary>
    /// 远程控制按钮：探测远程端口后启动 Windows 远程桌面（mstsc）。
    /// </summary>
    /// <summary>远程控制按钮：启动远程桌面（异常在此兜住，避免 async void 崩进程）。</summary>
    private async void btnRdp_Click(object? sender, EventArgs e)
    {
        try
        {
            await RdpCoreAsync();
        }
        catch (Exception ex)
        {
            AppLog.Exception("远程控制", ex);
            lblStatus.Text = "远程控制失败";
            MessageBox.Show("远程控制失败：" + ex.Message, "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RdpCoreAsync()
    {
        if (!_remoteEnabled)
        {
            return;
        }

        StationConfig? cfg = GetSelectedConfig();
        if (cfg is null)
        {
            MessageBox.Show("请先在左侧列表选中一条配置。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(cfg.RemoteIp))
        {
            MessageBox.Show("该配置未填写远程 IP，无法启动远程控制。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 检测当前连接的 WiFi 是否与选中配置一致，避免连错网络导致远程控制失败
        string currentWifi = await Task.Run(NetworkManager.GetCurrentWifiName);
        if (!string.IsNullOrWhiteSpace(cfg.Ssid) &&
            !string.Equals(currentWifi, cfg.Ssid, StringComparison.OrdinalIgnoreCase))
        {
            string currentDisplay = string.IsNullOrWhiteSpace(currentWifi) ? "未连接" : currentWifi;
            DialogResult r = MessageBox.Show(
                $"当前连接的 WiFi 是「{currentDisplay}」，与选中配置的「{cfg.Ssid}」不一致。\n\n" +
                "是否仍要继续远程控制？",
                "WiFi 不一致", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes)
            {
                lblStatus.Text = "已取消：WiFi 与配置不一致";
                return;
            }
        }

        string target = $"{cfg.RemoteIp}:{cfg.RemotePort}";
        lblStatus.Text = $"正在检测 {target} 端口...";

        // 先探测远程端口是否开放，避免直接弹出连接失败的窗口。
        // WiFi 刚连接后网络可能尚未就绪，失败时等待重试几次
        bool reachable = false;
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            reachable = await NetworkManager.TcpTestAsync(cfg.RemoteIp, cfg.RemotePort);
            if (reachable)
            {
                break;
            }
            if (attempt < 3)
            {
                lblStatus.Text = $"网络尚未就绪，正在重试（{attempt}/3）...";
                await Task.Delay(3000);
            }
        }

        if (!reachable)
        {
            lblStatus.Text = "远程端口不可达";
            MessageBox.Show($"无法连接到 {target}，请确认目标设备已开机且远程桌面已开启。",
                "远程控制", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            // 生成临时 .rdp 文件，指定被控制端的地址和用户名，避免默认使用本机用户名
            string rdpFile = BuildRdpFile(cfg);
            try
            {
                Process.Start("mstsc.exe", $"\"{rdpFile}\"");
                lblStatus.Text = $"已启动远程连接 {target}";
            }
            finally
            {
                // mstsc 启动后会读取 .rdp 文件内容，稍作延迟后删除临时文件
                _ = Task.Delay(3000).ContinueWith(_ =>
                {
                    try { if (File.Exists(rdpFile)) File.Delete(rdpFile); } catch { }
                });
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = "启动远程桌面失败";
            MessageBox.Show("启动远程桌面失败：" + ex.Message,
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 生成一个临时 .rdp 文件，用于指定远程桌面的目标地址和被控制端用户名。
    /// .rdp 文件使用 UTF-16 LE 编码和 CRLF 换行。
    /// </summary>
    /// <param name="cfg">当前配置。</param>
    /// <returns>临时 .rdp 文件的完整路径。</returns>
    private static string BuildRdpFile(StationConfig cfg)
    {
        // full address 指定目标，username 指定被控制端登录用户名
        var sb = new StringBuilder();
        sb.AppendLine($"full address:s:{cfg.RemoteIp}:{cfg.RemotePort}");
        if (!string.IsNullOrWhiteSpace(cfg.RemoteUser))
        {
            sb.AppendLine($"username:s:{cfg.RemoteUser}");
        }

        // 指定远程桌面分辨率（格式 "宽x高"，为空则全屏自适应）
        if (!string.IsNullOrWhiteSpace(cfg.RemoteResolution))
        {
            string[] parts = cfg.RemoteResolution.Split('x', 'X');
            if (parts.Length == 2 &&
                int.TryParse(parts[0].Trim(), out int width) &&
                int.TryParse(parts[1].Trim(), out int height))
            {
                // 窗口模式（1），以固定分辨率显示，避免全屏拉伸被控端画面
                sb.AppendLine("screen mode id:i:1");
                sb.AppendLine($"desktopwidth:i:{width}");
                sb.AppendLine($"desktopheight:i:{height}");
            }
        }
        else
        {
            // 未设置分辨率时使用全屏模式
            sb.AppendLine("screen mode id:i:2");
        }

        string tempFile = Path.Combine(Path.GetTempPath(), $"rdp_{Guid.NewGuid():N}.rdp");
        // .rdp 文件标准编码为 UTF-16 LE（Encoding.Unicode）
        File.WriteAllText(tempFile, sb.ToString(), Encoding.Unicode);
        return tempFile;
    }

    /// <summary>
    /// 回滚按钮：将选中配置的网卡恢复为 DHCP 自动获取。
    /// </summary>
    private async void btnRollback_Click(object? sender, EventArgs e)
    {
        if (!_actionsEnabled)
        {
            return;
        }

        StationConfig? cfg = GetSelectedConfig();
        if (cfg is null)
        {
            MessageBox.Show("请先在左侧列表选中一条配置。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 网口取无线网卡（本软件只面向 WiFi）
        string rollbackAdapter = ResolveWifiAdapter(cfg);
        if (string.IsNullOrWhiteSpace(rollbackAdapter))
        {
            MessageBox.Show("未找到可用的无线网卡，无法回滚 IP。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult confirm = MessageBox.Show($"确定将网卡“{rollbackAdapter}”恢复为 DHCP 自动获取吗？",
            "回滚 IP", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        lblStatus.Text = "正在回滚 IP...";
        try
        {
            string result = await Task.Run(() => NetworkManager.SetDhcp(rollbackAdapter));
            lblStatus.Text = "回滚完成";
            MessageBox.Show(result, "回滚结果", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshStatusAsync();
        }
        catch (Exception ex)
        {
            lblStatus.Text = "回滚失败";
            AppLog.Exception("回滚 IP", ex);
            MessageBox.Show("回滚失败：" + ex.Message + "\n请确认程序已以管理员身份运行。",
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 刷新按钮：刷新顶部 WiFi / 网口 / IP 状态。
    /// </summary>
    private async void btnRefreshStatus_Click(object? sender, EventArgs e)
    {
        await RefreshStatusAsync();
    }

    /// <summary>
    /// 刷新顶部状态栏：当前 WiFi、网口、本机 IP。
    /// </summary>
    private async Task RefreshStatusAsync()
    {
        lblStatus.Text = "正在刷新状态...";
        try
        {
            // 获取当前 WiFi 名称涉及 netsh 命令，放到后台线程执行
            string wifi = await Task.Run(NetworkManager.GetCurrentWifiName);

            // 获取本机主要网卡与 IPv4 地址（本地遍历，速度很快，无需后台）
            (string adapter, string ip) = GetLocalIpInfo();

            lblCurrentWifi.Text = string.IsNullOrWhiteSpace(wifi)
                ? "当前 WiFi：未连接"
                : $"当前 WiFi：{wifi}";
            lblCurrentAdapter.Text = string.IsNullOrWhiteSpace(adapter)
                ? "网口：无"
                : $"网口：{adapter}";
            lblCurrentIp.Text = string.IsNullOrWhiteSpace(ip)
                ? "IP：无"
                : $"IP：{ip}";

            lblStatus.Text = "就绪";
        }
        catch (Exception ex)
        {
            lblStatus.Text = "刷新失败";
            MessageBox.Show("刷新状态失败：" + ex.Message,
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 获取本机无线网卡的名称与 IPv4 地址。
    /// 优先返回无线网卡（WLAN）；未找到时退回有默认网关的网卡，再退回任意有 IP 的网卡。
    /// </summary>
    /// <returns>网卡名称与 IP 地址的元组；未找到时返回空字符串。</returns>
    private static (string Adapter, string Ip) GetLocalIpInfo()
    {
        NetworkInterface? gatewayFallback = null;
        string gatewayFallbackIp = string.Empty;
        NetworkInterface? anyFallback = null;
        string anyFallbackIp = string.Empty;

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            // 跳过未启用、回环、隧道等接口
            if (nic.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            IPInterfaceProperties props = nic.GetIPProperties();

            // 找该网卡第一个非回环、非自动私有地址（APIPA 169.254.x.x）的 IPv4 地址
            UnicastIPAddressInformation? ipv4 = props.UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork
                    && !IPAddress.IsLoopback(a.Address)
                    && !a.Address.ToString().StartsWith("169.254"));
            if (ipv4 is null)
            {
                continue;
            }

            // 优先返回无线网卡（WLAN）
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
            {
                return (nic.Name, ipv4.Address.ToString());
            }

            // 兜底1：有默认网关的网卡（系统实际联网使用的网卡）
            bool hasGateway = props.GatewayAddresses
                .Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
            if (hasGateway && gatewayFallback is null)
            {
                gatewayFallback = nic;
                gatewayFallbackIp = ipv4.Address.ToString();
            }

            // 兜底2：任意有 IPv4 地址的网卡
            if (anyFallback is null)
            {
                anyFallback = nic;
                anyFallbackIp = ipv4.Address.ToString();
            }
        }

        if (gatewayFallback is not null)
        {
            return (gatewayFallback.Name, gatewayFallbackIp);
        }
        return anyFallback is null ? (string.Empty, string.Empty) : (anyFallback.Name, anyFallbackIp);
    }

    /// <summary>
    /// 鼠标在表格上按下：记录被拖动行的索引，作为拖拽排序的起点。
    /// </summary>
    /// <param name="sender">事件源（表格）。</param>
    /// <param name="e">鼠标事件参数。</param>
    private void gridConfigs_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        DataGridView.HitTestInfo hit = gridConfigs.HitTest(e.X, e.Y);
        // 仅在命中数据单元格（或行头）时才允许启动拖拽排序，列头/空白处不触发，
        // 避免拖动列宽、点击表头时误进入拖拽排序
        if (hit.Type == DataGridViewHitTestType.Cell || hit.Type == DataGridViewHitTestType.RowHeader)
        {
            _dragRowIndex = hit.RowIndex;
            _dragStartPoint = new Point(e.X, e.Y);
        }
        else
        {
            _dragRowIndex = -1;
        }
    }

    /// <summary>
    /// 鼠标移动：按住左键且已命中某行时启动拖拽，拖拽结束后统一清理状态。
    /// </summary>
    /// <param name="sender">事件源（表格）。</param>
    /// <param name="e">鼠标事件参数。</param>
    private void gridConfigs_MouseMove(object? sender, MouseEventArgs e)
    {
        // 只有左键按下且起始行有效时才启动拖拽，避免在空白处误触发
        if (e.Button != MouseButtons.Left || _dragRowIndex < 0)
        {
            return;
        }

        // 移动距离超过系统拖拽阈值才启动拖拽，避免单击/拖动列宽时误触发排序
        int dx = Math.Abs(e.X - _dragStartPoint.X);
        int dy = Math.Abs(e.Y - _dragStartPoint.Y);
        if (dx < SystemInformation.DragSize.Width && dy < SystemInformation.DragSize.Height)
        {
            return;
        }

        _isDragging = true;
        // DoDragDrop 会阻塞直到用户松手，返回后即代表本次拖拽结束
        gridConfigs.DoDragDrop(_dragRowIndex, DragDropEffects.Move);
        ResetDragState();
    }

    /// <summary>
    /// 拖拽经过表格：计算插入目标行并设置拖放效果，同时请求重绘以更新指示线。
    /// </summary>
    /// <param name="sender">事件源（表格）。</param>
    /// <param name="e">拖拽事件参数。</param>
    private void gridConfigs_DragOver(object? sender, DragEventArgs e)
    {
        // 仅处理我们自己发起、携带整数行索引的拖拽
        if (e.Data is null || !e.Data.GetDataPresent(typeof(int)))
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        Point clientPoint = gridConfigs.PointToClient(new Point(e.X, e.Y));
        DataGridView.HitTestInfo hit = gridConfigs.HitTest(clientPoint.X, clientPoint.Y);

        int targetIndex;
        if (hit.RowIndex < 0)
        {
            // 拖到数据行之外的空白区域：插入到列表末尾
            targetIndex = _configs.Count;
        }
        else
        {
            // 命中某一行：根据鼠标位于该行上半部分还是下半部分，
            // 决定插入到该行之前（targetIndex=行号）还是之后（targetIndex=行号+1），
            // 从而支持拖到最后一行的下半部分即排到末尾
            Rectangle rowBounds = gridConfigs.GetRowDisplayRectangle(hit.RowIndex, false);
            int middle = rowBounds.Top + rowBounds.Height / 2;
            targetIndex = clientPoint.Y < middle ? hit.RowIndex : hit.RowIndex + 1;
        }

        _dropTargetIndex = targetIndex;
        e.Effect = DragDropEffects.Move;
        gridConfigs.Invalidate(); // 触发 RowPostPaint 重绘指示线
    }

    /// <summary>
    /// 拖拽释放：按目标位置移动 BindingList 中的元素，持久化顺序并选中移动后的行。
    /// </summary>
    /// <param name="sender">事件源（表格）。</param>
    /// <param name="e">拖拽事件参数。</param>
    private void gridConfigs_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data is null || !e.Data.GetDataPresent(typeof(int)))
        {
            ResetDragState();
            return;
        }

        int srcIndex = (int)e.Data.GetData(typeof(int))!;
        int targetIndex = _dropTargetIndex;

        // 源/目标无效或未发生移动（含"插入到自己之后"即 targetIndex == srcIndex + 1）时直接清理返回
        if (srcIndex < 0 || targetIndex < 0 || srcIndex == targetIndex || srcIndex == targetIndex - 1)
        {
            ResetDragState();
            return;
        }

        // 从原位置取出元素；若目标在源之后，移除后目标索引需前移一位以抵消偏移
        StationConfig item = _configs[srcIndex];
        _configs.RemoveAt(srcIndex);
        if (targetIndex > srcIndex)
        {
            targetIndex--;
        }
        _configs.Insert(targetIndex, item);

        // 顺序变化需要持久化到 config.json，保证下次启动保持新顺序
        ConfigStore.Save(_configs.ToList());
        lblStatus.Text = "已调整配置顺序";

        // 选中移动后的行，便于用户确认结果，并触发选中变化事件刷新右侧详情
        gridConfigs.ClearSelection();
        gridConfigs.Rows[targetIndex].Selected = true;
        gridConfigs.CurrentCell = gridConfigs.Rows[targetIndex].Cells[0];

        ResetDragState();
    }

    /// <summary>
    /// 行绘制完成后：在拖拽插入点画一条横线提示落点（插入到某行之前画在该行顶部，插入到末尾画在最后一行底部）。
    /// </summary>
    /// <param name="sender">事件源（表格）。</param>
    /// <param name="e">行绘制事件参数。</param>
    private void gridConfigs_RowPostPaint(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        if (!_isDragging || _dropTargetIndex < 0)
        {
            return;
        }

        int y;
        if (_dropTargetIndex >= _configs.Count)
        {
            // 插入到末尾：指示线画在最后一行底部
            if (e.RowIndex != _configs.Count - 1)
            {
                return;
            }
            y = e.RowBounds.Bottom;
        }
        else if (e.RowIndex == _dropTargetIndex)
        {
            // 插入到某行之前：指示线画在该行顶部
            y = e.RowBounds.Top;
        }
        else
        {
            return;
        }

        using var pen = new Pen(DragIndicatorColor, DragIndicatorWidth);
        e.Graphics.DrawLine(pen, e.RowBounds.Left, y, e.RowBounds.Right - 1, y);
    }

    /// <summary>
    /// 重置拖拽排序的所有临时状态，并请求重绘以清除指示线。
    /// </summary>
    private void ResetDragState()
    {
        _dragRowIndex = -1;
        _dropTargetIndex = -1;
        _isDragging = false;
        gridConfigs.Invalidate();
    }
}

using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;

namespace WifiStationTool;

/// <summary>界面主题模式。</summary>
internal enum ThemeMode
{
    /// <summary>浅色（默认）：淡蓝底 + 蓝色强调。</summary>
    Light,

    /// <summary>深色：深空蓝底 + 青蓝强调。</summary>
    Dark,
}

/// <summary>
/// 全局视觉主题。持有深色 / 浅色两套调色板，并提供按控件角色重新着色的能力，
/// 使运行时可实时切换而不必重启程序。
/// </summary>
internal static class Theme
{
    /// <summary>当前主题模式（首次运行为浅色）。</summary>
    public static ThemeMode Mode { get; private set; } = ThemeMode.Light;

    /// <summary>主题变化后触发（参数为新的模式）。</summary>
    public static event EventHandler<ThemeMode>? Changed;

    // ===== 调色板 =====

    private sealed class Palette
    {
        public Color AppBackground;
        public Color Surface;
        public Color SurfaceAlt;
        public Color TopBar;
        public Color Border;
        public Color GridLine;
        public Color TextPrimary;
        public Color TextSecondary;
        public Color TextMuted;
        public Color Accent;
        public Color AccentDeep;
        public Color AccentSoft;
        public Color OnAccent;
        public Color Danger;
        public Color Warning;
        public Color AccentDisabled;
        public Color ButtonHover;
        public Color ButtonPressed;
        public Color InputBackground;

        /// <summary>标题栏底色（比内容区略深或略蓝，用于分层）。</summary>
        public Color Chrome;

        /// <summary>页签栏底色（比标题栏再淡一档，形成"标题栏→页签栏→内容"三层）。</summary>
        public Color ChromeTab;
    }

    private static readonly Palette DarkPalette = new()
    {
        AppBackground = Color.FromArgb(11, 18, 32),
        Surface = Color.FromArgb(19, 28, 43),
        SurfaceAlt = Color.FromArgb(14, 21, 34),
        TopBar = Color.FromArgb(14, 21, 34),
        Border = Color.FromArgb(34, 48, 74),
        GridLine = Color.FromArgb(27, 39, 64),
        TextPrimary = Color.FromArgb(230, 237, 247),
        TextSecondary = Color.FromArgb(143, 163, 191),
        TextMuted = Color.FromArgb(124, 140, 166),
        Accent = Color.FromArgb(59, 130, 246),
        AccentDeep = Color.FromArgb(37, 99, 235),
        AccentSoft = Color.FromArgb(23, 50, 92),
        OnAccent = Color.FromArgb(246, 251, 255),
        Danger = Color.FromArgb(242, 85, 90),
        Warning = Color.FromArgb(245, 165, 36),
        AccentDisabled = Color.FromArgb(30, 62, 100),
        ButtonHover = Color.FromArgb(28, 38, 56),
        ButtonPressed = Color.FromArgb(24, 33, 49),
        InputBackground = Color.FromArgb(13, 21, 33),
        Chrome = Color.FromArgb(13, 20, 32),
        ChromeTab = Color.FromArgb(17, 25, 39),
    };

    private static readonly Palette LightPalette = new()
    {
        // 整体避免纯白：白色在低亮度环境里过亮，统一改为带蓝的浅灰蓝
        AppBackground = Color.FromArgb(220, 234, 248),
        Surface = Color.FromArgb(247, 251, 255),
        SurfaceAlt = Color.FromArgb(232, 241, 252),
        TopBar = Color.FromArgb(240, 247, 255),
        Border = Color.FromArgb(210, 224, 240),
        GridLine = Color.FromArgb(226, 236, 248),
        TextPrimary = Color.FromArgb(22, 35, 58),
        TextSecondary = Color.FromArgb(82, 98, 124),
        TextMuted = Color.FromArgb(126, 143, 168),
        Accent = Color.FromArgb(47, 128, 237),
        AccentDeep = Color.FromArgb(29, 111, 214),
        AccentSoft = Color.FromArgb(224, 237, 252),
        OnAccent = Color.FromArgb(248, 252, 255),
        Danger = Color.FromArgb(214, 69, 69),
        Warning = Color.FromArgb(178, 106, 0),
        AccentDisabled = Color.FromArgb(175, 205, 236),
        ButtonHover = Color.FromArgb(226, 238, 252),
        ButtonPressed = Color.FromArgb(213, 231, 249),
        InputBackground = Color.FromArgb(247, 251, 255),
        Chrome = Color.FromArgb(205, 224, 245),
        ChromeTab = Color.FromArgb(220, 233, 248),
    };

    private static Palette BasePalette => Mode == ThemeMode.Dark ? DarkPalette : LightPalette;

    // ===== 调色板取值 =====

    /// <summary>
    /// 当前生效的调色板（主题切换采用"快照交叉淡出"，颜色一次到位，不再逐帧插值）。
    /// </summary>
    private static Palette Current => BasePalette;


    // ===== 对外颜色（名称保持稳定，供设计器代码引用）=====

    /// <summary>应用窗口底色（最深）。</summary>
    public static Color AppBackground => Current.AppBackground;

    /// <summary>卡片 / 内容区底色。</summary>
    public static Color Surface => Current.Surface;

    /// <summary>次级表面（顶栏、工具条、表头）。</summary>
    public static Color SurfaceAlt => Current.SurfaceAlt;

    /// <summary>顶部信息栏底色。</summary>
    public static Color TopBar => Current.TopBar;

    /// <summary>普通分隔线 / 控件边框。</summary>
    public static Color Border => Current.Border;

    /// <summary>表格内的细分隔线。</summary>
    public static Color GridLine => Current.GridLine;

    /// <summary>主要文字。</summary>
    public static Color TextPrimary => Current.TextPrimary;

    /// <summary>次要文字（标签说明）。</summary>
    public static Color TextSecondary => Current.TextSecondary;

    /// <summary>弱化文字（占位提示）。</summary>
    public static Color TextMuted => Current.TextMuted;

    /// <summary>主强调色。</summary>
    public static Color Accent => Current.Accent;

    /// <summary>强调色深一档。</summary>
    public static Color AccentDeep => Current.AccentDeep;

    /// <summary>强调色淡底（选中行）。</summary>
    public static Color AccentSoft => Current.AccentSoft;

    /// <summary>主按钮上的文字颜色。</summary>
    public static Color OnAccent => Current.OnAccent;

    /// <summary>危险操作。</summary>
    public static Color Danger => Current.Danger;

    /// <summary>警示操作。</summary>
    public static Color Warning => Current.Warning;

    /// <summary>主按钮禁用时的底色。</summary>
    public static Color AccentDisabled => Current.AccentDisabled;

    /// <summary>次要按钮的悬停底色。</summary>
    public static Color ButtonHover => Current.ButtonHover;

    /// <summary>次要按钮的按下底色。</summary>
    public static Color ButtonPressed => Current.ButtonPressed;

    /// <summary>输入控件的底色。</summary>
    public static Color InputBackground => Current.InputBackground;

    /// <summary>标题栏 / 页签栏底色。</summary>
    public static Color Chrome => Current.Chrome;

    /// <summary>页签栏底色。</summary>
    public static Color ChromeTab => Current.ChromeTab;

    /// <summary>界面圆角半径（卡片、按钮、页签统一使用）。</summary>
    public const int Radius = 8;

    /// <summary>
    /// 生成圆角矩形路径（自绘控件使用）。
    /// </summary>
    /// <param name="bounds">外接矩形。</param>
    /// <param name="radius">圆角半径。</param>
    /// <returns>可直接用于 FillPath / DrawPath 的路径。</returns>
    public static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// 按比例混合两个颜色。
    /// </summary>
    /// <param name="a">起始色。</param>
    /// <param name="b">目标色。</param>
    /// <param name="t">比例（0~1）。</param>
    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * t),
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    // ===== 字体 =====

    /// <summary>界面基准字体名。</summary>
    public const string UiFontName = "Microsoft YaHei UI";

    /// <summary>等宽字体名（IP / 端口 / 密码）。</summary>
    public const string MonoFontName = "Consolas";

    /// <summary>界面基准字号（点）。</summary>
    public const float UiFontSize = 10.5F;

    /// <summary>创建界面字体。</summary>
    /// <param name="size">字号（点）。</param>
    /// <param name="style">字形。</param>
    public static Font UiFont(float size = UiFontSize, FontStyle style = FontStyle.Regular)
    {
        return new Font(UiFontName, size, style);
    }

    /// <summary>创建等宽字体。</summary>
    /// <param name="size">字号（点）。</param>
    /// <param name="style">字形。</param>
    public static Font MonoFont(float size = UiFontSize, FontStyle style = FontStyle.Regular)
    {
        return new Font(MonoFontName, size, style);
    }

    // ===== 切换与重着色 =====

    /// <summary>
    /// 切换主题模式：一次性切换（无动画）。
    /// <para>不做任何过渡动画——WinForms 里逐帧改色会因控件各自重绘而闪动，
    /// 用快照叠加淡出又会出现"新旧画面重叠"的重影，因此选择最干净的瞬时切换：
    /// 冻结重绘 → 全部改色 → 整窗刷新一次，用户只会看到一次完整的画面替换。</para>
    /// </summary>
    /// <param name="mode">目标模式。</param>
    /// <param name="persist">是否持久化到 config.json。</param>
    public static void SetMode(ThemeMode mode, bool persist = true)
    {
        if (persist)
        {
            ConfigStore.SaveThemeMode(mode);
        }

        // 模式未变化时不重复通知，避免"设置勾选状态 → 触发事件 → 再次设置"的死循环
        if (Mode == mode)
        {
            return;
        }

        Mode = mode;
        Changed?.Invoke(null, mode);
    }


    /// <summary>切换深色 / 浅色。</summary>
    public static void Toggle()
    {
        SetMode(Mode == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
    }

    /// <summary>
    /// 按当前主题重新给整个窗体着色（递归处理容器、表格、状态栏、输入控件等）。
    /// </summary>
    /// <param name="form">目标窗体。</param>
    /// <param name="useAppBackground">
    /// true 使用窗口底色（主窗体）；false 使用表面色（弹窗，整体是一块"卡片"）。
    /// </param>
    public static void ApplyTheme(Form form, bool useAppBackground = true)
    {
        // 首次着色时给窗体与各容器开启双缓冲，减少整体重绘时的闪烁
        PrepareForAnimation(form);

        // 冻结重绘 → 一次性改完所有控件颜色 → 只刷新一次，避免控件逐个重绘露出中间态
        bool frozen = form.IsHandleCreated;
        if (frozen)
        {
            SendMessage(form.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
        }

        try
        {
            form.BackColor = useAppBackground ? AppBackground : Surface;
            form.ForeColor = TextPrimary;
            ApplyDarkTitleBar(form);
            ApplyToChildren(form);
            ApplyToComponentMenus(form);
        }
        finally
        {
            if (frozen)
            {
                SendMessage(form.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
                form.Refresh();
            }
        }
    }

    /// <summary>已开启双缓冲的窗口（每窗口只处理一次）。</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Form, object> DoubleBufferedForms = new();
    /// <summary>
    /// 给窗体及其所有容器控件开启双缓冲（只做一次）。
    /// </summary>
    /// <param name="form">目标窗体。</param>
    private static void PrepareForAnimation(Form form)
    {
        if (!DoubleBufferedForms.TryAdd(form, form))
        {
            return;
        }

        EnableDoubleBuffering(form);
    }

    /// <summary>
    /// 递归给可承载子控件的容器开启双缓冲。
    /// </summary>
    private static void EnableDoubleBuffering(Control root)
    {
        if (root is Form or Panel or TableLayoutPanel or SplitContainer or FlowLayoutPanel)
        {
            try
            {
                typeof(Control)
                    .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(root, true);
            }
            catch
            {
                // 取不到就算了，最多是轻微闪烁
            }
        }

        foreach (Control child in root.Controls)
        {
            EnableDoubleBuffering(child);
        }
    }

    /// <summary>
    /// 处理窗体设计器里的"组件式"菜单。
    /// <para><see cref="ContextMenuStrip"/> 不在 Controls 集合里，遍历控件扫不到它，
    /// 深色模式下它会以系统默认的白底黑字弹出，与整体风格割裂。</para>
    /// </summary>
    private static void ApplyToComponentMenus(Form form)
    {
        try
        {
            System.Reflection.FieldInfo? field = form.GetType().GetField(
                "components",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            if (field?.GetValue(form) is System.ComponentModel.IContainer container)
            {
                foreach (System.ComponentModel.IComponent component in container.Components)
                {
                    if (component is ContextMenuStrip menu)
                    {
                        StyleContextMenu(menu);
                    }
                }
            }
        }
        catch
        {
            // 拿不到组件容器就算了，最多是右键菜单不跟随主题
        }
    }

    /// <summary>对外入口：给指定右键菜单应用当前主题（供运行时动态创建的菜单使用）。</summary>
    /// <param name="menu">目标菜单。</param>
    public static void ApplyTo(ContextMenuStrip menu) => StyleContextMenu(menu);

    /// <summary>给右键菜单应用主题：底色、文字色与悬停配色表。</summary>
    private static void StyleContextMenu(ContextMenuStrip menu)
    {
        menu.BackColor = SurfaceAlt;
        menu.ForeColor = TextPrimary;
        menu.Renderer = new ToolStripProfessionalRenderer(new MenuColorTable()) { RoundedEdges = false };

        foreach (ToolStripItem item in menu.Items)
        {
            item.ForeColor = TextPrimary;
            item.BackColor = Color.Transparent;
        }
    }

    /// <summary>右键菜单的配色表（跟随当前主题）。</summary>
    private sealed class MenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => SurfaceAlt;
        public override Color MenuItemSelected => AccentSoft;
        public override Color MenuItemSelectedGradientBegin => AccentSoft;
        public override Color MenuItemSelectedGradientEnd => AccentSoft;
        public override Color MenuItemBorder => AccentSoft;
        public override Color MenuBorder => Border;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Border;
        public override Color ImageMarginGradientBegin => SurfaceAlt;
        public override Color ImageMarginGradientMiddle => SurfaceAlt;
        public override Color ImageMarginGradientEnd => SurfaceAlt;
    }

    private const int WmSetRedraw = 0x000B;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private static void ApplyToChildren(Control root)
    {
        foreach (Control control in root.Controls)
        {
            switch (control)
            {
                case DataGridView grid:
                    StyleGrid(grid);
                    break;

                case StatusStrip strip:
                    strip.BackColor = SurfaceAlt;
                    foreach (ToolStripItem item in strip.Items)
                    {
                        item.ForeColor = item.Name == "lblAppVersion" ? TextMuted : TextSecondary;
                    }
                    break;

                // 必须排在 ToolStrip 之前：ContextMenuStrip 继承自 ToolStrip
                case ContextMenuStrip menu:
                    StyleContextMenu(menu);
                    break;

                case ToolStrip strip2:
                    strip2.BackColor = SurfaceAlt;
                    foreach (ToolStripItem item in strip2.Items)
                    {
                        item.ForeColor = TextPrimary;
                    }
                    break;

                case SplitContainer split:
                    split.BackColor = Border;

                    // 内容区用淡蓝底，与白色表格/卡片形成层次
                    split.Panel1.BackColor = AppBackground;
                    split.Panel2.BackColor = AppBackground;
                    break;

                case TextBox textBox:
                    textBox.BackColor = InputBackground;
                    textBox.ForeColor = TextPrimary;
                    break;

                case ComboBox comboBox:
                    StyleComboBox(comboBox);
                    break;

                case Button button:
                    StyleButton(button);
                    break;

                case Label label:
                    StyleLabel(label);
                    break;

                case CheckBox checkBox:
                    StyleCheckBox(checkBox);
                    break;

                case RadioButton radio:
                    StyleCheckBox(radio);
                    break;

                case TableLayoutPanel table:
                    table.BackColor = ResolveBackground(table.Parent);
                    break;

                case Panel panel:
                    StylePanel(panel);
                    break;
            }

            // 控件挂的右键菜单也要跟随主题（ContextMenuStrip 本身不在 Controls 里）
            if (control.ContextMenuStrip is { } contextMenu)
            {
                StyleContextMenu(contextMenu);
            }

            ApplyToChildren(control);
        }
    }

    /// <summary>
    /// 沿父链向上找到第一个不透明底色，用于给标签设置"看起来像透明"的实色背景。
    /// </summary>
    /// <param name="control">起始控件（标签的父容器）。</param>
    private static Color ResolveBackground(Control? control)
    {
        while (control is not null)
        {
            if (control.BackColor.A == 255)
            {
                return control.BackColor;
            }

            control = control.Parent;
        }

        return Surface;
    }

    private static void StylePanel(Panel panel)
    {
        // SplitterPanel 是 SplitContainer 的内部面板，会作为普通 Panel 递归到这里，
        // 若按默认规则刷成 Surface 就会把外层设置的内容区底色盖掉。
        if (panel is SplitterPanel)
        {
            panel.BackColor = AppBackground;
            return;
        }

        panel.BackColor = panel.Name switch
        {
            "pnlChrome" or "flpChrome" => Chrome,
            "pnlTabs" or "flpTabs" => ChromeTab,
            "pnlPage1" or "pnlPage2" => AppBackground,
            "pnlIoContent" => AppBackground,
            "pnlIoDrop" => Mix(Surface, Accent, 0.10),
            "pnlDetail" => AppBackground,
            "pnlTop" => TopBar,
            "pnlToolbar" => SurfaceAlt,

            // 这些是"贴在内容区上的条带/流式容器"，若刷成表面色会形成一条突兀的亮带，
            // 统一跟随内容区底色，靠分隔线区分层次
            "pnlActions" or "pnlButtonBar" or "pnlDetailHeader" => AppBackground,
            "flpIoButtons" or "flpToolbar" => AppBackground,

            _ when panel.Name.Contains("Divider", StringComparison.Ordinal) => Border,
            _ => Surface,
        };

        // 顶栏底边保持强调色，作为科技感的视觉锚点
        if (panel.Name == "pnlTopDivider")
        {
            panel.BackColor = AccentDeep;
        }
    }

    /// <summary>
    /// 给复选框 / 单选框上色。
    /// <para>默认样式在深色主题下是"白底黑框"，非常突兀；改为扁平风格后由主题色接管。</para>
    /// </summary>
    /// <param name="control">复选框或单选框。</param>
    private static void StyleCheckBox(ButtonBase control)
    {
        control.BackColor = ResolveBackground(control.Parent);
        control.ForeColor = TextPrimary;
        control.FlatStyle = FlatStyle.Flat;
        control.FlatAppearance.BorderColor = Border;
        control.FlatAppearance.CheckedBackColor = Accent;
        control.FlatAppearance.MouseOverBackColor = SurfaceAlt;
        control.FlatAppearance.MouseDownBackColor = SurfaceAlt;
    }

    private static void StyleLabel(Label label)
    {
        // 标签一律用"与父容器一致的不透明底色"而不是 Transparent：
        // 透明标签每次重绘都要父容器先画一遍背景，主题切换时会明显闪动。
        label.BackColor = label.Name switch
        {
            // 空状态提示铺在内容区上，底色跟随内容区（淡蓝），不要留一块白
            "lblEmpty" or "lblEmptyGrid" => AppBackground,

            // 盖在原生下拉按钮上的箭头，底色要和输入框一致
            "lblComboArrow" => InputBackground,

            _ => ResolveBackground(label.Parent),
        };

        label.ForeColor = label.Name switch
        {
            // 下拉框箭头：用强调色，深色主题下才看得清
            "lblComboArrow" => Accent,

            // 标题类
            "lblDetailTitle" => TextPrimary,

            // 说明文字（右对齐标签）
            "label1" or "label3" or "label5" or "label9" or "label13" or "label15" or "lblAddress"
                => TextSecondary,

            // 数值
            "lblDetailName" or "lblDetailSsid" or "lblDetailPassword"
                or "lblDetailIp" or "lblDetailDns" or "lblDetailRemote" => TextPrimary,

            // 顶栏状态
            "lblCurrentWifi" => TextPrimary,
            "lblCurrentAdapter" or "lblCurrentIp" => TextSecondary,

            // 弱化提示
            "lblEmpty" or "lblEmptyGrid" or "lblTagline" or "lblCopyright" or "lblAppVersion" => TextMuted,

            // 关于窗口的开发者信息（比版权稍显眼一点）
            "lblDeveloper" => TextSecondary,

            // 关于窗口
            "lblProduct" => TextPrimary,
            "lblVersion" => Accent,
            "lblDescription" => TextSecondary,

            _ => TextSecondary,
        };
    }

    private static void StyleButton(Button button)
    {
        bool primary = button.Name is "btnApply" or "btnAdd" or "btnOk";
        bool danger = button.Name is "btnDelete";
        bool warning = button.Name is "btnRollback";
        bool info = button.Name is "btnRdp";

        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;

        if (primary)
        {
            button.FlatAppearance.BorderSize = 0;
            SetButtonEnabled(button, button.Enabled, primary: true);
        }
        else
        {
            button.BackColor = Surface;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.BorderSize = 1;
            button.ForeColor = danger ? Danger : warning ? Warning : info ? Accent : TextSecondary;
        }

        // 悬停 / 按下反馈
        button.FlatAppearance.MouseOverBackColor = primary ? AccentDeep : ButtonHover;
        button.FlatAppearance.MouseDownBackColor = primary ? AccentDeep : ButtonPressed;
    }

    private static void StyleComboBox(ComboBox comboBox)
    {
        comboBox.BackColor = InputBackground;
        comboBox.ForeColor = TextPrimary;

        if (comboBox.DropDownStyle == ComboBoxStyle.DropDownList)
        {
            comboBox.FlatStyle = FlatStyle.Flat;
            comboBox.DrawMode = DrawMode.OwnerDrawFixed;
            comboBox.ItemHeight = 22;
            comboBox.DrawItem -= DrawComboBoxItem;
            comboBox.DrawItem += DrawComboBoxItem;
        }
    }

    /// <summary>表格是否已开启双缓冲（只设置一次）。</summary>
    private static bool _gridDoubleBuffered;

    private static void StyleGrid(DataGridView grid)
    {
        // 渐变动画期间表格会被逐帧重绘，开双缓冲避免闪烁（DataGridView 未公开该属性）
        if (!_gridDoubleBuffered)
        {
            try
            {
                typeof(DataGridView)
                    .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(grid, true);
            }
            catch
            {
                // 取不到就算了，最多是动画期间轻微闪烁
            }

            _gridDoubleBuffered = true;
        }

        grid.BackgroundColor = Surface;
        grid.GridColor = GridLine;
        grid.EnableHeadersVisualStyles = false;

        // DefaultCellStyle 只影响之后新建的行，已存在的行需要 RowsDefaultCellStyle 才会跟随。
        grid.RowsDefaultCellStyle.BackColor = Surface;
        grid.RowsDefaultCellStyle.ForeColor = TextPrimary;
        grid.RowsDefaultCellStyle.SelectionBackColor = AccentSoft;
        grid.RowsDefaultCellStyle.SelectionForeColor = Mode == ThemeMode.Dark ? Accent : AccentDeep;

        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = AccentSoft;
        grid.DefaultCellStyle.SelectionForeColor = Mode == ThemeMode.Dark ? Accent : AccentDeep;

        grid.AlternatingRowsDefaultCellStyle.BackColor = SurfaceAlt;
        grid.AlternatingRowsDefaultCellStyle.ForeColor = TextPrimary;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = AccentSoft;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Mode == ThemeMode.Dark ? Accent : AccentDeep;

        grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceAlt;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SurfaceAlt;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextSecondary;

        grid.Invalidate();
    }

    /// <summary>
    /// 设置按钮的启用状态，并同步调整颜色（自绘按钮的禁用态不会自动变灰）。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="enabled">是否启用。</param>
    /// <param name="primary">是否为主操作按钮。</param>
    public static void SetButtonEnabled(Button button, bool enabled, bool primary)
    {
        button.Enabled = enabled;

        if (primary)
        {
            button.BackColor = enabled ? Accent : AccentDisabled;
            button.ForeColor = enabled ? OnAccent : TextMuted;
        }
        else
        {
            button.ForeColor = enabled ? TextSecondary : TextMuted;
        }
    }

    /// <summary>
    /// 把输入类控件统一切换为深色底 + 浅色文字（供弹窗在加载时调用）。
    /// </summary>
    /// <param name="root">要遍历的容器。</param>
    public static void ApplyInputColors(Control root)
    {
        foreach (Control control in root.Controls)
        {
            switch (control)
            {
                case TextBox textBox:
                    textBox.BackColor = InputBackground;
                    textBox.ForeColor = TextPrimary;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;

                case ComboBox comboBox:
                    StyleComboBox(comboBox);
                    break;
            }

            ApplyInputColors(control);
        }
    }

    /// <summary>
    /// 自绘下拉框列表项，使其与主题一致。
    /// </summary>
    private static void DrawComboBoxItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox comboBox)
        {
            return;
        }

        using (var background = new SolidBrush(InputBackground))
        {
            e.Graphics.FillRectangle(background, e.Bounds);
        }

        if ((e.State & DrawItemState.Selected) != 0)
        {
            using var highlight = new SolidBrush(AccentSoft);
            e.Graphics.FillRectangle(highlight, e.Bounds);
        }

        string? text = e.Index >= 0
            ? comboBox.GetItemText(comboBox.Items[e.Index])
            : comboBox.Text;

        if (!string.IsNullOrEmpty(text))
        {
            var textBounds = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics, text, e.Font ?? comboBox.Font, textBounds,
                (e.State & DrawItemState.Selected) != 0 ? Accent : TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    // ===== 深色标题栏 =====

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;

    /// <summary>
    /// 按当前主题切换窗口标题栏的深浅。
    /// </summary>
    /// <param name="form">目标窗体（需已创建句柄）。</param>
    public static void ApplyDarkTitleBar(Form form)
    {
        if (!form.IsHandleCreated || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            return;
        }

        try
        {
            int enabled = Mode == ThemeMode.Dark ? 1 : 0;

            if (DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkModeLegacy, ref enabled, sizeof(int));
            }

            // 已经显示出来的窗口只改属性不会重画非客户区，需要强制刷新一次边框，
            // 否则"先打开窗口、再切换主题"时标题栏不会跟着变色。
            SetWindowPos(
                form.Handle, IntPtr.Zero, 0, 0, 0, 0,
                SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);

            // 窗口处于**非激活**状态时（例如被模态对话框挡住），系统只会按旧的记忆重画边框，
            // 这里先假装激活一次再退回非激活，逼它把两种状态都重画一遍。
            SendMessage(form.Handle, WmNcActivate, new IntPtr(1), IntPtr.Zero);
            SendMessage(form.Handle, WmNcActivate, IntPtr.Zero, IntPtr.Zero);

            RedrawWindow(form.Handle, IntPtr.Zero, IntPtr.Zero, RdwFrame | RdwInvalidate | RdwUpdateNow);
        }
        catch
        {
            // 忽略：标题栏颜色不影响功能
        }
    }

    private const int SwpNoSize = 0x0001;
    private const int SwpNoMove = 0x0002;
    private const int SwpNoZOrder = 0x0004;
    private const int SwpNoActivate = 0x0010;
    private const int SwpFrameChanged = 0x0020;

    private const int WmNcActivate = 0x0086;

    private const int RdwInvalidate = 0x0001;
    private const int RdwFrame = 0x0004;
    private const int RdwUpdateNow = 0x0100;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(IntPtr hWnd, IntPtr updateRect, IntPtr updateRgn, uint flags);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

/// <summary>
/// 程序集信息读取工具：版本号一律从程序集元数据取，
/// 避免依赖 <see cref="Application.ProductVersion"/>（它取的是入口进程，被别的程序宿主时会取错）。
/// </summary>
internal static class AppInfo
{
    /// <summary>语义化版本号，例如 "1.3.0"（已去掉 "+提交哈希" 后缀）。</summary>
    public static string Version
    {
        get
        {
            Assembly assembly = typeof(AppInfo).Assembly;
            string version =
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? assembly.GetName().Version?.ToString(3)
                ?? "1.0.0";

            int plusIndex = version.IndexOf('+');
            return plusIndex > 0 ? version[..plusIndex] : version;
        }
    }

    /// <summary>
    /// 开发者名称（取自程序集的 Company 字段）。
    /// </summary>
    public static string Author =>
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

    /// <summary>
    /// 版权信息（取自程序集的 Copyright 字段）。
    /// </summary>
    public static string Copyright =>
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;
}

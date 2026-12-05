using System.Drawing.Drawing2D;

namespace WifiStationTool;

/// <summary>
/// 页签按钮：左侧图标 + 文字，选中时高亮并在底部显示强调色短线。
/// </summary>
internal sealed class PageTab : Control
{
    /// <summary>图标字体（缓存，避免每次重绘都创建——悬停时会持续重绘）。</summary>
    private static readonly Font IconFont = new("Segoe MDL2 Assets", 11F);

    private bool _selected;
    private bool _hover;

    /// <summary>
    /// 构造函数。
    /// </summary>
    public PageTab()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        Cursor = Cursors.Hand;
        Size = new Size(112, 38);
        Font = new Font(Theme.UiFontName, 10.5F);
    }

    /// <summary>文字变化时按内容自适应宽度，避免长标题被省略号截断。</summary>
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);

        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        int width = TextRenderer.MeasureText(Text, Font).Width + 52;
        if (width > 0 && Width != width)
        {
            Width = width;
        }
    }

    /// <summary>页签图标（Segoe MDL2 Assets 字形）。</summary>
    [System.ComponentModel.DefaultValue("\uE8A5")]
    public string Glyph { get; set; } = "\uE8A5";

    /// <summary>是否选中。</summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            Invalidate();
        }
    }

    /// <inheritdoc/>
    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        // 选中项用"更深一档的蓝"做底色，与未选中拉开差距
        Color back = _selected
            ? Theme.Mix(Theme.AccentSoft, Theme.Accent, 0.35)
            : _hover ? Theme.ButtonHover : Color.Transparent;

        if (back.A > 0)
        {
            using GraphicsPath path = Theme.RoundedPath(bounds, 8);
            using var brush = new SolidBrush(back);
            g.FillPath(brush, path);
        }

        Color fore = _selected
            ? (Theme.Mode == ThemeMode.Dark ? Theme.Accent : Theme.AccentDeep)
            : Theme.TextSecondary;

        // 图标
        var iconRect = new Rectangle(12, 0, 20, Height);
        TextRenderer.DrawText(g, Glyph, IconFont, iconRect, fore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // 文字
        var textRect = new Rectangle(36, 0, Width - 44, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, fore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        // 选中时底部强调线（加粗到 3px，更醒目）
        if (_selected)
        {
            using var accent = new SolidBrush(Theme.Accent);
            g.FillRectangle(accent, 8, Height - 3, Width - 16, 3);
        }
    }
}

/// <summary>
/// 标题栏图标按钮：只画字形，悬停时显示圆角底色（关闭按钮悬停变红）。
/// </summary>
internal sealed class TitleIconButton : Control
{
    /// <summary>图标字体（缓存，避免每次重绘都创建）。</summary>
    private static readonly Font IconFont = new("Segoe MDL2 Assets", 10F);

    private bool _hover;
    private bool _down;

    /// <summary>
    /// 构造函数。
    /// </summary>
    public TitleIconButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        Cursor = Cursors.Hand;
        Size = new Size(40, 30);
    }

    /// <summary>按钮字形（Segoe MDL2 Assets）。</summary>
    [System.ComponentModel.DefaultValue("\uE713")]
    public string Glyph { get; set; } = "\uE713";

    /// <summary>是否为"关闭"按钮（悬停显示危险色）。</summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool IsClose { get; set; }

    /// <summary>是否为"窗口控制"按钮（不显示圆角底，只变淡背景）。</summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool IsCaption { get; set; }

    /// <inheritdoc/>
    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _down = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _down = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    /// <inheritdoc/>
    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _down = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color back = Color.Transparent;
        Color fore = IsCaption ? Theme.TextSecondary : Theme.TextPrimary;

        if (!Enabled)
        {
            fore = Theme.TextMuted;
        }
        else if (_hover)
        {
            back = IsClose ? Theme.Danger : Theme.ButtonHover;
            fore = IsClose ? Color.FromArgb(250, 252, 255) : Theme.TextPrimary;
        }

        if (_down && IsClose)
        {
            back = ControlPaint.Dark(Theme.Danger, 0.1f);
        }

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        if (back.A > 0)
        {
            using GraphicsPath path = Theme.RoundedPath(
                IsCaption ? bounds : new Rectangle(4, 1, Width - 9, Height - 3), 6);
            using var brush = new SolidBrush(back);
            g.FillPath(brush, path);
        }

        TextRenderer.DrawText(g, Glyph, IconFont, bounds, fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

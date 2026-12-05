namespace WifiStationTool;

/// <summary>
/// 主题化的进度条。
/// <para>WinForms 自带的 <see cref="ProgressBar"/> 由系统绘制，完全不接受 BackColor/ForeColor，
/// 在深色主题下会变成一条突兀的白条，因此这里改为自绘。</para>
/// </summary>
internal sealed class ThemeProgressBar : Control
{
    private int _value;
    private int _maximum = 100;

    /// <summary>
    /// 构造函数。
    /// </summary>
    public ThemeProgressBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        Height = 8;
        TabStop = false;
    }

    /// <summary>最大值。</summary>
    [System.ComponentModel.DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            _maximum = Math.Max(1, value);
            _value = Math.Clamp(_value, 0, _maximum);
            Invalidate();
        }
    }

    /// <summary>当前值。</summary>
    [System.ComponentModel.DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, 0, _maximum);
            Invalidate();
        }
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;

        // 未开始时完全不画：否则一条空轨道看起来就像"进度条卡在一半"
        if (_value <= 0)
        {
            g.Clear(Theme.Surface);
            return;
        }

        // 轨道只做"淡淡的凹槽"，不要看起来像已有进度；填充色才代表实际进度
        Color trackColor = Theme.Mix(Theme.Surface, Theme.Accent, 0.12);
        g.Clear(trackColor);

        using var track = new SolidBrush(trackColor);
        g.FillRectangle(track, ClientRectangle);

        if (_value <= 0)
        {
            return;
        }

        int width = (int)Math.Round(Width * (_value / (double)_maximum));
        if (width <= 0)
        {
            return;
        }

        using var fill = new SolidBrush(Theme.Accent);
        g.FillRectangle(fill, new Rectangle(0, 0, width, Height));
    }
}

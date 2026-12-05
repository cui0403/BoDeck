using System.Drawing.Drawing2D;

namespace WifiStationTool;

/// <summary>
/// 主题化的下拉框。
/// <para>WinForms 的 ComboBox 边框和下拉按钮都由系统绘制：深色主题下会留一圈白边、
/// 按钮也是一块浅色方框。这里在原生绘制完成后，自己补画强调色边框和下拉箭头，
/// 使整体配色与主题保持一致（不再用额外控件去"盖"按钮）。</para>
/// </summary>
internal sealed class ThemedComboBox : ComboBox
{
    private const int WmPaint = 0x000F;

    /// <inheritdoc/>
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg != WmPaint || !IsHandleCreated)
        {
            return;
        }

        try
        {
            using Graphics g = Graphics.FromHwnd(Handle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = ClientRectangle;

            // 1) 整个"下拉按钮"区域涂成强调色（浅蓝），彻底盖掉系统绘制的浅色按钮，
            //    宽度取系统按钮宽度再放宽几个像素，避免边缘残留一条白线。
            int buttonWidth = Math.Max(16, SystemInformation.VerticalScrollBarWidth) + 5;
            var buttonRect = new Rectangle(
                bounds.Width - buttonWidth,
                0,
                buttonWidth,
                bounds.Height);

            using (var fill = new SolidBrush(Theme.Accent))
            {
                g.FillRectangle(fill, buttonRect);
            }

            // 2) 在浅蓝底上画深色箭头（用与强调色底对比的颜色）
            int centerX = buttonRect.Left + (buttonRect.Width / 2);
            int centerY = buttonRect.Top + (buttonRect.Height / 2);
            const int halfWidth = 4;
            const int halfHeight = 2;

            Point[] arrow =
            [
                new Point(centerX - halfWidth, centerY - halfHeight),
                new Point(centerX + halfWidth, centerY - halfHeight),
                new Point(centerX, centerY + halfHeight + 1),
            ];

            using (var brush = new SolidBrush(Theme.OnAccent))
            {
                g.FillPolygon(brush, arrow);
            }

            // 3) 补一圈强调色边框（盖住系统的白边）
            using var pen = new Pen(Theme.Accent);
            g.DrawRectangle(pen, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }
        catch
        {
            // 绘制失败不影响功能
        }
    }
    /// <summary>
    /// 是否允许"点击控件任意位置展开下拉"。
    /// <para>默认 false：可编辑下拉框（如 Ping 地址）点一下只应进入输入状态。
    /// 只读用途的下拉框（如扫描页的网卡选择）可设为 true，点哪儿都能展开。</para>
    /// </summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool OpenDropDownOnClick { get; set; }

    /// <summary>
    /// 点击控件任意位置都能展开下拉（仅在 <see cref="OpenDropDownOnClick"/> 为 true 时生效）。
    /// </summary>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (OpenDropDownOnClick && e.Button == MouseButtons.Left && !DroppedDown)
        {
            DroppedDown = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // DropDown 样式内部有一个编辑框，点击文字区域时事件落在它身上
        foreach (Control child in Controls)
        {
            if (child is TextBox or ComboBox)
            {
                child.MouseDown -= InnerEditor_MouseDown;
                child.MouseDown += InnerEditor_MouseDown;
            }
        }
    }

    /// <summary>内部编辑框上按下时同样展开下拉。</summary>
    private void InnerEditor_MouseDown(object? sender, MouseEventArgs e)
    {
        if (OpenDropDownOnClick && e.Button == MouseButtons.Left && !DroppedDown)
        {
            DroppedDown = true;
        }
    }
}

using System.Diagnostics;
using System.Text;

namespace WifiStationTool;

/// <summary>
/// 环境自检窗口：围绕「工位切换 + WiFi」检查运行环境，并把结果整理成可复制的报告。
/// 布局全部使用 Dock / AutoSize / 流式布局，避免高 DPI 下文字或按钮被裁切。
/// </summary>
public sealed class EnvironmentCheckForm : Form
{
    private readonly ListView _list = new();
    private readonly TextBox _rawBox = new();
    private readonly Label _summary = new();
    private readonly Label _hint = new();
    private readonly Button _btnRun = new();
    private readonly Button _btnCopy = new();
    private readonly Button _btnExport = new();
    private readonly Button _btnLocation = new();
    private readonly Button _btnClose = new();

    private IReadOnlyList<CheckItem> _items = Array.Empty<CheckItem>();
    private EnvironmentDiagnostics.WifiProbe? _probe;
    private bool _running;

    /// <summary>构造函数。</summary>
    public EnvironmentCheckForm()
    {
        InitializeComponent();
        Theme.ApplyTheme(this, useAppBackground: false);

        Theme.Changed += OnThemeChanged;
        FormClosed += (_, _) => Theme.Changed -= OnThemeChanged;


        Resize += (_, _) => AdjustColumnWidths();
    }

    private void InitializeComponent()
    {
        Text = "环境自检";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        AutoScaleMode = AutoScaleMode.Font;
        AutoScaleDimensions = new SizeF(8F, 20F);
        MinimumSize = new Size(780, 540);
        Size = new Size(980, 720);
        MaximizeBox = true;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = Theme.UiFont();

        // ---------- 底部按钮条（自适应宽度，避免按钮被裁切） ----------
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16, 8, 16, 10),
        };

        _btnClose.Text = "关闭";
        _btnClose.AutoSize = true;
        _btnClose.MinimumSize = new Size(92, 34);
        _btnClose.Margin = new Padding(8, 0, 0, 0);
        _btnClose.Click += (_, _) => Close();

        _btnCopy.Text = "复制报告";
        _btnCopy.AutoSize = true;
        _btnCopy.MinimumSize = new Size(106, 34);
        _btnCopy.Margin = new Padding(8, 0, 0, 0);
        _btnCopy.Click += (_, _) => CopyReport();

        _btnExport.Text = "导出报告";
        _btnExport.AutoSize = true;
        _btnExport.MinimumSize = new Size(106, 34);
        _btnExport.Margin = new Padding(8, 0, 0, 0);
        _btnExport.Click += (_, _) => ExportReportDialog();

        _btnLocation.Text = "打开位置设置";
        _btnLocation.AutoSize = true;
        _btnLocation.MinimumSize = new Size(122, 34);
        _btnLocation.Margin = new Padding(8, 0, 0, 0);
        _btnLocation.Click += (_, _) => OpenLocationSettings();

        _btnRun.Text = "开始扫描";
        _btnRun.AutoSize = true;
        _btnRun.MinimumSize = new Size(106, 34);
        _btnRun.Margin = new Padding(0);
        _btnRun.Click += async (_, _) => await RunChecksAsync();

        buttons.Controls.Add(_btnClose);
        buttons.Controls.Add(_btnLocation);
        buttons.Controls.Add(_btnExport);
        buttons.Controls.Add(_btnCopy);
        buttons.Controls.Add(_btnRun);

        // ---------- 原始输出区 ----------
        var rawPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 180,
            Padding = new Padding(16, 4, 16, 6),
        };

        var rawLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Text = "netsh wlan show interfaces 原始输出（排查用）",
            ForeColor = Theme.TextSecondary,
        };

        _rawBox.Dock = DockStyle.Fill;
        _rawBox.Multiline = true;
        _rawBox.ReadOnly = true;
        _rawBox.ScrollBars = ScrollBars.Both;
        _rawBox.WordWrap = false;
        _rawBox.Font = new Font("Consolas", 9F);
        _rawBox.BackColor = Theme.SurfaceAlt;
        _rawBox.ForeColor = Theme.TextPrimary;
        _rawBox.BorderStyle = BorderStyle.FixedSingle;

        rawPanel.Controls.Add(_rawBox);
        rawPanel.Controls.Add(rawLabel);

        // ---------- 结论行（AutoSize，随字体缩放） ----------
        var summaryPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16, 2, 16, 4),
        };

        _summary.AutoSize = true;
        _summary.MaximumSize = new Size(900, 0);
        _summary.Font = new Font(Theme.UiFontName, 10F, FontStyle.Bold);
        _summary.Text = "尚未检测：点「开始扫描」开始（约 3–5 秒）";
        summaryPanel.Controls.Add(_summary);

        // ---------- 说明区（AutoSize + 自动换行） ----------
        var hintPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16, 10, 16, 2),
        };

        _hint.AutoSize = true;
        _hint.MaximumSize = new Size(900, 0);
        _hint.Text = "检查本机是否满足「连接 WiFi / 切换工位」的条件。只读取信息，不修改任何系统设置。\r\n" +
                     "点下方「开始扫描」才会检测；检测完可「复制报告」或「导出报告」发给维护人员。";
        _hint.ForeColor = Theme.TextSecondary;
        hintPanel.Controls.Add(_hint);

        // ---------- 检查结果列表 ----------
        _list.Dock = DockStyle.Fill;
        _list.View = View.Details;
        _list.FullRowSelect = true;
        _list.GridLines = true;
        _list.MultiSelect = false;
        _list.HideSelection = false;
        _list.BackColor = Theme.Surface;
        _list.ForeColor = Theme.TextPrimary;
        _list.Columns.Add("检查项", 190);
        _list.Columns.Add("状态", 70);
        _list.Columns.Add("说明", 620);

        Controls.Add(_list);
        Controls.Add(rawPanel);
        Controls.Add(buttons);
        Controls.Add(summaryPanel);
        Controls.Add(hintPanel);

        StyleButton(_btnRun, primary: true);
        StyleButton(_btnCopy, primary: false);
        StyleButton(_btnExport, primary: false);
        StyleButton(_btnLocation, primary: false);
        StyleButton(_btnClose, primary: false);
    }

    /// <summary>按窗口宽度调整说明列宽度，保证长文本能看到更多内容。</summary>
    private void AdjustColumnWidths()
    {
        if (_list.Columns.Count < 3 || _list.ClientSize.Width <= 0)
        {
            return;
        }

        int fixedWidth = _list.Columns[0].Width + _list.Columns[1].Width + 24;
        int last = _list.ClientSize.Width - fixedWidth;
        if (last > 220)
        {
            _list.Columns[2].Width = last;
        }

        int maxTextWidth = Math.Max(320, ClientSize.Width - 64);
        _hint.MaximumSize = new Size(maxTextWidth, 0);
        _summary.MaximumSize = new Size(maxTextWidth, 0);
    }

    private void OnThemeChanged(object? sender, ThemeMode mode)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        BackColor = Theme.Surface;
        ForeColor = Theme.TextPrimary;
        _hint.ForeColor = Theme.TextSecondary;
        _list.BackColor = Theme.Surface;
        _list.ForeColor = Theme.TextPrimary;
        _rawBox.BackColor = Theme.SurfaceAlt;
        _rawBox.ForeColor = Theme.TextPrimary;

        StyleButton(_btnRun, primary: true);
        StyleButton(_btnCopy, primary: false);
        StyleButton(_btnExport, primary: false);
        StyleButton(_btnLocation, primary: false);
        StyleButton(_btnClose, primary: false);
        Invalidate(true);
    }

    private void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Theme.Accent : Theme.Border;
        button.BackColor = primary ? Theme.Accent : Theme.Surface;
        button.ForeColor = primary ? Theme.OnAccent : Theme.TextPrimary;
        button.Cursor = Cursors.Hand;
    }

    private async Task RunChecksAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        _btnRun.Enabled = false;
        _btnRun.Text = "扫描中…";
        _items = Array.Empty<CheckItem>();
        _probe = null;
        _summary.Text = "正在扫描…（含周边 WiFi，约 3–5 秒）";
        _summary.ForeColor = Theme.TextPrimary;
        _list.Items.Clear();

        try
        {
            List<CheckItem> items = await Task.Run(() => EnvironmentDiagnostics.RunAsync(includeScan: true));

            if (IsDisposed || Disposing)
            {
                return;
            }

            _items = items;
            _probe = EnvironmentDiagnostics.InspectWifiInterfaces();

            foreach (CheckItem item in items)
            {
                var row = new ListViewItem(item.Name);
                row.SubItems.Add(StateText(item.State));
                row.SubItems.Add(item.Detail);
                row.ForeColor = item.State switch
                {
                    CheckState.Ok => Theme.TextPrimary,
                    CheckState.Warn => Theme.Warning,
                    _ => Theme.Danger,
                };
                _list.Items.Add(row);
            }

            if (_list.Items.Count > 0)
            {
                _list.Items[0].EnsureVisible();
                _list.SelectedItems.Clear();
            }

            int ok = items.Count(i => i.State == CheckState.Ok);
            int warn = items.Count(i => i.State == CheckState.Warn);
            int fail = items.Count(i => i.State == CheckState.Fail);
            _summary.Text = $"检测完成：正常 {ok} 项，注意 {warn} 项，失败 {fail} 项";
            _summary.ForeColor = fail > 0 ? Theme.Danger : (warn > 0 ? Theme.Warning : Theme.TextPrimary);

            _rawBox.Text = _probe.DisplayOutput;
            AdjustColumnWidths();
        }
        catch (Exception ex)
        {
            _summary.Text = "自检失败：" + ex.Message;
            _summary.ForeColor = Theme.Danger;
        }
        finally
        {
            _running = false;
            _btnRun.Enabled = true;
            _btnRun.Text = "开始扫描";
        }
    }

    private static string StateText(CheckState state) => state switch
    {
        CheckState.Ok => "正常",
        CheckState.Warn => "注意",
        _ => "失败",
    };

    /// <summary>跳转到 Windows「位置」隐私设置页（Win11 24H2 读取 WiFi 需要位置权限）。</summary>
    private void OpenLocationSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:privacy-location") { UseShellExecute = true });
            _summary.Text = "已打开「位置」设置：请开启「位置服务」与「让桌面应用访问你的位置」，再点「重新检测」";
            _summary.ForeColor = Theme.TextPrimary;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开设置页：" + ex.Message + "\r\n请手动打开：设置 → 隐私和安全性 → 位置", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>导出对话框：选择保存位置后写入 txt。</summary>
    private void ExportReportDialog()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "导出环境自检报告",
            Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
            FileName = $"BoDeck-环境自检-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            AddExtension = true,
            DefaultExt = "txt",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ExportReport(dialog.FileName);
            _summary.Text = "报告已导出：" + Path.GetFileName(dialog.FileName);
            _summary.ForeColor = Theme.TextPrimary;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "导出失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>把当前结果写入指定文件（UTF-8 带 BOM，记事本可直接看）。</summary>
    internal void ExportReport(string path)
    {
        string report = EnvironmentDiagnostics.BuildReport(_items, _probe);
        File.WriteAllText(path, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private void CopyReport()
    {
        try
        {
            string report = EnvironmentDiagnostics.BuildReport(_items, _probe);
            Clipboard.SetText(report);
            _summary.Text = "报告已复制到剪贴板";
            _summary.ForeColor = Theme.TextPrimary;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "复制失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

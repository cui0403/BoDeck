using System.ComponentModel;
using System.Text;
using ClosedXML.Excel;

namespace WifiStationTool;

/// <summary>
/// IP 占用扫描窗口：选择网卡 → 推导本机网段 → 限速扫描 → 展示结果 → 导出 Excel。
/// </summary>
public partial class ScanForm : Form, IReleasablePage
{
    private readonly BindingList<IpScanResult> _results = new();

    /// <summary>重建网卡下拉时抑制 SelectedIndexChanged，避免重复刷新。</summary>
    private bool _suppressAdapterChanged;

    /// <summary>上一次扫描使用的网段，用于判断"换了网络后旧结果是否还适用"。</summary>
    private string _lastScannedSubnet = string.Empty;

    private CancellationTokenSource? _cancellation;
    private ScanOptions? _lastOptions;
    private bool _scanning;
    private DateTime _scanStartedAt;

    private bool _startAllowed;
    private bool _stopAllowed;
    private bool _exportAllowed;

    /// <summary>
    /// 构造函数。
    /// </summary>
    public ScanForm()
    {
        InitializeComponent();
        Theme.ApplyTheme(this, useAppBackground: false);

        gridResults.DataSource = _results;
        gridResults.CellFormatting += GridResults_CellFormatting;
        gridResults.ColumnHeaderMouseClick += GridResults_ColumnHeaderMouseClick;

        // 只读选择用途：点文字区域也能展开下拉
        if (cboAdapter is ThemedComboBox themedAdapter)
        {
            themedAdapter.OpenDropDownOnClick = true;
        }

        cboAdapter.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressAdapterChanged)
            {
                return;
            }

            RefreshSubnetInfo();
        };

        // 可编辑样式下禁止键入（只允许从列表选择），避免用户改出无效网卡名
        cboAdapter.KeyPress += (_, e) => e.Handled = true;

        // 扫描进行中不真正禁用复选框（WinForms 会用系统深灰画禁用文字，
        // 在深色背景上几乎看不见），改为"点击回滚 + 配色降级"
        chkAuthorized.CheckedChanged += (_, _) =>
        {
            if (_scanning)
            {
                chkAuthorized.Checked = !chkAuthorized.Checked;
                return;
            }

            UpdateButtons();
        };

        chkArp.CheckedChanged += (_, _) =>
        {
            if (_scanning)
            {
                chkArp.Checked = !chkArp.Checked;
                return;
            }

            RefreshSubnetInfo();
        };
        btnStart.Click += BtnStart_Click;
        btnStop.Click += BtnStop_Click;
        btnExport.Click += BtnExport_Click;
        mniPing.Click += MniPing_Click;
        ctxMenu.Opening += (_, e) => e.Cancel = gridResults.CurrentRow is null;

        RefreshAdapters();
        UpdateButtons();
    }

    /// <summary>
    /// 重新读取本机网卡并刷新网段提示；切回本页时调用，保证换过 WiFi 后看到的是当前网络。
    /// 若网段相对上次扫描发生变化，会清空旧结果（避免导出错网段的数据）。
    /// </summary>
    public void RefreshAdapters()
    {
        if (_scanning)
        {
            return;
        }

        // 记住当前选中的网卡：优先按接口索引，其次按 IP，最后退回第一项
        AdapterInfo? previous = cboAdapter.SelectedItem as AdapterInfo;
        int previousIndex = previous?.InterfaceIndex ?? 0;
        string previousIp = previous?.IpAddress ?? string.Empty;

        IReadOnlyList<AdapterInfo> adapters;
        try
        {
            adapters = AdapterListProvider.GetAdapters();
        }
        catch (Exception ex)
        {
            AppLog.Exception("读取网卡列表", ex);
            return;
        }

        _suppressAdapterChanged = true;
        try
        {
            cboAdapter.Items.Clear();
            foreach (AdapterInfo adapter in adapters)
            {
                cboAdapter.Items.Add(adapter);
            }
        }
        finally
        {
            _suppressAdapterChanged = false;
        }

        if (cboAdapter.Items.Count == 0)
        {
            _descriptor = null;
            lblSubnetInfo.Text = "未找到可用网卡（需要已启用且已获取 IPv4 地址的网卡）。";

            // 不用 Enabled=false（系统会画成深灰字，深色主题下看不清），改为配色降级
            _startAllowed = false;
            StylePrimaryButton(btnStart, false);
            ClearResultsForSubnetChange(null);
            return;
        }

        int selected = 0;
        for (int i = 0; i < cboAdapter.Items.Count; i++)
        {
            if (cboAdapter.Items[i] is AdapterInfo item && previousIndex > 0 && item.InterfaceIndex == previousIndex)
            {
                selected = i;
                break;
            }
        }

        if (selected == 0 && !string.IsNullOrEmpty(previousIp))
        {
            for (int i = 0; i < cboAdapter.Items.Count; i++)
            {
                if (cboAdapter.Items[i] is AdapterInfo item && item.IpAddress == previousIp)
                {
                    selected = i;
                    break;
                }
            }
        }

        cboAdapter.SelectedIndex = selected;
        RefreshSubnetInfo();
        ClearResultsForSubnetChange(_descriptor);
    }

    /// <summary>
    /// 网段变化后清空旧结果：扫描结果只对当时那个网段有效，换了网络就不该再导出。
    /// </summary>
    /// <param name="current">当前网段解析结果；为空表示没有可用网卡。</param>
    private void ClearResultsForSubnetChange(SubnetDescriptor? current)
    {
        string currentCidr = current?.Cidr ?? string.Empty;
        if (string.IsNullOrEmpty(_lastScannedSubnet) || currentCidr == _lastScannedSubnet)
        {
            return;
        }

        _results.Clear();
        SetExportAllowed(false);

        string to = string.IsNullOrEmpty(currentCidr) ? "无网段" : currentCidr;
        lblSummary.Text = $"网段已变化（{_lastScannedSubnet} → {to}），已清空上次扫描结果";
        _lastScannedSubnet = string.Empty;
    }

    /// <summary>所选网卡的当前解析结果。</summary>
    private SubnetDescriptor? _descriptor;

    /// <summary>
    /// 根据所选网卡刷新网段提示与预计耗时。
    /// </summary>
    private void RefreshSubnetInfo()
    {
        _descriptor = null;

        if (cboAdapter.SelectedItem is not AdapterInfo adapter)
        {
            lblSubnetInfo.Text = "请选择网卡。";
            UpdateButtons();
            return;
        }

        SubnetDescriptor descriptor = LocalSubnetResolver.Resolve(adapter);
        if (!string.IsNullOrEmpty(descriptor.Error))
        {
            lblSubnetInfo.Text = descriptor.Error;
            UpdateButtons();
            return;
        }

        _descriptor = descriptor;

        // 与 IpScanService 的节奏保持一致：Ping 阶段 并发4/间隔50ms/超时500ms；
        // 开启 ARP 时还有一轮"补查"阶段（并发 16，每个未响应地址约 1.1 秒）
        int count = descriptor.Addresses.Count;
        double pingSeconds = count * 0.05 + Math.Ceiling(count / 4.0) * 0.5;

        // ARP 补查：并发 16，单个未在线地址要等满 3.2 秒（SendARP 的系统超时），
        // 所以按"批次数 × 3.2 秒"估算，再加 0.7 秒的缓存沉降时间
        double arpSeconds = chkArp.Checked ? Math.Ceiling(count / 16.0) * 3.2 + 0.7 : 0;
        double estimate = pingSeconds + arpSeconds;

        lblSubnetInfo.Text = $"{descriptor.Cidr}  ·  {count} 个地址  ·  预计约 {Math.Max(1, Math.Round(estimate))} 秒";
        UpdateButtons();
    }

    /// <summary>
    /// 让进度条与右侧进度文字随窗口宽度自适应（设计时是固定宽度，
    /// 嵌入主窗口后页面变宽，进度条会短一截，看起来像"已经走了一半"）。
    /// </summary>
    private void LayoutProgressRow()
    {
        int labelWidth = Dpi(200);
        int right = ClientSize.Width - Dpi(24);

        lblProgress.Left = Math.Max(progressBar.Left + Dpi(120), right - labelWidth);
        lblProgress.Width = Math.Max(Dpi(120), right - lblProgress.Left);

        int barWidth = lblProgress.Left - progressBar.Left - Dpi(12);
        if (barWidth > Dpi(80))
        {
            progressBar.Width = barWidth;
        }
    }

    /// <summary>
    /// 切走本页时调用：清掉进度条与临时提示，保留已扫描结果（用户可能还要看）。
    /// </summary>
    /// <inheritdoc/>
    public bool IsBusy => _scanning;

    /// <inheritdoc/>
    public void ReleaseResources()
    {
        if (_scanning)
        {
            return;
        }

        progressBar.Value = 0;
        lblProgress.Text = string.Empty;

        // 结果过多时只保留最近的 500 条，避免长期占用内存
        const int keep = 500;
        if (_results.Count > keep)
        {
            _results.RaiseListChangedEvents = false;
            while (_results.Count > keep)
            {
                _results.RemoveAt(0);
            }
            _results.RaiseListChangedEvents = true;
            _results.ResetBindings();
        }
    }

    /// <summary>根据状态刷新按钮可用性。</summary>
    private void UpdateButtons()
    {
        bool ready = !_scanning && _descriptor is not null && chkAuthorized.Checked;

        // 注意：不能靠 Enabled=false 表达"不可用"——WinForms 的扁平按钮禁用时
        // 会用系统固定的深灰色画文字，在深色背景上几乎看不见。
        // 这里改为"保持可用 + 配色降级 + 点击拦截"，颜色完全由主题控制。
        _startAllowed = ready;
        _stopAllowed = _scanning;

        StylePrimaryButton(btnStart, _startAllowed);
        StyleStopButton(btnStop, _stopAllowed);

        // 三个次要按钮（停止/导出/关闭）统一用最亮的正文色，深色下才看得清
        btnStop.ForeColor = _stopAllowed ? ContrastText(Theme.Warning) : Theme.TextPrimary;
        btnExport.ForeColor = Theme.TextPrimary;
        btnClose.ForeColor = Theme.TextPrimary;

        cboAdapter.Enabled = !_scanning;

        // 复选框不禁用，改用颜色区分运行中状态，避免出现几乎看不见的深灰字
        chkArp.Enabled = true;
        chkAuthorized.Enabled = true;
        chkArp.ForeColor = _scanning ? Theme.TextMuted : Theme.TextPrimary;
        chkAuthorized.ForeColor = _scanning ? Theme.TextMuted : Theme.TextPrimary;
    }

    /// <summary>
    /// 主操作按钮（开始扫描）：可用时强调色实心；不可用时退成"普通描边按钮"，
    /// 而不是淡色底 + 灰字（那样对比度太低，看不清）。
    /// </summary>
    private static void StylePrimaryButton(Button button, bool allowed)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = allowed ? 0 : 1;
        button.FlatAppearance.BorderColor = Theme.Border;
        button.FlatAppearance.MouseOverBackColor = allowed ? Theme.AccentDeep : Theme.SurfaceAlt;
        button.FlatAppearance.MouseDownBackColor = allowed ? Theme.AccentDeep : Theme.SurfaceAlt;
        button.BackColor = allowed ? Theme.Accent : Theme.SurfaceAlt;
        button.ForeColor = allowed ? Theme.OnAccent : Theme.TextSecondary;
        button.Cursor = allowed ? Cursors.Hand : Cursors.Default;
    }

    /// <summary>
    /// 停止按钮：默认与「关闭」完全同色（低调的描边按钮），
    /// 只有扫描进行中才临时变成告警色实心，提示"这是个终止动作"。
    /// </summary>
    private static void StyleStopButton(Button button, bool active)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = active ? Theme.Warning : Theme.Border;
        button.FlatAppearance.MouseOverBackColor = active ? ControlPaint.Dark(Theme.Warning, 0.15f) : Theme.ButtonHover;
        button.FlatAppearance.MouseDownBackColor = active ? ControlPaint.Dark(Theme.Warning, 0.25f) : Theme.ButtonHover;
        button.BackColor = active ? Theme.Warning : Theme.Surface;
        button.ForeColor = active ? ContrastText(Theme.Warning) : Theme.TextPrimary;
        button.Cursor = active ? Cursors.Hand : Cursors.Default;
    }

    /// <summary>按底色明暗自动选择黑字或白字，保证对比度。</summary>
    private static Color ContrastText(Color background)
    {
        int luminance = ((background.R * 299) + (background.G * 587) + (background.B * 114)) / 1000;
        return luminance > 145 ? Color.FromArgb(20, 22, 26) : Color.White;
    }

    /// <summary>设置"导出 Excel"的可用状态（与「关闭」同款描边按钮，仅光标与点击行为变化）。</summary>
    /// <param name="allowed">是否可用。</param>
    private void SetExportAllowed(bool allowed)
    {
        _exportAllowed = allowed;

        btnExport.FlatStyle = FlatStyle.Flat;
        btnExport.UseVisualStyleBackColor = false;
        btnExport.BackColor = Theme.Surface;
        btnExport.FlatAppearance.BorderSize = 1;
        btnExport.FlatAppearance.BorderColor = Theme.Border;
        btnExport.FlatAppearance.MouseOverBackColor = Theme.ButtonHover;
        btnExport.FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
        btnExport.ForeColor = Theme.TextPrimary;
        btnExport.Cursor = allowed ? Cursors.Hand : Cursors.Default;
    }

    /// <summary>开始扫描。</summary>
    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        if (!_startAllowed || _descriptor is null || _scanning)
        {
            return;
        }

        _results.Clear();
        _scanning = true;
        _cancellation = new CancellationTokenSource();
        _scanStartedAt = DateTime.Now;

        progressBar.Value = 0;
        progressBar.Maximum = Math.Max(1, _descriptor.Addresses.Count);
        lblSummary.Text = "扫描中…";
        SetExportAllowed(false);
        UpdateButtons();

        _lastScannedSubnet = _descriptor.Cidr;

        _lastOptions = new ScanOptions
        {
            Addresses = _descriptor.Addresses,
            UseArp = chkArp.Checked,
            SourceIp = (cboAdapter.SelectedItem as AdapterInfo)?.IpAddress ?? string.Empty,
            InterfaceIndex = (cboAdapter.SelectedItem as AdapterInfo)?.InterfaceIndex ?? 0,
        };

        var progress = new Progress<ScanProgress>(p =>
        {
            // 每个阶段各自一根进度条：Total 变化说明进入新阶段（Ping → ARP 补查），
            // 先清空再从 0 走一遍，而不是接着上一阶段的百分比往上爬
            if (p.Total > 0 && p.Total != progressBar.Maximum)
            {
                progressBar.Maximum = p.Total;
                progressBar.Value = 0;
            }

            // 并发探测返回顺序不固定，进度只允许前进，避免来回跳动
            int next = Math.Min(p.Completed, progressBar.Maximum);
            if (next > progressBar.Value)
            {
                progressBar.Value = next;
            }

            if (p.Last is not null)
            {
                // 阶段一回填新行；阶段二命中的是"已存在的地址"，需要替换而不是追加，否则会重复显示
                int existed = -1;
                for (int i = 0; i < _results.Count; i++)
                {
                    if (string.Equals(_results[i].IpAddress, p.Last.IpAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        existed = i;
                        break;
                    }
                }

                if (existed >= 0)
                {
                    _results[existed] = p.Last;
                }
                else
                {
                    _results.Add(p.Last);
                }
            }

            // ARP 阶段的小标题里已经带了"53/239"，不再重复拼一次计数
            lblProgress.Text = string.IsNullOrEmpty(p.Phase)
                ? $"{p.Completed} / {p.Total}"
                : p.Phase.StartsWith("ARP", StringComparison.Ordinal)
                    ? p.Phase
                    : $"{p.Phase}  {p.Completed}/{p.Total}";
        });

        var service = new IpScanService();

        try
        {
            IReadOnlyList<IpScanResult> all = await service.ScanAsync(_lastOptions, progress, _cancellation.Token);

            // 用最终结果替换列表（保证排序与冲突标记生效）
            _results.RaiseListChangedEvents = false;
            _results.Clear();
            foreach (IpScanResult item in all)
            {
                _results.Add(item);
            }

            _results.RaiseListChangedEvents = true;
            _results.ResetBindings();

            TimeSpan elapsed = DateTime.Now - _scanStartedAt;
            int inUse = all.Count(r => r.State == IpState.InUse);
            int conflict = all.Count(r => r.State == IpState.Conflict);
            int noResponse = all.Count(r => r.State == IpState.NoResponse);

            lblSummary.Text = $"占用 {inUse} · 冲突 {conflict} · 无响应 {noResponse} · 耗时 {elapsed.TotalSeconds:F1} 秒";

            // ARP 模式下仍有地址没取到 MAC 时给个提示：多半是负缓存/无线丢包，
            // 隔几秒重扫一次通常就能补上
            if (chkArp.Checked)
            {
                int missingMac = all.Count(r => r.State == IpState.NoResponse && string.IsNullOrEmpty(r.Mac));
                if (missingMac > 0)
                {
                    lblSummary.Text += $"（{missingMac} 个地址未取到 MAC，可再扫一次）";
                }
            }

            SetExportAllowed(all.Count > 0);
        }
        catch (OperationCanceledException)
        {
            lblSummary.Text = $"已停止（已完成 {_results.Count} 个）";
            SetExportAllowed(_results.Count > 0);
        }
        catch (Exception ex)
        {
            lblSummary.Text = "扫描失败";
            MessageBox.Show(this, "扫描失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _scanning = false;
            _cancellation?.Dispose();
            _cancellation = null;
            progressBar.Value = 0;
            UpdateButtons();
        }
    }

    /// <summary>停止扫描。</summary>
    private void BtnStop_Click(object? sender, EventArgs e)
    {
        if (!_stopAllowed)
        {
            return;
        }

        _cancellation?.Cancel();
        _stopAllowed = false; btnStop.ForeColor = Theme.TextMuted;
        lblSummary.Text = "正在停止…";
    }

    /// <summary>按状态给"状态"列上色。</summary>
    private void GridResults_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (gridResults.Columns[e.ColumnIndex].Name != "colState" || e.Value is not string text)
        {
            return;
        }

        e.CellStyle!.ForeColor = text switch
        {
            "占用" => Theme.Accent,
            "冲突" => Theme.Danger,
            "无响应" => Theme.TextMuted,
            _ => Theme.TextPrimary,
        };
    }

    /// <summary>点击列头排序。</summary>
    private void GridResults_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (_results.Count == 0)
        {
            return;
        }

        string column = gridResults.Columns[e.ColumnIndex].Name;
        List<IpScanResult> sorted = column switch
        {
            "colState" => _results.OrderBy(r => r.State).ToList(),
            "colConfidence" => _results.OrderByDescending(r => r.Confidence).ToList(),
            "colVendor" => _results.OrderBy(r => r.Vendor, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => _results.OrderBy(r => IpSortKey(r.IpAddress)).ToList(),
        };

        _results.RaiseListChangedEvents = false;
        _results.Clear();
        foreach (IpScanResult item in sorted)
        {
            _results.Add(item);
        }

        _results.RaiseListChangedEvents = true;
        _results.ResetBindings();
    }

    private static uint IpSortKey(string ip)
    {
        string[] parts = ip.Split('.');
        if (parts.Length != 4)
        {
            return 0;
        }

        uint value = 0;
        foreach (string part in parts)
        {
            value = (value << 8) | (uint)(byte.TryParse(part, out byte b) ? b : 0);
        }

        return value;
    }

    /// <summary>右键 Ping 选中的地址（原「Ping 测试」功能入口）。</summary>
    private void MniPing_Click(object? sender, EventArgs e)
    {
        if (gridResults.CurrentRow?.DataBoundItem is not IpScanResult result)
        {
            return;
        }

        using var ping = new PingForm(new[] { result.IpAddress });
        ping.ShowDialog(this);
    }

    /// <summary>导出为 Excel（.xlsx）：带表头样式、冻结首行、自动筛选、状态着色。</summary>
    private void BtnExport_Click(object? sender, EventArgs e)
    {
        if (!_exportAllowed || _results.Count == 0)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel 工作簿 (*.xlsx)|*.xlsx",
            FileName = $"ipscan_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            WriteExcel(dialog.FileName);
            lblSummary.Text = "已导出：" + Path.GetFileName(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 把扫描结果写成 Excel。
    /// </summary>
    /// <param name="path">目标文件路径。</param>
    private void WriteExcel(string path)
    {
        string[] headers = ["IP 地址", "状态", "置信度", "延迟(ms)", "MAC", "厂商", "依据"];
        double[] widths = [17, 11, 9, 11, 21, 15, 13];

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("IP扫描");

        for (int c = 0; c < headers.Length; c++)
        {
            IXLCell cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
        }

        var head = sheet.Range(1, 1, 1, headers.Length);
        head.Style.Font.Bold = true;
        head.Style.Font.FontColor = XLColor.FromHtml("#17456B");
        head.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCEBF9");
        head.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        head.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        head.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        head.Style.Border.BottomBorderColor = XLColor.FromHtml("#A8C6E4");
        sheet.Row(1).Height = 26;

        int row = 2;
        foreach (IpScanResult result in _results)
        {
            sheet.Cell(row, 1).Value = result.IpAddress;
            sheet.Cell(row, 2).Value = result.StateText;
            sheet.Cell(row, 3).Value = result.Confidence;
            sheet.Cell(row, 4).SetValue(result.LatencyMs);
            sheet.Cell(row, 5).Value = result.Mac;
            sheet.Cell(row, 6).Value = result.Vendor;
            sheet.Cell(row, 7).Value = result.Evidence;

            // 状态列着色，便于一眼分辨
            IXLCell stateCell = sheet.Cell(row, 2);
            stateCell.Style.Font.FontColor = result.State switch
            {
                IpState.InUse => XLColor.FromHtml("#0E7490"),
                IpState.Conflict => XLColor.FromHtml("#DC2626"),
                IpState.NoResponse => XLColor.FromHtml("#6B7280"),
                _ => XLColor.FromHtml("#374151"),
            };
            stateCell.Style.Font.Bold = result.State is IpState.InUse or IpState.Conflict;

            row++;
        }

        int lastRow = row - 1;
        if (lastRow >= 2)
        {
            var body = sheet.Range(2, 1, lastRow, headers.Length);
            body.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            body.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            body.Style.Border.InsideBorderColor = XLColor.FromHtml("#E5E7EB");
            body.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E5E7EB");
            body.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            sheet.Range(1, 1, lastRow, headers.Length).SetAutoFilter();
        }

        for (int c = 0; c < widths.Length; c++)
        {
            sheet.Column(c + 1).Width = widths[c];
        }

        sheet.SheetView.FreezeRows(1);

        workbook.SaveAs(path);
    }

    /// <summary>关闭窗口时取消进行中的扫描。</summary>
    /// <param name="e">关闭参数。</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cancellation?.Cancel();
        base.OnFormClosing(e);
    }

    /// <summary>
    /// 句柄创建后把标题栏切换为深色。
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <summary>
    /// 窗体加载后再上一次色。
    /// <para>下拉框在句柄创建完成后仍会被系统按视觉样式重绘（表现为"白底"），
    /// 必须在句柄存在之后再设置一次扁平样式与配色。</para>
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Theme.ApplyInputColors(this);
        Theme.ApplyTheme(this, useAppBackground: false);
        LayoutProgressRow();
        UpdateButtons();
        SetExportAllowed(_results.Count > 0);
    }

    /// <summary>按当前 DPI 换算设计像素。</summary>
    private int Dpi(int value) => (int)Math.Round(value * DeviceDpi / 96.0);

    /// <inheritdoc/>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (progressBar is not null)
        {
            LayoutProgressRow();
        }
    }
}

using System.Net.NetworkInformation;
using System.Text;

namespace WifiStationTool;

/// <summary>
/// Ping 测试窗口：输入（或从历史下拉选择）地址后连续发送 ICMP 探测，
/// 实时显示每一条的往返时间与 TTL，停止后给出汇总统计。
/// </summary>
public partial class PingForm : Form
{
    /// <summary>单次连续 ping 的最大次数（避免用户忘记停止）。</summary>
    private const int MaxRuns = 1000;

    /// <summary>单次 ping 的超时时间（毫秒）。</summary>
    private const int TimeoutMs = 1000;

    /// <summary>两次 ping 之间的间隔（毫秒）。</summary>
    private const int IntervalMs = 1000;

    private CancellationTokenSource? _cts;
    private bool _running;

    private long _sent;
    private long _received;
    private long _sumMs;
    private long _minMs = long.MaxValue;
    private long _maxMs;

    /// <summary>本次测试的地址（兼容旧调用方；窗口现在自带执行逻辑）。</summary>
    public string Address { get; private set; } = string.Empty;

    /// <summary>
    /// 构造函数。
    /// </summary>
    /// <param name="history">历史地址列表（最新在最前），用于填充下拉框并带出上次使用的地址。</param>
    public PingForm(IReadOnlyList<string> history)
    {
        InitializeComponent();
        BindEvents();
        Theme.ApplyTheme(this, useAppBackground: false);

        foreach (string item in history)
        {
            cboAddress.Items.Add(item);
        }

        cboAddress.Text = history.Count > 0 ? history[0] : string.Empty;
        UpdateButtonState();
    }

    /// <summary>绑定事件。</summary>
    private void BindEvents()
    {
        btnStart.Click += BtnStart_Click;
        btnStop.Click += BtnStop_Click;
        btnClose.Click += BtnClose_Click;
        FormClosing += PingForm_FormClosing;
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    /// <inheritdoc/>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Theme.ApplyInputColors(this);
        AlignAddressRow();
        UpdateButtonState();
    }

    /// <inheritdoc/>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        AlignAddressRow();
    }

    /// <summary>让"地址"标签与下拉框垂直对齐。</summary>
    private void AlignAddressRow()
    {
        lblAddress.Top = cboAddress.Top;
        lblAddress.Height = cboAddress.Height;
    }

    /// <inheritdoc/>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        cboAddress.Focus();
        cboAddress.SelectAll();
    }

    /// <summary>开始 ping（按钮点击）。</summary>
    /// <summary>开始按钮（异常在此兜住，避免 async void 崩进程）。</summary>
    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        try
        {
            await StartCoreAsync();
        }
        catch (Exception ex)
        {
            AppLog.Exception("Ping 测试", ex);
            lblStats.Text = "出错：" + ex.Message;
        }
    }

    private async Task StartCoreAsync()
    {
        if (_running)
        {
            return;
        }

        string host = cboAddress.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            MessageBox.Show("请输入要 Ping 的地址。", "输入有误",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            cboAddress.Focus();
            return;
        }

        Address = host;
        _sent = 0;
        _received = 0;
        _sumMs = 0;
        _minMs = long.MaxValue;
        _maxMs = 0;

        txtOutput.Clear();
        lblStats.Text = "正在 Ping ...";

        _cts = new CancellationTokenSource();
        _running = true;
        UpdateButtonState();

        try
        {
            using var ping = new Ping();
            int run = 0;

            while (!_cts.IsCancellationRequested && run < MaxRuns)
            {
                run++;

                PingReply reply;
                try
                {
                    reply = await ping.SendPingAsync(host, TimeoutMs).ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    AppendLine("错误：" + ex.Message);
                    break;
                }

                _sent++;

                if (reply.Status == IPStatus.Success)
                {
                    _received++;
                    long ms = reply.RoundtripTime;
                    _sumMs += ms;
                    _minMs = Math.Min(_minMs, ms);
                    _maxMs = Math.Max(_maxMs, ms);

                    int ttl = reply.Options?.Ttl ?? 0;
                    AppendLine($"来自 {reply.Address} 的回复: 字节={reply.Buffer.Length} 时间={ms}ms TTL={ttl}");
                }
                else
                {
                    AppendLine(reply.Status == IPStatus.TimedOut
                        ? "请求超时。"
                        : $"无响应（{DescribeStatus(reply.Status)}）");
                }

                UpdateStats();

                try
                {
                    await Task.Delay(IntervalMs, _cts.Token).ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
        finally
        {
            _running = false;
            _cts?.Dispose();
            _cts = null;
            AppendSummary();
            UpdateButtonState();
        }
    }

    /// <summary>停止 ping。</summary>
    private void BtnStop_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
    }

    /// <summary>关闭窗口（先停止 ping）。</summary>
    private void BtnClose_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        Close();
    }

    /// <summary>关闭前停止后台 ping，避免窗口销毁后还在写控件。</summary>
    private void PingForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _cts?.Cancel();
    }

    /// <summary>追加一行输出并滚动到底部。</summary>
    private void AppendLine(string text)
    {
        if (txtOutput.IsDisposed)
        {
            return;
        }

        txtOutput.AppendText(text + Environment.NewLine);
    }

    /// <summary>刷新统计行。</summary>
    private void UpdateStats()
    {
        if (_sent == 0)
        {
            lblStats.Text = "尚未开始";
            return;
        }

        long loss = _sent - _received;
        int lossPercent = (int)Math.Round(loss * 100.0 / _sent);
        string avg = _received > 0 ? (_sumMs / _received).ToString() : "—";

        lblStats.Text = $"已发送 {_sent} · 已接收 {_received} · 丢失 {loss} ({lossPercent}%) · 平均 {avg} ms";
    }

    /// <summary>结束后输出汇总。</summary>
    private void AppendSummary()
    {
        if (_sent == 0)
        {
            return;
        }

        long loss = _sent - _received;
        int lossPercent = (int)Math.Round(loss * 100.0 / _sent);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"{cboAddress.Text.Trim()} 的 Ping 统计：");
        sb.AppendLine($"    数据包: 已发送 = {_sent}，已接收 = {_received}，丢失 = {loss} ({lossPercent}% 丢失)");

        if (_received > 0)
        {
            sb.AppendLine($"    往返时间: 最短 = {_minMs}ms，最长 = {_maxMs}ms，平均 = {_sumMs / _received}ms");
        }

        AppendLine(sb.ToString().TrimEnd());
        UpdateStats();
    }

    /// <summary>
    /// 按运行状态刷新按钮配色。
    /// <para>不做真禁用（Enabled=false 会被系统画成深灰字，深色主题下看不清）。</para>
    /// </summary>
    private void UpdateButtonState()
    {
        // 开始：可用时强调色实心；运行中退成描边
        btnStart.FlatAppearance.BorderSize = _running ? 1 : 0;
        btnStart.FlatAppearance.BorderColor = Theme.Border;
        btnStart.FlatAppearance.MouseOverBackColor = _running ? Theme.SurfaceAlt : Theme.AccentDeep;
        btnStart.FlatAppearance.MouseDownBackColor = _running ? Theme.SurfaceAlt : Theme.AccentDeep;
        btnStart.BackColor = _running ? Theme.SurfaceAlt : Theme.Accent;
        btnStart.ForeColor = _running ? Theme.TextMuted : Theme.OnAccent;
        btnStart.Cursor = _running ? Cursors.Default : Cursors.Hand;

        // 停止：运行中高亮，空闲时低调
        btnStop.FlatAppearance.BorderColor = _running ? Theme.Warning : Theme.Border;
        btnStop.ForeColor = _running ? Theme.Warning : Theme.TextMuted;
        btnStop.Cursor = _running ? Cursors.Hand : Cursors.Default;
    }

    /// <summary>把 PingStatus 翻译成简短中文。</summary>
    private static string DescribeStatus(IPStatus status) => status switch
    {
        IPStatus.TimedOut => "超时",
        IPStatus.DestinationHostUnreachable => "主机不可达",
        IPStatus.DestinationNetworkUnreachable => "网络不可达",
        IPStatus.DestinationPortUnreachable => "端口不可达",
        IPStatus.DestinationUnreachable => "目标不可达",
        IPStatus.TtlExpired => "TTL 耗尽",
        _ => status.ToString(),
    };
}

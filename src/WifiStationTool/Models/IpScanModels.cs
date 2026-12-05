namespace WifiStationTool;

/// <summary>IP 扫描结果的状态。</summary>
public enum IpState
{
    /// <summary>尚未探测。</summary>
    Unknown,

    /// <summary>判定为已被占用。</summary>
    InUse,

    /// <summary>无任何响应（不代表一定空闲）。</summary>
    NoResponse,

    /// <summary>同一 IP 出现多个 MAC 地址，判定为冲突。</summary>
    Conflict,
}

/// <summary>可选网卡信息（用于扫描窗口的下拉框）。</summary>
public sealed class AdapterInfo
{
    /// <summary>网卡名称（如 "WLAN"）。</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>网卡描述。</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>该网卡的 IPv4 地址。</summary>
    public string IpAddress { get; init; } = string.Empty;

    /// <summary>子网掩码。</summary>
    public string SubnetMask { get; init; } = string.Empty;

    /// <summary>是否无线网卡。</summary>
    public bool IsWireless { get; init; }

    /// <summary>是否有默认网关。</summary>
    public bool HasGateway { get; init; }

    /// <summary>默认网关地址（无网关时为空）。</summary>
    public string GatewayIp { get; init; } = string.Empty;

    /// <summary>IPv4 接口索引（用于过滤本机 ARP 表中属于该网卡的记录）。</summary>
    public int InterfaceIndex { get; init; }

    /// <summary>显示文本："WLAN (192.168.1.100)"。</summary>
    public override string ToString() => $"{Name} ({IpAddress})";
}

/// <summary>本机网段解析结果。</summary>
public sealed class SubnetDescriptor
{
    /// <summary>CIDR 文本，如 "192.168.1.0/24"。</summary>
    public string Cidr { get; init; } = string.Empty;

    /// <summary>待扫描地址列表（已排除网络地址、广播地址、本机与网关）。</summary>
    public IReadOnlyList<string> Addresses { get; init; } = [];

    /// <summary>错误信息；为空表示解析成功。</summary>
    public string Error { get; init; } = string.Empty;
}

/// <summary>扫描参数。</summary>
public sealed class ScanOptions
{
    /// <summary>待扫描地址列表。</summary>
    public IReadOnlyList<string> Addresses { get; init; } = [];

    /// <summary>是否启用 ARP 查询（可发现禁 Ping 的设备）。</summary>
    public bool UseArp { get; init; }

    /// <summary>单个地址超时（毫秒）。</summary>
    public int TimeoutMs { get; init; } = 500;

    /// <summary>相邻探测的最小启动间隔（毫秒）。</summary>
    public int MinIntervalMs { get; init; } = 50;

    /// <summary>并发上限（硬上限 4）。</summary>
    public int MaxConcurrency { get; init; } = 4;

    /// <summary>探测所用的源 IP（所选网卡的地址），用于让 ARP 走正确的网卡。</summary>
    public string SourceIp { get; init; } = string.Empty;

    /// <summary>所选网卡的接口索引；0 表示不过滤 ARP 表。</summary>
    public int InterfaceIndex { get; init; }
}

/// <summary>单个 IP 的扫描结果。</summary>
public sealed class IpScanResult
{
    /// <summary>IP 地址。</summary>
    public string IpAddress { get; init; } = string.Empty;

    /// <summary>判定状态。</summary>
    public IpState State { get; init; }

    /// <summary>置信度（0~100）。</summary>
    public int Confidence { get; init; }

    /// <summary>ICMP 往返延迟（毫秒）；-1 表示没有响应。</summary>
    public long LatencyMs { get; init; } = -1;

    /// <summary>MAC 地址（仅启用 ARP 时可能有值）。</summary>
    public string Mac { get; init; } = string.Empty;

    /// <summary>厂商名称（由 MAC 的 OUI 反查；未知时为"未知"）。</summary>
    public string Vendor { get; init; } = string.Empty;

    /// <summary>判定依据文本，如 "ARP+Ping"。</summary>
    public string Evidence { get; init; } = string.Empty;

    /// <summary>状态显示文本。</summary>
    public string StateText => State switch
    {
        IpState.InUse => "占用",
        IpState.NoResponse => "无响应",
        IpState.Conflict => "冲突",
        _ => "未知",
    };

    /// <summary>延迟显示文本（无响应时为 "—"）。</summary>
    public string LatencyText => LatencyMs < 0 ? "—" : $"{LatencyMs} ms";
}

/// <summary>扫描进度。</summary>
public sealed class ScanProgress
{
    /// <summary>已完成数量。</summary>
    public int Completed { get; init; }

    /// <summary>总数。</summary>
    public int Total { get; init; }

    /// <summary>本次新增的结果。</summary>
    public IpScanResult? Last { get; init; }

    /// <summary>当前阶段说明，如 "Ping 扫描"、"ARP 补查 12/80"。</summary>
    public string Phase { get; init; } = string.Empty;
}

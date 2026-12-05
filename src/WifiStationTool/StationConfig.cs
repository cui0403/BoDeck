namespace WifiStationTool;

/// <summary>
/// 表示一个 WiFi 工位配置项，保存某台工控设备联网所需的全部参数。
/// </summary>
public class StationConfig
{
    /// <summary>配置的显示名称，便于用户识别该条配置的用途。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>要连接的 WiFi 名称（SSID）。</summary>
    public string Ssid { get; set; } = string.Empty;

    /// <summary>WiFi 连接密码。</summary>
    public string WifiPassword { get; set; } = string.Empty;

    /// <summary>用于设置静态 IP 的网卡名称（例如“以太网”）。</summary>
    public string AdapterName { get; set; } = string.Empty;

    /// <summary>静态 IP 地址，形如 192.168.1.100。</summary>
    public string IpAddress { get; set; } = string.Empty;

    /// <summary>子网掩码，形如 255.255.255.0。</summary>
    public string SubnetMask { get; set; } = string.Empty;

    /// <summary>默认网关，形如 192.168.1.1。</summary>
    public string Gateway { get; set; } = string.Empty;

    /// <summary>首选 DNS 服务器地址。</summary>
    public string Dns1 { get; set; } = string.Empty;

    /// <summary>备用 DNS 服务器地址。</summary>
    public string Dns2 { get; set; } = string.Empty;

    /// <summary>远程控制（RDP）目标 IP 地址。</summary>
    public string RemoteIp { get; set; } = string.Empty;

    /// <summary>远程控制（RDP）端口号，默认 3389。</summary>
    public int RemotePort { get; set; } = 3389;

    /// <summary>远程控制（RDP）登录用户名（被控制端的用户名）。</summary>
    public string RemoteUser { get; set; } = string.Empty;

    /// <summary>远程桌面分辨率，形如 "1920x1080"；为空表示全屏（自适应）。</summary>
    public string RemoteResolution { get; set; } = string.Empty;

    /// <summary>备注信息，用于补充说明该配置的用途或注意事项。</summary>
    public string Remark { get; set; } = string.Empty;
}

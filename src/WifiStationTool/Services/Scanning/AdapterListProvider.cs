using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace WifiStationTool;

/// <summary>
/// 枚举本机可用于扫描的网卡（已启用、有有效 IPv4 地址）。
/// </summary>
internal static class AdapterListProvider
{
    /// <summary>
    /// 获取网卡列表，无线网卡排在最前，其次是有网关的网卡。
    /// </summary>
    public static IReadOnlyList<AdapterInfo> GetAdapters()
    {
        var list = new List<AdapterInfo>();

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            IPInterfaceProperties properties;
            try
            {
                properties = nic.GetIPProperties();
            }
            catch
            {
                continue;
            }

            UnicastIPAddressInformation? ipv4 = properties.UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);

            if (ipv4 is null)
            {
                continue;
            }

            string ip = ipv4.Address.ToString();
            string mask = ipv4.IPv4Mask?.ToString() ?? string.Empty;

            // 跳过自动私有地址（169.254.x.x）：没有实际网络，扫描没有意义
            if (ip.StartsWith("169.254.", StringComparison.Ordinal) || string.IsNullOrEmpty(mask))
            {
                continue;
            }

            string gateway = properties.GatewayAddresses
                .FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? string.Empty;

            list.Add(new AdapterInfo
            {
                Name = nic.Name,
                Description = nic.Description,
                IpAddress = ip,
                SubnetMask = mask,
                IsWireless = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211,
                HasGateway = gateway.Length > 0,
                GatewayIp = gateway,
                InterfaceIndex = GetInterfaceIndex(nic),
            });
        }

        return list
            .OrderByDescending(a => a.IsWireless)
            .ThenByDescending(a => a.HasGateway)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// 读取网卡的 IPv4 接口索引（用于过滤 ARP 表）。
    /// </summary>
    /// <param name="nic">网卡。</param>
    /// <returns>接口索引；读取失败返回 0。</returns>
    private static int GetInterfaceIndex(NetworkInterface nic)
    {
        try
        {
            return nic.GetIPProperties().GetIPv4Properties()?.Index ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// 判断地址是否为自动私有地址（APIPA）。
    /// </summary>
    /// <param name="ip">IPv4 地址。</param>
    public static bool IsApipa(string ip) => ip.StartsWith("169.254.", StringComparison.Ordinal);

    /// <summary>把点分十进制掩码转换成前缀长度（如 255.255.255.0 → 24）。</summary>
    /// <param name="mask">子网掩码文本。</param>
    /// <returns>前缀长度；非法掩码返回 -1。</returns>
    public static int MaskToPrefix(string mask)
    {
        if (!IPAddress.TryParse(mask, out IPAddress? address))
        {
            return -1;
        }

        byte[] bytes = address.GetAddressBytes();
        int prefix = 0;
        bool zeroSeen = false;

        foreach (byte b in bytes)
        {
            for (int bit = 7; bit >= 0; bit--)
            {
                bool set = (b & (1 << bit)) != 0;
                if (set)
                {
                    if (zeroSeen)
                    {
                        return -1;   // 掩码不连续，非法
                    }

                    prefix++;
                }
                else
                {
                    zeroSeen = true;
                }
            }
        }

        return prefix;
    }
}

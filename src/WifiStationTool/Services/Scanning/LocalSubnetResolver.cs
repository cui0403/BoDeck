using System.Net;

namespace WifiStationTool;

/// <summary>
/// 由所选网卡推导本机所在网段，并生成待扫描地址列表。
/// </summary>
internal static class LocalSubnetResolver
{
    /// <summary>允许的最小前缀长度（即最大 /22，约 1022 个地址）。</summary>
    public const int MinimumPrefix = 22;

    /// <summary>
    /// 解析网段。
    /// </summary>
    /// <param name="adapter">所选网卡。</param>
    /// <returns>解析结果；失败时 <see cref="SubnetDescriptor.Error"/> 非空。</returns>
    public static SubnetDescriptor Resolve(AdapterInfo adapter)
    {
        if (string.IsNullOrWhiteSpace(adapter.IpAddress) || string.IsNullOrWhiteSpace(adapter.SubnetMask))
        {
            return new SubnetDescriptor { Error = "该网卡没有有效的 IPv4 地址或掩码。" };
        }

        if (!IPAddress.TryParse(adapter.IpAddress, out IPAddress? ip)
            || !IPAddress.TryParse(adapter.SubnetMask, out IPAddress? mask))
        {
            return new SubnetDescriptor { Error = "无法解析该网卡的地址或掩码。" };
        }

        int prefix = AdapterListProvider.MaskToPrefix(adapter.SubnetMask);
        if (prefix < 0)
        {
            return new SubnetDescriptor { Error = "该网卡的子网掩码不合法。" };
        }

        if (prefix < MinimumPrefix)
        {
            return new SubnetDescriptor
            {
                Error = $"该网段为 /{prefix}（{CountHosts(prefix)} 个地址），超出扫描上限 /{MinimumPrefix}。请改用范围更小的网段。",
            };
        }

        if (prefix >= 31)
        {
            return new SubnetDescriptor { Error = $"该网段为 /{prefix}，没有可扫描的主机地址。" };
        }

        uint ipValue = IphlpapiNative.ToHostOrderUInt(ip);
        uint maskValue = IphlpapiNative.ToHostOrderUInt(mask);
        uint network = ipValue & maskValue;
        uint broadcast = network | ~maskValue;

        var addresses = new List<string>();
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            adapter.IpAddress,
        };

        if (!string.IsNullOrWhiteSpace(adapter.GatewayIp))
        {
            excluded.Add(adapter.GatewayIp);
        }

        for (uint value = network + 1; value < broadcast; value++)
        {
            string text = ToIpString(value);
            if (!excluded.Contains(text))
            {
                addresses.Add(text);
            }
        }

        string cidr = $"{ToIpString(network)}/{prefix}";

        return new SubnetDescriptor
        {
            Cidr = cidr,
            Addresses = addresses,
        };
    }

    /// <summary>计算该前缀下的主机地址数量（用于提示）。</summary>
    /// <param name="prefix">前缀长度。</param>
    public static int CountHosts(int prefix) => prefix >= 31 ? 0 : (1 << (32 - prefix)) - 2;

    /// <summary>把大端 uint 还原成点分十进制文本。</summary>
    private static string ToIpString(uint value)
    {
        return $"{(value >> 24) & 0xFF}.{(value >> 16) & 0xFF}.{(value >> 8) & 0xFF}.{value & 0xFF}";
    }
}

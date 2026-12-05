using System.Net;
using System.Runtime.InteropServices;

namespace WifiStationTool;

/// <summary>iphlpapi.dll 的 P/Invoke 封装：读本机 ARP 表 + 单点 ARP 查询（全部只读）。</summary>
internal static class IphlpapiNative
{
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>MIB_IPNETROW 的固定长度：4+4+8+4+4。</summary>
    private const int ArpRowSize = 24;

    /// <summary>ARP 表项类型：3=动态，4=静态。</summary>
    private const int ArpTypeDynamic = 3;
    private const int ArpTypeStatic = 4;

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint SendARP(uint destIp, uint srcIp, byte[] macAddr, ref uint phyAddrLen);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetIpNetTable(IntPtr pIpNetTable, ref int pdwSize, bool bOrder);

    /// <summary>
    /// 一次读取本机 ARP 表（不发送任何报文），返回 IP → MAC 的映射。
    /// <para>只能拿到"本机已知道"的映射（曾经通信过或刚被查询过），但读取本身零成本。</para>
    /// </summary>
    /// <param name="interfaceIndex">只取该接口的记录；0 表示不过滤。</param>
    /// <returns>IP → MAC（形如 "00-1B-44-11-3A-B7"）。</returns>
    public static Dictionary<string, string> ReadArpTable(int interfaceIndex = 0)
    {
        var table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        int size = 0;
        uint probe = GetIpNetTable(IntPtr.Zero, ref size, false);
        if (probe != ErrorInsufficientBuffer || size <= 0)
        {
            return table;
        }

        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (GetIpNetTable(buffer, ref size, false) != 0)
            {
                return table;
            }

            int count = Marshal.ReadInt32(buffer);
            IntPtr row = IntPtr.Add(buffer, 4);

            for (int i = 0; i < count; i++, row = IntPtr.Add(row, ArpRowSize))
            {
                int index = Marshal.ReadInt32(row, 0);
                int length = Marshal.ReadInt32(row, 4);
                int type = Marshal.ReadInt32(row, 20);

                if (interfaceIndex > 0 && index != interfaceIndex)
                {
                    continue;
                }

                if (type != ArpTypeDynamic && type != ArpTypeStatic)
                {
                    continue;
                }

                if (length <= 0 || length > 8)
                {
                    continue;
                }

                // dwAddr 是网络字节序，内存中的 4 个字节正好是点分十进制的四段
                var addressBytes = new byte[4];
                Marshal.Copy(IntPtr.Add(row, 16), addressBytes, 0, 4);
                string ip = new IPAddress(addressBytes).ToString();

                var macBytes = new byte[length];
                Marshal.Copy(IntPtr.Add(row, 8), macBytes, 0, length);

                if (macBytes.All(b => b == 0))
                {
                    continue;
                }

                table[ip] = string.Join("-", macBytes.Select(b => b.ToString("X2")));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return table;
    }

    /// <summary>
    /// 主动查询目标 IPv4 的 MAC（二层，仅同一广播域有效）。
    /// </summary>
    /// <param name="ip">目标地址。</param>
    /// <param name="sourceIp">源地址（所选网卡的 IP）；为空则交给系统选择。</param>
    /// <returns>形如 "00-1B-44-11-3A-B7" 的 MAC；未命中或失败时返回空字符串。</returns>
    public static string QueryMac(string ip, string sourceIp = "") => QueryMac(ip, sourceIp, out _);

    /// <summary>
    /// 主动查询目标 IPv4 的 MAC，并回传 SendARP 的错误码（用于区分"设备不在"与"探测被挡"）。
    /// </summary>
    /// <param name="ip">目标地址。</param>
    /// <param name="sourceIp">源地址（所选网卡的 IP）；为空则交给系统选择。</param>
    /// <param name="error">SendARP 的返回码；0 表示成功。</param>
    /// <returns>形如 "00-1B-44-11-3A-B7" 的 MAC；未命中或失败时返回空字符串。</returns>
    public static string QueryMac(string ip, string sourceIp, out uint error)
    {
        error = 0;

        if (!IPAddress.TryParse(ip, out IPAddress? address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return string.Empty;
        }

        uint source = 0;
        if (!string.IsNullOrWhiteSpace(sourceIp)
            && IPAddress.TryParse(sourceIp, out IPAddress? sourceAddress)
            && sourceAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            source = ToArpUInt(sourceAddress);
        }

        try
        {
            var macBytes = new byte[6];
            uint length = 6;

            uint result = SendARP(ToArpUInt(address), source, macBytes, ref length);
            error = result;

            if (result != 0 || length == 0)
            {
                return string.Empty;
            }

            if (macBytes.All(b => b == 0))
            {
                return string.Empty;
            }

            return string.Join("-", macBytes.Take((int)length).Select(b => b.ToString("X2")));
        }
        catch (Exception ex)
        {
            error = unchecked((uint)ex.HResult);
            return string.Empty;
        }
    }

    /// <summary>
    /// 转换为 <see cref="SendARP"/> 需要的取值（等价于 C 的 inet_addr：字节按网络序排列，
    /// 但作为无符号整数读出来是小端含义）。
    /// </summary>
    /// <param name="address">IPv4 地址。</param>
    public static uint ToArpUInt(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return ((uint)bytes[3] << 24) | ((uint)bytes[2] << 16) | ((uint)bytes[1] << 8) | bytes[0];
    }

    /// <summary>
    /// 转换为便于网段计算的数值（第一段在最高位：192.168.1.100 → 0xC00B0FDE）。
    /// <para>掩码与网段运算必须用这个序，否则 /24 会被算成 40 亿个地址。</para>
    /// </summary>
    /// <param name="address">IPv4 地址。</param>
    public static uint ToHostOrderUInt(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }
}

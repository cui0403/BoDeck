using System.Runtime.InteropServices;

namespace WifiStationTool;

/// <summary>
/// WiFi 扫描封装（WlanAPI）。
/// <para>netsh 没有"触发扫描"的命令，<c>netsh wlan connect</c> 只能依赖系统已有的可见网络缓存。
/// 这里直接调用 WlanScan 主动触发一次扫描，并读取当前可见的 SSID 列表，
/// 从而在连接前就能判断"目标网络是否在范围内"。</para>
/// </summary>
internal static class WifiScanner
{
    private const int WlanClientVersion = 2;
    private const int ErrorSuccess = 0;

    /// <summary>扫描结果。</summary>
    /// <param name="AdapterFound">是否找到可用的无线网卡。</param>
    /// <param name="Ssids">扫描期间观察到的 SSID 集合（去重）。</param>
    /// <param name="Error">失败原因（成功时为空）。</param>
    public sealed record ScanResult(bool AdapterFound, IReadOnlyList<string> Ssids, string Error);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WlanInterfaceInfo
    {
        public Guid InterfaceGuid;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string InterfaceDescription;

        public int IsState;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Dot11Ssid
    {
        public uint SsidLength;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] Ssid;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WlanAvailableNetwork
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string ProfileName;

        public Dot11Ssid Ssid;
        public uint BssType;
        public uint NumberOfBssids;

        // Win32 BOOL 统一用 int，避免 MarshalAs(Bool) 的边界差异
        public int NetworkConnectable;
        public uint NotConnectableReason;
        public uint NumberOfPhyTypes;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public uint[] PhyTypes;

        public int MorePhyTypes;
        public uint SignalQuality;
        public int SecurityEnabled;
        public uint DefaultAuthAlgorithm;
        public uint DefaultCipherAlgorithm;
        public uint Flags;
        public uint Reserved;
    }

    [DllImport("wlanapi.dll")]
    private static extern int WlanOpenHandle(int dwClientVersion, IntPtr pReserved, out int pdwNegotiatedVersion, out IntPtr phClientHandle);

    [DllImport("wlanapi.dll")]
    private static extern int WlanCloseHandle(IntPtr hClientHandle, IntPtr pReserved);

    [DllImport("wlanapi.dll")]
    private static extern int WlanEnumInterfaces(IntPtr hClientHandle, IntPtr pReserved, out IntPtr ppInterfaceList);

    [DllImport("wlanapi.dll")]
    private static extern int WlanScan(IntPtr hClientHandle, ref Guid pInterfaceGuid, IntPtr pDot11Ssid, IntPtr pIeData, IntPtr pReserved);

    [DllImport("wlanapi.dll")]
    private static extern int WlanGetAvailableNetworkList(
        IntPtr hClientHandle, ref Guid pInterfaceGuid, int dwFlags, IntPtr pReserved, out IntPtr ppAvailableNetworkList);

    [DllImport("wlanapi.dll")]
    private static extern void WlanFreeMemory(IntPtr pMemory);

    /// <summary>
    /// 主动触发一次扫描，并在指定时间内收集可见的 SSID。
    /// </summary>
    /// <param name="waitMs">最长观察时间（毫秒）。扫描是异步的，结果会陆续出现。</param>
    /// <param name="pollMs">每次读取列表的间隔（毫秒）。</param>
    /// <param name="targetSsid">目标 SSID；一旦扫描到就提前结束等待（用于加快成功路径）。</param>
    /// <returns>扫描结果。</returns>
    public static ScanResult Scan(int waitMs = 3000, int pollMs = 500, string? targetSsid = null)
    {
        var ssids = new List<string>();
        int lastError = 0;

        int openResult = WlanOpenHandle(WlanClientVersion, IntPtr.Zero, out _, out IntPtr handle);
        if (openResult != ErrorSuccess)
        {
            return new ScanResult(false, ssids, $"无法打开 WLAN 服务（错误码 {openResult}），请确认无线网卡已启用、WLAN 服务正在运行。");
        }

        try
        {
            if (WlanEnumInterfaces(handle, IntPtr.Zero, out IntPtr interfaceListPtr) != ErrorSuccess)
            {
                return new ScanResult(false, ssids, "无法枚举无线网卡。");
            }

            try
            {
                int count = Marshal.ReadInt32(interfaceListPtr);
                if (count <= 0)
                {
                    return new ScanResult(false, ssids, "本机没有可用的无线网卡。");
                }

                // 结构体头 8 字节（dwNumberOfItems + dwIndex），之后是连续数组
                int offset = interfaceListPtr.ToInt64() == 0 ? 0 : 8;
                int itemSize = Marshal.SizeOf<WlanInterfaceInfo>();
                IntPtr firstItem = IntPtr.Add(interfaceListPtr, offset);
                var interfaceInfo = Marshal.PtrToStructure<WlanInterfaceInfo>(firstItem);
                Guid interfaceGuid = interfaceInfo.InterfaceGuid;

                // 触发一次扫描（异步，立即返回）
                _ = WlanScan(handle, ref interfaceGuid, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int elapsed = 0;

                while (elapsed < waitMs)
                {
                    Thread.Sleep(pollMs);
                    elapsed += pollMs;

                    List<string> batch = ReadAvailableSsids(handle, ref interfaceGuid, out int readError);
                    if (readError != 0)
                    {
                        lastError = readError;
                    }

                    foreach (string ssid in batch)
                    {
                        if (seen.Add(ssid))
                        {
                            ssids.Add(ssid);
                        }
                    }

                    // 已经看到目标网络就不必继续等满整个窗口
                    if (targetSsid is not null
                        && ssids.Any(s => string.Equals(s, targetSsid, StringComparison.OrdinalIgnoreCase)))
                    {
                        break;
                    }
                }
            }
            finally
            {
                WlanFreeMemory(interfaceListPtr);
            }
        }
        catch (Exception ex)
        {
            return new ScanResult(false, ssids, "扫描 WiFi 时出错：" + ex.Message);
        }
        finally
        {
            _ = WlanCloseHandle(handle, IntPtr.Zero);
        }

        if (ssids.Count == 0 && lastError == 5)
        {
            return new ScanResult(true, ssids, LocationPermissionMessage);
        }

        if (ssids.Count == 0 && lastError != 0)
        {
            return new ScanResult(false, ssids, $"读取 WiFi 列表失败（错误码 {lastError}）。");
        }

        return new ScanResult(true, ssids, string.Empty);
    }

    /// <summary>Windows 11 24H2 起，读取 WLAN 信息需要「位置」权限时的提示。</summary>
    public const string LocationPermissionMessage =
        "系统未授予「位置」权限，无法读取 WiFi 信息。" +
        "请打开：设置 → 隐私和安全性 → 位置，开启「位置服务」和「让桌面应用访问你的位置」，然后重试。";

    /// <summary>
    /// 判断指定 SSID 是否在扫描结果中。
    /// </summary>
    /// <param name="result">扫描结果。</param>
    /// <param name="ssid">要查找的 SSID。</param>
    public static bool Contains(ScanResult result, string ssid) =>
        result.Ssids.Any(s => string.Equals(s, ssid, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 读取一次可见网络列表。
    /// </summary>
    private static List<string> ReadAvailableSsids(IntPtr handle, ref Guid interfaceGuid, out int errorCode)
    {
        var list = new List<string>();
        errorCode = 0;

        int result = WlanGetAvailableNetworkList(handle, ref interfaceGuid, 0, IntPtr.Zero, out IntPtr networkListPtr);
        if (result != ErrorSuccess || networkListPtr == IntPtr.Zero)
        {
            errorCode = result;
            return list;
        }

        try
        {
            int count = Marshal.ReadInt32(networkListPtr);
            int itemSize = Marshal.SizeOf<WlanAvailableNetwork>();
            IntPtr firstItem = IntPtr.Add(networkListPtr, 8);

            for (int i = 0; i < count; i++)
            {
                var network = Marshal.PtrToStructure<WlanAvailableNetwork>(IntPtr.Add(firstItem, i * itemSize));

                byte[] bytes = network.Ssid.Ssid ?? [];
                int length = (int)Math.Min(network.Ssid.SsidLength, (uint)bytes.Length);
                if (length <= 0)
                {
                    continue;
                }

                string ssid = System.Text.Encoding.UTF8.GetString(bytes, 0, length);
                if (!string.IsNullOrWhiteSpace(ssid))
                {
                    list.Add(ssid);
                }
            }
        }
        finally
        {
            WlanFreeMemory(networkListPtr);
        }

        return list;
    }
}

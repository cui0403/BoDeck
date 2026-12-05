using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Principal;
using System.Text;

namespace WifiStationTool;

/// <summary>自检结果状态。</summary>
public enum CheckState
{
    /// <summary>通过。</summary>
    Ok,

    /// <summary>可疑，可能影响部分功能。</summary>
    Warn,

    /// <summary>失败，功能不可用。</summary>
    Fail,
}

/// <summary>一条自检结果。</summary>
/// <param name="Name">检查项名称。</param>
/// <param name="State">状态。</param>
/// <param name="Detail">说明（会显示在界面上，也会进入报告）。</param>
public sealed record CheckItem(string Name, CheckState State, string Detail);

/// <summary>
/// 环境自检：围绕「工位切换 + WiFi」这条主线，检查运行环境是否具备条件。
/// 只读取信息，不修改任何系统设置（唯一例外是往程序目录写一个临时探针文件后立刻删除）。
/// </summary>
public static class EnvironmentDiagnostics
{
    /// <summary>无线接口的原始探测结果，便于把 netsh 的真实输出带给开发排查。</summary>
    public sealed record WifiProbe(
        string RawOutput,
        string DisplayOutput,
        long ElapsedMs,
        bool TimedOut,
        bool HasSsidLine,
        string Ssid,
        int InterfaceCount,
        string StateText);

    /// <summary>
    /// 执行全部自检。
    /// </summary>
    /// <param name="includeScan">是否主动扫描周边 WiFi（会多花约 3 秒）。</param>
    /// <param name="progress">进度回调（检查项名称）。</param>
    public static async Task<List<CheckItem>> RunAsync(bool includeScan = true, Action<string>? progress = null)
    {
        var items = new List<CheckItem>();

        void Add(string name, CheckState state, string detail)
        {
            items.Add(new CheckItem(name, state, detail));
            progress?.Invoke(name);
        }

        // 1. 管理员权限
        bool isAdmin;
        try
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            isAdmin = false;
        }

        Add("管理员权限", isAdmin ? CheckState.Ok : CheckState.Fail,
            isAdmin ? "已以管理员身份运行（可连接 WiFi、设置 IP）"
                    : "未以管理员运行：无法连接 WiFi、无法设置静态 IP，请右键「以管理员身份运行」");

        // 2. 系统版本
        Add("操作系统", CheckState.Ok,
            $"{Environment.OSVersion.VersionString}（{(Environment.Is64BitOperatingSystem ? "64 位" : "32 位")}）");

        // 3. WLAN AutoConfig 服务
        (CheckState svcState, string svcDetail) = CheckWlanService();
        Add("WLAN 服务（WlanSvc）", svcState, svcDetail);

        // 4. 无线网卡是否存在/启用
        (int upCount, string adapterDetail, string? adapterIp) = CheckWirelessAdapters();
        Add("无线网卡", upCount > 0 ? CheckState.Ok : CheckState.Fail, adapterDetail);

        // 5. netsh wlan show interfaces（与软件实际使用的路径一致）
        WifiProbe probe = InspectWifiInterfaces();
        bool locationDenied = LooksLikeLocationDenied(probe.RawOutput) || LooksLikeLocationDenied(probe.DisplayOutput);

        Add("位置服务权限", locationDenied ? CheckState.Fail : CheckState.Ok,
            locationDenied
                ? "系统未授予位置权限：Windows 11 24H2 起读取 WiFi 信息必须开启位置。请到 设置 → 隐私和安全性 → 位置，开启「位置服务」与「让桌面应用访问你的位置」，然后点「重新检测」"
                : "未发现权限拦截（若读不到 SSID，再检查此项是否为关）");

        string probeDetail = probe.TimedOut
            ? $"命令超时（{probe.ElapsedMs} ms），netsh 无响应"
            : $"{probe.ElapsedMs} ms，接口 {probe.InterfaceCount} 个，状态「{(string.IsNullOrWhiteSpace(probe.StateText) ? "未知" : probe.StateText)}」";

        if (locationDenied)
        {
            Add("读取当前 WiFi（netsh）", CheckState.Fail,
                "被位置权限拦截（WlanQueryInterface 返回 error 5），拿不到 SSID；" + probeDetail);
        }
        else if (!probe.TimedOut && probe.HasSsidLine)
        {
            Add("读取当前 WiFi（netsh）", CheckState.Ok, $"SSID = {probe.Ssid}；{probeDetail}");
        }
        else if (probe.TimedOut)
        {
            Add("读取当前 WiFi（netsh）", CheckState.Fail, probeDetail);
        }
        else
        {
            Add("读取当前 WiFi（netsh）", CheckState.Warn,
                $"未检测到 SSID 行；{probeDetail}（当前可能未连接 WiFi，或接口状态异常）");
        }

        // 6. 软件实际解析结果（GetCurrentWifiName 的返回值）
        string parsedSsid = NetworkManager.GetCurrentWifiName();
        Add("软件解析 SSID", string.IsNullOrWhiteSpace(parsedSsid) ? CheckState.Warn : CheckState.Ok,
            string.IsNullOrWhiteSpace(parsedSsid) ? "解析结果为空（界面会显示未连接）" : $"解析到「{parsedSsid}」");

        // 7. 已保存的 WiFi 配置
        string profiles = NetworkManager.RunCmd("netsh wlan show profiles");
        int profileCount = CountProfiles(profiles);
        Add("已保存的 WiFi 配置", profileCount > 0 ? CheckState.Ok : CheckState.Warn,
            $"共 {profileCount} 个（连接新网络需要能创建配置）");

        // 8. 主动扫描周边 WiFi
        if (includeScan)
        {
            WifiScanner.ScanResult scan = WifiScanner.Scan();
            string scanDetail = scan.AdapterFound
                ? (string.IsNullOrEmpty(scan.Error)
                    ? $"扫描到 {scan.Ssids.Count} 个网络：{string.Join("、", scan.Ssids.Take(8))}{(scan.Ssids.Count > 8 ? " 等" : string.Empty)}"
                    : scan.Error)
                : "未找到可用的无线网卡";

            CheckState scanState = !scan.AdapterFound || !string.IsNullOrEmpty(scan.Error)
                ? CheckState.Fail
                : (scan.Ssids.Count == 0 ? CheckState.Warn : CheckState.Ok);

            if (scan.Ssids.Count == 0 && string.IsNullOrEmpty(scan.Error))
            {
                scanDetail = "扫描到 0 个网络：可能未开启位置权限，或附近没有 WiFi";
            }

            Add("扫描周边 WiFi", scanState, scanDetail);
        }

        // 9. 当前 WiFi 密码可读性
        if (!string.IsNullOrWhiteSpace(parsedSsid))
        {
            string pwd = NetworkManager.GetWifiPassword(parsedSsid);
            Add("读取 WiFi 密码", string.IsNullOrEmpty(pwd) ? CheckState.Warn : CheckState.Ok,
                string.IsNullOrEmpty(pwd)
                    ? "读不到明文密码（「添加当前 WiFi」会缺少密码，可手工填写）"
                    : "已读取到明文密码");
        }

        // 10. 配置文件可读写
        (bool cfgOk, string cfgDetail) = CheckConfigWritable();
        Add("配置文件 config.json", cfgOk ? CheckState.Ok : CheckState.Fail, cfgDetail);

        // 11. 日志目录可写
        (bool logOk, string logDetail) = CheckLogsWritable();
        Add("日志目录", logOk ? CheckState.Ok : CheckState.Warn, logDetail);

        // 12. 网关连通性
        (CheckState gwState, string gwDetail) = await PingGatewayAsync(adapterIp).ConfigureAwait(false);
        Add("网关连通性", gwState, gwDetail);

        // 13. IP 扫描可用的网卡
        int scanAdapterCount = AdapterListProvider.GetAdapters().Count;
        Add("IP 扫描网卡", scanAdapterCount > 0 ? CheckState.Ok : CheckState.Warn,
            scanAdapterCount > 0 ? $"可用网卡 {scanAdapterCount} 个" : "没有可扫描的网卡（需要已启用且有 IPv4）");

        return items;
    }

    /// <summary>生成可直接复制的纯文本报告。</summary>
    public static string BuildReport(IReadOnlyList<CheckItem> items, WifiProbe? probe = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BoDeck 环境自检报告");
        sb.AppendLine($"时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"计算机: {Environment.MachineName}");
        sb.AppendLine($"版本: {AppInfo.Version}");
        sb.AppendLine();

        foreach (CheckItem item in items)
        {
            string tag = item.State switch
            {
                CheckState.Ok => "[正常]",
                CheckState.Warn => "[注意]",
                _ => "[失败]",
            };

            sb.AppendLine($"{tag} {item.Name}：{item.Detail}");
        }

        if (probe is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== netsh wlan show interfaces 输出（可读版） ===");
            sb.AppendLine($"耗时: {probe.ElapsedMs} ms；超时: {probe.TimedOut}");
            sb.AppendLine(probe.DisplayOutput);
        }

        return sb.ToString();
    }

    /// <summary>
    /// 按软件实际使用的方式执行 netsh wlan show interfaces，并解析出关键字段。
    /// </summary>
    public static WifiProbe InspectWifiInterfaces()
    {
        var sw = Stopwatch.StartNew();
        string output = NetworkManager.RunCmdRaw("netsh wlan show interfaces");
        sw.Stop();

        bool timedOut = output.StartsWith("执行命令超时", StringComparison.Ordinal);
        if (timedOut)
        {
            return new WifiProbe(output, output, sw.ElapsedMilliseconds, true, false, string.Empty, 0, string.Empty);
        }

        int interfaceCount = 0;
        bool hasSsid = false;
        string ssid = string.Empty;
        string state = string.Empty;

        foreach (string rawLine in output.Split(Environment.NewLine))
        {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;

            int colon = line.IndexOf(':');
            if (colon <= 0) continue;

            string label = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();

            if (label.Equals("SSID", StringComparison.OrdinalIgnoreCase))
            {
                hasSsid = true;
                if (ssid.Length == 0) ssid = value;
            }
            else if (label is "状态" || label.Equals("State", StringComparison.OrdinalIgnoreCase))
            {
                if (state.Length == 0) state = value;
            }
            else if (label.Equals("GUID", StringComparison.OrdinalIgnoreCase))
            {
                interfaceCount++;
            }
        }

        // 另取一份「可读」输出（切 UTF-8 代码页），用于界面/报告展示，并从其中解析状态
        string display = NetworkManager.RunCmd("netsh wlan show interfaces");
        if (display.StartsWith("执行命令超时", StringComparison.Ordinal)) display = output;

        foreach (string rawLine in display.Split(Environment.NewLine))
        {
            string line = rawLine.Trim();
            int colon = line.IndexOf(':');
            if (colon <= 0) continue;

            string label = line[..colon].Trim();
            if (label is "状态" || label.Equals("State", StringComparison.OrdinalIgnoreCase))
            {
                state = line[(colon + 1)..].Trim();
                break;
            }
        }

        return new WifiProbe(output, display, sw.ElapsedMilliseconds, false, hasSsid, ssid, interfaceCount, state);
    }

    /// <summary>判断输出是否表示「缺少位置权限」（Win11 24H2 读取 WLAN 信息需要位置）。</summary>
    public static bool LooksLikeLocationDenied(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (text.Contains("location permission", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("Location services", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("privacy-location", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("WlanQueryInterface returns error 5", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("returns error 5", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("Access is denied", StringComparison.OrdinalIgnoreCase)) return true;

        return false;
    }

    private static (CheckState, string) CheckWlanService()
    {
        string output = NetworkManager.RunCmd("sc query WlanSvc");
        if (output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
        {
            return (CheckState.Ok, "正在运行");
        }

        if (output.Contains("STOPPED", StringComparison.OrdinalIgnoreCase))
        {
            return (CheckState.Fail, "已停止：请启动「WLAN AutoConfig」服务（services.msc）");
        }

        return (CheckState.Warn, "无法确定状态：" + FirstLine(output));
    }

    /// <summary>排除 Wi-Fi Direct、各类过滤驱动（WFP/NPCAP/QoS 等）与虚拟适配器。</summary>
    private static bool IsVirtualOrFilterDriver(NetworkInterface nic)
    {
        foreach (string text in new[] { nic.Name, nic.Description })
        {
            if (text.Contains("Direct", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("Virtual", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("Filter", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("LightWeight", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("NPCAP", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("Scheduler", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("Native MAC", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("Switch", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Contains("-0000", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static (int UpCount, string Detail, string? Ip) CheckWirelessAdapters()
    {
        var names = new List<string>();
        int up = 0;
        string? ip = null;

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
            if (IsVirtualOrFilterDriver(nic)) continue;

            names.Add($"{nic.Name}({nic.OperationalStatus})");
            if (nic.OperationalStatus != OperationalStatus.Up) continue;

            up++;
            if (ip is null)
            {
                ip = nic.GetIPProperties().UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
            }
        }

        if (names.Count == 0)
        {
            return (0, "未找到无线网卡：检查驱动是否安装、是否在 BIOS/设备管理器中被禁用", null);
        }

        string detail = $"找到 {names.Count} 个无线网卡：{string.Join("、", names)}";
        if (up == 0) detail += "；但没有一个处于启用状态（检查飞行模式 / 硬件开关 / 设备管理器）";
        else if (!string.IsNullOrEmpty(ip)) detail += $"；当前 IPv4 = {ip}";

        return (up, detail, ip);
    }

    private static int CountProfiles(string output)
    {
        int count = 0;
        foreach (string rawLine in output.Split(Environment.NewLine))
        {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("所有用户配置文件", StringComparison.Ordinal)
                || line.StartsWith("All User Profile", StringComparison.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count;
    }

    private static (bool, string) CheckConfigWritable()
    {
        try
        {
            string dir = AppContext.BaseDirectory;
            string probe = Path.Combine(dir, ".bodeck-write-test");

            File.WriteAllText(probe, "ok", Encoding.UTF8);
            File.Delete(probe);

            return (true, $"可写：{dir}");
        }
        catch (Exception ex)
        {
            return (false, "不可写：" + ex.Message);
        }
    }

    private static (bool, string) CheckLogsWritable()
    {
        try
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(dir);

            string probe = Path.Combine(dir, ".write-test");
            File.WriteAllText(probe, "ok", Encoding.UTF8);
            File.Delete(probe);

            return (true, dir);
        }
        catch (Exception ex)
        {
            return (false, "不可写：" + ex.Message);
        }
    }

    private static async Task<(CheckState, string)> PingGatewayAsync(string? adapterIp)
    {
        if (string.IsNullOrWhiteSpace(adapterIp))
        {
            return (CheckState.Warn, "当前无线网卡没有 IPv4，无法测试网关");
        }

        string? gateway = null;
        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;

            gateway = nic.GetIPProperties().GatewayAddresses
                .FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();

            if (!string.IsNullOrEmpty(gateway)) break;
        }

        if (string.IsNullOrEmpty(gateway))
        {
            return (CheckState.Warn, "无线网卡未设置默认网关（静态 IP 未配网关时属正常）");
        }

        int ok = 0;
        for (int i = 0; i < 2; i++)
        {
            try
            {
                using var ping = new Ping();
                PingReply reply = await ping.SendPingAsync(gateway, 1000).ConfigureAwait(false);
                if (reply.Status == IPStatus.Success) ok++;
            }
            catch
            {
                // 忽略，按失败计
            }
        }

        return ok > 0
            ? (CheckState.Ok, $"网关 {gateway} 可达（{ok}/2）")
            : (CheckState.Warn, $"网关 {gateway} 不可达（0/2），可能网线/交换机/网段不对");
    }

    private static string FirstLine(string text)
    {
        string[] lines = text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 0 ? lines[0].Trim() : "(无输出)";
    }
}

using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace WifiStationTool;

/// <summary>
/// 网络管理类：封装 netsh 命令执行、WiFi 连接、静态 IP/DNS 设置、网卡枚举、Ping 与端口探测等底层网络操作。
/// 所有方法均为静态方法，可直接通过 <c>NetworkManager.xxx</c> 调用。
/// </summary>
public static class NetworkManager
{
    /// <summary>执行外部命令（netsh/cmd）的最长等待时间，超过即强杀并报错，避免界面永久卡在等待。</summary>
    private const int CommandTimeoutMs = 30_000;

    /// <summary>
    /// 执行一条 CMD 命令（隐藏黑框），并返回命令的标准输出与错误输出合并后的文本。
    /// 默认会先执行 "chcp 65001" 将控制台代码页切换为 UTF-8。
    /// </summary>
    /// <param name="arguments">要执行的命令（不含 "cmd /c" 前缀），例如 "netsh interface show interface"。</param>
    /// <returns>命令输出文本；若执行失败则返回以"执行命令出错"开头的错误描述。</returns>
    public static string RunCmd(string arguments) => RunCmd(arguments, useUtf8CodePage: true);

    /// <summary>
    /// 以「不切换代码页」的方式执行命令（与 netsh wlan show interfaces 的原始输出保持一致）。
    /// 供环境自检复用，确保诊断看到的就是软件实际读到的内容。
    /// </summary>
    internal static string RunCmdRaw(string arguments) => RunCmd(arguments, useUtf8CodePage: false);

    /// <summary>
    /// 执行一条 CMD 命令（隐藏黑框），并可按需决定是否先切换控制台代码页为 UTF-8。
    /// </summary>
    /// <param name="arguments">要执行的命令（不含 "cmd /c" 前缀）。</param>
    /// <param name="useUtf8CodePage">
    /// 是否先执行 "chcp 65001" 将控制台切到 UTF-8 代码页。
    /// 注意：读取 netsh wlan show interfaces 的 SSID 时必须传 false —— 该命令的 SSID 值本身就是 UTF-8，
    /// 一旦切到 65001，netsh 会对其再错误编码一轮（GBK 往返），导致汉字 SSID 变成乱码。
    /// </param>
    /// <returns>命令输出文本；若执行失败则返回以"执行命令出错"开头的错误描述。</returns>
    private static string RunCmd(string arguments, bool useUtf8CodePage)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            // 需要时才切换 UTF-8 代码页；netsh wlan show interfaces 不能切换（见 useUtf8CodePage 说明）
            Arguments = useUtf8CodePage
                ? $"/c chcp 65001 >nul & {arguments}"
                : $"/c {arguments}",
            CreateNoWindow = true,          // 隐藏黑色控制台窗口
            UseShellExecute = false,        // 必须为 false 才能重定向输出
            RedirectStandardOutput = true,  // 重定向标准输出
            RedirectStandardError = true,   // 重定向标准错误
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return string.Empty;
            }

            // 同时异步读取 stdout 与 stderr，避免某一方缓冲区写满导致进程死锁
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();

            // 命令必须带超时：netsh 在 WLAN 服务/驱动异常时可能一直不返回，
            // 没有超时会让"应用配置"永久停在等待状态，只能杀进程
            if (!process.WaitForExit(CommandTimeoutMs))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // 杀不掉也只能放弃，返回超时说明
                }

                AppLog.Warn($"命令超时（{CommandTimeoutMs / 1000} 秒）：{arguments}");
                return $"执行命令超时（{CommandTimeoutMs / 1000} 秒未返回），已强制结束：{arguments}";
            }

            // 同步等待两个异步读取任务完成（GetResult 不会像 await 那样回到 UI 上下文，避免死锁）
            string stdout = stdoutTask.GetAwaiter().GetResult();
            string stderr = stderrTask.GetAwaiter().GetResult();

            // 优先返回标准输出；若标准错误非空则一并拼接，便于排查问题
            return string.IsNullOrWhiteSpace(stderr)
                ? stdout.Trim()
                : (stdout + Environment.NewLine + stderr).Trim();
        }
        catch (Exception ex)
        {
            AppLog.Exception($"执行命令：{arguments}", ex);
            return $"执行命令出错：{ex.Message}";
        }
    }

    /// <summary>
    /// 获取当前已连接的 WiFi 名称（SSID）。
    /// </summary>
    /// <returns>当前 WiFi 名称；未连接或解析失败时返回空字符串。</returns>
    public static string GetCurrentWifiName()
    {
        // 关键：不要切换代码页（chcp 65001）——SSID 值本身就是 UTF-8，切换后 netsh 会再错误编码一轮导致汉字乱码；
        // 此处直接以 UTF-8 读取原始输出即可正确解析 SSID（标签为 GBK 会被解成乱码，但不影响对 "SSID" 行的匹配）。
        string output = RunCmd("netsh wlan show interfaces", useUtf8CodePage: false);

        // 逐行扫描，查找以 "SSID" 开头的行（注意 "BSSID" 以 B 开头，不会被误匹配）
        foreach (string rawLine in output.Split(Environment.NewLine))
        {
            string line = rawLine.Trim();
            if (!line.StartsWith("SSID", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int colonIndex = line.IndexOf(':');
            if (colonIndex >= 0 && colonIndex + 1 < line.Length)
            {
                // 截取冒号后面的内容并去除首尾空白
                return line[(colonIndex + 1)..].Trim();
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 读取指定 WiFi（已保存的 profile）的密码明文。
    /// 需要管理员权限（key=clear）；无权限或 profile 不存在时返回空字符串。
    /// </summary>
    /// <param name="ssid">WiFi 名称（SSID）。</param>
    /// <returns>WiFi 密码明文；读取失败时返回空字符串。</returns>
    public static string GetWifiPassword(string ssid)
    {
        if (string.IsNullOrWhiteSpace(ssid))
        {
            return string.Empty;
        }

        // key=clear 会以明文输出密码（需要管理员权限）
        string output = RunCmd($"netsh wlan show profile name=\"{ssid}\" key=clear");

        foreach (string rawLine in output.Split(Environment.NewLine))
        {
            string line = rawLine.Trim();
            int colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            // 兼容中英文系统的字段名："Key Content" / "关键内容"
            string label = line[..colon].Trim();
            if (label.Equals("Key Content", StringComparison.OrdinalIgnoreCase) || label == "关键内容")
            {
                return line[(colon + 1)..].Trim();
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 获取本机无线网卡（WLAN 接口）的名称，用于写入配置的网口字段。
    /// </summary>
    /// <returns>无线网卡名称（如 "WLAN"）；未找到时返回空字符串。</returns>
    public static string GetWifiAdapterName()
    {
        string? fallback = null;

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211)
            {
                continue;
            }

            // 排除 Wi-Fi Direct 之类的虚拟适配器（名称或描述带 Direct）
            if (nic.Name.Contains("Direct", StringComparison.OrdinalIgnoreCase)
                || nic.Description.Contains("Direct", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // 已启用的无线网卡优先；未启用的（例如 WiFi 被关闭）作为兜底，
            // 避免"当前没连 WiFi"就取不到网卡名，进而把有线网卡的选择写进配置
            if (nic.OperationalStatus == OperationalStatus.Up)
            {
                return nic.Name;
            }

            fallback ??= nic.Name;
        }

        return fallback ?? string.Empty;
    }

    /// <summary>
    /// 连接到指定的 WiFi 网络。若提供了密码，会先为该网络创建 WLAN 配置文件（profile），
    /// 从而支持连接从未连接过的 WiFi；否则直接尝试连接（依赖已保存的 profile）。
    /// </summary>
    /// <param name="ssid">目标 WiFi 名称（SSID）。</param>
    /// <param name="password">WiFi 密码（可为空，为空则只连接已保存的网络）。</param>
    /// <returns>各条 netsh 命令的输出合并文本。</returns>
    public static string ConnectWifi(string ssid, string password)
    {
        if (string.IsNullOrWhiteSpace(ssid))
        {
            return "未指定 WiFi 名称（SSID）。";
        }

        var sb = new StringBuilder();

        // 已经连着目标网络时不再重复关联：netsh wlan connect 对已连接的同名网络
        // 会让系统先断开再重连（约 1–3 秒断网），并重置该 WiFi 的配置文件。
        // 这里直接跳过扫描、写 profile 和连接动作；IP/DNS 仍由后续步骤处理。
        string current = GetCurrentWifiName();
        if (string.Equals(current, ssid, StringComparison.OrdinalIgnoreCase))
        {
            return $"已连接到 WiFi：{ssid}（无需重复连接）";
        }

        // 连接前先主动扫描一次：netsh wlan connect 只依赖系统缓存，
        // 若目标不在范围内（或系统还没扫描过），只能空等超时。
        // 这里用 WlanAPI 主动触发扫描，先把"搜不到"这种情况当场判掉。
        WifiScanner.ScanResult scan = WifiScanner.Scan(targetSsid: ssid);
        if (!scan.AdapterFound)
        {
            return $"未连接 WiFi「{ssid}」：{scan.Error}";
        }

        if (!WifiScanner.Contains(scan, ssid))
        {
            string visible = scan.Ssids.Count == 0
                ? "（当前没有扫描到任何网络）"
                : string.Join("、", scan.Ssids.Take(10)) + (scan.Ssids.Count > 10 ? " 等" : string.Empty);

            return $"未搜索到 WiFi「{ssid}」——该网络可能不在信号范围内。\n当前可见网络：{visible}\n" +
                   "请确认 WiFi 名称是否正确；若该网络是隐藏 SSID，请先在系统 WiFi 列表中手动连接一次。";
        }

        // 提供了密码时，先创建/更新 WLAN 配置文件，否则直接连接会因无 profile 而失败
        if (!string.IsNullOrEmpty(password))
        {
            sb.AppendLine("[创建 WiFi 配置文件]");
            sb.AppendLine(AddWifiProfile(ssid, password));
        }

        // name="..." 必须加引号，防止 SSID 中包含空格时被拆成多个参数
        sb.AppendLine("[连接 WiFi]");
        sb.AppendLine(RunCmd($"netsh wlan connect name=\"{ssid}\""));

        // 关键：netsh wlan connect 是异步的，命令会立刻返回"成功"，真实连接在后台进行。
        // 因此这里轮询确认是否真的连上了目标网络，避免给用户"成功"假象。
        sb.AppendLine("[等待连接建立]");
        bool connected = WaitForWifiConnected(ssid, 15);
        sb.AppendLine(connected
            ? $"已成功连接到 WiFi：{ssid}"
            : $"连接失败：等待 15 秒后仍未连上 WiFi“{ssid}”。该网络已扫描到，请确认密码是否正确。");

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 等待并确认已连接到指定 WiFi（轮询当前 WiFi 名称，直到与目标 SSID 一致或超时）。
    /// </summary>
    /// <param name="ssid">目标 WiFi 名称（SSID）。</param>
    /// <param name="timeoutSeconds">最长等待秒数。</param>
    /// <returns>在超时前连上目标 WiFi 返回 true，否则返回 false。</returns>
    public static bool WaitForWifiConnected(string ssid, int timeoutSeconds)
    {
        for (int i = 0; i < timeoutSeconds; i++)
        {
            // 每秒检查一次；未连接时 GetCurrentWifiName() 返回空串，连上后才返回对应 SSID
            Thread.Sleep(1000);
            if (string.Equals(GetCurrentWifiName(), ssid, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 为指定 WiFi 创建一个 WLAN 配置文件（profile），用于支持连接从未连接过的网络。
    /// 内部会生成一个临时的 XML 配置文件，执行 netsh wlan add profile 后立即删除临时文件。
    /// </summary>
    /// <param name="ssid">WiFi 名称（SSID）。</param>
    /// <param name="password">WiFi 密码。</param>
    /// <returns>netsh wlan add profile 命令的输出文本。</returns>
    private static string AddWifiProfile(string ssid, string password)
    {
        string xml = BuildWifiProfileXml(ssid, password);
        // 用随机文件名避免并发冲突
        string tempFile = Path.Combine(Path.GetTempPath(), $"wifi_{Guid.NewGuid():N}.xml");

        try
        {
            // 以 UTF-8 无 BOM 写入临时 XML 文件
            File.WriteAllText(tempFile, xml, new UTF8Encoding(false));
            return RunCmd($"netsh wlan add profile filename=\"{tempFile}\" user=all");
        }
        finally
        {
            // 无论成功与否都清理临时文件
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    /// <summary>
    /// 生成 WPA2-PSK 类型的 WLAN 配置文件 XML 文本。
    /// </summary>
    /// <param name="ssid">WiFi 名称（SSID）。</param>
    /// <param name="password">WiFi 密码。</param>
    /// <returns>WLAN profile 的 XML 字符串。</returns>
    private static string BuildWifiProfileXml(string ssid, string password)
    {
        // 对 SSID 和密码做 XML 转义，防止其中的 & < > " ' 破坏 XML 结构
        string escapedSsid = System.Security.SecurityElement.Escape(ssid);
        string escapedPassword = System.Security.SecurityElement.Escape(password);

        // 关键：<SSID> 必须用 <hex>（SSID 的 UTF-8 字节十六进制）而不是 <name>。
        // Windows 解析 <SSID><name> 时会用系统 ANSI 代码页（中文系统为 GBK）把字符串转成 SSID 字节，
        // 而手机/路由器实际广播的 SSID 字节是 UTF-8，二者不一致会导致中文 SSID 永远匹配不上、无法连接。
        // （这正是"用乱码 SSID 反而能连上"的原因：乱码经 GBK 转换后恰好还原成正确的 UTF-8 字节。）
        string ssidHex = Convert.ToHexString(Encoding.UTF8.GetBytes(ssid));

        // 使用 C# 原始字符串字面量（"""）保留 XML 的可读格式
        return $"""
            <?xml version="1.0"?>
            <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
                <name>{escapedSsid}</name>
                <SSIDConfig>
                    <SSID>
                        <hex>{ssidHex}</hex>
                    </SSID>
                </SSIDConfig>
                <connectionType>ESS</connectionType>
                <connectionMode>manual</connectionMode>
                <MSM>
                    <security>
                        <authEncryption>
                            <authentication>WPA2PSK</authentication>
                            <encryption>AES</encryption>
                            <useOneX>false</useOneX>
                        </authEncryption>
                        <sharedKey>
                            <keyType>passPhrase</keyType>
                            <protected>false</protected>
                            <keyMaterial>{escapedPassword}</keyMaterial>
                        </sharedKey>
                    </security>
                </MSM>
            </WLANProfile>
            """;
    }

    /// <summary>
    /// 为指定网卡设置静态 IP 地址、子网掩码、网关以及 DNS 服务器。
    /// </summary>
    /// <param name="adapterName">网卡名称（与 netsh 中的接口名一致）。</param>
    /// <param name="ip">静态 IP 地址。</param>
    /// <param name="mask">子网掩码。</param>
    /// <param name="gateway">默认网关（可为空，为空则不设置网关）。</param>
    /// <param name="dns1">首选 DNS 服务器（可为空）。</param>
    /// <param name="dns2">备用 DNS 服务器（可为空）。</param>
    /// <returns>各条 netsh 命令的输出合并文本。</returns>
    public static string SetStaticIp(string adapterName, string ip, string mask, string gateway, string dns1, string dns2)
    {
        var sb = new StringBuilder();

        // 设置 IP 地址与掩码；网关为空时省略网关参数，避免命令报错
        string addressCmd = string.IsNullOrWhiteSpace(gateway)
            ? $"netsh interface ip set address name=\"{adapterName}\" static {ip} {mask}"
            : $"netsh interface ip set address name=\"{adapterName}\" static {ip} {mask} {gateway}";
        string addressResult = RunCmd(addressCmd);
        // netsh 命令成功时通常不输出内容，此处转换为可读提示
        sb.AppendLine(string.IsNullOrWhiteSpace(addressResult)
            ? $"已将“{adapterName}”的 IP 地址设置为 {ip} / {mask}。"
            : addressResult);

        // 设置首选 DNS
        if (!string.IsNullOrWhiteSpace(dns1))
        {
            string dns1Result = RunCmd($"netsh interface ip set dns name=\"{adapterName}\" static {dns1}");
            sb.AppendLine(string.IsNullOrWhiteSpace(dns1Result)
                ? $"已将“{adapterName}”的首选 DNS 设置为 {dns1}。"
                : dns1Result);
        }

        // 设置备用 DNS（使用 add 并指定 index=2）
        if (!string.IsNullOrWhiteSpace(dns2))
        {
            string dns2Result = RunCmd($"netsh interface ip add dns name=\"{adapterName}\" {dns2} index=2");
            sb.AppendLine(string.IsNullOrWhiteSpace(dns2Result)
                ? $"已将“{adapterName}”的备用 DNS 设置为 {dns2}。"
                : dns2Result);
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 将指定网卡的 IP 与 DNS 恢复为自动获取（DHCP）。用于"回滚 IP"。
    /// </summary>
    /// <param name="adapterName">网卡名称。</param>
    /// <returns>netsh 命令输出文本。</returns>
    public static string SetDhcp(string adapterName)
    {
        var sb = new StringBuilder();
        string addressResult = RunCmd($"netsh interface ip set address name=\"{adapterName}\" dhcp");
        string dnsResult = RunCmd($"netsh interface ip set dns name=\"{adapterName}\" dhcp");

        // netsh 命令成功时通常不输出内容，此处转换为可读提示
        sb.AppendLine(string.IsNullOrWhiteSpace(addressResult)
            ? $"已将“{adapterName}”的 IP 地址设置为自动获取。"
            : addressResult);
        sb.AppendLine(string.IsNullOrWhiteSpace(dnsResult)
            ? $"已将“{adapterName}”的 DNS 设置为自动获取。"
            : dnsResult);

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 获取本机所有物理网卡名称列表。通过 netsh 只保留"专用"（Dedicated）类型的真实网络连接，
    /// 天然排除环回、隧道、虚拟适配器等非物理接口，与 Windows「网络连接」面板中能看到的一致。
    /// </summary>
    /// <returns>网卡名称列表（与 netsh 中的接口名一致）。</returns>
    public static List<string> GetAdapters()
    {
        var result = new List<string>();
        string output = RunCmd("netsh interface show interface");

        // 按行解析 netsh 输出
        foreach (string rawLine in output.Split('\n'))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            // 只处理"类型"为"专用"（Dedicated）的物理网卡行；
            // 表头、分隔线以及"环回""隧道"等虚拟接口行都会被跳过
            int nameStart;
            if (line.Contains("专用"))
            {
                nameStart = line.IndexOf("专用", StringComparison.Ordinal) + "专用".Length;
            }
            else if (line.Contains("Dedicated", StringComparison.OrdinalIgnoreCase))
            {
                nameStart = line.IndexOf("Dedicated", StringComparison.OrdinalIgnoreCase) + "Dedicated".Length;
            }
            else
            {
                continue;
            }

            // 接口名称是"类型"之后的内容（如 "以太网 4"、"WLAN"，可能含空格），截取到行尾并去首尾空白
            string name = line[nameStart..].Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            // 按接口名去重
            if (result.Contains(name))
            {
                continue;
            }

            // 通过网卡描述排除虚拟网卡（netsh 会把 Siemens PLCSIM 等虚拟网卡也标记为"专用"）
            if (IsVirtualAdapter(name))
            {
                continue;
            }

            result.Add(name);
        }

        return result;
    }

    /// <summary>
    /// 判断指定接口名对应的网卡是否为虚拟网卡（通过网卡描述关键字识别）。
    /// </summary>
    /// <param name="adapterName">网卡接口名（与 netsh 中的接口名一致）。</param>
    /// <returns>是虚拟网卡返回 true，否则返回 false。</returns>
    private static bool IsVirtualAdapter(string adapterName)
    {
        // 虚拟网卡常见的描述关键字
        string[] virtualKeywords =
        {
            "virtual", "plcsim", "vmware", "virtualbox", "hyper-v", "wsl",
            "bluetooth", "vpn", "tap", "tun", "wireguard", "zerotier", "pseudo", "npcap",
        };

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (!string.Equals(nic.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string description = nic.Description;
            foreach (string keyword in virtualKeywords)
            {
                if (description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>自动私有地址（APIPA）前缀，形如 169.254.x.x 的地址不代表有效联网。</summary>
    private const string ApipaPrefix = "169.254";

    /// <summary>
    /// 获取指定网卡当前生效的 IPv4 地址。
    /// </summary>
    /// <param name="adapterName">网卡接口名（与 netsh / 「网络连接」面板中显示的名称一致，大小写不敏感）。</param>
    /// <returns>该网卡首个有效 IPv4 地址（已排除回环与 APIPA 地址）；网卡不存在或未分配有效 IPv4 时返回空字符串。</returns>
    public static string GetAdapterIPv4(string adapterName)
    {
        if (string.IsNullOrWhiteSpace(adapterName))
        {
            return string.Empty;
        }

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            // 按接口名匹配（大小写不敏感），未命中的网卡跳过
            if (!string.Equals(nic.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // 取该网卡第一个非回环、非 APIPA 的 IPv4 地址
            UnicastIPAddressInformation? ipv4 = nic.GetIPProperties().UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork
                    && !IPAddress.IsLoopback(a.Address)
                    && !a.Address.ToString().StartsWith(ApipaPrefix, StringComparison.Ordinal));
            return ipv4?.Address.ToString() ?? string.Empty;
        }

        return string.Empty;
    }

    /// <summary>
    /// 异步 Ping 指定的 IP 地址。
    /// </summary>
    /// <param name="ip">目标 IP 地址。</param>
    /// <returns>往返延迟（毫秒）；失败或超时返回 -1。</returns>
    public static async Task<long> PingAsync(string ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return -1;
        }

        try
        {
            using var ping = new Ping();
            // 3 秒超时，避免长时间卡住界面
            PingReply reply = await ping.SendPingAsync(ip, 3000);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : -1;
        }
        catch
        {
            // 捕获所有网络异常（如 IP 非法、网络不可达），统一返回 -1 表示失败
            return -1;
        }
    }

    /// <summary>
    /// 异步检测指定主机的 TCP 端口是否开放（例如用于探测 RDP 的 3389 端口）。
    /// </summary>
    /// <param name="ip">目标主机 IP 或域名。</param>
    /// <param name="port">目标端口号。</param>
    /// <returns>端口连通返回 true；否则返回 false。</returns>
    public static async Task<bool> TcpTestAsync(string ip, int port)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return false;
        }

        try
        {
            using var client = new TcpClient();
            // 3 秒超时，连接失败会抛出异常，由下方 catch 捕获
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await client.ConnectAsync(ip, port, cts.Token);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

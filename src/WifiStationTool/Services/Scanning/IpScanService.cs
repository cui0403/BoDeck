using System.Net.NetworkInformation;

namespace WifiStationTool;

/// <summary>
/// IP 占用扫描服务：两阶段探测。
/// <para>阶段一：Ping 全网段（超时短、并发 4、限速），先把"能 Ping 通"的设备全部找出来；</para>
/// <para>阶段二（可选）：只对"Ping 不通且 ARP 表里没有"的地址主动发 ARP，
/// 并发更高、不额外限速——避免给每个空地址都付一次 ARP 超时，从而显著提速。</para>
/// <para>全程只读，不修改任何网络配置；可通过 CancellationToken 随时停止。</para>
/// </summary>
internal sealed class IpScanService
{
    /// <summary>Ping 阶段的并发硬上限。</summary>
    public const int HardMaxConcurrency = 4;

    /// <summary>ARP 补查阶段的并发上限（ARP 是二层小报文，可以更密）。</summary>
    public const int ArpConcurrency = 16;

    /// <summary>重试阶段的并发（降低到一半，减少无线环境下的广播丢包）。</summary>
    public const int ArpRetryConcurrency = 8;

    /// <summary>
    /// 阶段一结束到 ARP 补查之间的等待（毫秒）。
    /// <para>ICMP 失败会在邻居缓存里留下"未完成"条目，这段时间内 SendARP 会直接失败，
    /// 等一会儿再查能明显提高首次扫描的命中率。</para>
    /// </summary>
    public const int ArpSettleDelayMs = 700;

    /// <summary>两轮 ARP 补查之间的间隔（毫秒）。</summary>
    public const int ArpRetryDelayMs = 400;

    /// <summary>SendARP 返回"网络上找不到该名字"（目标设备确实不在线）。</summary>
    public const uint ArpNoSuchHost = 67;

    /// <summary>相邻探测最小间隔的硬下限（毫秒）。</summary>
    public const int HardMinIntervalMs = 50;

    /// <summary>
    /// 执行扫描。
    /// </summary>
    /// <param name="options">扫描参数。</param>
    /// <param name="progress">进度回调。</param>
    /// <param name="token">取消令牌。</param>
    /// <returns>按 IP 数值升序排序的结果列表。</returns>
    public async Task<IReadOnlyList<IpScanResult>> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken token)
    {
        int concurrency = Math.Clamp(options.MaxConcurrency, 1, HardMaxConcurrency);
        int interval = Math.Max(options.MinIntervalMs, HardMinIntervalMs);
        int timeout = Math.Clamp(options.TimeoutMs, 200, 2000);

        // 一次性读取本机 ARP 表（不发包、零成本）
        Dictionary<string, string> arpTable = options.UseArp
            ? IphlpapiNative.ReadArpTable(options.InterfaceIndex)
            : new Dictionary<string, string>();

        var results = new List<IpScanResult>(options.Addresses.Count);
        var tasks = new List<Task>(options.Addresses.Count);
        var gate = new object();

        int completed = 0;
        int total = options.Addresses.Count;
        long lastStart = 0;

        var semaphore = new SemaphoreSlim(concurrency, concurrency);

        foreach (string ip in options.Addresses)
        {
            token.ThrowIfCancellationRequested();

            // 限速：保证相邻两次 Ping 的启动间隔不小于 interval
            long now = Environment.TickCount64;
            long wait = interval - (now - lastStart);
            if (wait > 0)
            {
                await Task.Delay((int)wait, token).ConfigureAwait(true);
            }

            lastStart = Environment.TickCount64;

            await semaphore.WaitAsync(token).ConfigureAwait(true);

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    IpScanResult result = await PingProbeAsync(ip, options.UseArp, arpTable, timeout, token).ConfigureAwait(false);

                    lock (gate)
                    {
                        results.Add(result);
                        completed++;
                        progress?.Report(new ScanProgress
                        {
                            Completed = completed,
                            Total = total,
                            Last = result,
                            Phase = "Ping 扫描",
                        });
                    }
                }
                finally
                {
                    try
                    {
                        semaphore.Release();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 取消扫描时信号量可能已释放，忽略即可
                    }
                }
            }, token));
        }

        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 取消时等待已启动的任务走完 finally，再释放信号量
            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(true);
            }
            catch
            {
                // 忽略
            }
        }
        finally
        {
            semaphore.Dispose();
        }

        // 阶段二：只对"无响应且 ARP 表里没有"的地址做主动 ARP 查询。
        // 为什么先等一会儿：阶段一的 ICMP 会顺带触发 ARP 解析，未应答的地址会在
        // Windows 邻居缓存里留下"未完成"条目，此时紧跟的 SendARP 往往直接返回失败
        // （不重发 ARP 请求）。等 700 ms 让缓存落定，能显著提高首次扫描的命中率。
        if (options.UseArp)
        {
            var arpErrors = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            List<string> pending = CollectArpCandidates(results, arpTable);

            if (pending.Count > 0)
            {
                await Task.Delay(ArpSettleDelayMs, token).ConfigureAwait(true);
                await FillByArpAsync(results, pending, options, progress, token, arpErrors, ArpConcurrency, "ARP 补查")
                    .ConfigureAwait(true);

                // SendARP 有时返回失败、但条目其实已经写进邻居表，补读一次表能把这类地址捞回来
                MergeArpTable(results, options.InterfaceIndex);

                // 只重试"可能是瞬时失败"的地址：
                // 错误码 67（ERROR_BAD_NET_NAME）表示真的没这号设备，SendARP 会整整等 3.17 秒，
                // 对这类地址重试纯属浪费时间，直接跳过。
                List<string> retry = results
                    .Where(r => r.State == IpState.NoResponse
                                && string.IsNullOrEmpty(r.Mac)
                                && arpErrors.TryGetValue(r.IpAddress, out uint code)
                                && code != 0
                                && code != ArpNoSuchHost)
                    .Select(r => r.IpAddress)
                    .ToList();

                if (retry.Count > 0)
                {
                    await Task.Delay(ArpRetryDelayMs, token).ConfigureAwait(true);
                    await FillByArpAsync(results, retry, options, progress, token, arpErrors, ArpRetryConcurrency, "ARP 重试")
                        .ConfigureAwait(true);

                    MergeArpTable(results, options.InterfaceIndex);
                }
            }
        }

        MarkDuplicateMacs(results);

        return results
            .OrderBy(r => IpToValue(r.IpAddress))
            .ToList();
    }

    /// <summary>
    /// 阶段二：对指定地址并发做 SendARP，命中则把结果升级为"占用"。
    /// </summary>
    private static async Task FillByArpAsync(
        List<IpScanResult> results,
        IReadOnlyList<string> pending,
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken token,
        Dictionary<string, uint> arpErrors,
        int concurrency,
        string phaseLabel)
    {
        int done = 0;
        int total = pending.Count;
        var gate = new object();

        var semaphore = new SemaphoreSlim(concurrency, concurrency);

        var tasks = new List<Task>(pending.Count);

        foreach (string ip in pending)
        {
            token.ThrowIfCancellationRequested();
            await semaphore.WaitAsync(token).ConfigureAwait(true);

            tasks.Add(Task.Run(() =>
            {
                try
                {
                    string mac = IphlpapiNative.QueryMac(ip, options.SourceIp, out uint arpError);

                    lock (gate)
                    {
                        arpErrors[ip] = arpError;

                        IpScanResult? updated = null;
                        int index = results.FindIndex(r => r.IpAddress == ip);

                        if (mac.Length > 0 && index >= 0)
                        {
                            IpScanResult old = results[index];
                            updated = new IpScanResult
                            {
                                IpAddress = ip,
                                State = IpState.InUse,
                                Confidence = 70,
                                LatencyMs = old.LatencyMs,
                                Mac = mac,
                                Vendor = OuiVendorLookup.Lookup(mac),
                                Evidence = "ARP",
                            };

                            results[index] = updated;
                        }
                        else if (index >= 0 && mac.Length == 0)
                        {
                            // 没取到 MAC：把 SendARP 的失败原因留在界面上，便于判断是
                            // "设备确实不在"还是"探测被挡/超时"，避免只显示一个破折号
                            results[index] = new IpScanResult
                            {
                                IpAddress = ip,
                                State = results[index].State,
                                Confidence = results[index].Confidence,
                                LatencyMs = results[index].LatencyMs,
                                Mac = string.Empty,
                                Vendor = string.Empty,
                                Evidence = DescribeArpFailure(arpError),
                            };
                        }

                        // 无论是否命中都要上报：否则界面在 ARP 阶段完全没有反馈，看起来像卡死。
                        // Completed/Total 只反映"本阶段"的进度：阶段二从 0 重新开始计数，
                        // 界面检测到 Total 变化后会清空进度条，从头走一遍。
                        done++;
                        progress?.Report(new ScanProgress
                        {
                            Completed = done,
                            Total = total,
                            Last = updated,
                            Phase = $"{phaseLabel} {done}/{total}",
                        });
                    }
                }
                finally
                {
                    try
                    {
                        semaphore.Release();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 取消扫描时信号量可能已释放，忽略即可
                    }
                }
            }, token));
        }

        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 取消时等待已启动的任务走完 finally，再释放信号量
            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(true);
            }
            catch
            {
                // 忽略
            }
        }
        finally
        {
            semaphore.Dispose();
        }
    }

    /// <summary>
    /// 收集"需要做 ARP 补查"的地址：无响应、没拿到 MAC、且阶段一的旧快照里也没有。
    /// </summary>
    private static List<string> CollectArpCandidates(List<IpScanResult> results, Dictionary<string, string> arpTable) =>
        results
            .Where(r => r.State == IpState.NoResponse && string.IsNullOrEmpty(r.Mac) && !arpTable.ContainsKey(r.IpAddress))
            .Select(r => r.IpAddress)
            .ToList();

    /// <summary>
    /// 重新读取邻居表，把"SendARP 失败但表里已有"的条目补进结果。
    /// </summary>
    private static void MergeArpTable(List<IpScanResult> results, int interfaceIndex)
    {
        Dictionary<string, string> fresh;
        try
        {
            fresh = IphlpapiNative.ReadArpTable(interfaceIndex);
        }
        catch
        {
            return;
        }

        if (fresh.Count == 0)
        {
            return;
        }

        for (int i = 0; i < results.Count; i++)
        {
            IpScanResult item = results[i];
            if (!string.IsNullOrEmpty(item.Mac))
            {
                continue;
            }

            if (!fresh.TryGetValue(item.IpAddress, out string? mac) || string.IsNullOrEmpty(mac))
            {
                continue;
            }

            results[i] = new IpScanResult
            {
                IpAddress = item.IpAddress,
                State = IpState.InUse,
                Confidence = 70,
                LatencyMs = item.LatencyMs,
                Mac = mac,
                Vendor = OuiVendorLookup.Lookup(mac),
                Evidence = "ARP表",
            };
        }
    }

    /// <summary>把 SendARP 的失败码翻译成可读文案。</summary>
    private static string DescribeArpFailure(uint error) => error switch
    {
        0 => "—",
        31 => "ARP 无应答",        // ERROR_GEN_FAILURE
        67 => "未发现设备",        // ERROR_BAD_NET_NAME：设备不在线或不在同一广播域
        50 => "ARP 不支持",        // ERROR_NOT_SUPPORTED：目标不在本网段
        57 => "网卡已断开",        // ERROR_ADAP_HDW_ERR
        87 => "参数无效",          // ERROR_INVALID_PARAMETER
        121 => "等待超时",         // ERROR_SEM_TIMEOUT
        1236 => "网络已断开",      // ERROR_CONNECTION_ABORTED
        1231 => "网络不可达",      // ERROR_NETWORK_UNREACHABLE
        _ => $"ARP 失败({error})",
    };

    /// <summary>
    /// 阶段一：Ping 单个地址；若 ARP 表里已有该地址的 MAC，直接一并带上（不发包）。
    /// </summary>
    private static async Task<IpScanResult> PingProbeAsync(
        string ip,
        bool useArp,
        Dictionary<string, string> arpTable,
        int timeoutMs,
        CancellationToken token)
    {
        long latency = -1;
        try
        {
            using var ping = new Ping();
            PingReply reply = await ping.SendPingAsync(ip, timeoutMs).ConfigureAwait(false);
            if (reply.Status == IPStatus.Success)
            {
                latency = reply.RoundtripTime;
            }
        }
        catch
        {
            // 探测失败按"无响应"处理
        }

        token.ThrowIfCancellationRequested();

        bool pingHit = latency >= 0;

        string mac = string.Empty;
        string source = string.Empty;

        if (useArp && arpTable.TryGetValue(ip, out string? cached) && !string.IsNullOrEmpty(cached))
        {
            mac = cached;
            source = "ARP表";
        }

        bool arpHit = mac.Length > 0;

        IpState state;
        int confidence;
        string evidence;

        if (arpHit && pingHit)
        {
            state = IpState.InUse;
            confidence = 90;
            evidence = "ARP表+Ping";
        }
        else if (arpHit)
        {
            state = IpState.InUse;
            confidence = 65;
            evidence = "ARP表";
        }
        else if (pingHit)
        {
            state = IpState.InUse;
            confidence = 60;
            evidence = "Ping";
        }
        else
        {
            state = IpState.NoResponse;
            confidence = 10;
            evidence = "—";
        }

        return new IpScanResult
        {
            IpAddress = ip,
            State = state,
            Confidence = confidence,
            LatencyMs = latency,
            Mac = mac,
            Vendor = arpHit ? OuiVendorLookup.Lookup(mac) : string.Empty,
            Evidence = evidence,
        };
    }

    /// <summary>
    /// 同一 MAC 出现在多个 IP 上 → 标记为冲突（可能是 IP 冲突或 ARP 异常）。
    /// </summary>
    private static void MarkDuplicateMacs(List<IpScanResult> results)
    {
        HashSet<string> duplicated = results
            .Where(r => !string.IsNullOrEmpty(r.Mac))
            .GroupBy(r => r.Mac, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (duplicated.Count == 0)
        {
            return;
        }

        for (int i = 0; i < results.Count; i++)
        {
            IpScanResult r = results[i];
            if (!string.IsNullOrEmpty(r.Mac) && duplicated.Contains(r.Mac))
            {
                results[i] = new IpScanResult
                {
                    IpAddress = r.IpAddress,
                    State = IpState.Conflict,
                    Confidence = r.Confidence,
                    LatencyMs = r.LatencyMs,
                    Mac = r.Mac,
                    Vendor = r.Vendor,
                    Evidence = "MAC 重复",
                };
            }
        }
    }

    private static uint IpToValue(string ip)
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
}

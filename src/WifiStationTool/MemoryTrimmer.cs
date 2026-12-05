using System.Runtime.InteropServices;

namespace WifiStationTool;

/// <summary>
/// 内存回收辅助：把工作集归还给操作系统（任务管理器里"内存"数字会明显下降）。
/// 不是修复泄漏，而是让长期运行的工控机不被闲置缓存占着物理内存。
/// </summary>
internal static class MemoryTrimmer
{
    [DllImport("psapi.dll")]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    /// <summary>
    /// 强制回收托管内存并归还工作集。仅应在"离开耗时页面"这类低频时机调用。
    /// </summary>
    private static DateTime _lastTrim = DateTime.MinValue;

    /// <summary>距上次回收太近就跳过，避免频繁 GC 拖慢界面。</summary>
    public static void Trim(int minIntervalMs = 2500)
    {
        if ((DateTime.UtcNow - _lastTrim).TotalMilliseconds < minIntervalMs)
        {
            return;
        }

        _lastTrim = DateTime.UtcNow;

        try
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);

            EmptyWorkingSet(GetCurrentProcess());
        }
        catch
        {
            // 回收失败不影响功能
        }
    }
}

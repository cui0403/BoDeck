using System.Text;

namespace WifiStationTool;

/// <summary>
/// 轻量日志：写到 exe 同目录的 logs\app-yyyyMMdd.log。
/// <para>单个文件超过 <see cref="MaxFileBytes"/> 自动滚动，最多保留 <see cref="MaxFiles"/> 个。
/// 写日志本身不允许抛异常，任何失败都静默忽略，绝不能影响主流程。</para>
/// </summary>
internal static class AppLog
{
    private const long MaxFileBytes = 1024 * 1024;
    private const int MaxFiles = 5;

    private static readonly object Gate = new();

    /// <summary>日志目录（exe 同级的 logs 文件夹）。</summary>
    public static string Directory => Path.Combine(AppContext.BaseDirectory, "logs");

    /// <summary>当天日志文件路径。</summary>
    public static string CurrentFile => Path.Combine(Directory, $"app-{DateTime.Now:yyyyMMdd}.log");

    /// <summary>写一条信息日志。</summary>
    /// <param name="message">内容。</param>
    public static void Info(string message) => Write("INFO", message);

    /// <summary>写一条警告日志。</summary>
    /// <param name="message">内容。</param>
    public static void Warn(string message) => Write("WARN", message);

    /// <summary>写一条错误日志。</summary>
    /// <param name="message">内容。</param>
    public static void Error(string message) => Write("ERROR", message);

    /// <summary>记录一次异常（含完整堆栈）。</summary>
    /// <param name="context">发生位置/正在执行的操作，便于定位。</param>
    /// <param name="ex">异常对象。</param>
    public static void Exception(string context, Exception ex)
    {
        Write("ERROR", $"【{context}】{ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex}");
    }

    /// <summary>写入日志（内部统一加时间戳与滚动处理）。</summary>
    /// <param name="level">级别。</param>
    /// <param name="message">内容。</param>
    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                System.IO.Directory.CreateDirectory(Directory);
                RollIfNeeded();

                string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(CurrentFile, line, new UTF8Encoding(false));
            }
        }
        catch
        {
            // 日志失败不能影响程序本身
        }
    }

    /// <summary>当前文件超过上限时，把它改名归档并清理超量文件。</summary>
    private static void RollIfNeeded()
    {
        string current = CurrentFile;
        if (!File.Exists(current))
        {
            return;
        }

        var info = new FileInfo(current);
        if (info.Length < MaxFileBytes)
        {
            return;
        }

        string archived = Path.Combine(Directory, $"app-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        try
        {
            File.Move(current, archived);
        }
        catch
        {
            return;
        }

        try
        {
            foreach (var old in System.IO.Directory
                         .GetFiles(Directory, "app-*.log")
                         .OrderByDescending(File.GetLastWriteTime)
                         .Skip(MaxFiles))
            {
                File.Delete(old);
            }
        }
        catch
        {
            // 清理失败忽略
        }
    }
}

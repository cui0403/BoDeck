using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WifiStationTool
{
    internal static class Program
    {
        /// <summary>
        /// 单实例互斥体名。用 Local\ 前缀：每个登录会话允许一个实例，
        /// 多人共用一台调试机时不会互相踢掉。
        /// </summary>
        private const string SingleInstanceMutexName = @"Local\BoDeck.SingleInstance";

        /// <summary>激活已有实例时最多重试几次（第一次可能还在创建窗口）。</summary>
        private const int ActivateRetryCount = 5;

        /// <summary>每次重试的间隔（毫秒）。</summary>
        private const int ActivateRetryDelayMs = 200;

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 单实例检查：已经有实例在跑时，把那个窗口叫到前台，然后本进程退出。
            // Mutex 由 using 释放；进程异常结束时系统会自动回收，不会残留。
            using var mutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);

            if (!isFirstInstance)
            {
                ActivateExistingInstance();
                return;
            }

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // 先确定主题：设计器代码在构造控件时就会读取主题色，
            // 因此必须在创建任何窗体之前设置。
            Theme.SetMode(ConfigStore.PeekThemeMode(), persist: false);

            // 全局异常捕获：任何未处理异常都写日志，必要时提示用户日志位置
            InstallCrashHandlers();

            AppLog.Info($"===== 启动 v{AppInfo.Version} / {Environment.OSVersion.VersionString} / 管理员={IsElevated()} =====");

            try
            {
                Application.Run(new Form1());
                AppLog.Info("===== 正常退出 =====");
            }
            catch (Exception ex)
            {
                AppLog.Exception("主循环", ex);
                MessageBox.Show(
                    "程序遇到未处理的错误，已记录到日志：\n" + AppLog.CurrentFile + "\n\n" + ex.Message,
                    "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
            finally
            {
                AppLog.Info("===== 进程结束 =====");
            }
        }

        /// <summary>
        /// 安装全局异常捕获：UI 线程、后台线程、未观察的 Task 异常都写日志。
        /// </summary>
        private static void InstallCrashHandlers()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            Application.ThreadException += (_, e) =>
            {
                AppLog.Exception("UI 线程未处理异常", e.Exception);
                MessageBox.Show(
                    "界面线程出现异常，已记录到日志：\n" + AppLog.CurrentFile + "\n\n" + e.Exception.Message,
                    "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    AppLog.Exception($"后台线程未处理异常（IsTerminating={e.IsTerminating}）", ex);
                }
                else
                {
                    AppLog.Error($"非异常对象崩溃：{e.ExceptionObject}");
                }
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                AppLog.Exception("未观察的 Task 异常", e.Exception);
                e.SetObserved();
            };
        }

        /// <summary>当前进程是否以管理员身份运行（写日志时便于判断权限相关问题）。</summary>
        private static bool IsElevated()
        {
            try
            {
                using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 把已经在运行的实例的窗口还原并置前。
        /// <para>找不到窗口时（比如第一个实例还在启动）会短暂重试，最终仍找不到就安静退出。</para>
        /// </summary>
        private static void ActivateExistingInstance()
        {
            for (int attempt = 0; attempt < ActivateRetryCount; attempt++)
            {
                if (TryActivateExistingWindow())
                {
                    return;
                }

                Thread.Sleep(ActivateRetryDelayMs);
            }
        }

        /// <summary>
        /// 尝试激活一个已在运行的实例窗口。
        /// </summary>
        /// <returns>找到并激活成功返回 true。</returns>
        private static bool TryActivateExistingWindow()
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName);
            }
            catch
            {
                return false;
            }

            foreach (Process process in processes)
            {
                try
                {
                    if (process.Id == Environment.ProcessId)
                    {
                        continue;
                    }

                    IntPtr handle = process.MainWindowHandle;
                    if (handle == IntPtr.Zero)
                    {
                        continue;
                    }

                    // 先允许对方抢占前台，再还原、置前（否则会被 Windows 前台锁拦住）
                    _ = AllowSetForegroundWindow(process.Id);
                    _ = ShowWindowAsync(handle, SwRestore);
                    _ = SetForegroundWindow(handle);
                    return true;
                }
                catch
                {
                    // 权限不足或进程已退出：继续找下一个
                }
                finally
                {
                    process.Dispose();
                }
            }

            return false;
        }

        private const int SwRestore = 9;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllowSetForegroundWindow(int dwProcessId);
    }
}

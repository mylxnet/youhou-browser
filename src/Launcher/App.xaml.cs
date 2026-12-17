using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using YouhouApp.Interop;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class App : Application
    {
        private const string MainWindowTitle = "优猴浏览器";
        public const string MutexName = @"Local\YouhouApp.Browser";
        private Mutex _mutex;
        private bool _ownsMutex;
        private LogService _log;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnDispatcherUnhandledException;

            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            if (!createdNew)
            {
                _mutex.Dispose();
                _mutex = null;
                NativeMethods.ActivateWindow(MainWindowTitle);
                Shutdown();
                return;
            }
            _ownsMutex = true;

            AppPaths paths;
            try
            {
                paths = PathService.Resolve();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, MainWindowTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
                return;
            }

            try
            {
                StartLauncher(paths);
            }
            catch (Exception ex)
            {
                ReportStartupFailure(ex);
            }
        }

        private void StartLauncher(AppPaths paths)
        {
            var log = new LogService(paths);
            _log = log;
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var error = args.ExceptionObject as Exception;
                log.Error("后台未处理异常：" + (error != null ? error.ToString() : args.ExceptionObject.ToString()));
            };

            log.Info("启动器启动 " + PathService.VersionText);
            log.Info("便携数据目录：" + paths.Root);
            log.Info("数据目录：" + paths.DataDir);
            if (paths.HasKernel)
            {
                log.Info("内核已就绪：" + paths.ChromiumExe);
                KernelSecurityService.EnsureReadable(paths, log);
            }
            else
            {
                log.Warn("未找到 chromium\\chromium.exe，内核尚未安装");
            }

            var window = new MainWindow(paths, log) { Title = MainWindowTitle };
            MainWindow = window;
            window.Show();
            log.Info("启动检查完成");
        }

        private void ReportStartupFailure(Exception ex)
        {
            if (_log != null)
            {
                _log.Error("启动失败：" + ex);
            }
            try
            {
                MessageBox.Show(
                    BuildStartupFailureMessage(ex),
                    MainWindowTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
            }
            Shutdown(1);
        }

        public static string BuildStartupFailureMessage(Exception ex)
        {
            string detail = ex == null ? string.Empty : ex.Message;
            if (ex is FileNotFoundException || ex is FileLoadException ||
                ex is BadImageFormatException || ex is DirectoryNotFoundException)
            {
                return "启动失败：缺少运行文件，程序可能没有完整解压。\n\n" +
                       "请先把整个压缩包完整解压到普通文件夹，再运行解压目录中的 YouhouBrowser.exe。\n" +
                       "不要直接在压缩包预览里运行，也不要只复制 exe 文件。\n\n" +
                       "详细信息：" + detail;
            }
            return "启动失败，程序无法继续运行。\n\n" +
                   "请确认已把压缩包完整解压到可写文件夹后再运行；若问题持续，请查看 logs 目录中的日志。\n\n" +
                   "详细信息：" + detail;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (_log != null)
            {
                _log.Error("界面未处理异常：" + e.Exception);
            }
            bool noWindow = MainWindow == null || !MainWindow.IsVisible;
            try
            {
                MessageBox.Show(
                    noWindow
                        ? BuildStartupFailureMessage(e.Exception)
                        : "程序发生未处理异常：" + e.Exception.Message,
                    MainWindowTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
            }
            e.Handled = true;
            if (noWindow)
            {
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_log != null)
            {
                _log.Info("启动器退出，退出码 " + e.ApplicationExitCode);
            }
            if (_mutex != null)
            {
                if (_ownsMutex)
                {
                    try { _mutex.ReleaseMutex(); }
                    catch { }
                    _ownsMutex = false;
                }
                _mutex.Dispose();
                _mutex = null;
            }
            base.OnExit(e);
        }
    }
}

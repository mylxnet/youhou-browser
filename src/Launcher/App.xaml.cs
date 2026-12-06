using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using YouhouApp.Interop;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class App : Application
    {
        private const string MutexName = @"Local\YouhouApp.Browser";
        private Mutex _mutex;
        private LogService _log;

        protected override void OnStartup(StartupEventArgs e)
        {
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            if (!createdNew)
            {
                NativeMethods.ActivateWindow(MainWindowTitle);
                Shutdown();
                return;
            }

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            base.OnStartup(e);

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

        private const string MainWindowTitle = "优猴浏览器";

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (_log != null)
            {
                _log.Error("界面未处理异常：" + e.Exception);
            }
            MessageBox.Show(
                "启动器发生未处理异常：" + e.Exception.Message,
                MainWindowTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_log != null)
            {
                _log.Info("启动器退出，退出码 " + e.ApplicationExitCode);
            }
            if (_mutex != null)
            {
                try { _mutex.ReleaseMutex(); }
                catch { }
                _mutex.Dispose();
                _mutex = null;
            }
            base.OnExit(e);
        }
    }
}

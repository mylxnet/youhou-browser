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
        private const string MutexName = @"Local\YouhouApp.Launcher";
        private Mutex _mutex;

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

            var paths = PathService.Resolve();
            var log = new LogService(paths);

            log.Info("启动器启动 " + PathService.VersionText);
            log.Info(paths.UsedFallback
                ? "程序目录不可写，已切换到用户目录：" + paths.Root
                : "程序目录可写，采用便携模式：" + paths.Root);
            log.Info("数据目录：" + paths.DataDir);
            if (paths.HasKernel)
            {
                log.Info("内核已就绪：" + paths.ChromiumExe);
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

        private const string MainWindowTitle = "优猴桌面版";

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "启动器发生未处理异常：" + e.Exception.Message,
                MainWindowTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        protected override void OnExit(ExitEventArgs e)
        {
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

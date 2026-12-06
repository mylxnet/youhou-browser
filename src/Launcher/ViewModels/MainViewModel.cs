using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using YouhouApp.Services;

namespace YouhouApp.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly AppPaths _paths;
        private readonly LogService _log;
        private string _statusText = "就绪";

        public event PropertyChangedEventHandler PropertyChanged;

        public MainViewModel(AppPaths paths, LogService log)
        {
            _paths = paths;
            _log = log;
            Logs = log.Items;
            OpenDataCommand = new RelayCommand(OpenDataDir);
            OpenLogsCommand = new RelayCommand(OpenLogsDir);
        }

        public string Version
        {
            get { return PathService.VersionText; }
        }

        public string ProgramDir
        {
            get { return _paths.Root; }
        }

        public string DataDir
        {
            get { return _paths.DataDir; }
        }

        public string KernelText
        {
            get { return _paths.HasKernel ? "已就绪" : "未安装（chromium/ 缺失）"; }
        }

        public Brush KernelBrush
        {
            get { return _paths.HasKernel ? GreenBrush : AmberBrush; }
        }

        public string LogFilePath
        {
            get { return _log.LogFile; }
        }

        public ObservableCollection<LogItem> Logs { get; private set; }

        public ICommand OpenDataCommand { get; private set; }

        public ICommand OpenLogsCommand { get; private set; }

        public string StatusText
        {
            get { return _statusText; }
        }

        public void SetStatus(string text)
        {
            if (_statusText == text)
            {
                return;
            }
            _statusText = text;
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs("StatusText"));
            }
        }

        public string FooterText
        {
            get { return "离线模式 · 数据仅存本机"; }
        }

        private static readonly Brush GreenBrush = CreateBrush(0x05, 0x96, 0x69);
        private static readonly Brush AmberBrush = CreateBrush(0xB4, 0x53, 0x09);

        private void OpenDataDir()
        {
            OpenInExplorer(_paths.DataDir);
        }

        private void OpenLogsDir()
        {
            OpenInExplorer(_paths.LogsDir);
        }

        private void OpenInExplorer(string path)
        {
            try
            {
                var info = new ProcessStartInfo("explorer.exe", "\"" + path + "\"");
                Process.Start(info);
            }
            catch (Exception ex)
            {
                _log.Error("打开目录失败：" + ex.Message);
                MessageBox.Show("无法打开目录：" + path, "优猴浏览器", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static Brush CreateBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}

using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace YouhouApp.Services
{
    public enum LogLevel
    {
        Info,
        Warn,
        Error
    }

    public sealed class LogItem
    {
        public string Time { get; set; }
        public string LevelText { get; set; }
        public string Message { get; set; }
        public Brush LevelBrush { get; set; }
    }

    public sealed class LogService
    {
        private const int MaxItems = 2000;
        private readonly object _fileLock = new object();
        private readonly string _logFile;
        private readonly ObservableCollection<LogItem> _items = new ObservableCollection<LogItem>();

        private static readonly Brush InfoBrush = CreateBrush(0x6B, 0x72, 0x80);
        private static readonly Brush WarnBrush = CreateBrush(0xB4, 0x53, 0x09);
        private static readonly Brush ErrorBrush = CreateBrush(0xDC, 0x26, 0x26);

        public LogService(AppPaths paths)
        {
            _logFile = Path.Combine(paths.LogsDir, "app-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
        }

        public ObservableCollection<LogItem> Items
        {
            get { return _items; }
        }

        public string LogFile
        {
            get { return _logFile; }
        }

        public void Info(string message)
        {
            Write(LogLevel.Info, message);
        }

        public void Warn(string message)
        {
            Write(LogLevel.Warn, message);
        }

        public void Error(string message)
        {
            Write(LogLevel.Error, message);
        }

        public void Write(LogLevel level, string message)
        {
            var now = DateTime.Now;
            string levelText = level == LogLevel.Info ? "INFO " : level == LogLevel.Warn ? "WARN " : "ERROR";
            var item = new LogItem
            {
                Time = now.ToString("HH:mm:ss"),
                LevelText = levelText,
                Message = message,
                LevelBrush = BrushFor(level)
            };

            AppendFile(now, levelText, message);

            var dispatcher = Application.Current != null ? Application.Current.Dispatcher : null;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                AddItem(item);
            }
            else
            {
                dispatcher.BeginInvoke(new Action(() => AddItem(item)));
            }
        }

        private void AddItem(LogItem item)
        {
            _items.Add(item);
            while (_items.Count > MaxItems)
            {
                _items.RemoveAt(0);
            }
        }

        private void AppendFile(DateTime time, string levelText, string message)
        {
            try
            {
                lock (_fileLock)
                {
                    string line = "[" + time.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] [" +
                                  levelText + "] " + message + Environment.NewLine;
                    File.AppendAllText(_logFile, line, new UTF8Encoding(false));
                }
            }
            catch
            {
                // 日志写盘失败不影响主流程
            }
        }

        private static Brush BrushFor(LogLevel level)
        {
            if (level == LogLevel.Warn)
            {
                return WarnBrush;
            }
            if (level == LogLevel.Error)
            {
                return ErrorBrush;
            }
            return InfoBrush;
        }

        private static Brush CreateBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}

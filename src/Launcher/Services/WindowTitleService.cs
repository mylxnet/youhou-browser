using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace YouhouApp.Services
{
    public sealed class WindowTitleService : IDisposable
    {
        private const string Separator = " - ";

        private readonly ProcessRegistry _registry;
        private readonly LogService _log;
        private readonly Dictionary<string, string> _labels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _renamedFrom =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly DispatcherTimer _timer;

        public WindowTitleService(ProcessRegistry registry, LogService log)
        {
            _registry = registry;
            _log = log;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            _timer.Tick += (sender, args) => ApplyAll();
        }

        public void Register(string profileKey, string identityName)
        {
            if (string.IsNullOrEmpty(profileKey) || string.IsNullOrWhiteSpace(identityName))
            {
                return;
            }

            string name = identityName.Trim();
            string previous;
            if (_labels.TryGetValue(profileKey, out previous) &&
                !string.Equals(previous, name, StringComparison.Ordinal))
            {
                _renamedFrom[profileKey] = previous;
            }

            _labels[profileKey] = name;
            if (!_timer.IsEnabled)
            {
                _timer.Start();
            }
        }

        public void Dispose()
        {
            _timer.Stop();
        }

        public static string AppendIdentity(string title, string identityName, string previousIdentityName = null)
        {
            if (string.IsNullOrEmpty(title) || string.IsNullOrWhiteSpace(identityName))
            {
                return title;
            }

            string suffix = Separator + identityName.Trim();
            if (!string.IsNullOrWhiteSpace(previousIdentityName))
            {
                string previousSuffix = Separator + previousIdentityName.Trim();
                if (title.EndsWith(previousSuffix, StringComparison.Ordinal) &&
                    !title.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return title.Substring(0, title.Length - previousSuffix.Length) + suffix;
                }
            }

            return title.EndsWith(suffix, StringComparison.Ordinal) ? title : title + suffix;
        }

        private void ApplyAll()
        {
            foreach (var pair in _registry.Snapshot())
            {
                string identityName;
                if (!_labels.TryGetValue(pair.Key, out identityName))
                {
                    continue;
                }

                string previous;
                _renamedFrom.TryGetValue(pair.Key, out previous);
                try
                {
                    ApplyToProcess(pair.Value.Id, identityName, previous);
                }
                catch (Exception ex)
                {
                    _log.Warn("附加身份名到窗口标题失败：" + ex.Message);
                }
            }

            _renamedFrom.Clear();
        }

        private static void ApplyToProcess(int processId, string identityName, string previousName)
        {
            string suffix = Separator + identityName;
            EnumWindows((hWnd, lParam) =>
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid != (uint)processId || !IsWindowVisible(hWnd))
                {
                    return true;
                }

                int length = GetWindowTextLength(hWnd);
                if (length <= 0)
                {
                    return true;
                }

                var buffer = new StringBuilder(length + suffix.Length + 16);
                GetWindowText(hWnd, buffer, buffer.Capacity);
                string title = buffer.ToString();
                if (title.Length == 0)
                {
                    return true;
                }

                string updated = AppendIdentity(title, identityName, previousName);
                if (!string.Equals(title, updated, StringComparison.Ordinal))
                {
                    SetWindowText(hWnd, updated);
                }
                return true;
            }, IntPtr.Zero);
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetWindowText(IntPtr hWnd, string text);
    }
}

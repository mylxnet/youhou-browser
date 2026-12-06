using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace YouhouApp.Services
{
    public sealed class ProcessRegistry
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, Process> _running =
            new Dictionary<string, Process>(StringComparer.OrdinalIgnoreCase);

        public bool AnyRunning
        {
            get
            {
                var entries = CopyEntries();
                return entries.Any(pair => IsAlive(pair.Value));
            }
        }

        public bool IsRunning(string profileKey)
        {
            lock (_lock)
            {
                Process process;
                return _running.TryGetValue(profileKey, out process) && IsAlive(process);
            }
        }

        public bool IsAnyRunning(Func<string, bool> match)
        {
            var entries = CopyEntries();
            return entries.Any(pair => IsAlive(pair.Value) && match(pair.Key));
        }

        public List<KeyValuePair<string, Process>> Snapshot()
        {
            var entries = CopyEntries();
            return entries.Where(pair => IsAlive(pair.Value)).ToList();
        }

        // HasExited 可能同步触发 Exited 回调并改写 _running，须先拷贝再判断存活
        private List<KeyValuePair<string, Process>> CopyEntries()
        {
            lock (_lock)
            {
                return _running.ToList();
            }
        }

        public void Track(string profileKey, Process process)
        {
            process.EnableRaisingEvents = true;
            process.Exited += (sender, args) =>
            {
                lock (_lock)
                {
                    Process current;
                    if (_running.TryGetValue(profileKey, out current) && ReferenceEquals(current, process))
                    {
                        _running.Remove(profileKey);
                    }
                }
            };

            lock (_lock)
            {
                _running[profileKey] = process;
            }
        }

        public int CloseAll(TimeSpan grace)
        {
            List<Process> snapshot;
            lock (_lock)
            {
                snapshot = _running.Values.ToList();
                _running.Clear();
            }

            int closed = 0;
            foreach (var process in snapshot)
            {
                try
                {
                    if (!IsAlive(process))
                    {
                        continue;
                    }
                    process.CloseMainWindow();
                    if (!process.WaitForExit((int)grace.TotalMilliseconds))
                    {
                        KillTree(process.Id);
                        process.WaitForExit(2000);
                    }
                    closed++;
                }
                catch
                {
                    // 单个进程关闭失败不影响其它进程
                }
            }
            return closed;
        }

        private static bool IsAlive(Process process)
        {
            try
            {
                return process != null && !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private static void KillTree(int pid)
        {
            try
            {
                var info = new ProcessStartInfo("taskkill", "/PID " + pid + " /T /F")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(info);
            }
            catch
            {
                try
                {
                    Process.GetProcessById(pid).Kill();
                }
                catch
                {
                }
            }
        }
    }
}

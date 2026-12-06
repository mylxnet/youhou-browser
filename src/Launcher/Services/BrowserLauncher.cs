using System;
using System.Diagnostics;
using System.IO;

namespace YouhouApp.Services
{
    public sealed class LaunchResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public int Pid { get; set; }
        public bool Fresh { get; set; }
    }

    public sealed class BrowserLauncher
    {
        private readonly AppPaths _paths;
        private readonly LogService _log;
        private readonly ProcessRegistry _registry;
        private readonly WindowTitleService _titles;

        public BrowserLauncher(AppPaths paths, LogService log, ProcessRegistry registry,
            WindowTitleService titles = null)
        {
            _paths = paths;
            _log = log;
            _registry = registry;
            _titles = titles;
        }

        public LaunchResult Launch(string siteId, string identityId, string url, string identityName = null)
        {
            if (!File.Exists(_paths.ChromiumExe))
            {
                return new LaunchResult
                {
                    Ok = false,
                    Error = "内核尚未安装：缺少 chromium\\chromium.exe，请放入 Chrome 便携内核后重试。"
                };
            }

            KernelSecurityService.EnsureReadable(_paths, _log);

            string profileDir = ProfileDir(_paths, siteId, identityId);
            // 该内核快照首次创建档案时会丢弃命令行网址，先起窗口再复用实例打开网址
            bool firstRun = !File.Exists(Path.Combine(profileDir, "Local State"));
            Directory.CreateDirectory(profileDir);
            string profileKey = ProfileKey(siteId, identityId);
            bool fresh = !_registry.IsRunning(profileKey);

            Process process;
            if (firstRun)
            {
                process = StartKernel(BuildArguments(_paths, siteId, identityId, null));
                if (process == null)
                {
                    return new LaunchResult { Ok = false, Error = "浏览器进程启动失败" };
                }
                WaitForWindow(process);
                // 新档案首个窗口出现后，实例间导航通道未必就绪；首次从 U 盘/新目录启动更慢
                System.Threading.Thread.Sleep(1500);
                var navigation = StartKernel(BuildArguments(_paths, siteId, identityId, url));
                if (navigation == null)
                {
                    _log.Warn("内核已启动，但打开网址失败");
                }
            }
            else
            {
                process = StartKernel(BuildArguments(_paths, siteId, identityId, url));
                if (process == null)
                {
                    return new LaunchResult { Ok = false, Error = "浏览器进程启动失败" };
                }
            }

            if (fresh)
            {
                _registry.Track(profileKey, process);
            }

            if (_titles != null)
            {
                _titles.Register(profileKey, identityName);
            }

            _log.Info("启动内核：档案 " + profileKey + (fresh ? "，新进程" : "，复用已有进程并在新标签打开") +
                      "，PID " + process.Id);
            return new LaunchResult { Ok = true, Pid = process.Id, Fresh = fresh };
        }

        public static string ProfileKey(string siteId, string identityId)
        {
            return siteId + "/" + identityId;
        }

        public static string ProfileDir(AppPaths paths, string siteId, string identityId)
        {
            return Path.Combine(paths.ProfilesDir, siteId, identityId);
        }

        private Process StartKernel(string arguments)
        {
            var info = new ProcessStartInfo(_paths.ChromiumExe, arguments)
            {
                WorkingDirectory = _paths.Root,
                UseShellExecute = false
            };
            return Process.Start(info);
        }

        private static void WaitForWindow(Process process)
        {
            for (int i = 0; i < 100; i++)
            {
                try
                {
                    process.Refresh();
                    if (process.HasExited || process.MainWindowHandle != IntPtr.Zero)
                    {
                        return;
                    }
                }
                catch
                {
                    return;
                }
                System.Threading.Thread.Sleep(100);
            }
        }

        public static string BuildArguments(AppPaths paths, string siteId, string identityId, string url)
        {
            string profileDir = ProfileDir(paths, siteId, identityId);
            string extDir = paths.ExtDir;
            string arguments = "--user-data-dir=\"" + profileDir + "\" " +
                               "--load-extension=\"" + extDir + "\" " +
                               "--disable-extensions-except=\"" + extDir + "\" " +
                               "--no-first-run --no-default-browser-check --disable-sync --lang=zh-CN";
            return string.IsNullOrEmpty(url) ? arguments : arguments + " \"" + url + "\"";
        }
    }
}

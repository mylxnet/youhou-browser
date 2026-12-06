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
            Directory.CreateDirectory(profileDir);
            string profileKey = ProfileKey(siteId, identityId);
            bool fresh = !_registry.IsRunning(profileKey);

            Process process;
            if (!fresh)
            {
                process = StartKernel(BuildArguments(_paths, siteId, identityId, url));
                if (process == null)
                {
                    return new LaunchResult { Ok = false, Error = "浏览器进程启动失败" };
                }
                if (_titles != null)
                {
                    _titles.Register(profileKey, identityName);
                }
                _log.Info("复用已有内核进程并在新标签打开：档案 " + profileKey + "，PID " + process.Id);
                return new LaunchResult { Ok = true, Pid = process.Id, Fresh = false };
            }

            // 新版 Chrome 不再支持 --load-extension，先空启动，再通过调试协议加载注入扩展并导航。
            DeleteActivePortFile(profileDir);
            process = StartKernel(BuildArguments(_paths, siteId, identityId, null));
            if (process == null)
            {
                return new LaunchResult { Ok = false, Error = "浏览器进程启动失败" };
            }
            _registry.Track(profileKey, process);

            if (!DevToolsClient.LoadExtensionAndNavigate(profileDir, _paths.ExtDir, url, _log))
            {
                var navigation = StartKernel(BuildArguments(_paths, siteId, identityId, url));
                if (navigation == null)
                {
                    _log.Warn("内核已启动，但打开网址失败");
                }
            }

            if (_titles != null)
            {
                _titles.Register(profileKey, identityName);
            }

            _log.Info("启动内核：档案 " + profileKey + "，新进程，PID " + process.Id);
            return new LaunchResult { Ok = true, Pid = process.Id, Fresh = true };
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

        private static void DeleteActivePortFile(string profileDir)
        {
            try
            {
                string file = Path.Combine(profileDir, "DevToolsActivePort");
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            catch
            {
            }
        }

        public static string BuildArguments(AppPaths paths, string siteId, string identityId, string url)
        {
            string profileDir = ProfileDir(paths, siteId, identityId);
            string arguments = "--user-data-dir=\"" + profileDir + "\" " +
                               "--remote-debugging-port=0 " +
                               "--no-first-run --no-default-browser-check --disable-sync --lang=zh-CN";
            return string.IsNullOrEmpty(url) ? arguments : arguments + " \"" + url + "\"";
        }
    }
}

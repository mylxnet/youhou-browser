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

        public BrowserLauncher(AppPaths paths, LogService log, ProcessRegistry registry)
        {
            _paths = paths;
            _log = log;
            _registry = registry;
        }

        public LaunchResult Launch(string identityId, string url)
        {
            if (!File.Exists(_paths.ChromiumExe))
            {
                return new LaunchResult
                {
                    Ok = false,
                    Error = "内核尚未安装：缺少 chromium\\chromium.exe，请放入开源 Chromium 便携内核后重试。"
                };
            }

            Directory.CreateDirectory(Path.Combine(_paths.ProfilesDir, identityId));
            bool fresh = !_registry.IsRunning(identityId);

            var info = new ProcessStartInfo(_paths.ChromiumExe, BuildArguments(_paths, identityId, url))
            {
                WorkingDirectory = _paths.Root,
                UseShellExecute = false
            };

            var process = Process.Start(info);
            if (process == null)
            {
                return new LaunchResult { Ok = false, Error = "浏览器进程启动失败" };
            }

            if (fresh)
            {
                _registry.Track(identityId, process);
            }

            _log.Info("启动内核：身份 " + identityId + (fresh ? "，新进程" : "，复用已有进程") +
                      "，PID " + process.Id);
            return new LaunchResult { Ok = true, Pid = process.Id, Fresh = fresh };
        }

        public static string BuildArguments(AppPaths paths, string identityId, string url)
        {
            string profileDir = Path.Combine(paths.ProfilesDir, identityId);
            string extDir = paths.ExtDir;
            return "--user-data-dir=\"" + profileDir + "\" " +
                   "--load-extension=\"" + extDir + "\" " +
                   "--disable-extensions-except=\"" + extDir + "\" " +
                   "--no-first-run --no-default-browser-check --disable-sync --lang=zh-CN " +
                   "\"" + url + "\"";
        }
    }
}

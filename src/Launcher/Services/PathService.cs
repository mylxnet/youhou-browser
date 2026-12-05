using System;
using System.IO;
using System.Reflection;

namespace YouhouApp.Services
{
    public sealed class AppPaths
    {
        public string Root { get; set; }
        public string DataDir { get; set; }
        public string ScriptsDir { get; set; }
        public string BackupDir { get; set; }
        public string ProfilesDir { get; set; }
        public string ExtDir { get; set; }
        public string ExtScriptsDir { get; set; }
        public string LogsDir { get; set; }
        public string ChromiumDir { get; set; }

        public string ChromiumExe
        {
            get { return Path.Combine(ChromiumDir, "chromium.exe"); }
        }

        public bool HasKernel
        {
            get { return File.Exists(ChromiumExe); }
        }
    }

    public static class PathService
    {
        public static AppPaths Resolve()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            string probeError;
            if (!TryProbe(exeDir, out probeError))
            {
                throw new InvalidOperationException(
                    "程序目录不可写，无法以便携模式运行。请把整个程序放到可写的文件夹或 U 盘后重试。\n" +
                    "目录：" + exeDir + "\n原因：" + probeError);
            }

            var paths = new AppPaths
            {
                Root = exeDir
            };

            paths.DataDir = Path.Combine(paths.Root, "data");
            paths.ScriptsDir = Path.Combine(paths.DataDir, "scripts");
            paths.BackupDir = Path.Combine(paths.DataDir, "backup");
            paths.ProfilesDir = Path.Combine(paths.Root, "profiles");
            paths.ExtDir = Path.Combine(paths.Root, "ext");
            paths.ExtScriptsDir = Path.Combine(paths.ExtDir, "scripts");
            paths.LogsDir = Path.Combine(paths.Root, "logs");
            paths.ChromiumDir = Path.Combine(paths.Root, "chromium");

            EnsureDirectories(paths);
            return paths;
        }

        private static bool TryProbe(string dir, out string error)
        {
            error = null;
            string probe = Path.Combine(dir, ".write-probe-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var stream = File.Create(probe))
                {
                    stream.WriteByte(0);
                }
                File.Delete(probe);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void EnsureDirectories(AppPaths paths)
        {
            string[] dirs =
            {
                paths.DataDir,
                paths.ScriptsDir,
                paths.BackupDir,
                paths.ProfilesDir,
                paths.ExtDir,
                paths.ExtScriptsDir,
                paths.LogsDir
            };
            foreach (var dir in dirs)
            {
                Directory.CreateDirectory(dir);
            }
        }

        public static string VersionText
        {
            get
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;
                return "v" + version.ToString(3);
            }
        }
    }
}

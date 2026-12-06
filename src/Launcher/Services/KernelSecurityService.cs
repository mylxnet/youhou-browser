using System;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace YouhouApp.Services
{
    public static class KernelSecurityService
    {
        // 便携 Chrome 内核的 AppContainer 子进程需要该 SID 对可执行文件有读取权限，否则网络服务会崩溃重启。
        private const string AppContainerSid = "S-1-15-2-1";

        public static bool EnsureReadable(AppPaths paths, LogService log)
        {
            string exe = paths.ChromiumExe;
            if (!File.Exists(exe))
            {
                return false;
            }
            if (HasAppContainerAccess(exe))
            {
                if (log != null)
                {
                    log.Info("内核沙箱读取权限已具备（ALL APPLICATION PACKAGES）");
                }
                return true;
            }

            try
            {
                var info = new ProcessStartInfo("icacls")
                {
                    Arguments = "\"" + paths.ChromiumDir + "\" /grant *" + AppContainerSid +
                                ":(OI)(CI)(RX) /T /C /Q",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var process = Process.Start(info))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(60000))
                    {
                        if (log != null)
                        {
                            log.Warn("授予内核沙箱读取权限超时，内核仍将尝试启动");
                        }
                        return false;
                    }
                    if (process.ExitCode == 0 && HasAppContainerAccess(exe))
                    {
                        if (log != null)
                        {
                            log.Info("内核沙箱读取权限已就绪（ALL APPLICATION PACKAGES）");
                        }
                        return true;
                    }
                    if (log != null)
                    {
                        log.Warn("授予内核沙箱读取权限失败，退出码 " + process.ExitCode +
                                 "：" + (error + output).Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                if (log != null)
                {
                    log.Warn("授予内核沙箱读取权限失败：" + ex.Message);
                }
            }
            return false;
        }

        private static bool HasAppContainerAccess(string path)
        {
            try
            {
                FileSecurity security = File.GetAccessControl(path);
                foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                {
                    if (!string.Equals(rule.IdentityReference.Value, AppContainerSid, StringComparison.OrdinalIgnoreCase) ||
                        rule.AccessControlType != AccessControlType.Allow)
                    {
                        continue;
                    }
                    if ((rule.FileSystemRights & FileSystemRights.ReadAndExecute) == FileSystemRights.ReadAndExecute)
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }
    }
}

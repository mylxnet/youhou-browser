using System;
using System.IO;
using System.Linq;

namespace YouhouApp.Services
{
    public static class ScriptStorage
    {
        private const int KeepBackups = 3;

        public static string Backup(AppPaths paths, string fileName)
        {
            string source = Path.Combine(paths.ScriptsDir, fileName);
            if (!File.Exists(source))
            {
                return null;
            }

            string baseName = Path.GetFileName(fileName);
            baseName = baseName.EndsWith(".user.js", StringComparison.OrdinalIgnoreCase)
                ? baseName.Substring(0, baseName.Length - ".user.js".Length)
                : Path.GetFileNameWithoutExtension(baseName);
            string dir = Path.Combine(paths.BackupDir, "scripts", baseName);
            Directory.CreateDirectory(dir);

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            string target = Path.Combine(dir, stamp + ".user.js");
            int suffix = 1;
            while (File.Exists(target))
            {
                target = Path.Combine(dir, stamp + "-" + suffix + ".user.js");
                suffix++;
            }

            File.Copy(source, target, false);
            Prune(dir);
            return target;
        }

        public static void Write(AppPaths paths, string fileName, byte[] content)
        {
            string dest = Path.Combine(paths.ScriptsDir, fileName);
            string temp = dest + ".tmp";
            File.WriteAllBytes(temp, content);
            if (File.Exists(dest))
            {
                File.Replace(temp, dest, null);
            }
            else
            {
                File.Move(temp, dest);
            }
        }

        public static void MoveToBackup(AppPaths paths, string fileName)
        {
            string backup = Backup(paths, fileName);
            if (backup == null)
            {
                return;
            }
            File.Delete(Path.Combine(paths.ScriptsDir, fileName));
        }

        private static void Prune(string dir)
        {
            var files = Directory.GetFiles(dir, "*.user.js")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ThenByDescending(Path.GetFileName, StringComparer.Ordinal)
                .ToList();
            for (int i = KeepBackups; i < files.Count; i++)
            {
                try
                {
                    File.Delete(files[i]);
                }
                catch
                {
                    // 清理失败不影响本次备份
                }
            }
        }
    }
}

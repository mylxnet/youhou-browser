using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class ScriptSyncResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public int Copied { get; set; }
        public int Removed { get; set; }
        public int Total { get; set; }
        public List<string> Warnings { get; set; }
    }

    public sealed class ScriptLibraryService
    {
        public ScriptSyncResult Sync(AppPaths paths, AppConfig config)
        {
            var result = new ScriptSyncResult { Warnings = new List<string>() };
            try
            {
                Directory.CreateDirectory(paths.ExtScriptsDir);

                var desired = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var scripts = config == null || config.scripts == null ? new List<ScriptEntry>() : config.scripts;
                foreach (var entry in scripts)
                {
                    if (entry == null || !entry.enabled || string.IsNullOrEmpty(entry.file))
                    {
                        continue;
                    }

                    string source = Path.Combine(paths.ScriptsDir, entry.file);
                    if (!File.Exists(source))
                    {
                        result.Warnings.Add("启用脚本文件缺失，已跳过：" + entry.name + "（" + entry.file + "）");
                        continue;
                    }

                    desired.Add(entry.file);
                    string dest = Path.Combine(paths.ExtScriptsDir, entry.file);
                    if (!File.Exists(dest) || !SameContent(source, dest))
                    {
                        CopyAtomic(source, dest);
                        result.Copied++;
                    }
                }

                foreach (var file in Directory.GetFiles(paths.ExtScriptsDir, "*.user.js"))
                {
                    if (!desired.Contains(Path.GetFileName(file)))
                    {
                        File.Delete(file);
                        result.Removed++;
                    }
                }

                result.Total = desired.Count;
                result.Ok = true;
            }
            catch (Exception ex)
            {
                result.Ok = false;
                result.Error = ex.Message;
            }
            return result;
        }

        private static bool SameContent(string left, string right)
        {
            var a = new FileInfo(left);
            var b = new FileInfo(right);
            if (a.Length != b.Length)
            {
                return false;
            }

            byte[] leftBytes = File.ReadAllBytes(left);
            byte[] rightBytes = File.ReadAllBytes(right);
            for (int i = 0; i < leftBytes.Length; i++)
            {
                if (leftBytes[i] != rightBytes[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static void CopyAtomic(string source, string dest)
        {
            string temp = dest + ".tmp";
            File.Copy(source, temp, true);
            if (File.Exists(dest))
            {
                File.Replace(temp, dest, null);
            }
            else
            {
                File.Move(temp, dest);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
        private static readonly byte[] WrapperPrefix = Encoding.UTF8.GetBytes("(function () {\n");
        private static readonly byte[] WrapperSuffix = Encoding.UTF8.GetBytes("\n})();\n");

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
                    byte[] wrapped = Wrap(File.ReadAllBytes(source));
                    if (!File.Exists(dest) || !SameContent(wrapped, dest))
                    {
                        CopyAtomic(wrapped, dest);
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

        // 油猴以函数包裹方式执行脚本，顶层 return 才合法；直接注入会被语法拒绝。
        private static byte[] Wrap(byte[] source)
        {
            int start = source.Length >= 3 && source[0] == 0xEF && source[1] == 0xBB && source[2] == 0xBF ? 3 : 0;
            int bodyLength = source.Length - start;
            var result = new byte[WrapperPrefix.Length + bodyLength + WrapperSuffix.Length];
            Buffer.BlockCopy(WrapperPrefix, 0, result, 0, WrapperPrefix.Length);
            Buffer.BlockCopy(source, start, result, WrapperPrefix.Length, bodyLength);
            Buffer.BlockCopy(WrapperSuffix, 0, result, WrapperPrefix.Length + bodyLength, WrapperSuffix.Length);
            return result;
        }

        private static bool SameContent(byte[] expected, string path)
        {
            if (new FileInfo(path).Length != expected.Length)
            {
                return false;
            }

            byte[] actual = File.ReadAllBytes(path);
            for (int i = 0; i < expected.Length; i++)
            {
                if (expected[i] != actual[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static void CopyAtomic(byte[] content, string dest)
        {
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
    }
}

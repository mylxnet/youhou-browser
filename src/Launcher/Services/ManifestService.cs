using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class ManifestResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string Path { get; set; }
        public int ScriptCount { get; set; }
        public List<string> Warnings { get; set; }
    }

    public sealed class ManifestService
    {
        public const string ExtensionVersion = "1.0.0";
        public const string ExtensionName = "优猴浏览器脚本注入";

        public ManifestResult Generate(AppPaths paths, AppConfig config)
        {
            var result = new ManifestResult { Warnings = new List<string>() };
            try
            {
                var scripts = config == null || config.scripts == null
                    ? new List<ScriptEntry>()
                    : config.scripts;

                var selected = new List<ScriptEntry>();
                foreach (var entry in scripts)
                {
                    if (entry == null || !entry.enabled || string.IsNullOrEmpty(entry.file))
                    {
                        continue;
                    }
                    if (!File.Exists(Path.Combine(paths.ScriptsDir, entry.file)))
                    {
                        result.Warnings.Add("启用脚本文件缺失，未写入 manifest：" + entry.name + "（" + entry.file + "）");
                        continue;
                    }
                    if (entry.matches == null || entry.matches.Count == 0)
                    {
                        result.Warnings.Add("脚本没有匹配规则，未写入 manifest：" + entry.name);
                        continue;
                    }
                    selected.Add(entry);
                }

                var ordered = selected
                    .OrderBy(e => RunAtPriority(e.runAt))
                    .ThenBy(e => e.order)
                    .ThenBy(e => e.file, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var contentScripts = new JArray();
                foreach (var entry in ordered)
                {
                    contentScripts.Add(new JObject(
                        new JProperty("matches", new JArray(entry.matches)),
                        new JProperty("js", new JArray("scripts/" + entry.file)),
                        new JProperty("run_at", ToManifestRunAt(entry.runAt)),
                        new JProperty("world", "MAIN")));
                }

                var manifest = new JObject(
                    new JProperty("manifest_version", 3),
                    new JProperty("name", ExtensionName),
                    new JProperty("version", ExtensionVersion),
                    new JProperty("description", "由优猴浏览器启动时自动生成，请勿手动修改。"),
                    new JProperty("background", new JObject(new JProperty("service_worker", "bg.js"))),
                    new JProperty("content_scripts", contentScripts));

                Directory.CreateDirectory(paths.ExtDir);
                // 空后台用于向启动器确认扩展安装完成，再导航才不会丢注入。
                File.WriteAllText(Path.Combine(paths.ExtDir, "bg.js"),
                    "self.__youhouInjection = true;\n", new UTF8Encoding(false));
                string dest = Path.Combine(paths.ExtDir, "manifest.json");
                string temp = dest + ".tmp";
                File.WriteAllText(temp, manifest.ToString(Formatting.Indented), new UTF8Encoding(false));
                if (File.Exists(dest))
                {
                    File.Replace(temp, dest, null);
                }
                else
                {
                    File.Move(temp, dest);
                }

                result.Ok = true;
                result.Path = dest;
                result.ScriptCount = ordered.Count;
            }
            catch (Exception ex)
            {
                result.Ok = false;
                result.Error = ex.Message;
            }
            return result;
        }

        public static string ToManifestRunAt(string runAt)
        {
            switch (UserscriptParser.NormalizeRunAt(runAt))
            {
                case "document-start":
                    return "document_start";
                case "document-end":
                    return "document_end";
                default:
                    return "document_idle";
            }
        }

        private static int RunAtPriority(string runAt)
        {
            switch (UserscriptParser.NormalizeRunAt(runAt))
            {
                case "document-start":
                    return 0;
                case "document-end":
                    return 1;
                default:
                    return 2;
            }
        }
    }
}

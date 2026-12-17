using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using YouhouApp.Models;
using YouhouApp.Services;

namespace YouhouConsoleTests
{
    internal static class Program
    {
        private const string SameUrl = "https://exam.example.com/login";
        private static string _tempRoot;
        private static int _passed;
        private static int _failed;

        [STAThread]
        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            _tempRoot = Path.Combine(
                Path.GetTempPath(),
                "youhou-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempRoot);

            try
            {
                Run("默认配置生成", TestDefaultConfig);
                Run("配置保存与回读", TestRoundtrip);
                Run("配置损坏恢复", TestCorruptRecovery);
                Run("身份删除保护", TestIdentityGuards);
                Run("站点校验", TestSiteValidation);
                Run("内核启动参数", TestBuildArguments);
                Run("配置自动修复", TestNormalize);
                Run("脚本解析错误码", TestParserErrors);
                Run("脚本解析与哈希", TestParserAccept);
                Run("脚本版本比较", TestVersionCompare);
                Run("导入与同名覆盖", TestImportFlow);
                Run("编辑器保存", TestScriptEditorSave);
                Run("备份保留数量", TestBackupRetention);
                Run("脚本删除", TestScriptDelete);
                Run("扩展脚本同步", TestScriptSync);
                Run("manifest 生成", TestManifest);
                Run("内核沙箱权限", TestKernelSecurity);
                Run("启动兜底与单实例", TestStartupGuards);
                Run("真实 gkexam 脚本（可选）", TestRealGkexam);
                Run("便携打包", TestPortablePackage);
                Run("进程登记与关闭", TestProcessRegistry);
            }
            finally
            {
                try
                {
                    Directory.Delete(_tempRoot, true);
                }
                catch
                {
                }
            }

            Console.WriteLine();
            Console.WriteLine("通过 " + _passed + " 项，失败 " + _failed + " 项");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
            _passed++;
        }

        private static AppPaths NewPaths(string name)
        {
            string root = Path.Combine(_tempRoot, name);
            var paths = new AppPaths
            {
                Root = root,
                DataDir = Path.Combine(root, "data"),
                ScriptsDir = Path.Combine(root, "data", "scripts"),
                BackupDir = Path.Combine(root, "data", "backup"),
                ProfilesDir = Path.Combine(root, "profiles"),
                ExtDir = Path.Combine(root, "ext"),
                ExtScriptsDir = Path.Combine(root, "ext", "scripts"),
                LogsDir = Path.Combine(root, "logs"),
                ChromiumDir = Path.Combine(root, "chromium")
            };
            Directory.CreateDirectory(paths.DataDir);
            Directory.CreateDirectory(paths.ScriptsDir);
            Directory.CreateDirectory(paths.BackupDir);
            Directory.CreateDirectory(paths.ProfilesDir);
            Directory.CreateDirectory(paths.ExtDir);
            Directory.CreateDirectory(paths.ExtScriptsDir);
            Directory.CreateDirectory(paths.LogsDir);
            Directory.CreateDirectory(paths.ChromiumDir);
            return paths;
        }

        private static void TestDefaultConfig()
        {
            var paths = NewPaths("default");
            var service = new ConfigService(paths, new LogService(paths));
            var config = service.Load();

            Check(File.Exists(service.ConfigPath), "config.json 未生成");
            Check(config.version == 3, "配置版本应为 3");
            Check(config.identities.Count == 1, "默认身份数量应为 1");
            Check(config.identities[0].id == "default", "默认身份 id 应为 default");
            Check(config.sites.Count == 0, "默认站点应为空");
            Check(config.settings.lastIdentity == "default", "默认身份应为 default");
            Check(config.settings.logKeepDays == 7, "日志保留天数应为 7");
            Check(!File.Exists(service.ConfigPath + ".tmp"), "不应残留 .tmp 文件");
        }

        private static void TestRoundtrip()
        {
            var paths = NewPaths("roundtrip");
            var log = new LogService(paths);
            var service = new ConfigService(paths, log);
            var config = service.Load();

            var identities = new IdentityService(paths, log);
            var sites = new SiteService(paths, log);

            var accountB = identities.Create(config, "账号B");
            var siteA = sites.Add(config, "站点A", SameUrl, "default");
            var siteB = sites.Add(config, "站点B", SameUrl, accountB.id);
            config.settings.lastIdentity = accountB.id;
            service.Save(config);

            string json = File.ReadAllText(service.ConfigPath, Encoding.UTF8);
            Check(json.Contains("\"identityId\""), "JSON 应包含 identityId 字段");
            Check(File.Exists(service.ConfigPath + ".bak"), "保存后应生成 .bak");
            Check(!File.Exists(service.ConfigPath + ".tmp"), "保存后不应残留 .tmp");

            var loaded = new ConfigService(paths, new LogService(paths)).Load();
            Check(loaded.identities.Count == 2, "回读身份数量应为 2");
            Check(loaded.sites.Count == 2, "回读站点数量应为 2");
            Check(loaded.sites[0].id == siteA.id && loaded.sites[1].id == siteB.id, "站点 id 应保持");
            Check(loaded.sites.All(s => s.url == SameUrl), "同网址应原样保留");
            Check(loaded.sites[0].identityId == "default", "站点A 绑定默认身份");
            Check(loaded.sites[1].identityId == accountB.id, "站点B 绑定账号B");
            Check(loaded.settings.lastIdentity == accountB.id, "lastIdentity 应回读为账号B");
            Check(Directory.GetDirectories(paths.ProfilesDir).Length == 0, "建站时不应预建档案目录");
        }

        private static void TestCorruptRecovery()
        {
            var paths = NewPaths("corrupt");
            var service = new ConfigService(paths, new LogService(paths));
            service.Load();
            File.WriteAllText(service.ConfigPath, "{{{ not json", new UTF8Encoding(false));

            var config = new ConfigService(paths, new LogService(paths)).Load();
            Check(config.identities.Count == 1 && config.identities[0].id == "default", "应恢复默认身份");
            Check(Directory.GetFiles(paths.Root, "config.corrupt-*.json").Length == 1, "应备份损坏配置");
            Check(File.ReadAllText(service.ConfigPath).Contains("\"version\""), "应重写有效配置");
        }

        private static void TestIdentityGuards()
        {
            var paths = NewPaths("identity");
            var log = new LogService(paths);
            var service = new ConfigService(paths, log);
            var identities = new IdentityService(paths, log);
            var sites = new SiteService(paths, log);
            var config = service.Load();

            var only = identities.Delete(config, "default");
            Check(!only.Ok && only.Error.Contains("至少保留"), "最后一个身份不可删除");

            var used = identities.Create(config, "被引用");
            sites.Add(config, "引用站点", SameUrl, used.id);
            var blocked = identities.Delete(config, used.id);
            Check(!blocked.Ok, "被站点引用的身份不可删除");
            Check(blocked.Error.Contains("引用站点"), "错误信息应列出站点名称");
            Check(config.identities.Any(i => i.id == used.id), "阻止删除后身份应保留");

            var unused = identities.Create(config, "可删除");
            string staleSite = "site_aaaaaa";
            string staleProfile = Path.Combine(paths.ProfilesDir, staleSite, unused.id);
            Directory.CreateDirectory(staleProfile);
            File.WriteAllText(Path.Combine(staleProfile, "marker.txt"), "x");
            var deleted = identities.Delete(config, unused.id);
            Check(deleted.Ok, "未引用身份应可删除：" + deleted.Error);
            Check(!Directory.Exists(staleProfile), "站点档案应已移走");
            Check(!Directory.Exists(Path.Combine(paths.ProfilesDir, staleSite)), "空站点档案目录应清理");
            string backupRoot = Path.Combine(paths.BackupDir, "deleted-profiles");
            Check(Directory.Exists(backupRoot) && Directory.GetDirectories(backupRoot).Length == 1,
                "档案应移入备份目录");
        }

        private static void TestSiteValidation()
        {
            var paths = NewPaths("site");
            var log = new LogService(paths);
            var config = ConfigService.CreateDefault();
            Check(SiteService.Validate(config, "", SameUrl, "default") == "站点名称不能为空", "空名称校验");
            Check(SiteService.Validate(config, "站点", "ftp://x", "default") != null, "非 http 协议校验");
            Check(SiteService.Validate(config, "站点", "not-a-url", "default") != null, "非法网址校验");
            Check(SiteService.Validate(config, "站点", SameUrl, "missing") == "请选择站点绑定的身份", "身份校验");
            Check(SiteService.Validate(config, "站点", SameUrl, "default") == null, "合法站点应通过");

            var service = new SiteService(paths, log);
            var entry = service.Add(config, "站点", SameUrl, "default");
            Check(entry.id.StartsWith("site_") && entry.id.Length == 11, "站点 id 格式应为 site_ + 6 位");
            Check(config.sites.Count == 1, "新增后站点数应为 1");

            bool threw = false;
            try
            {
                service.Add(config, "坏站点", "bad-url", "default");
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Check(threw, "非法站点应抛出 ArgumentException");

            service.Update(config, entry, "改名站点", "https://other.example.com/", "default");
            Check(entry.name == "改名站点" && entry.url == "https://other.example.com/", "站点更新应生效");

            string siteProfile = Path.Combine(paths.ProfilesDir, entry.id, "default");
            Directory.CreateDirectory(siteProfile);
            service.Delete(config, entry.id);
            Check(config.sites.Count == 0, "删除后站点数应为 0");
            Check(!Directory.Exists(Path.Combine(paths.ProfilesDir, entry.id)), "站点档案应已移走");
            string siteBackup = Path.Combine(paths.BackupDir, "deleted-sites");
            Check(Directory.Exists(siteBackup) && Directory.GetDirectories(siteBackup).Length == 1,
                "站点档案应移入备份目录");
        }

        private static void TestBuildArguments()
        {
            var paths = NewPaths("args");
            string siteId = "site_a1b2c3";
            string profileDir = Path.Combine(paths.ProfilesDir, siteId, "default");
            string args = BrowserLauncher.BuildArguments(paths, siteId, "default", SameUrl);

            Check(args.Contains("--user-data-dir=\"" + profileDir + "\""), "应包含站点×身份档案目录");
            Check(args.Contains("--remote-debugging-port=0"), "应开启调试端口以加载注入扩展");
            Check(!args.Contains("--load-extension"), "新版内核已不支持 --load-extension");
            Check(!args.Contains(paths.ExtDir), "扩展目录不应再通过命令行传入");
            Check(!args.Contains("--new-window"), "复用档案时不强制另开窗口");
            Check(args.Contains("\"" + SameUrl + "\""), "网址应为最后一个参数");
            Check(args.Contains("--no-first-run"), "应包含静默启动参数");
            Check(args.EndsWith("\"" + SameUrl + "\""), "网址应位于参数末尾");

            int port;
            string browserPath;
            Check(DevToolsClient.TryParseActivePortText("9457\n/devtools/browser/abc\n", out port, out browserPath) &&
                  port == 9457 && browserPath == "/devtools/browser/abc", "应解析内核调试端口文件");
            Check(!DevToolsClient.TryParseActivePortText("", out port, out browserPath), "空端口文件应判为无效");
            Check(!DevToolsClient.TryParseActivePortText("abc\n/devtools/browser/x", out port, out browserPath),
                "非数字端口应判为无效");

            string otherIdentity = BrowserLauncher.BuildArguments(paths, siteId, "id_b", SameUrl);
            string otherSite = BrowserLauncher.BuildArguments(paths, "site_ffffff", "default", SameUrl);
            Check(!otherIdentity.Contains(profileDir), "同站点不同身份应使用不同档案");
            Check(!otherSite.Contains(profileDir), "不同站点应使用不同档案");
            Check(BrowserLauncher.ProfileKey(siteId, "default") !=
                  BrowserLauncher.ProfileKey(siteId, "id_b"), "档案键应按身份区分");
            Check(BrowserLauncher.ProfileKey(siteId, "default") !=
                  BrowserLauncher.ProfileKey("site_ffffff", "default"), "档案键应按站点区分");

            Check(WindowTitleService.AppendIdentity("页面 - Chromium", "管理员") ==
                  "页面 - Chromium - 管理员", "窗口标题应追加身份名");
            Check(WindowTitleService.AppendIdentity("页面 - Chromium - 管理员", "管理员") ==
                  "页面 - Chromium - 管理员", "已含身份名时不应重复追加");
            Check(WindowTitleService.AppendIdentity("页面 - Chromium", "") ==
                  "页面 - Chromium", "身份名为空时保持原标题");
            Check(WindowTitleService.AppendIdentity("页面 - Chromium - 旧名", "新名", "旧名") ==
                  "页面 - Chromium - 新名", "身份重命名应替换旧身份名而非叠加");

            var registry = new ProcessRegistry();
            var launcher = new BrowserLauncher(paths, new LogService(paths), registry);
            var result = launcher.Launch(siteId, "default", SameUrl);
            Check(!result.Ok && result.Error.Contains("内核尚未安装"), "缺少内核时应提示安装");
        }

        private static void TestNormalize()
        {
            var paths = NewPaths("normalize");
            string json =
                "{\"version\":1,\"identities\":[" +
                "{\"id\":\"a\",\"name\":\"A\"}," +
                "{\"id\":\"a\",\"name\":\"重复\"}," +
                "{\"id\":\"b\",\"name\":\"\"}]," +
                "\"sites\":[" +
                "{\"name\":\"站点X\",\"url\":\"https://x.example.com\",\"identityId\":\"missing\"}," +
                "{\"id\":\"\",\"name\":\"\",\"url\":\"https://y.example.com\"}]," +
                "\"settings\":{}}";
            File.WriteAllText(Path.Combine(paths.Root, "config.json"), json, new UTF8Encoding(false));

            var config = new ConfigService(paths, new LogService(paths)).Load();
            Check(config.version == 3, "版本应升级为 3");
            Check(config.identities.Count == 2, "重复身份应去重");
            Check(config.identities[1].name == "b", "空名称应回填 id");
            Check(config.sites[0].identityId == "a", "缺失身份应回退到第一个身份");
            Check(config.sites[1].id.StartsWith("site_"), "空站点 id 应自动生成");
            Check(config.sites[1].name == "https://y.example.com", "空站点名称应回填网址");
            Check(config.settings.lastIdentity == "a", "lastIdentity 应修复为第一个身份");
            Check(config.settings.logKeepDays == 7, "logKeepDays 应修复为 7");
        }

        private static string MakeScript(string name, string version, string runAt = null, string extra = null)
        {
            var lines = new List<string> { "// ==UserScript==" };
            if (name != null)
            {
                lines.Add("// @name " + name);
            }
            if (version != null)
            {
                lines.Add("// @version " + version);
            }
            lines.Add("// @match https://exam.example.com/*");
            lines.Add("// @match http://exam.example.com/*");
            if (runAt != null)
            {
                lines.Add("// @run-at " + runAt);
            }
            lines.Add("// @grant none");
            if (extra != null)
            {
                lines.Add(extra);
            }
            lines.Add("// ==/UserScript==");
            lines.Add("console.log('ok');");
            return string.Join("\n", lines);
        }

        private static void TestParserErrors()
        {
            var parser = new UserscriptParser();
            Func<string, string> codeOf = text =>
            {
                var result = parser.Parse(Encoding.UTF8.GetBytes(text), "e.user.js");
                return result.Ok ? "OK" : result.Code;
            };

            Check(codeOf("console.log(1);") == "E-IMP-001", "缺头部应报 E-IMP-001");
            Check(codeOf("// ==UserScript==\n// @version 1.0\n// @match https://x.example.com/*\n// ==/UserScript==\n") == "E-IMP-002",
                "缺名称应报 E-IMP-002");
            Check(codeOf("// ==UserScript==\n// @name A\n// @version 1.0\n// ==/UserScript==\n") == "E-IMP-003",
                "缺匹配应报 E-IMP-003");

            var gm = parser.Parse(Encoding.UTF8.GetBytes(
                "// ==UserScript==\n// @name A\n// @match https://x.example.com/*\n" +
                "// @grant GM_setValue\n// ==/UserScript==\n"), "g.user.js");
            Check(!gm.Ok && gm.Code == "E-IMP-011" && gm.Message.Contains("GM_setValue"), "GM 接口应报 E-IMP-011");

            var require = parser.Parse(Encoding.UTF8.GetBytes(
                "// ==UserScript==\n// @name A\n// @match https://x.example.com/*\n" +
                "// @require https://cdn.example.com/lib.js\n// ==/UserScript==\n"), "r.user.js");
            Check(!require.Ok && require.Code == "E-IMP-012", "外部 require 应报 E-IMP-012");

            var include = parser.Parse(Encoding.UTF8.GetBytes(
                "// ==UserScript==\n// @name A\n// @include /^https:\\/\\/x/\n// ==/UserScript==\n"), "i.user.js");
            Check(!include.Ok && include.Code == "E-IMP-010", "正则 include 应报 E-IMP-010");

            var plain = Encoding.UTF8.GetBytes(MakeScript("BOM", "1.0"));
            var bom = new byte[plain.Length + 3];
            bom[0] = 0xEF;
            bom[1] = 0xBB;
            bom[2] = 0xBF;
            Array.Copy(plain, 0, bom, 3, plain.Length);
            Check(parser.Parse(bom, "bom.user.js").Code == "E-IMP-007", "BOM 应报 E-IMP-007");

            Check(parser.Parse(new byte[] { 0xFF, 0xFE, 0x41, 0x00 }, "bad.user.js").Code == "E-IMP-008",
                "非 UTF-8 应报 E-IMP-008");
            Check(parser.Parse(new byte[2 * 1024 * 1024 + 1], "big.user.js").Code == "E-IMP-006",
                "超过 2 MB 应报 E-IMP-006");
        }

        private static void TestParserAccept()
        {
            var parser = new UserscriptParser();
            byte[] bytes = Encoding.UTF8.GetBytes(
                MakeScript("gkexam 测试", "0.8.1", "document-start", "// @include https://alt.example.com/*"));
            var result = parser.Parse(bytes, "gk.user.js");

            Check(result.Ok, "合法脚本应通过：" + result.Code + " " + result.Message);
            var script = result.Script;
            Check(script.Name == "gkexam 测试", "名称应解析");
            Check(script.Version == "0.8.1", "版本应解析");
            Check(script.Matches.Count == 3, "2 条 @match + 1 条 @include");
            Check(script.RunAt == "document-start", "run-at 应保留");
            Check(script.Grants.Count == 1 && script.Grants[0] == "none", "grant none 应记录");
            Check(script.Sha256.Length == 64, "SHA256 应为 64 位");
            Check(script.File.StartsWith("s_") && script.File.EndsWith(".user.js") && script.File.Length == 18,
                "文件名为 s_ + 8 位哈希 + .user.js");
            Check(script.Size == bytes.Length, "大小应为字节数");
            Check(script.SourceFile == "gk.user.js", "来源文件名应保留");

            var noVersion = parser.Parse(Encoding.UTF8.GetBytes(MakeScript("无版本", null)), "v.user.js");
            Check(noVersion.Ok && noVersion.Script.Version == "0.0.0", "缺版本应按 0.0.0");
            Check(noVersion.Script.RunAt == "document-idle", "缺 run-at 应为 document-idle");

            var same = parser.Parse(bytes, "again.user.js");
            Check(same.Script.File == script.File, "同一内容文件哈希应一致");
        }

        private static void TestVersionCompare()
        {
            Check(UserscriptParser.CompareVersions("0.10.0", "0.8.1") > 0, "0.10.0 应高于 0.8.1");
            Check(UserscriptParser.CompareVersions("0.8.1", "0.10.0") < 0, "0.8.1 应低于 0.10.0");
            Check(UserscriptParser.CompareVersions("1.0", "1.0.0") == 0, "1.0 与 1.0.0 应相等");
            Check(UserscriptParser.CompareVersions("2.0", "1.9.9") > 0, "2.0 应高于 1.9.9");
            Check(UserscriptParser.CompareVersions("0.0.0", "0.0.0") == 0, "同版本应相等");
        }

        private static void TestImportFlow()
        {
            var paths = NewPaths("import");
            var log = new LogService(paths);
            var config = new ConfigService(paths, log).Load();
            var parser = new UserscriptParser();
            var service = new ImportService(paths);

            var bytes1 = Encoding.UTF8.GetBytes(MakeScript("测试脚本", "0.8.1"));
            var parsed1 = parser.Parse(bytes1, "a.user.js");
            var first = service.ImportParsed(bytes1, parsed1.Script, config, null);
            Check(first.Ok && !first.Skipped && !first.Replaced, "首次导入应成功：" + first.Message);
            Check(config.scripts.Count == 1 && config.scripts[0].order == 1, "首次导入 order 应为 1");
            var entry = config.scripts[0];
            Check(entry.enabled, "新导入默认启用");
            Check(File.Exists(Path.Combine(paths.ScriptsDir, entry.file)), "脚本应写入 data/scripts");
            DateTimeOffset importedAt;
            Check(DateTimeOffset.TryParse(entry.importedAt, out importedAt), "导入时间应为 ISO 格式");
            string firstFile = entry.file;

            var again = service.ImportParsed(bytes1, parser.Parse(bytes1, "b.user.js").Script, config, null);
            Check(again.Ok && again.Skipped && config.scripts.Count == 1, "同内容重复导入应跳过");

            var bytes2 = Encoding.UTF8.GetBytes(MakeScript("测试脚本", "0.9.0"));
            var second = service.ImportParsed(bytes2, parser.Parse(bytes2, "c.user.js").Script, config,
                (e, p, c) => ConflictChoice.Replace);
            Check(second.Ok && second.Replaced && config.scripts.Count == 1, "同名更高版本应覆盖");
            Check(config.scripts[0].version == "0.9.0", "覆盖后版本应更新");
            Check(!File.Exists(Path.Combine(paths.ScriptsDir, firstFile)), "旧版本源文件应清理");
            Check(!string.IsNullOrEmpty(second.BackupPath) && File.Exists(second.BackupPath),
                "覆盖前应备份旧文件");

            var bytes3 = Encoding.UTF8.GetBytes(MakeScript("测试脚本", "0.9.1"));
            var third = service.ImportParsed(bytes3, parser.Parse(bytes3, "d.user.js").Script, config,
                (e, p, c) => ConflictChoice.AddNew);
            Check(third.Ok && !third.Replaced && config.scripts.Count == 2, "另存应新增条目");
            Check(config.scripts[1].order == 2, "另存条目 order 应递增");

            var bytes4 = Encoding.UTF8.GetBytes(MakeScript("测试脚本", "0.9.2"));
            var cancel = service.ImportParsed(bytes4, parser.Parse(bytes4, "e.user.js").Script, config,
                (e, p, c) => ConflictChoice.Cancel);
            Check(!cancel.Ok && cancel.Code == "E-IMP-020" && config.scripts.Count == 2, "取消不应改动配置");

            new ConfigService(paths, log).Save(config);
            var loaded = new ConfigService(paths, new LogService(paths)).Load();
            Check(loaded.scripts.Count == 2, "脚本配置应回读");
            Check(loaded.scripts[0].version == "0.9.0" && loaded.scripts[0].matches.Count == 2,
                "版本与匹配规则应回读");
            Check(loaded.scripts[0].enabled, "启用状态应回读");
        }

        private static void TestScriptEditorSave()
        {
            var paths = NewPaths("editor");
            var log = new LogService(paths);
            var config = new ConfigService(paths, log).Load();
            var service = new ImportService(paths);

            var created = service.ImportText(MakeScript("编辑器脚本", "1.0.0"), "编辑器.user.js", config, null);
            Check(created.Ok && !created.Skipped, "编辑器新建应成功：" + created.Message);
            var entry = created.Entry;
            Check(config.scripts.Count == 1 && entry.enabled, "新建脚本应启用");
            byte[] onDisk = File.ReadAllBytes(Path.Combine(paths.ScriptsDir, entry.file));
            Check(onDisk.Length > 3 && !(onDisk[0] == 0xEF && onDisk[1] == 0xBB && onDisk[2] == 0xBF),
                "编辑器保存不应带 BOM");

            var empty = service.ImportText(null, "编辑器.user.js", config, null);
            Check(!empty.Ok && empty.Code == "E-IMP-001", "空内容应报 E-IMP-001");
            var invalid = service.ImportText("console.log(1);", "编辑器.user.js", config, null);
            Check(!invalid.Ok && invalid.Code == "E-IMP-001", "无头部应报 E-IMP-001");

            entry.enabled = false;
            entry.order = 7;
            string oldFile = entry.file;
            bool resolverCalled = false;
            var edited = service.ImportText(
                MakeScript("编辑器脚本", "1.1.0"),
                "编辑器.user.js",
                config,
                (e, p, c) =>
                {
                    resolverCalled = true;
                    return ConflictChoice.Cancel;
                },
                entry);
            Check(edited.Ok && !edited.Skipped && ReferenceEquals(edited.Entry, entry),
                "编辑保存应沿用同一条目：" + edited.Message);
            Check(!resolverCalled, "编辑保存不应触发冲突对话框");
            Check(entry.version == "1.1.0" && !entry.enabled, "编辑应更新版本并保留禁用状态");
            Check(entry.order == 7, "编辑应保留排序");
            Check(!File.Exists(Path.Combine(paths.ScriptsDir, oldFile)), "编辑后旧文件应清理");
            Check(!string.IsNullOrEmpty(edited.BackupPath) && File.Exists(edited.BackupPath),
                "编辑覆盖前应备份");

            var same = service.ImportText(
                MakeScript("编辑器脚本", "1.1.0"), "编辑器.user.js", config, null, entry);
            Check(same.Ok && same.Skipped, "内容未变化应跳过");

            var renamed = service.ImportText(
                MakeScript("编辑器脚本改", "1.2.0"), "编辑器.user.js", config, null, entry);
            Check(renamed.Ok && renamed.Entry.name == "编辑器脚本改", "编辑可改名");
            Check(config.scripts.Count == 1, "改名不应新增条目");

            var otherBytes = Encoding.UTF8.GetBytes(MakeScript("另一个脚本", "1.0.0"));
            var other = service.ImportParsed(
                otherBytes,
                new UserscriptParser().Parse(otherBytes, "o.user.js").Script,
                config,
                null);
            Check(other.Ok, "冲突测试需先导入另一脚本");

            var collide = service.ImportText(
                MakeScript("另一个脚本", "2.0.0"), "编辑器.user.js", config, null, entry);
            Check(!collide.Ok && collide.Code == "E-IMP-023", "编辑改名撞名应报 E-IMP-023");
            Check(entry.name == "编辑器脚本改", "撞名失败不应改变名称");

            new ConfigService(paths, log).Save(config);
            var loaded = new ConfigService(paths, new LogService(paths)).Load();
            Check(loaded.scripts.Count == 2 && loaded.scripts.Any(s => s.name == "另一个脚本"),
                "编辑器保存结果应回读");
        }

        private static void TestBackupRetention()
        {
            var paths = NewPaths("backup");
            string fileName = "s_deadbeef.user.js";
            File.WriteAllBytes(Path.Combine(paths.ScriptsDir, fileName), Encoding.UTF8.GetBytes("x"));
            for (int i = 0; i < 4; i++)
            {
                ScriptStorage.Backup(paths, fileName);
            }

            string dir = Path.Combine(paths.BackupDir, "scripts", "s_deadbeef");
            Check(Directory.Exists(dir), "备份目录应存在");
            Check(Directory.GetFiles(dir, "*.user.js").Length == 3, "每个脚本最多保留 3 份备份");
        }

        private static void TestScriptDelete()
        {
            var paths = NewPaths("delete");
            var config = ConfigService.CreateDefault();
            var parser = new UserscriptParser();
            var importer = new ImportService(paths);
            var bytes = Encoding.UTF8.GetBytes(MakeScript("待删除", "1.0.0"));
            var imported = importer.ImportParsed(bytes, parser.Parse(bytes, "d.user.js").Script, config, null);
            Check(imported.Ok, "删除测试需先导入");

            var entry = config.scripts[0];
            string canonical = Path.Combine(paths.ScriptsDir, entry.file);
            var result = new ScriptService().Delete(paths, config, entry);
            Check(result.Ok, "删除应成功：" + result.Error);
            Check(config.scripts.Count == 0, "删除后配置应清空");
            Check(!File.Exists(canonical), "删除后源文件应移走");
            string baseName = Path.GetFileName(entry.file);
            baseName = baseName.Substring(0, baseName.Length - ".user.js".Length);
            string dir = Path.Combine(paths.BackupDir, "scripts", baseName);
            Check(Directory.Exists(dir) && Directory.GetFiles(dir, "*.user.js").Length == 1,
                "删除前应备份源文件");
        }

        private static ScriptEntry AddScript(AppPaths paths, AppConfig config, string name, string runAt,
            int order, bool enabled, string fileName, bool writeFile = true)
        {
            var entry = new ScriptEntry
            {
                name = name,
                version = "1.0.0",
                file = fileName,
                matches = new List<string> { "https://exam.example.com/*" },
                runAt = runAt,
                order = order,
                enabled = enabled,
                size = 16
            };
            config.scripts.Add(entry);
            if (writeFile)
            {
                File.WriteAllBytes(Path.Combine(paths.ScriptsDir, fileName),
                    Encoding.UTF8.GetBytes("// " + name + "\n"));
            }
            return entry;
        }

        private static void TestScriptSync()
        {
            var paths = NewPaths("sync");
            var config = ConfigService.CreateDefault();
            AddScript(paths, config, "甲", "document-idle", 1, true, "s_11111111.user.js");
            AddScript(paths, config, "乙", "document-start", 2, true, "s_22222222.user.js");
            AddScript(paths, config, "丙", "document-idle", 3, false, "s_33333333.user.js");
            File.WriteAllText(Path.Combine(paths.ExtScriptsDir, "s_99999999.user.js"), "stale");

            var service = new ScriptLibraryService();
            var sync = service.Sync(paths, config);
            Check(sync.Ok, "同步应成功：" + sync.Error);
            Check(sync.Copied == 2, "应复制 2 个启用脚本");
            Check(sync.Removed == 1, "应清理 1 个过期脚本");
            Check(sync.Total == 2, "同步总数应为 2");
            Check(File.Exists(Path.Combine(paths.ExtScriptsDir, "s_11111111.user.js")), "启用脚本应进入 ext/scripts");
            Check(File.Exists(Path.Combine(paths.ExtScriptsDir, "s_22222222.user.js")), "第二个启用脚本应进入 ext/scripts");
            Check(!File.Exists(Path.Combine(paths.ExtScriptsDir, "s_33333333.user.js")), "禁用脚本不应同步");
            Check(!File.Exists(Path.Combine(paths.ExtScriptsDir, "s_99999999.user.js")), "过期脚本应被清理");

            var again = service.Sync(paths, config);
            Check(again.Copied == 0 && again.Removed == 0, "重复同步应无变化");

            File.WriteAllBytes(Path.Combine(paths.ScriptsDir, "s_11111111.user.js"), Encoding.UTF8.GetBytes("// changed"));
            var changed = service.Sync(paths, config);
            Check(changed.Copied == 1, "内容变化应重新复制");
            Check(File.ReadAllText(Path.Combine(paths.ExtScriptsDir, "s_11111111.user.js")) == "(function () {\n// changed\n})();\n",
                "ext 中内容应更新为函数包裹形式");

            AddScript(paths, config, "顶层返回", "document-idle", 6, true, "s_55555555.user.js");
            File.WriteAllBytes(Path.Combine(paths.ScriptsDir, "s_55555555.user.js"),
                Encoding.UTF8.GetBytes("if (true) {\n  return;\n}\n"));
            var wrapped = service.Sync(paths, config);
            Check(wrapped.Ok && wrapped.Copied == 1, "含顶层 return 的脚本应可同步");
            string wrappedText = File.ReadAllText(Path.Combine(paths.ExtScriptsDir, "s_55555555.user.js"));
            Check(wrappedText.StartsWith("(function () {\n") && wrappedText.TrimEnd().EndsWith("})();"),
                "顶层 return 应被包裹进函数");

            AddScript(paths, config, "缺失", "document-idle", 5, true, "s_44444444.user.js", false);
            var missing = service.Sync(paths, config);
            Check(missing.Warnings.Any(w => w.Contains("缺失")), "缺失源文件应给出警告");
            Check(!File.Exists(Path.Combine(paths.ExtScriptsDir, "s_44444444.user.js")), "缺失源文件不应复制");
        }

        private static void TestKernelSecurity()
        {
            var paths = NewPaths("kernel");
            string exe = Path.Combine(paths.ChromiumDir, "chromium.exe");
            File.WriteAllBytes(exe, new byte[] { 0x4D, 0x5A });

            Check(KernelSecurityService.EnsureReadable(paths, null), "应为内核目录授予 AppContainer 读取权限");
            Check(KernelSecurityService.EnsureReadable(paths, null), "权限已存在时应直接返回成功");
        }

        private static void TestStartupGuards()
        {
            string name = YouhouApp.App.MutexName;
            Check(name == @"Local\YouhouApp.Browser", "单实例互斥名应为固定的全机唯一名称");
            Check(name.StartsWith(@"Local\"), "互斥名应限定在当前用户会话命名空间");
            Check(name.Split('.').Length == 2, "互斥名不应附带目录哈希后缀");

            string missing = YouhouApp.App.BuildStartupFailureMessage(
                new FileNotFoundException("未能加载文件或程序集 Newtonsoft.Json", "Newtonsoft.Json.dll"));
            Check(missing.Contains("缺少运行文件"), "缺文件提示应说明缺少运行文件");
            Check(missing.Contains("完整解压"), "缺文件提示应要求先完整解压");
            Check(missing.Contains("YouhouBrowser.exe"), "缺文件提示应指明运行文件");
            Check(missing.Contains("Newtonsoft.Json"), "缺文件提示应保留原始错误详情");

            string generic = YouhouApp.App.BuildStartupFailureMessage(new InvalidOperationException("boom"));
            Check(generic.Contains("启动失败") && generic.Contains("boom"), "通用启动失败提示应包含原因");
        }

        private static void TestManifest()
        {
            var paths = NewPaths("manifest");
            var config = ConfigService.CreateDefault();
            AddScript(paths, config, "空闲", "document-idle", 1, true, "s_aaaa0001.user.js");
            AddScript(paths, config, "启动", "document-start", 2, true, "s_aaaa0002.user.js");
            AddScript(paths, config, "结束", "document-end", 3, true, "s_aaaa0003.user.js");
            AddScript(paths, config, "空闲先", "document-idle", 0, true, "s_aaaa0004.user.js");
            AddScript(paths, config, "停用", "document-start", 0, false, "s_aaaa0005.user.js");
            AddScript(paths, config, "缺失", "document-idle", 9, true, "s_aaaa0006.user.js", false);

            var result = new ManifestService().Generate(paths, config);
            Check(result.Ok, "manifest 应生成成功：" + result.Error);
            Check(result.ScriptCount == 4, "应写入 4 个启用且存在的脚本");
            Check(File.Exists(result.Path), "manifest.json 应存在");
            Check(!File.Exists(result.Path + ".tmp"), "不应残留 .tmp");

            byte[] raw = File.ReadAllBytes(result.Path);
            Check(raw.Length < 3 || !(raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF),
                "manifest 应为 UTF-8 无 BOM");

            var json = JObject.Parse(File.ReadAllText(result.Path));
            Check((int)json["manifest_version"] == 3, "manifest_version 应为 3");
            var scripts = (JArray)json["content_scripts"];
            Check(scripts.Count == 4, "content_scripts 应有 4 条");
            Check((string)scripts[0]["js"][0] == "scripts/s_aaaa0002.user.js", "document-start 应排最前");
            Check((string)scripts[1]["js"][0] == "scripts/s_aaaa0003.user.js", "document-end 应排第二");
            Check((string)scripts[2]["js"][0] == "scripts/s_aaaa0004.user.js", "同 run-at 内 order 小者在前");
            Check((string)scripts[3]["js"][0] == "scripts/s_aaaa0001.user.js", "同 run-at 内 order 大者在后");
            Check((string)scripts[0]["run_at"] == "document_start", "run_at 应转为下划线形式");
            Check((string)scripts[2]["run_at"] == "document_idle", "document-idle 应转为 document_idle");
            Check((string)scripts[2]["world"] == "MAIN", "world 应为 MAIN");
            Check(((JArray)scripts[2]["matches"]).Count == 1, "matches 应保留匹配规则");
            Check(!scripts.Any(s => (string)s["js"][0] == "scripts/s_aaaa0005.user.js"), "禁用脚本不应写入");
            Check(!scripts.Any(s => (string)s["js"][0] == "scripts/s_aaaa0006.user.js"), "缺失脚本不应写入");
            Check(result.Warnings.Any(w => w.Contains("缺失")), "缺失脚本应给出警告");

            var emptyPaths = NewPaths("manifest-empty");
            var empty = new ManifestService().Generate(emptyPaths, ConfigService.CreateDefault());
            Check(empty.Ok && empty.ScriptCount == 0, "空脚本库应生成空 manifest");
            var emptyJson = JObject.Parse(File.ReadAllText(empty.Path));
            Check(((JArray)emptyJson["content_scripts"]).Count == 0, "空 manifest 的 content_scripts 应为空数组");
        }

        private static void TestRealGkexam()
        {
            const string path = @"F:\UserFiles\DeskTop\gkexam-1246-1340 (1).user.js";
            if (!File.Exists(path))
            {
                Console.WriteLine("  (未找到真实脚本，跳过)");
                return;
            }

            var paths = NewPaths("gkexam");
            var config = new ConfigService(paths, new LogService(paths)).Load();
            var importer = new ImportService(paths);
            var result = importer.Import(path, config, null);

            Check(result.Ok, "真实脚本应导入成功：" + result.Code + " " + result.Message);
            var entry = config.scripts[0];
            Check(entry.name.Contains("gkexam"), "名称应包含 gkexam");
            Check(entry.version == "0.8.1", "版本应为 0.8.1");
            Check(entry.matches.Count == 2, "应有 https/http 两条匹配");
            Check(entry.runAt == "document-idle", "run-at 应为 document-idle");
            Check(entry.grants.Count == 1 && entry.grants[0] == "none", "应记录 grant none");
            Check(entry.size == new FileInfo(path).Length, "大小应与源文件一致");
            Check(File.Exists(Path.Combine(paths.ScriptsDir, entry.file)), "源文件应写入脚本库");
        }

        private static void TestPortablePackage()
        {
            var paths = NewPaths("package");
            File.WriteAllText(Path.Combine(paths.Root, "YouhouBrowser.exe"), "stub");
            File.WriteAllText(Path.Combine(paths.Root, "YouhouBrowser.exe.config"), "stub");
            File.WriteAllText(Path.Combine(paths.Root, "Newtonsoft.Json.dll"), "stub");
            File.WriteAllText(Path.Combine(paths.Root, "LICENSE.txt"), "license");
            File.WriteAllText(Path.Combine(paths.Root, "README.txt"), "readme");
            File.WriteAllText(Path.Combine(paths.Root, "config.json.bak"), "backup");
            File.WriteAllText(Path.Combine(paths.ChromiumDir, "chromium.exe"), "stub");
            File.WriteAllText(Path.Combine(paths.ChromiumDir, "icudtl.dat"), "icu");
            string licensesDir = Path.Combine(paths.Root, "LICENSES");
            Directory.CreateDirectory(licensesDir);
            File.WriteAllText(Path.Combine(licensesDir, "NOTICE.txt"), "notice");

            File.WriteAllText(Path.Combine(paths.ProfilesDir, "cookie"), "secret");
            File.WriteAllText(Path.Combine(paths.LogsDir, "app.log"), "log");
            File.WriteAllText(Path.Combine(paths.BackupDir, "old.user.js"), "backup");
            File.WriteAllText(Path.Combine(paths.ExtDir, "manifest.json"), "{}");
            File.WriteAllText(Path.Combine(paths.ScriptsDir, "s_orphan.user.js"), "orphan");

            var config = ConfigService.CreateDefault();
            config.identities.Add(new IdentityEntry { id = "id_b", name = "账号B", note = "" });
            config.sites.Add(new SiteEntry
            {
                id = "site_test",
                name = "测试站",
                url = SameUrl,
                identityId = "default"
            });
            config.sites.Add(new SiteEntry
            {
                id = "site_test2",
                name = "测试站2",
                url = SameUrl,
                identityId = "id_b"
            });

            var parser = new UserscriptParser();
            byte[] scriptBytes = Encoding.UTF8.GetBytes(MakeScript("打包测试", "1.0.0"));
            var parsed = parser.Parse(scriptBytes, "p.user.js");
            Check(parsed.Ok, "打包测试脚本应解析成功");
            var imported = new ImportService(paths).ImportParsed(scriptBytes, parsed.Script, config, null);
            Check(imported.Ok, "打包测试脚本应导入成功：" + imported.Message);

            var script = config.scripts[0];
            script.sourceFile = @"C:\Users\me\Desktop\p.user.js";
            string scriptPath = Path.Combine(paths.ScriptsDir, script.file);

            var service = new PortablePackageService(paths, config, new LogService(paths));
            var plan = service.BuildPlan();
            Check(plan.SiteCount == 2, "打包清单应统计 2 个站点");
            Check(plan.IdentityCount == 2, "打包清单应统计 2 个身份");
            Check(plan.ScriptCount == 1 && plan.EnabledScriptCount == 1, "打包清单应统计 1 个启用脚本");
            Check(plan.Files.Any(f => f.EntryPath == "YouhouBrowser.exe"), "应包含启动器");
            Check(plan.Files.Any(f => f.EntryPath == "chromium/chromium.exe"), "应包含内核");
            Check(plan.Files.Any(f => f.EntryPath == "LICENSES/NOTICE.txt"), "应包含许可目录");
            Check(plan.Files.Any(f => f.EntryPath == "data/scripts/" + script.file), "应包含脚本");
            Check(!plan.Files.Any(f => f.EntryPath.StartsWith("profiles/")), "不应包含登录档案");
            Check(!plan.Files.Any(f => f.EntryPath.StartsWith("logs/")), "不应包含日志");
            Check(!plan.Files.Any(f => f.EntryPath.StartsWith("data/backup/")), "不应包含备份");
            Check(!plan.Files.Any(f => f.EntryPath.StartsWith("ext/")), "不应包含扩展缓存");
            Check(!plan.Files.Any(f => f.EntryPath == "data/scripts/s_orphan.user.js"), "不应包含孤儿脚本");

            string output = Path.Combine(_tempRoot, "portable-output.zip");
            var result = service.Create(plan, output, null, CancellationToken.None);
            Check(result.Ok, "打包应成功：" + result.Error);
            Check(File.Exists(output), "打包后 zip 应存在");
            Check(result.Size > 0, "zip 大小应大于 0");
            Check(result.Sha256 != null && result.Sha256.Length == 64, "应返回 SHA256");

            string root = Path.GetFileNameWithoutExtension(output);
            using (var zip = ZipFile.OpenRead(output))
            {
                var names = zip.Entries.Select(e => e.FullName).ToList();
                Check(names.Contains(root + "/YouhouBrowser.exe"), "zip 应包含顶层启动器");
                Check(names.Contains(root + "/chromium/chromium.exe"), "zip 应包含内核");
                Check(names.Contains(root + "/data/scripts/" + script.file), "zip 应包含脚本");
                Check(names.Contains(root + "/config.json"), "zip 应包含配置");
                Check(names.Contains(root + "/README-PACKAGE.txt"), "zip 应包含打包说明");
                Check(!names.Any(n => n.StartsWith(root + "/profiles/")), "zip 不应包含登录档案");
                Check(!names.Any(n => n.StartsWith(root + "/logs/")), "zip 不应包含日志");
                Check(!names.Any(n => n.StartsWith(root + "/data/backup/")), "zip 不应包含备份");
                Check(!names.Any(n => n.StartsWith(root + "/ext/")), "zip 不应包含扩展缓存");
                Check(!names.Any(n => n == root + "/config.json.bak"), "zip 不应包含配置备份");
                Check(!names.Any(n => n == root + "/data/scripts/s_orphan.user.js"), "zip 不应包含孤儿脚本");

                var configEntry = zip.GetEntry(root + "/config.json");
                Check(configEntry != null, "zip 应包含 config.json");
                string json;
                using (var reader = new StreamReader(configEntry.Open(), Encoding.UTF8, true))
                {
                    json = reader.ReadToEnd();
                }
                Check(!json.Contains(@"C:\Users\me"), "配置快照不应包含本机导入路径");
                var packaged = JObject.Parse(json);
                Check(((JArray)packaged["scripts"]).Count == 1, "配置快照应保留脚本");
                Check(packaged["scripts"][0]["sourceFile"] == null, "配置快照应移除 sourceFile");

                var readmeEntry = zip.GetEntry(root + "/README-PACKAGE.txt");
                string readme;
                using (var reader = new StreamReader(readmeEntry.Open(), Encoding.UTF8, true))
                {
                    readme = reader.ReadToEnd();
                }
                Check(readme.Contains("不包含登录档案"), "打包说明应提示不含登录档案");
            }

            var cts = new CancellationTokenSource();
            cts.Cancel();
            string canceledPath = Path.Combine(_tempRoot, "portable-cancel.zip");
            var canceled = service.Create(plan, canceledPath, null, cts.Token);
            Check(canceled.Canceled, "取消后应返回取消状态");
            Check(!File.Exists(canceledPath), "取消后不应生成 zip");
            Check(!Directory.GetFiles(_tempRoot, "*.partial", SearchOption.AllDirectories).Any(),
                "取消后不应残留 partial 文件");

            byte[] savedScript = File.ReadAllBytes(scriptPath);
            File.Delete(scriptPath);
            bool missingBlocked = false;
            try
            {
                service.BuildPlan();
            }
            catch (InvalidOperationException ex)
            {
                missingBlocked = ex.Message.Contains("源文件缺失");
            }
            Check(missingBlocked, "脚本源文件缺失时应阻止打包");
            File.WriteAllBytes(scriptPath, savedScript);

            File.Delete(Path.Combine(paths.ChromiumDir, "chromium.exe"));
            bool kernelBlocked = false;
            try
            {
                service.BuildPlan();
            }
            catch (InvalidOperationException ex)
            {
                kernelBlocked = ex.Message.Contains("缺少内核");
            }
            Check(kernelBlocked, "内核缺失时应阻止打包");
        }

        private static void TestProcessRegistry()
        {
            var registry = new ProcessRegistry();
            var info = new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 > nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var process = Process.Start(info);
            Check(process != null, "测试进程应启动");
            registry.Track("site_a1b2c3/default", process);
            Check(registry.AnyRunning, "登记后应显示运行中");
            Check(registry.IsRunning("site_a1b2c3/default"), "档案应处于运行中");
            Check(registry.IsAnyRunning(key => key.StartsWith("site_a1b2c3/")), "按站点前缀应能匹配档案");
            Check(!registry.IsAnyRunning(key => key.StartsWith("site_ffffff/")), "其他站点前缀不应匹配");

            int closed = registry.CloseAll(TimeSpan.FromSeconds(1));
            Check(closed == 1, "应关闭 1 个进程");
            for (int i = 0; i < 30 && registry.AnyRunning; i++)
            {
                Thread.Sleep(100);
            }
            Check(!registry.AnyRunning, "关闭后不应有运行中进程");
        }
    }
}

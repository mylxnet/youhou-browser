using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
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
            var sites = new SiteService();
            identities.EnsureProfileDirectories(config);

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

            int profileCount = Directory.GetDirectories(paths.ProfilesDir).Length;
            Check(profileCount == 2, "身份档案目录应为 2 个");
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
            var sites = new SiteService();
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
            File.WriteAllText(Path.Combine(paths.ProfilesDir, unused.id, "marker.txt"), "x");
            var deleted = identities.Delete(config, unused.id);
            Check(deleted.Ok, "未引用身份应可删除：" + deleted.Error);
            Check(!Directory.Exists(Path.Combine(paths.ProfilesDir, unused.id)), "档案目录应已移走");
            string backupRoot = Path.Combine(paths.BackupDir, "deleted-profiles");
            Check(Directory.Exists(backupRoot) && Directory.GetDirectories(backupRoot).Length == 1,
                "档案应移入备份目录");
        }

        private static void TestSiteValidation()
        {
            var config = ConfigService.CreateDefault();
            Check(SiteService.Validate(config, "", SameUrl, "default") == "站点名称不能为空", "空名称校验");
            Check(SiteService.Validate(config, "站点", "ftp://x", "default") != null, "非 http 协议校验");
            Check(SiteService.Validate(config, "站点", "not-a-url", "default") != null, "非法网址校验");
            Check(SiteService.Validate(config, "站点", SameUrl, "missing") == "请选择站点绑定的身份", "身份校验");
            Check(SiteService.Validate(config, "站点", SameUrl, "default") == null, "合法站点应通过");

            var service = new SiteService();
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

            service.Delete(config, entry.id);
            Check(config.sites.Count == 0, "删除后站点数应为 0");
        }

        private static void TestBuildArguments()
        {
            var paths = NewPaths("args");
            string args = BrowserLauncher.BuildArguments(paths, "default", SameUrl);

            Check(args.Contains("--user-data-dir=\"" + Path.Combine(paths.ProfilesDir, "default") + "\""),
                "应包含身份档案目录");
            Check(args.Contains("--load-extension=\"" + paths.ExtDir + "\""), "应加载扩展目录");
            Check(args.Contains("--disable-extensions-except=\"" + paths.ExtDir + "\""), "应限定扩展目录");
            Check(args.Contains("\"" + SameUrl + "\""), "网址应为最后一个参数");
            Check(args.Contains("--no-first-run"), "应包含静默启动参数");

            var registry = new ProcessRegistry();
            var launcher = new BrowserLauncher(paths, new LogService(paths), registry);
            var result = launcher.Launch("default", SameUrl);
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
            registry.Track("default", process);
            Check(registry.AnyRunning, "登记后应显示运行中");
            Check(registry.IsRunning("default"), "身份应处于运行中");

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

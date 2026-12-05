using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class ConfigService
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include
        };

        private readonly AppPaths _paths;
        private readonly LogService _log;

        public ConfigService(AppPaths paths, LogService log)
        {
            _paths = paths;
            _log = log;
        }

        public string ConfigPath
        {
            get { return Path.Combine(_paths.Root, "config.json"); }
        }

        public AppConfig Load()
        {
            if (!File.Exists(ConfigPath))
            {
                var created = CreateDefault();
                Save(created);
                _log.Info("未找到 config.json，已生成默认配置");
                return created;
            }

            AppConfig config;
            try
            {
                string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                config = JsonConvert.DeserializeObject<AppConfig>(json, JsonSettings);
                if (config == null)
                {
                    throw new InvalidDataException("配置内容为空");
                }
            }
            catch (Exception ex)
            {
                string corruptPath = Path.Combine(
                    _paths.Root,
                    "config.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                try
                {
                    File.Move(ConfigPath, corruptPath);
                }
                catch
                {
                    // 改名失败也继续用默认配置启动
                }
                _log.Warn("配置损坏，已备份为 " + Path.GetFileName(corruptPath) + "；原因：" + ex.Message);
                config = CreateDefault();
                Save(config);
                return config;
            }

            Normalize(config);
            return config;
        }

        public void Save(AppConfig config)
        {
            string json = JsonConvert.SerializeObject(config, JsonSettings);
            string tempPath = ConfigPath + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));

            if (File.Exists(ConfigPath))
            {
                File.Replace(tempPath, ConfigPath, ConfigPath + ".bak", true);
            }
            else
            {
                File.Move(tempPath, ConfigPath);
            }
        }

        public static AppConfig CreateDefault()
        {
            return new AppConfig
            {
                version = 3,
                identities = new List<IdentityEntry>
                {
                    new IdentityEntry { id = "default", name = "默认", note = "" }
                },
                scripts = new List<ScriptEntry>(),
                sites = new List<SiteEntry>(),
                cert = new CertConfig { allowSelfSigned = true, spkiHashes = new List<string>() },
                settings = new SettingsEntry { lastIdentity = "default", logKeepDays = 7 }
            };
        }

        private void Normalize(AppConfig config)
        {
            config.version = 3;

            if (config.identities == null)
            {
                config.identities = new List<IdentityEntry>();
            }
            config.identities.RemoveAll(i => i == null || string.IsNullOrWhiteSpace(i.id));
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            config.identities.RemoveAll(i => !seenIds.Add(i.id));
            foreach (var identity in config.identities)
            {
                if (string.IsNullOrWhiteSpace(identity.name))
                {
                    identity.name = identity.id;
                }
            }
            if (config.identities.Count == 0)
            {
                config.identities.Add(new IdentityEntry { id = "default", name = "默认", note = "" });
            }

            if (config.scripts == null)
            {
                config.scripts = new List<ScriptEntry>();
            }

            if (config.sites == null)
            {
                config.sites = new List<SiteEntry>();
            }
            config.sites.RemoveAll(s => s == null);
            var siteIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var site in config.sites)
            {
                if (string.IsNullOrWhiteSpace(site.id))
                {
                    site.id = NewUniqueId("site_", siteIds);
                }
                siteIds.Add(site.id);

                if (string.IsNullOrWhiteSpace(site.name))
                {
                    site.name = site.url;
                }
                if (!IdentityExists(config, site.identityId))
                {
                    string fallback = config.identities[0].id;
                    _log.Warn("站点「" + site.name + "」的身份缺失，已改绑为「" +
                              config.identities[0].name + "」");
                    site.identityId = fallback;
                }
            }

            config.scripts.RemoveAll(s => s == null || string.IsNullOrWhiteSpace(s.file));
            var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            config.scripts.RemoveAll(s => !seenFiles.Add(s.file));
            int nextOrder = 1;
            foreach (var script in config.scripts)
            {
                if (string.IsNullOrWhiteSpace(script.name))
                {
                    script.name = script.file;
                }
                if (string.IsNullOrWhiteSpace(script.version))
                {
                    script.version = "0.0.0";
                }
                if (script.matches == null)
                {
                    script.matches = new List<string>();
                }
                script.runAt = UserscriptParser.NormalizeRunAt(script.runAt);
                if (script.grants == null)
                {
                    script.grants = new List<string>();
                }
                if (script.requires == null)
                {
                    script.requires = new List<string>();
                }
                if (script.order <= 0)
                {
                    script.order = nextOrder;
                }
                nextOrder = Math.Max(nextOrder, script.order + 1);
            }

            if (config.cert == null)
            {
                config.cert = new CertConfig { allowSelfSigned = true, spkiHashes = new List<string>() };
            }
            if (config.cert.spkiHashes == null)
            {
                config.cert.spkiHashes = new List<string>();
            }
            if (config.settings == null)
            {
                config.settings = new SettingsEntry();
            }
            if (config.settings.logKeepDays <= 0)
            {
                config.settings.logKeepDays = 7;
            }
            if (!IdentityExists(config, config.settings.lastIdentity))
            {
                config.settings.lastIdentity = config.identities[0].id;
            }
        }

        private static bool IdentityExists(AppConfig config, string identityId)
        {
            if (string.IsNullOrWhiteSpace(identityId))
            {
                return false;
            }
            return config.identities.Exists(i => string.Equals(i.id, identityId, StringComparison.OrdinalIgnoreCase));
        }

        private static string NewUniqueId(string prefix, HashSet<string> existing)
        {
            string id;
            do
            {
                id = prefix + Guid.NewGuid().ToString("N").Substring(0, 6);
            }
            while (existing.Contains(id));
            return id;
        }
    }
}

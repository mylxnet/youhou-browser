using System;
using System.IO;
using System.Linq;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class SiteService
    {
        private readonly AppPaths _paths;
        private readonly LogService _log;

        public SiteService(AppPaths paths, LogService log)
        {
            _paths = paths;
            _log = log;
        }
        public SiteEntry Add(AppConfig config, string name, string url, string identityId)
        {
            string error = Validate(config, name, url, identityId);
            if (error != null)
            {
                throw new ArgumentException(error);
            }

            var entry = new SiteEntry
            {
                id = NewSiteId(config),
                name = name.Trim(),
                url = url.Trim(),
                identityId = identityId
            };
            config.sites.Add(entry);
            return entry;
        }

        public void Update(AppConfig config, SiteEntry entry, string name, string url, string identityId)
        {
            string error = Validate(config, name, url, identityId);
            if (error != null)
            {
                throw new ArgumentException(error);
            }

            entry.name = name.Trim();
            entry.url = url.Trim();
            entry.identityId = identityId;
        }

        public void Delete(AppConfig config, string siteId)
        {
            config.sites.RemoveAll(s => string.Equals(s.id, siteId, StringComparison.OrdinalIgnoreCase));

            string profileDir = Path.Combine(_paths.ProfilesDir, siteId);
            if (!Directory.Exists(profileDir))
            {
                return;
            }

            string backupDir = Path.Combine(
                _paths.BackupDir,
                "deleted-sites",
                siteId + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(Path.GetDirectoryName(backupDir));
            Directory.Move(profileDir, backupDir);
            _log.Info("站点档案已移入 data/backup/deleted-sites：" + siteId);
        }

        public static string Validate(AppConfig config, string name, string url, string identityId)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "站点名称不能为空";
            }
            if (name.Trim().Length > 40)
            {
                return "站点名称不能超过 40 个字";
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                return "网址不能为空";
            }
            if (url.Trim().Length > 2048)
            {
                return "网址过长";
            }

            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return "网址需以 http:// 或 https:// 开头";
            }

            if (string.IsNullOrWhiteSpace(identityId) ||
                !config.identities.Any(i => string.Equals(i.id, identityId, StringComparison.OrdinalIgnoreCase)))
            {
                return "请选择站点绑定的身份";
            }

            return null;
        }

        public static string NewSiteId(AppConfig config)
        {
            do
            {
                string id = "site_" + Guid.NewGuid().ToString("N").Substring(0, 6);
                if (!config.sites.Any(s => string.Equals(s.id, id, StringComparison.OrdinalIgnoreCase)))
                {
                    return id;
                }
            }
            while (true);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class DeleteIdentityResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
    }

    public sealed class IdentityService
    {
        private readonly AppPaths _paths;
        private readonly LogService _log;

        public IdentityService(AppPaths paths, LogService log)
        {
            _paths = paths;
            _log = log;
        }

        public IdentityEntry Create(AppConfig config, string name)
        {
            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                throw new ArgumentException("身份名称不能为空");
            }
            if (name.Length > 20)
            {
                throw new ArgumentException("身份名称不能超过 20 个字");
            }

            string id = NewUniqueId(config);
            var entry = new IdentityEntry { id = id, name = name, note = "" };
            config.identities.Add(entry);
            _log.Info("新增身份：" + name);
            return entry;
        }

        public void Rename(AppConfig config, string id, string name)
        {
            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                throw new ArgumentException("身份名称不能为空");
            }
            if (name.Length > 20)
            {
                throw new ArgumentException("身份名称不能超过 20 个字");
            }

            var entry = config.identities.FirstOrDefault(i => string.Equals(i.id, id, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                throw new ArgumentException("身份不存在");
            }
            string oldName = entry.name;
            entry.name = name;
            _log.Info("身份改名：" + oldName + " → " + name);
        }

        public DeleteIdentityResult Delete(AppConfig config, string id)
        {
            if (config.identities.Count <= 1)
            {
                return new DeleteIdentityResult { Ok = false, Error = "至少保留一个身份" };
            }

            var entry = config.identities.FirstOrDefault(i => string.Equals(i.id, id, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                return new DeleteIdentityResult { Ok = false, Error = "身份不存在" };
            }

            var usedBy = config.sites.Where(s => string.Equals(s.identityId, id, StringComparison.OrdinalIgnoreCase)).ToList();
            if (usedBy.Count > 0)
            {
                return new DeleteIdentityResult
                {
                    Ok = false,
                    Error = "该身份被 " + usedBy.Count + " 个站点使用：" +
                            string.Join("、", usedBy.Select(s => s.name)) +
                            "。请先改绑或删除这些站点。"
                };
            }

            string backupRoot = Path.Combine(_paths.BackupDir, "deleted-profiles");
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            int moved = 0;
            if (Directory.Exists(_paths.ProfilesDir))
            {
                foreach (var siteDir in Directory.GetDirectories(_paths.ProfilesDir))
                {
                    string profileDir = Path.Combine(siteDir, entry.id);
                    if (!Directory.Exists(profileDir))
                    {
                        continue;
                    }
                    string backupDir = Path.Combine(
                        backupRoot,
                        Path.GetFileName(siteDir) + "-" + entry.id + "-" + stamp);
                    try
                    {
                        Directory.CreateDirectory(backupRoot);
                        Directory.Move(profileDir, backupDir);
                        moved++;
                        if (!Directory.EnumerateFileSystemEntries(siteDir).Any())
                        {
                            Directory.Delete(siteDir);
                        }
                    }
                    catch (Exception ex)
                    {
                        return new DeleteIdentityResult { Ok = false, Error = "档案移入备份失败：" + ex.Message };
                    }
                }
            }

            config.identities.Remove(entry);
            if (string.Equals(config.settings.lastIdentity, id, StringComparison.OrdinalIgnoreCase))
            {
                config.settings.lastIdentity = config.identities[0].id;
            }
            _log.Info("删除身份：" + entry.name + (moved > 0
                ? "（" + moved + " 个站点档案已移入 data/backup/deleted-profiles）"
                : ""));
            return new DeleteIdentityResult { Ok = true };
        }

        private static string NewUniqueId(AppConfig config)
        {
            var existing = new HashSet<string>(config.identities.Select(i => i.id), StringComparer.OrdinalIgnoreCase);
            string id;
            do
            {
                id = "id_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            }
            while (existing.Contains(id));
            return id;
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public enum ConflictChoice
    {
        Replace,
        AddNew,
        Cancel
    }

    public sealed class ImportResult
    {
        public bool Ok { get; set; }
        public bool Skipped { get; set; }
        public bool Replaced { get; set; }
        public string Code { get; set; }
        public string Message { get; set; }
        public string BackupPath { get; set; }
        public ScriptEntry Entry { get; set; }
    }

    public sealed class ImportService
    {
        private readonly AppPaths _paths;
        private readonly UserscriptParser _parser = new UserscriptParser();

        public ImportService(AppPaths paths)
        {
            _paths = paths;
        }

        public ImportResult Import(
            string filePath,
            AppConfig config,
            Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver)
        {
            byte[] content;
            try
            {
                content = File.ReadAllBytes(filePath);
            }
            catch (Exception ex)
            {
                return Fail("E-IMP-022", "读取文件失败：" + ex.Message);
            }

            var parsed = _parser.Parse(content, Path.GetFileName(filePath));
            if (!parsed.Ok)
            {
                return Fail(parsed.Code, parsed.Message);
            }

            return ImportParsed(content, parsed.Script, config, conflictResolver);
        }

        public ImportResult ImportText(
            string text,
            string sourceName,
            AppConfig config,
            Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver,
            ScriptEntry targetEntry = null)
        {
            if (text == null)
            {
                return Fail("E-IMP-001", "内容为空，未找到 UserScript 头部");
            }

            byte[] content;
            try
            {
                content = new UTF8Encoding(false, true).GetBytes(text);
            }
            catch (EncoderFallbackException)
            {
                return Fail("E-IMP-008", "脚本不是合法的 UTF-8 文本");
            }

            var parsed = _parser.Parse(content, sourceName ?? "脚本编辑器");
            if (!parsed.Ok)
            {
                return Fail(parsed.Code, parsed.Message);
            }

            return ImportParsed(content, parsed.Script, config, conflictResolver, targetEntry);
        }

        public ImportResult ImportParsed(
            byte[] content,
            ParsedScript parsed,
            AppConfig config,
            Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver,
            ScriptEntry targetEntry = null)
        {
            ScriptEntry existing;
            if (targetEntry != null)
            {
                var collision = config.scripts.FirstOrDefault(s =>
                    !ReferenceEquals(s, targetEntry) &&
                    string.Equals(s.name, parsed.Name, StringComparison.OrdinalIgnoreCase));
                if (collision != null)
                {
                    return Fail("E-IMP-023", "名称「" + parsed.Name + "」已被其他脚本使用");
                }
                existing = targetEntry;
            }
            else
            {
                existing = config.scripts.FirstOrDefault(s =>
                    string.Equals(s.name, parsed.Name, StringComparison.OrdinalIgnoreCase));
            }

            if (existing != null &&
                string.Equals(existing.sha256, parsed.Sha256, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.file, parsed.File, StringComparison.OrdinalIgnoreCase))
            {
                return new ImportResult
                {
                    Ok = true,
                    Skipped = true,
                    Entry = existing,
                    Message = "内容未变化，无需导入"
                };
            }

            int versionCompare = existing == null ? 0 : UserscriptParser.CompareVersions(existing.version, parsed.Version);
            ConflictChoice choice;
            if (existing == null || targetEntry != null)
            {
                choice = ConflictChoice.Replace;
            }
            else if (conflictResolver != null)
            {
                choice = conflictResolver(existing, parsed, versionCompare);
            }
            else
            {
                choice = versionCompare > 0 ? ConflictChoice.Replace : ConflictChoice.Cancel;
            }

            if (choice == ConflictChoice.Cancel)
            {
                return Fail("E-IMP-020", "已取消导入：" + parsed.Name);
            }

            string backupPath = null;
            if (existing != null && choice == ConflictChoice.Replace)
            {
                try
                {
                    backupPath = ScriptStorage.Backup(_paths, existing.file);
                }
                catch (Exception ex)
                {
                    return Fail("E-IMP-021", "未能备份旧版本，已取消覆盖：" + ex.Message);
                }
            }

            try
            {
                ScriptStorage.Write(_paths, parsed.File, content);
            }
            catch (Exception ex)
            {
                return Fail("E-IMP-022", "写入脚本失败：" + ex.Message);
            }

            bool replaced = choice == ConflictChoice.Replace && existing != null;
            if (replaced && !string.Equals(existing.file, parsed.File, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(Path.Combine(_paths.ScriptsDir, existing.file));
                }
                catch
                {
                    // 备份已成功，旧文件删除失败不影响新版本启用
                }
            }
            ScriptEntry entry;
            if (replaced)
            {
                entry = existing;
            }
            else
            {
                entry = new ScriptEntry
                {
                    order = NextOrder(config),
                    enabled = true
                };
                config.scripts.Add(entry);
            }

            entry.name = parsed.Name;
            entry.version = parsed.Version;
            entry.file = parsed.File;
            entry.matches = parsed.Matches.ToList();
            entry.runAt = parsed.RunAt;
            entry.enabled = targetEntry == null || targetEntry.enabled;
            entry.sha256 = parsed.Sha256;
            entry.size = parsed.Size;
            entry.importedAt = DateTimeOffset.Now.ToString("o");
            entry.sourceFile = parsed.SourceFile;
            entry.grants = parsed.Grants.ToList();
            entry.requires = parsed.Requires.ToList();

            return new ImportResult
            {
                Ok = true,
                Replaced = replaced,
                Entry = entry,
                BackupPath = backupPath,
                Message = replaced ? "已覆盖同名脚本" : "导入成功"
            };
        }

        private static int NextOrder(AppConfig config)
        {
            return config.scripts.Count == 0 ? 1 : config.scripts.Max(s => s.order) + 1;
        }

        private static ImportResult Fail(string code, string message)
        {
            return new ImportResult { Ok = false, Code = code, Message = message };
        }
    }
}

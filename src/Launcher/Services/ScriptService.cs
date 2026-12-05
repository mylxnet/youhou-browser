using System;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class ScriptDeleteResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
    }

    public sealed class ScriptService
    {
        public ScriptDeleteResult Delete(AppPaths paths, AppConfig config, ScriptEntry entry)
        {
            if (entry == null)
            {
                return new ScriptDeleteResult { Ok = false, Error = "脚本不存在" };
            }

            try
            {
                ScriptStorage.MoveToBackup(paths, entry.file);
            }
            catch (Exception ex)
            {
                return new ScriptDeleteResult { Ok = false, Error = "备份脚本失败，未删除：" + ex.Message };
            }

            config.scripts.Remove(entry);
            return new ScriptDeleteResult { Ok = true };
        }
    }
}

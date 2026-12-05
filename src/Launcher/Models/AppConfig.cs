using System.Collections.Generic;

namespace YouhouApp.Models
{
    public sealed class AppConfig
    {
        public int version { get; set; }
        public List<IdentityEntry> identities { get; set; }
        public List<ScriptEntry> scripts { get; set; }
        public List<SiteEntry> sites { get; set; }
        public CertConfig cert { get; set; }
        public SettingsEntry settings { get; set; }
    }

    public sealed class CertConfig
    {
        public bool allowSelfSigned { get; set; }
        public List<string> spkiHashes { get; set; }
    }

    public sealed class SettingsEntry
    {
        public string lastIdentity { get; set; }
        public int logKeepDays { get; set; }
    }
}

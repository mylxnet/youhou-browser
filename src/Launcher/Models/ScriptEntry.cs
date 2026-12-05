using System.Collections.Generic;

namespace YouhouApp.Models
{
    public sealed class ScriptEntry
    {
        public string name { get; set; }
        public string version { get; set; }
        public string file { get; set; }
        public List<string> matches { get; set; }
        public string runAt { get; set; }
        public int order { get; set; }
        public bool enabled { get; set; }
        public string sha256 { get; set; }
        public int size { get; set; }
        public string importedAt { get; set; }
        public string sourceFile { get; set; }
        public List<string> grants { get; set; }
        public List<string> requires { get; set; }
    }
}

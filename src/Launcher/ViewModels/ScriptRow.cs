namespace YouhouApp.ViewModels
{
    public sealed class ScriptRow
    {
        public string File { get; set; }
        public string Name { get; set; }
        public string Version { get; set; }
        public bool Enabled { get; set; }
        public string EnabledText { get; set; }
        public string MatchesText { get; set; }
        public string ImportedText { get; set; }
        public string Summary { get; set; }
    }
}

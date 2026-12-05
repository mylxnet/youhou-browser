using System.Windows;
using YouhouApp.Models;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class ScriptConflictWindow : Window
    {
        public ScriptConflictWindow(ScriptEntry existing, ParsedScript parsed, int versionCompare)
        {
            InitializeComponent();
            Choice = ConflictChoice.Cancel;

            TitleText.Text = "已存在同名脚本「" + parsed.Name + "」";
            string hint = versionCompare > 0
                ? "新文件版本更高，建议更新覆盖。"
                : "新文件版本不高于现有版本，可另存为新条目。";
            DetailText.Text = "现有版本 v" + existing.version + "（" + existing.file + "）\n" +
                              "新文件版本 v" + parsed.Version + "（" + parsed.File + "）\n" +
                              hint;
            ReplaceButton.Content = versionCompare > 0 ? "更新到 v" + parsed.Version : "覆盖安装";
        }

        public ConflictChoice Choice { get; private set; }

        private void Replace_Click(object sender, RoutedEventArgs e)
        {
            Choice = ConflictChoice.Replace;
            DialogResult = true;
        }

        private void AddNew_Click(object sender, RoutedEventArgs e)
        {
            Choice = ConflictChoice.AddNew;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Choice = ConflictChoice.Cancel;
            DialogResult = false;
        }
    }
}

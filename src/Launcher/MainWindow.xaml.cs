using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using YouhouApp.Services;
using YouhouApp.ViewModels;

namespace YouhouApp
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow(AppPaths paths, LogService log)
        {
            InitializeComponent();
            _viewModel = new MainViewModel(paths, log);
            DataContext = _viewModel;

            _viewModel.Logs.CollectionChanged += (sender, args) => ScrollLogsToEnd();
            TabScripts.Checked += (sender, args) => ShowScripts();
            TabSites.Checked += (sender, args) => ShowSites();
        }

        private void ScrollLogsToEnd()
        {
            if (_viewModel.Logs.Count == 0)
            {
                return;
            }
            var last = _viewModel.Logs[_viewModel.Logs.Count - 1];
            Dispatcher.BeginInvoke(new System.Action(() => LogList.ScrollIntoView(last)),
                DispatcherPriority.Background);
        }

        private void ShowScripts()
        {
            EmptyTitle.Text = "脚本库为空";
            EmptyHint.Text = "导入的 .user.js 会出现在这里，按导入顺序注入";
            ImportButton.Content = "导入脚本";
            ImportButton.ToolTip = "导入功能将在下一阶段接入";
        }

        private void ShowSites()
        {
            EmptyTitle.Text = "暂无站点";
            EmptyHint.Text = "站点绑定身份，同一网址可建多个入口\n打开时脚本按 @match 自动注入";
            ImportButton.Content = "添加站点";
            ImportButton.ToolTip = "站点管理将在下一阶段接入";
        }
    }
}

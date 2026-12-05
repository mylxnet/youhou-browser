using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using YouhouApp.Models;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class IdentityManagerWindow : Window
    {
        private readonly IdentityService _identityService;
        private readonly ConfigService _configService;
        private readonly AppConfig _config;
        private readonly LogService _log;

        public IdentityManagerWindow(
            IdentityService identityService,
            ConfigService configService,
            AppConfig config,
            LogService log)
        {
            InitializeComponent();
            _identityService = identityService;
            _configService = configService;
            _config = config;
            _log = log;
            RefreshList(_config.settings.lastIdentity);
        }

        private void RefreshList(string selectId)
        {
            IdentityList.ItemsSource = null;
            IdentityList.ItemsSource = _config.identities;
            if (!string.IsNullOrEmpty(selectId))
            {
                IdentityList.SelectedItem = _config.identities
                    .FirstOrDefault(i => string.Equals(i.id, selectId, StringComparison.OrdinalIgnoreCase));
            }
            if (IdentityList.SelectedItem == null && _config.identities.Count > 0)
            {
                IdentityList.SelectedIndex = 0;
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasSelection = IdentityList.SelectedItem != null;
            RenameButton.IsEnabled = hasSelection;
            DeleteButton.IsEnabled = hasSelection;
        }

        private void IdentityList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateButtons();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new TextInputDialog("新增身份", "身份名称", string.Empty) { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                var created = _identityService.Create(_config, dialog.Value);
                _configService.Save(_config);
                RefreshList(created.id);
            }
            catch (Exception ex)
            {
                _log.Error("新增身份失败：" + ex.Message);
                MessageBox.Show(ex.Message, "身份管理", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Rename_Click(object sender, RoutedEventArgs e)
        {
            var selected = IdentityList.SelectedItem as IdentityEntry;
            if (selected == null)
            {
                return;
            }

            var dialog = new TextInputDialog("重命名身份", "身份名称", selected.name) { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                _identityService.Rename(_config, selected.id, dialog.Value);
                _configService.Save(_config);
                RefreshList(selected.id);
            }
            catch (Exception ex)
            {
                _log.Error("重命名身份失败：" + ex.Message);
                MessageBox.Show(ex.Message, "身份管理", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = IdentityList.SelectedItem as IdentityEntry;
            if (selected == null)
            {
                return;
            }

            var confirm = MessageBox.Show(
                "删除身份「" + selected.name + "」？其浏览器档案会移入备份，不会物理删除。",
                "删除身份",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            var result = _identityService.Delete(_config, selected.id);
            if (!result.Ok)
            {
                MessageBox.Show(result.Error, "身份管理", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _configService.Save(_config);
            }
            catch (Exception ex)
            {
                _log.Error("保存配置失败：" + ex.Message);
            }
            RefreshList(_config.identities[0].id);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

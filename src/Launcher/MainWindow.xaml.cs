using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using YouhouApp.Models;
using YouhouApp.Services;
using YouhouApp.ViewModels;

namespace YouhouApp
{
    public partial class MainWindow : Window
    {
        private readonly AppPaths _paths;
        private readonly LogService _log;
        private readonly ConfigService _configService;
        private readonly IdentityService _identityService;
        private readonly SiteService _siteService = new SiteService();
        private readonly ProcessRegistry _registry;
        private readonly BrowserLauncher _launcher;
        private readonly MainViewModel _viewModel;

        private AppConfig _config;
        private bool _loadingIdentities;
        private string _selectedSiteId;

        public MainWindow(AppPaths paths, LogService log)
        {
            InitializeComponent();

            _paths = paths;
            _log = log;
            _configService = new ConfigService(paths, log);
            _identityService = new IdentityService(paths, log);
            _registry = new ProcessRegistry();
            _launcher = new BrowserLauncher(paths, log, _registry);
            _viewModel = new MainViewModel(paths, log);

            DataContext = _viewModel;
            _viewModel.Logs.CollectionChanged += Logs_CollectionChanged;

            _config = _configService.Load();
            _identityService.EnsureProfileDirectories(_config);

            RefreshIdentityCombo(_config.settings.lastIdentity);
            RefreshSiteList(null);

            TabScripts.Checked += (sender, args) => ShowScripts();
            TabSites.Checked += (sender, args) => ShowSites();
            ShowScripts();

            _log.Info("配置已加载：身份 " + _config.identities.Count + " 个，站点 " + _config.sites.Count + " 个");
        }

        private void Logs_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add && LogList.Items.Count > 0)
            {
                LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
            }
        }

        private void RefreshIdentityCombo(string preferredId)
        {
            _loadingIdentities = true;
            try
            {
                IdentityCombo.ItemsSource = null;
                IdentityCombo.ItemsSource = _config.identities;
                string id = !string.IsNullOrEmpty(preferredId) ? preferredId : _config.settings.lastIdentity;
                var item = _config.identities.FirstOrDefault(i =>
                    string.Equals(i.id, id, StringComparison.OrdinalIgnoreCase));
                if (item == null)
                {
                    item = _config.identities[0];
                }
                IdentityCombo.SelectedValue = item.id;
            }
            finally
            {
                _loadingIdentities = false;
            }
        }

        private void IdentityCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingIdentities)
            {
                return;
            }
            string id = IdentityCombo.SelectedValue as string;
            if (string.IsNullOrEmpty(id) || id == _config.settings.lastIdentity)
            {
                return;
            }
            _config.settings.lastIdentity = id;
            SaveQuiet();
        }

        private void RefreshSiteList(string selectId)
        {
            var rows = _config.sites
                .Select(s => new SiteRow
                {
                    Id = s.id,
                    Name = s.name,
                    Url = s.url,
                    IdentityId = s.identityId,
                    IdentityName = IdentityName(s.identityId)
                })
                .ToList();

            SiteList.ItemsSource = rows;

            bool hasSites = rows.Count > 0;
            SiteList.Visibility = hasSites ? Visibility.Visible : Visibility.Collapsed;
            SiteEmptyPanel.Visibility = hasSites ? Visibility.Collapsed : Visibility.Visible;

            if (!string.IsNullOrEmpty(selectId))
            {
                SiteList.SelectedItem = rows.FirstOrDefault(r =>
                    string.Equals(r.Id, selectId, StringComparison.OrdinalIgnoreCase));
            }
            if (SiteList.SelectedItem == null && rows.Count > 0)
            {
                SiteList.SelectedIndex = 0;
            }

            UpdateSiteButtons();
        }

        private string IdentityName(string identityId)
        {
            var identity = _config.identities.FirstOrDefault(i =>
                string.Equals(i.id, identityId, StringComparison.OrdinalIgnoreCase));
            return identity != null ? identity.name : identityId;
        }

        private SiteRow SelectedSite
        {
            get { return SiteList.SelectedItem as SiteRow; }
        }

        private void UpdateSiteButtons()
        {
            bool hasSelection = SelectedSite != null;
            _selectedSiteId = SelectedSite != null ? SelectedSite.Id : null;
            EditSiteButton.IsEnabled = hasSelection;
            DeleteSiteButton.IsEnabled = hasSelection;
            OpenSiteButton.IsEnabled = hasSelection;
        }

        private void SiteList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSiteButtons();
        }

        private void SiteList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (SelectedSite != null)
            {
                OpenSelectedSite();
            }
        }

        private void ShowScripts()
        {
            ScriptsEmptyPanel.Visibility = Visibility.Visible;
            SitesPanel.Visibility = Visibility.Collapsed;
            ImportButton.Visibility = Visibility.Visible;
            SiteActions.Visibility = Visibility.Collapsed;
        }

        private void ShowSites()
        {
            ScriptsEmptyPanel.Visibility = Visibility.Collapsed;
            SitesPanel.Visibility = Visibility.Visible;
            ImportButton.Visibility = Visibility.Collapsed;
            SiteActions.Visibility = Visibility.Visible;
        }

        private void AddSite_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SiteEditWindow(_config.identities, null, IdentityCombo.SelectedValue as string)
            {
                Owner = this
            };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                var entry = _siteService.Add(_config, dialog.SiteName, dialog.SiteUrl, dialog.IdentityId);
                _configService.Save(_config);
                RefreshSiteList(entry.id);
                _log.Info("新增站点：" + entry.name + "（身份 " + IdentityName(entry.identityId) + "）");
            }
            catch (Exception ex)
            {
                ShowActionError("新增站点失败", ex);
            }
        }

        private void EditSite_Click(object sender, RoutedEventArgs e)
        {
            var row = SelectedSite;
            if (row == null)
            {
                return;
            }
            var site = _config.sites.FirstOrDefault(s =>
                string.Equals(s.id, row.Id, StringComparison.OrdinalIgnoreCase));
            if (site == null)
            {
                return;
            }

            var dialog = new SiteEditWindow(_config.identities, site, site.identityId) { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                _siteService.Update(_config, site, dialog.SiteName, dialog.SiteUrl, dialog.IdentityId);
                _configService.Save(_config);
                RefreshSiteList(site.id);
                _log.Info("更新站点：" + site.name + "（身份 " + IdentityName(site.identityId) + "）");
            }
            catch (Exception ex)
            {
                ShowActionError("更新站点失败", ex);
            }
        }

        private void DeleteSite_Click(object sender, RoutedEventArgs e)
        {
            var row = SelectedSite;
            if (row == null)
            {
                return;
            }

            var confirm = MessageBox.Show(
                "删除站点「" + row.Name + "」？",
                "删除站点",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            int index = SiteList.SelectedIndex;
            _siteService.Delete(_config, row.Id);
            try
            {
                _configService.Save(_config);
            }
            catch (Exception ex)
            {
                _log.Error("保存配置失败：" + ex.Message);
            }
            _log.Info("删除站点：" + row.Name);
            RefreshSiteList(null);

            if (SiteList.Items.Count > 0)
            {
                SiteList.SelectedIndex = Math.Min(index, SiteList.Items.Count - 1);
            }
        }

        private void OpenSite_Click(object sender, RoutedEventArgs e)
        {
            OpenSelectedSite();
        }

        private void OpenSelectedSite()
        {
            var row = SelectedSite;
            if (row == null)
            {
                return;
            }

            LaunchResult result;
            try
            {
                result = _launcher.Launch(row.IdentityId, row.Url);
            }
            catch (Exception ex)
            {
                result = new LaunchResult { Ok = false, Error = "打开失败：" + ex.Message };
            }

            if (!result.Ok)
            {
                _log.Warn(result.Error);
                MessageBox.Show(result.Error, "打开站点", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _log.Info("打开站点：" + row.Name + "（身份 " + row.IdentityName +
                      (result.Fresh ? "，新进程" : "，复用进程") + "）");
        }

        private void ManageIdentities_Click(object sender, RoutedEventArgs e)
        {
            string currentId = IdentityCombo.SelectedValue as string;
            var dialog = new IdentityManagerWindow(_identityService, _configService, _config, _log)
            {
                Owner = this
            };
            dialog.ShowDialog();

            RefreshIdentityCombo(currentId);
            RefreshSiteList(_selectedSiteId);
        }

        private void SaveQuiet()
        {
            try
            {
                _configService.Save(_config);
            }
            catch (Exception ex)
            {
                _log.Error("保存配置失败：" + ex.Message);
            }
        }

        private void ShowActionError(string title, Exception ex)
        {
            _log.Error(title + "：" + ex.Message);
            MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (_registry.AnyRunning)
            {
                var confirm = MessageBox.Show(
                    "还有浏览器窗口在运行，退出时会一并关闭。继续退出？",
                    "退出优猴桌面版",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                int closed = _registry.CloseAll(TimeSpan.FromSeconds(3));
                _log.Info("退出前关闭浏览器进程：" + closed + " 个");
            }

            SaveQuiet();
            base.OnClosing(e);
        }
    }
}

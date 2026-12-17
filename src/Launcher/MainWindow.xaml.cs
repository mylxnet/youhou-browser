using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
        private readonly SiteService _siteService;
        private readonly ImportService _importService;
        private readonly ScriptService _scriptService = new ScriptService();
        private readonly ScriptLibraryService _scriptLibrary = new ScriptLibraryService();
        private readonly ManifestService _manifestService = new ManifestService();
        private readonly ProcessRegistry _registry;
        private readonly WindowTitleService _titles;
        private readonly BrowserLauncher _launcher;
        private readonly MainViewModel _viewModel;

        private AppConfig _config;
        private bool _constructed;
        private bool _loadingIdentities;
        private string _selectedSiteId;

        private static readonly Brush NavActiveBackground = new SolidColorBrush(Color.FromRgb(0xEC, 0xFD, 0xF5));
        private static readonly Brush NavActiveBorder = new SolidColorBrush(Color.FromRgb(0x0F, 0x76, 0x6E));
        private static readonly Brush NavIdleBackground = new SolidColorBrush(Colors.White);
        private static readonly Brush NavIdleBorder = new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB));
        private static readonly Brush NavIdleForeground = new SolidColorBrush(Color.FromRgb(0x37, 0x41, 0x51));

        public MainWindow(AppPaths paths, LogService log)
        {
            InitializeComponent();

            _paths = paths;
            _log = log;
            _configService = new ConfigService(paths, log);
            _identityService = new IdentityService(paths, log);
            _siteService = new SiteService(paths, log);
            _importService = new ImportService(paths);
            _registry = new ProcessRegistry();
            _titles = new WindowTitleService(_registry, log);
            _launcher = new BrowserLauncher(paths, log, _registry, _titles);
            _viewModel = new MainViewModel(paths, log);

            DataContext = _viewModel;
            _viewModel.Logs.CollectionChanged += Logs_CollectionChanged;

            _config = _configService.Load();

            RefreshIdentityCombo(_config.settings.lastIdentity);
            RefreshSiteList(null);
            RefreshScriptList(null);

            ShowSites();

            _log.Info("配置已加载：身份 " + _config.identities.Count + " 个，站点 " +
                      _config.sites.Count + " 个，脚本 " + _config.scripts.Count + " 个");

            BuildExtension();
            _constructed = true;
        }

        private void BuildExtension()
        {
            if (_registry.AnyRunning)
            {
                _log.Info("内核运行中，跳过扩展同步");
                return;
            }

            try
            {
                var sync = _scriptLibrary.Sync(_paths, _config);
                if (!sync.Ok)
                {
                    _log.Warn("脚本同步失败：" + sync.Error);
                    return;
                }
                foreach (var warning in sync.Warnings)
                {
                    _log.Warn(warning);
                }

                var manifest = _manifestService.Generate(_paths, _config);
                if (!manifest.Ok)
                {
                    _log.Warn("manifest 生成失败：" + manifest.Error);
                    return;
                }
                foreach (var warning in manifest.Warnings)
                {
                    _log.Warn(warning);
                }

                _log.Info("扩展已生成：启用脚本 " + manifest.ScriptCount + " 个，复制 " +
                          sync.Copied + " 个，清理 " + sync.Removed + " 个");
            }
            catch (Exception ex)
            {
                _log.Warn("扩展同步异常：" + ex.Message);
            }
        }

        private void Logs_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                // 同步 ScrollIntoView 会在布局过程中重入，连续日志时触发 ItemsControl 不一致
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (LogList.Items.Count > 0)
                    {
                        LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
                    }
                }), System.Windows.Threading.DispatcherPriority.Background);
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

        private void ShowScripts_Click(object sender, RoutedEventArgs e)
        {
            ShowScripts();
        }

        private void BackToSites_Click(object sender, RoutedEventArgs e)
        {
            ShowSites();
        }

        private void ShowScripts()
        {
            SitesRoot.Visibility = Visibility.Collapsed;
            ScriptsPage.Visibility = Visibility.Visible;
            OpenScriptsButton.Background = NavActiveBackground;
            OpenScriptsButton.BorderBrush = NavActiveBorder;
            OpenScriptsButton.Foreground = NavActiveBorder;
        }

        private void ShowSites()
        {
            ScriptsPage.Visibility = Visibility.Collapsed;
            SitesRoot.Visibility = Visibility.Visible;
            SitesPanel.Visibility = Visibility.Visible;
            SiteActions.Visibility = Visibility.Visible;
            OpenScriptsButton.Background = NavIdleBackground;
            OpenScriptsButton.BorderBrush = NavIdleBorder;
            OpenScriptsButton.Foreground = NavIdleForeground;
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

            if (_registry.IsAnyRunning(key =>
                key.StartsWith(row.Id + "/", StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(
                    "该站点还有浏览器窗口在运行，请先关闭后再删除。",
                    "删除站点",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                "删除站点「" + row.Name + "」？\n该站点的登录档案会移入备份目录。",
                "删除站点",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            int index = SiteList.SelectedIndex;
            try
            {
                _siteService.Delete(_config, row.Id);
            }
            catch (Exception ex)
            {
                ShowActionError("删除站点", ex);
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

            if (!_registry.AnyRunning)
            {
                BuildExtension();
            }

            LaunchResult result;
            try
            {
                result = _launcher.Launch(row.Id, row.IdentityId, row.Url, row.IdentityName);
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

        private void Package_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PackageWindow(_paths, _config, _log)
            {
                Owner = this
            };
            dialog.ShowDialog();
        }

        private ScriptRow SelectedScript
        {
            get { return ScriptList.SelectedItem as ScriptRow; }
        }

        private void RefreshScriptList(string selectFile)
        {
            var rows = _config.scripts
                .OrderBy(s => s.order)
                .Select(s => new ScriptRow
                {
                    File = s.file,
                    Name = s.name,
                    Version = s.version,
                    Enabled = s.enabled,
                    EnabledText = s.enabled ? "启用" : "已禁用",
                    MatchesText = (s.matches == null ? 0 : s.matches.Count) + " 条",
                    ImportedText = FormatImportedAt(s.importedAt),
                    Summary = "v" + s.version + " · " + (s.matches == null ? 0 : s.matches.Count) +
                              " 条匹配 · " + s.file
                })
                .ToList();

            ScriptList.ItemsSource = rows;

            bool hasScripts = rows.Count > 0;
            ScriptList.Visibility = hasScripts ? Visibility.Visible : Visibility.Collapsed;
            ScriptEmptyPanel.Visibility = hasScripts ? Visibility.Collapsed : Visibility.Visible;

            int enabledCount = rows.Count(r => r.Enabled);
            ScriptCountText.Text = rows.Count.ToString();
            ScriptSummaryText.Text = "共 " + rows.Count + " 个 · " + enabledCount + " 启用";
            ScriptFootText.Text = "启用 " + enabledCount + " · 已禁用 " + (rows.Count - enabledCount);

            if (!string.IsNullOrEmpty(selectFile))
            {
                ScriptList.SelectedItem = rows.FirstOrDefault(r =>
                    string.Equals(r.File, selectFile, StringComparison.OrdinalIgnoreCase));
            }
            if (ScriptList.SelectedItem == null && rows.Count > 0)
            {
                ScriptList.SelectedIndex = 0;
            }

            UpdateScriptButtons();
        }

        private static string FormatImportedAt(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "—";
            }
            var text = raw.Length > 16 ? raw.Substring(0, 16) : raw;
            return text.Replace('T', ' ');
        }

        private void UpdateScriptButtons()
        {
            var row = SelectedScript;
            bool hasSelection = row != null;
            ToggleScriptButton.IsEnabled = hasSelection;
            DeleteScriptButton.IsEnabled = hasSelection;
            EditScriptButton.IsEnabled = hasSelection;
            ToggleScriptButton.Content = hasSelection && !row.Enabled ? "启用" : "禁用";
        }

        private ScriptEntry FindScript(string file)
        {
            return _config.scripts.FirstOrDefault(s =>
                string.Equals(s.file, file, StringComparison.OrdinalIgnoreCase));
        }

        private void ScriptList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateScriptButtons();
        }

        private void NewScript_Click(object sender, RoutedEventArgs e)
        {
            OpenScriptEditor(null, null);
        }

        private void EditScript_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedScript();
        }

        private void ScriptList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedScript != null)
            {
                EditSelectedScript();
            }
        }

        private void EditSelectedScript()
        {
            var row = SelectedScript;
            if (row == null)
            {
                return;
            }
            var entry = FindScript(row.File);
            if (entry == null)
            {
                return;
            }

            string content;
            try
            {
                content = File.ReadAllText(
                    Path.Combine(_paths.ScriptsDir, entry.file),
                    new UTF8Encoding(false, true));
            }
            catch (Exception ex)
            {
                _log.Error("读取脚本失败：" + ex.Message);
                MessageBox.Show("读取脚本文件失败：" + ex.Message, "编辑脚本",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OpenScriptEditor(entry, content);
        }

        private void OpenScriptEditor(ScriptEntry entry, string content)
        {
            var otherNames = _config.scripts
                .Where(s => !ReferenceEquals(s, entry))
                .Select(s => s.name);
            var dialog = new ScriptEditorWindow(entry, content, otherNames,
                (owner, text) => SaveEditorText(owner, text, entry))
            {
                Owner = this
            };

            if (dialog.ShowDialog() != true || dialog.SavedEntry == null)
            {
                return;
            }

            RefreshScriptList(dialog.SavedEntry.file);
            MarkPendingIfRunning();
        }

        private ImportResult SaveEditorText(Window owner, string text, ScriptEntry target)
        {
            Func<ScriptEntry, ParsedScript, int, ConflictChoice> resolver = null;
            if (target == null)
            {
                resolver = (existing, parsed, versionCompare) =>
                    ResolveScriptConflict(owner, existing, parsed, versionCompare);
            }

            var result = _importService.ImportText(text, "脚本编辑器", _config, resolver, target);
            if (!result.Ok)
            {
                return result;
            }

            try
            {
                _configService.Save(_config);
            }
            catch (Exception ex)
            {
                _log.Error("保存配置失败：" + ex.Message);
                return new ImportResult
                {
                    Ok = false,
                    Code = "E-IMP-024",
                    Message = "脚本已写入，但配置保存失败：" + ex.Message
                };
            }

            if (result.Skipped)
            {
                _log.Info("脚本编辑器：" + result.Message + "（" + result.Entry.name + "）");
                return result;
            }

            _log.Info((target == null ? "新建脚本：" : "保存脚本：") + result.Entry.name +
                      " v" + result.Entry.version + "（" + result.Entry.file + "）");
            if (!string.IsNullOrEmpty(result.BackupPath))
            {
                _log.Info("旧版本已备份：" + result.BackupPath);
            }
            return result;
        }

        private void ImportScripts_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "导入油猴脚本",
                Filter = "油猴脚本 (*.user.js;*.js)|*.user.js;*.js|所有文件 (*.*)|*.*",
                Multiselect = true
            };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            int imported = 0;
            int skipped = 0;
            int failed = 0;
            string selectFile = null;

            foreach (var path in dialog.FileNames)
            {
                var result = _importService.Import(path, _config, ResolveScriptConflict);
                if (!result.Ok)
                {
                    if (string.Equals(result.Code, "E-IMP-020", StringComparison.OrdinalIgnoreCase))
                    {
                        skipped++;
                        _log.Info("跳过脚本：" + result.Message);
                    }
                    else
                    {
                        failed++;
                        _log.Warn("导入失败 [" + result.Code + "] " + result.Message);
                    }
                    continue;
                }

                if (result.Skipped)
                {
                    skipped++;
                    _log.Info("跳过脚本：" + result.Message);
                    selectFile = result.Entry.file;
                    continue;
                }

                imported++;
                selectFile = result.Entry.file;
                _log.Info((result.Replaced ? "覆盖导入：" : "导入脚本：") + result.Entry.name +
                          " v" + result.Entry.version + "（" + result.Entry.file + "，" +
                          (result.Entry.size < 1024 ? result.Entry.size + " B" : (result.Entry.size / 1024) + " KB") + "）");
                if (!string.IsNullOrEmpty(result.BackupPath))
                {
                    _log.Info("旧版本已备份：" + result.BackupPath);
                }
            }

            if (imported > 0)
            {
                try
                {
                    _configService.Save(_config);
                }
                catch (Exception ex)
                {
                    _log.Error("保存配置失败：" + ex.Message);
                }
                MarkPendingIfRunning();
            }

            RefreshScriptList(selectFile);

            if (failed > 0)
            {
                MessageBox.Show(
                    "本次导入 " + imported + " 个，跳过 " + skipped + " 个，失败 " + failed +
                    " 个。失败原因见运行日志。",
                    "导入脚本",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private ConflictChoice ResolveScriptConflict(ScriptEntry existing, ParsedScript parsed, int versionCompare)
        {
            return ResolveScriptConflict(this, existing, parsed, versionCompare);
        }

        private ConflictChoice ResolveScriptConflict(
            Window owner,
            ScriptEntry existing,
            ParsedScript parsed,
            int versionCompare)
        {
            var dialog = new ScriptConflictWindow(existing, parsed, versionCompare)
            {
                Owner = owner ?? this
            };
            return dialog.ShowDialog() == true ? dialog.Choice : ConflictChoice.Cancel;
        }

        private void ToggleScript_Click(object sender, RoutedEventArgs e)
        {
            var row = SelectedScript;
            if (row == null)
            {
                return;
            }
            var entry = FindScript(row.File);
            if (entry == null)
            {
                return;
            }

            entry.enabled = !entry.enabled;
            SaveQuiet();
            RefreshScriptList(entry.file);
            MarkPendingIfRunning();
            _log.Info((entry.enabled ? "启用脚本：" : "禁用脚本：") + entry.name);
        }

        private void DeleteScript_Click(object sender, RoutedEventArgs e)
        {
            var row = SelectedScript;
            if (row == null)
            {
                return;
            }
            var entry = FindScript(row.File);
            if (entry == null)
            {
                return;
            }

            var confirm = MessageBox.Show(
                "删除脚本「" + entry.name + "」？源文件会移入备份目录。",
                "删除脚本",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            int index = ScriptList.SelectedIndex;
            var result = _scriptService.Delete(_paths, _config, entry);
            if (!result.Ok)
            {
                _log.Error(result.Error);
                MessageBox.Show(result.Error, "删除脚本", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveQuiet();
            _log.Info("删除脚本：" + entry.name + "（源文件已移入备份）");
            MarkPendingIfRunning();
            RefreshScriptList(null);
            if (ScriptList.Items.Count > 0)
            {
                ScriptList.SelectedIndex = Math.Min(index, ScriptList.Items.Count - 1);
            }
        }

        private void MarkPendingIfRunning()
        {
            _viewModel.SetStatus(_registry.AnyRunning ? "有改动待生效 · 重启内核后生效" : "就绪");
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

        protected override void OnClosed(EventArgs e)
        {
            if (_titles != null)
            {
                _titles.Dispose();
            }
            base.OnClosed(e);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // 构造中途抛异常时 WPF 仍会在 Shutdown 时关闭半成品窗口，这里避免访问未加载的配置
            if (!_constructed)
            {
                base.OnClosing(e);
                return;
            }
            if (_registry.AnyRunning)
            {
                var confirm = MessageBox.Show(
                    "还有浏览器窗口在运行，退出时会一并关闭。继续退出？",
                    "退出优猴浏览器",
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

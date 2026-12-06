using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using YouhouApp.Models;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class PackageWindow : Window
    {
        private readonly AppPaths _paths;
        private readonly AppConfig _config;
        private readonly LogService _log;
        private readonly PortablePackageService _service;

        private PackagePlan _plan;
        private CancellationTokenSource _cts;
        private bool _packaging;
        private bool _closeAfterCancel;
        private string _lastZipPath;

        public PackageWindow(AppPaths paths, AppConfig config, LogService log)
        {
            InitializeComponent();
            _paths = paths;
            _config = config;
            _log = log;
            _service = new PortablePackageService(paths, config, log);

            Loaded += (sender, args) =>
            {
                InitializePlan();
                SetDefaultPath();
            };
        }

        private void InitializePlan()
        {
            try
            {
                _plan = _service.BuildPlan();
                SummaryText.Text = "站点 " + _plan.SiteCount + " 个 · 身份 " + _plan.IdentityCount +
                                   " 个 · 脚本 " + _plan.ScriptCount + " 个（启用 " +
                                   _plan.EnabledScriptCount + " 个）";
                long estimated = (long)(_plan.TotalBytes * 0.45);
                EstimateText.Text = "待打包文件 " + PortablePackageService.FormatSize(_plan.TotalBytes) +
                                    "，预计 zip 约 " + PortablePackageService.FormatSize(estimated) +
                                    "（以实际为准）";
                if (_plan.Warnings.Count > 0)
                {
                    PlanWarningText.Text = string.Join(Environment.NewLine, _plan.Warnings);
                    PlanWarningText.Visibility = Visibility.Visible;
                }
                else
                {
                    PlanWarningText.Visibility = Visibility.Collapsed;
                }
                StartButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                _plan = null;
                SummaryText.Text = "无法打包";
                EstimateText.Text = ex.Message;
                PlanWarningText.Visibility = Visibility.Collapsed;
                StartButton.IsEnabled = false;
                ShowResult("打包预检失败：" + ex.Message, true);
            }
        }

        private void SetDefaultPath()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop))
            {
                desktop = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }
            if (string.IsNullOrEmpty(desktop))
            {
                desktop = Environment.CurrentDirectory;
            }

            string fileName = "YouhouApp-" + PathService.VersionText + "-portable-" +
                              DateTime.Now.ToString("yyyyMMdd-HHmm") + ".zip";
            PathBox.Text = Path.Combine(desktop, fileName);
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            if (_packaging)
            {
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "选择便携包保存位置",
                Filter = "Zip 压缩包 (*.zip)|*.zip",
                DefaultExt = ".zip",
                AddExtension = true,
                OverwritePrompt = true
            };

            try
            {
                string current = PathBox.Text.Trim();
                if (current.Length > 0)
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(current);
                    dialog.FileName = Path.GetFileName(current);
                }
            }
            catch
            {
            }

            if (dialog.ShowDialog(this) == true)
            {
                PathBox.Text = dialog.FileName;
            }
        }

        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            if (_packaging)
            {
                return;
            }

            string path = PathBox.Text.Trim();
            if (path.Length == 0)
            {
                ShowResult("请选择保存位置", true);
                return;
            }
            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                path += ".zip";
            }

            try
            {
                path = Path.GetFullPath(path);
            }
            catch (Exception ex)
            {
                ShowResult("保存路径无效：" + ex.Message, true);
                return;
            }

            if (File.Exists(path))
            {
                var overwrite = MessageBox.Show(
                    "文件已存在，是否覆盖？\n" + path,
                    "打包为便携压缩包",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (overwrite != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            PathBox.Text = path;

            try
            {
                InitializePlan();
                if (_plan == null)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                ShowResult("打包预检失败：" + ex.Message, true);
                return;
            }

            _lastZipPath = null;
            OpenFolderButton.Visibility = Visibility.Collapsed;
            ResultText.Visibility = Visibility.Collapsed;
            StartButton.Content = "开始打包";
            SetPackaging(true);
            CurrentFileText.Text = "正在准备…";
            PercentText.Text = "0%";
            SizeText.Text = string.Empty;
            PackProgressBar.Value = 0;
            ProgressPanel.Visibility = Visibility.Visible;

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var progress = new Progress<PackageProgress>(UpdateProgress);
            PackageResult result;

            try
            {
                result = await Task.Run(() => _service.Create(_plan, path, progress, token));
            }
            catch (Exception ex)
            {
                result = new PackageResult { Ok = false, Error = ex.Message };
            }
            finally
            {
                if (_cts != null)
                {
                    _cts.Dispose();
                    _cts = null;
                }
                SetPackaging(false);
            }

            if (result.Ok)
            {
                _lastZipPath = result.ZipPath;
                CurrentFileText.Text = "打包完成";
                PackProgressBar.Value = 100;
                PercentText.Text = "100%";
                SizeText.Text = PortablePackageService.FormatSize(result.Size);
                OpenFolderButton.Visibility = Visibility.Visible;
                StartButton.Content = "重新打包";
                ShowResult(
                    "已生成：" + result.ZipPath + Environment.NewLine +
                    "大小：" + PortablePackageService.FormatSize(result.Size) + Environment.NewLine +
                    "SHA256：" + result.Sha256,
                    false);
            }
            else if (result.Canceled)
            {
                CurrentFileText.Text = "已取消";
                ShowResult("已取消打包，未生成 zip 文件。", true);
            }
            else
            {
                CurrentFileText.Text = "打包失败";
                ShowResult("打包失败：" + result.Error, true);
            }

            if (_closeAfterCancel)
            {
                _closeAfterCancel = false;
                Close();
            }
        }

        private void UpdateProgress(PackageProgress progress)
        {
            if (progress == null)
            {
                return;
            }
            CurrentFileText.Text = progress.CurrentFile;
            PackProgressBar.Value = progress.Percent;
            PercentText.Text = progress.Percent + "%";
            SizeText.Text = PortablePackageService.FormatSize(progress.ProcessedBytes) + " / " +
                            PortablePackageService.FormatSize(progress.TotalBytes);
        }

        private void SetPackaging(bool packaging)
        {
            _packaging = packaging;
            BrowseButton.IsEnabled = !packaging;
            StartButton.IsEnabled = !packaging;
            CloseButton.Content = packaging ? "取消打包" : "关闭";
            CloseButton.IsEnabled = true;
            OpenFolderButton.IsEnabled = !packaging;
        }

        private void ShowResult(string text, bool error)
        {
            ResultText.Text = text;
            ResultText.Foreground = error
                ? new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C))
                : new SolidColorBrush(Color.FromRgb(0x16, 0x65, 0x34));
            ResultText.Background = error
                ? new SolidColorBrush(Color.FromRgb(0xFE, 0xF2, 0xF2))
                : new SolidColorBrush(Color.FromRgb(0xF0, 0xFD, 0xF4));
            ResultText.BorderBrush = error
                ? new SolidColorBrush(Color.FromRgb(0xFE, 0xCA, 0xCA))
                : new SolidColorBrush(Color.FromRgb(0xBB, 0xF7, 0xD0));
            ResultText.Visibility = Visibility.Visible;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            if (_packaging)
            {
                _cts?.Cancel();
                CloseButton.IsEnabled = false;
                CurrentFileText.Text = "正在取消…";
                return;
            }
            Close();
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_lastZipPath) || !File.Exists(_lastZipPath))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + _lastZipPath + "\"")
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "打开所在文件夹", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (_packaging)
            {
                var answer = MessageBox.Show(
                    "正在打包，取消并退出？",
                    "打包为便携压缩包",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                e.Cancel = true;
                if (answer == MessageBoxResult.Yes)
                {
                    _closeAfterCancel = true;
                    _cts?.Cancel();
                    CloseButton.IsEnabled = false;
                    CurrentFileText.Text = "正在取消…";
                }
                return;
            }
            base.OnClosing(e);
        }
    }
}

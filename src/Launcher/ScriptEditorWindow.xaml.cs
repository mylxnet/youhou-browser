using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using YouhouApp.Models;
using YouhouApp.Services;

namespace YouhouApp
{
    public partial class ScriptEditorWindow : Window
    {
        private const string DefaultTemplate = @"// ==UserScript==
// @name         我的脚本
// @namespace    local.youhou
// @version      1.0.0
// @description  在这里写脚本用途
// @match        https://example.com/*
// @grant        none
// ==/UserScript==

(function () {
  'use strict';

  // 在这里粘贴或编写脚本代码
})();
";

        private const string Example = @"// ==UserScript==
// @name         示例：页面标题加前缀
// @namespace    local.youhou.demo
// @version      1.0.0
// @description  给匹配页面的标题加一个前缀
// @match        https://example.com/*
// @match        http://10.0.0.10/*
// @grant        none
// ==/UserScript==

(function () {
  'use strict';
  document.title = '[优猴] ' + document.title;
})();
";

        private readonly UserscriptParser _parser = new UserscriptParser();
        private readonly HashSet<string> _otherNames;
        private readonly Func<Window, string, ImportResult> _saveHandler;
        private readonly ScriptEntry _target;
        private ScrollViewer _codeScroll;
        private ScrollViewer _lineScroll;

        public ScriptEditorWindow(
            ScriptEntry existing,
            string content,
            IEnumerable<string> otherNames,
            Func<Window, string, ImportResult> saveHandler)
        {
            InitializeComponent();

            _target = existing;
            _saveHandler = saveHandler;
            _otherNames = new HashSet<string>(
                otherNames ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            if (existing == null)
            {
                Title = "新建脚本";
                HeadingText.Text = "新建脚本";
                SubtitleText.Text = "粘贴完整 .user.js 内容，保存时校验头部";
                CodeBox.Text = content ?? DefaultTemplate;
            }
            else
            {
                Title = "编辑脚本";
                HeadingText.Text = "编辑：" + existing.name;
                SubtitleText.Text = existing.file + " · 保存后保留原启停状态";
                ExampleButton.Visibility = Visibility.Collapsed;
                CodeBox.Text = content ?? string.Empty;
            }

            Loaded += OnLoaded;
            PreviewKeyDown += OnPreviewKeyDown;
        }

        public ScriptEntry SavedEntry { get; private set; }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            CodeBox.CaretIndex = 0;
            CodeBox.Focus();
            _codeScroll = FindVisualChild<ScrollViewer>(CodeBox);
            _lineScroll = FindVisualChild<ScrollViewer>(LineNumbers);
            if (_codeScroll != null)
            {
                _codeScroll.ScrollChanged += CodeScroll_ScrollChanged;
            }
            SyncLineScroll();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
            {
                Save_Click(sender, e);
                e.Handled = true;
            }
        }

        private void CodeBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateGutter();
            RefreshPreview();
        }

        private void CodeScroll_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SyncLineScroll();
        }

        private void SyncLineScroll()
        {
            if (_lineScroll != null && _codeScroll != null)
            {
                _lineScroll.ScrollToVerticalOffset(_codeScroll.VerticalOffset);
            }
        }

        private void UpdateGutter()
        {
            string text = CodeBox.Text ?? string.Empty;
            int lines = string.IsNullOrEmpty(text) ? 1 : text.Split('\n').Length;
            var builder = new StringBuilder();
            for (int i = 1; i <= lines; i++)
            {
                if (i > 1)
                {
                    builder.Append('\n');
                }
                builder.Append(i);
            }
            LineNumbers.Text = builder.ToString();
            SyncLineScroll();
        }

        private ParseResult ParseCurrent(out int bytes)
        {
            string text = CodeBox.Text ?? string.Empty;
            bytes = Encoding.UTF8.GetByteCount(text);
            try
            {
                byte[] content = new UTF8Encoding(false, true).GetBytes(text);
                return _parser.Parse(content, "脚本编辑器");
            }
            catch (EncoderFallbackException)
            {
                return ParseResult.Fail("E-IMP-008", "脚本不是合法的 UTF-8 文本");
            }
        }

        private void RefreshPreview()
        {
            string text = CodeBox.Text ?? string.Empty;
            int lines = string.IsNullOrEmpty(text) ? 0 : text.Split('\n').Length;
            int bytes;
            var parsed = ParseCurrent(out bytes);
            MetricsText.Text = lines + " 行 · " + FormatSize(bytes);

            if (string.IsNullOrWhiteSpace(text))
            {
                ShowIdle();
                return;
            }

            if (!parsed.Ok)
            {
                ShowInvalid(parsed.Message);
                return;
            }

            ShowParsed(parsed.Script);
        }

        private void ShowIdle()
        {
            ParseStateBorder.Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6));
            ParseStateText.Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x8D, 0x94));
            ParseStateText.Text = "等待输入";
            ParseErrorText.Visibility = Visibility.Collapsed;
            MetaPanel.Visibility = Visibility.Collapsed;
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x8D, 0x94));
            StatusText.Text = "等待输入";
            SaveScriptButton.IsEnabled = false;
        }

        private void ShowInvalid(string message)
        {
            ParseStateBorder.Background = new SolidColorBrush(Color.FromRgb(0xFB, 0xEC, 0xEB));
            ParseStateText.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0x3A, 0x2E));
            ParseStateText.Text = "校验未通过";
            ParseErrorText.Text = message;
            ParseErrorText.Visibility = Visibility.Visible;
            MetaPanel.Visibility = Visibility.Collapsed;
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0x3A, 0x2E));
            StatusText.Text = "校验未通过：" + message;
            SaveScriptButton.IsEnabled = false;
        }

        private void ShowParsed(ParsedScript script)
        {
            ParseStateBorder.Background = new SolidColorBrush(Color.FromRgb(0xEC, 0xFD, 0xF5));
            ParseStateText.Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x9D, 0x61));
            ParseStateText.Text = "校验通过，元数据完整，可以保存。";
            ParseErrorText.Visibility = Visibility.Collapsed;
            MetaPanel.Visibility = Visibility.Visible;

            NameText.Text = script.Name;
            VersionText.Text = script.Version;
            MatchesText.Text = string.Join("\n", script.Matches);
            RunAtText.Text = script.RunAt;
            GrantsText.Text = script.Grants.Count == 0 ||
                              script.Grants.All(g => string.Equals(g, "none", StringComparison.OrdinalIgnoreCase))
                ? "@grant none"
                : string.Join(", ", script.Grants);
            FileNameText.Text = script.File;

            bool conflict = _otherNames.Contains(script.Name);
            if (conflict)
            {
                ConflictText.Visibility = Visibility.Visible;
                ConflictText.Text = _target == null
                    ? "同名脚本已存在，保存时会询问覆盖或另存。"
                    : "名称已被其他脚本使用，请换一个名称。";
            }
            else
            {
                ConflictText.Visibility = Visibility.Collapsed;
            }

            bool blocked = conflict && _target != null;
            SaveScriptButton.IsEnabled = !blocked;
            StatusText.Foreground = blocked
                ? new SolidColorBrush(Color.FromRgb(0xB2, 0x6A, 0x00))
                : new SolidColorBrush(Color.FromRgb(0x1F, 0x9D, 0x61));
            StatusText.Text = blocked ? "名称与其他脚本冲突" : "校验通过，可保存到脚本库。";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var parsed = ParseCurrent(out _);
            if (!parsed.Ok)
            {
                ShowInvalid(parsed.Message);
                CodeBox.Focus();
                return;
            }

            ImportResult result;
            try
            {
                result = _saveHandler(this, CodeBox.Text);
            }
            catch (Exception ex)
            {
                ShowSaveError("保存失败：" + ex.Message);
                return;
            }

            if (result == null)
            {
                ShowSaveError("保存失败：未返回结果");
                return;
            }
            if (!result.Ok)
            {
                ShowSaveError(result.Message);
                return;
            }

            SavedEntry = result.Entry;
            DialogResult = true;
        }

        private void ShowSaveError(string message)
        {
            ParseStateBorder.Background = new SolidColorBrush(Color.FromRgb(0xFB, 0xEC, 0xEB));
            ParseStateText.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0x3A, 0x2E));
            ParseStateText.Text = "保存失败";
            ParseErrorText.Text = message;
            ParseErrorText.Visibility = Visibility.Visible;
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0x3A, 0x2E));
            StatusText.Text = message;
        }

        private static string FormatSize(int bytes)
        {
            if (bytes < 1024)
            {
                return bytes + " B";
            }
            if (bytes < 1024 * 1024)
            {
                return (bytes / 1024.0).ToString("0.0") + " KB";
            }
            return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
        }

        private void Example_Click(object sender, RoutedEventArgs e)
        {
            CodeBox.Text = Example;
            CodeBox.CaretIndex = 0;
            CodeBox.Focus();
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            CodeBox.Text = string.Empty;
            CodeBox.Focus();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null)
            {
                return null;
            }
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                var match = child as T;
                if (match != null)
                {
                    return match;
                }
                var nested = FindVisualChild<T>(child);
                if (nested != null)
                {
                    return nested;
                }
            }
            return null;
        }
    }
}

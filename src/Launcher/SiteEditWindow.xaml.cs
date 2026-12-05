using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using YouhouApp.Models;

namespace YouhouApp
{
    public partial class SiteEditWindow : Window
    {
        public SiteEditWindow(IEnumerable<IdentityEntry> identities, SiteEntry existing, string defaultIdentityId)
        {
            InitializeComponent();
            var list = identities.ToList();
            IdentityCombo.ItemsSource = list;

            if (existing != null)
            {
                Title = "编辑站点";
                NameBox.Text = existing.name;
                UrlBox.Text = existing.url;
                IdentityCombo.SelectedValue = existing.identityId;
            }
            else
            {
                Title = "添加站点";
                IdentityCombo.SelectedValue = defaultIdentityId;
                if (IdentityCombo.SelectedValue == null && list.Count > 0)
                {
                    IdentityCombo.SelectedIndex = 0;
                }
            }

            Loaded += (sender, args) => NameBox.Focus();
        }

        public string SiteName { get; private set; }
        public string SiteUrl { get; private set; }
        public string IdentityId { get; private set; }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            string url = UrlBox.Text.Trim();
            string identityId = IdentityCombo.SelectedValue as string;

            if (name.Length == 0)
            {
                ErrorText.Text = "请输入站点名称";
                NameBox.Focus();
                return;
            }

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                ErrorText.Text = "网址需以 http:// 或 https:// 开头";
                UrlBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(identityId))
            {
                ErrorText.Text = "请选择站点绑定的身份";
                IdentityCombo.Focus();
                return;
            }

            SiteName = name;
            SiteUrl = url;
            IdentityId = identityId;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}

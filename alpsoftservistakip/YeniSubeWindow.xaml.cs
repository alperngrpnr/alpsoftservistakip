using System.Windows;

namespace alpsoftservistakip
{
    public partial class YeniSubeWindow : Window
    {
        public string SubeAdi { get; private set; }

        public YeniSubeWindow(string baslik = "🏢 Yeni Şube Ekle", string varsayilanAd = "")
        {
            InitializeComponent();
            if (!string.IsNullOrEmpty(baslik))
            {
                txtBaslik.Text = baslik;
                btnKaydet.Content = baslik.Contains("Düzenle") ? "Güncelle" : "Şubeyi Ekle";
            }

            Loaded += (s, e) =>
            {
                if (!string.IsNullOrEmpty(varsayilanAd))
                {
                    txtSubeAdi.Text = varsayilanAd;
                    txtSubeAdi.SelectAll();
                }
                txtSubeAdi.Focus();
            };
        }

        private void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSubeAdi.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir şube adı giriniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SubeAdi = txtSubeAdi.Text.Trim();
            try { DialogResult = true; } catch { Close(); }
        }
    }
}

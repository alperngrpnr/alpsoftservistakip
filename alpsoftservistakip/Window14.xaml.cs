using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Newtonsoft.Json;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class Window14 : Window
    {
        private string asilKod;
        private string kullaniciEmail;
        public bool DogrulandiMi { get; set; } = false;

        public Window14(string gelenKod, string gelenEmail)
        {
            InitializeComponent();
            asilKod = gelenKod;
            kullaniciEmail = gelenEmail;
        }

        private void Kapat_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            this.Close();
        }

        private void btnIslem_Click(object sender, RoutedEventArgs e)
        {
            // AŞAMA 1: KOD DOĞRULAMA
            if (pnlYeniSifre.Visibility == Visibility.Collapsed)
            {
                if (txtCode.Text.Trim() == asilKod)
                {
                    // Başarılı: Kod alanını kapat, şifre alanını aç
                    brdCode.Visibility = Visibility.Collapsed;
                    pnlYeniSifre.Visibility = Visibility.Visible;
                    lblBilgi.Text = "Onaylandı! Aşağıdan yeni şifrenizi belirleyebilirsiniz.";
                    lblBilgi.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2ECC71"));
                    btnIslem.Content = "ŞİFREYİ GÜNCELLE";
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Girdiğiniz kod hatalı!", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            // AŞAMA 2: ŞİFRE GÜNCELLEME
            else
            {
                string yeniSifre = txtYeniSifre.Password;
                string tekrarSifre = txtYeniSifreTekrar.Password;

                if (string.IsNullOrEmpty(yeniSifre) || yeniSifre.Length < 4)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şifre en az 4 karakter olmalıdır!");
                    return;
                }

                if (yeniSifre != tekrarSifre)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şifreler uyuşmuyor!");
                    return;
                }

                SifreyiGuncelle(yeniSifre);
            }
        }

        private async void SifreyiGuncelle(string sifre)
        {
            try
            {
                string hashedSifre = HashSifre(sifre);
                var dto = new ResetPasswordDto
                {
                    Email = kullaniciEmail,
                    PasswordHash = hashedSifre
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    var json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Auth/reset-password", content);

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şifreniz başarıyla güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şifre güncellenemedi: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata oluştu: " + ex.Message);
            }
        }

        private string HashSifre(string sifre)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sifre));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes) builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }
    }
}

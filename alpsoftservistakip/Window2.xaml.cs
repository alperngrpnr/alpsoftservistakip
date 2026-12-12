using System;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using Services = alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class WindowRegister : Window
    {
        // Doğrudan SQL bağlantısı güvenlik nedeniyle kaldırılmıştır.

        public WindowRegister()
        {
            InitializeComponent();
        }

        private void AltPencere_Closing(object sender, CancelEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try { Application.Current?.Shutdown(); } catch { }
            }));
        }
        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            // 1. Girdileri Al ve Temizle
            string name = txtFullName.Text.Trim();
            string email = txtEmail.Text.Trim().ToLower();
            string p1 = txtPassword.Password;
            string p2 = txtPasswordRepeat.Password;
            string company = txtCompanyName.Text.Trim();

            // Hem tireyi hem boşluğu siliyoruz, böylece her türlü giriş kabul edilir
            string activation = txtActivationCode.Text.Trim()
                                .Replace("-", "")
                                .Replace(" ", "")
                                .ToUpper();

            // 2. Basit Kontroller
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(company) || string.IsNullOrWhiteSpace(activation))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen tüm alanları doldurun.", "Uyarı");
                return;
            }

            if (p1 != p2)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şifreler uyuşmuyor.", "Hata");
                return;
            }

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen güncel API tabanlı kayıt ekranını kullanınız.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private string HashPassword(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private void BtnLogin_Click(object sender, MouseButtonEventArgs e)
        {
            // Giriş penceresinden bir örnek oluşturuyoruz
            LoginHostWindow loginWin = new LoginHostWindow();

            // Yeni pencereyi gösteriyoruz
            loginWin.Show();

            // Mevcut Kayıt Ol (WindowRegister) penceresini kapatıyoruz
            this.Close();
        }
    }
}
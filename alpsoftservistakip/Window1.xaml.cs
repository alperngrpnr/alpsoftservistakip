using System;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Services = alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class LoginWindow : Window
    {
        // Global ID takibi için (Window5'te de kullanılabilir)
        public static int aktifKullaniciID = 0;

        // Doğrudan SQL bağlantısı güvenlik nedeniyle kaldırılmıştır.

        public LoginWindow()
        {
            InitializeComponent();
            Loaded += LoginWindow_Loaded;
            this.Closing += AltPencere_Closing;
        }

        private void AltPencere_Closing(object sender, CancelEventArgs e)
        {
            // Eğer ana pencereye geçiş yapılmadıysa kapanış tamamlanınca uygulamayı kapat
            if (Application.Current != null && Application.Current.Windows.Count <= 1)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { Application.Current?.Shutdown(); } catch { }
                }));
            }
        }

        

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            login();
        }

        private string HashSifre(string sifre)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sifre));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes)
                    builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        private void LoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(Properties.Settings.Default.HatirlananEposta))
            {
                txtUser.Text = Properties.Settings.Default.HatirlananEposta;
                chkHatirla.IsChecked = true;
                txtPass.Focus();
            }
        }

        private void SifremiUnuttum_Click(object sender, MouseButtonEventArgs e)
        {
            string email = txtUser.Text.Trim();
            if (string.IsNullOrEmpty(email))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce e-posta kutusuna adresinizi yazın.");
                return;
            }

            Random rnd = new Random();
            string kod = rnd.Next(100000, 999999).ToString();
            MailGonder(email, kod);

            Window14 verifyWin = new Window14(kod, email);
            verifyWin.ShowDialog();
        }

        private void MailGonder(string aliciEmail, string dogrulamaKodu)
        {
            try
            {
                var fromAddress = new MailAddress("alpsoft41@gmail.com", "Alpsoft Yazılım");
                var toAddress = new MailAddress(aliciEmail);
                string subject = "Şifre Sıfırlama Doğrulama Kodu - ALPSOFT";

                // Mail içerik tasarımı oldukça modern ve profesyonel bir görünüme kavuşturuldu.
                string body = $@"
                <div style='font-family: ""Segoe UI"", Arial, sans-serif; background-color: #F4F7F6; padding: 40px 10px;'>
                    <div style='max-width: 600px; margin: 0 auto; background-color: #FFFFFF; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.05);'>

                        <!-- Üst Banner (Logolu kısım) -->
                        <div style='background-color: #252B36; padding: 30px; text-align: center;'>
                            <h1 style='color: #FFF5C721; margin: 0; font-size: 28px; letter-spacing: 2px;'>ALPSOFT</h1>
                            <p style='color: #A0AEC0; margin: 5px 0 0 0; font-size: 14px;'>Servis Yönetim Platformu</p>
                        </div>

                        <!-- Ana İçerik -->
                        <div style='padding: 40px 30px;'>
                            <h2 style='color: #2D3748; margin-top: 0;'>Şifre Sıfırlama Talebi</h2>
                            <p style='font-size: 16px; line-height: 1.6; color: #4A5568;'>
                                Merhaba,<br><br>
                                Hesabınızın şifresini sıfırlamak için bir talepte bulundunuz. İşleminize devam etmek için aşağıdaki 6 haneli doğrulama kodunu kullanabilirsiniz:
                            </p>

                            <!-- Kod Kutusu -->
                            <div style='background-color: #F8FAFC; border: 2px dashed #CBD5E1; border-radius: 8px; padding: 25px; text-align: center; margin: 35px 0;'>
                                <span style='font-size: 36px; font-weight: bold; letter-spacing: 8px; color: #E74C3C;'>{dogrulamaKodu}</span>
                            </div>

                            <p style='font-size: 14px; color: #718096; line-height: 1.5;'>
                                Eğer bu talebi siz yapmadıysanız, lütfen bu e-postayı dikkate almayın ve hesabınızın güvende olduğundan emin olun.<br><br>
                                <strong>Önemli:</strong> Güvenliğiniz için bu doğrulama kodunu hiç kimseyle paylaşmayınız.
                            </p>
                        </div>

                        <!-- Alt Kısım (Footer) -->
                        <div style='background-color: #F1F5F9; padding: 20px; text-align: center; border-top: 1px solid #E2E8F0;'>
                            <p style='margin: 0; font-size: 12px; color: #A0AEC0;'>
                                &copy; {DateTime.Now.Year} Alpsoft Yazılım - Tüm hakları saklıdır.
                            </p>
                        </div>

                    </div>
                </div>";

                var smtp = new SmtpClient
                {
                    Host = "smtp.gmail.com",
                    Port = 587,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(fromAddress.Address, "xuugdfgfhzmrtcji")
                };

                using (var message = new MailMessage(fromAddress, toAddress) { Subject = subject, Body = body, IsBodyHtml = true })
                {
                    smtp.Send(message);
                }
            }
            catch (Exception ex) { global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Mail hatası: " + ex.Message); }
        }

        private async void KayitOl_Click(object sender, MouseButtonEventArgs e)
        {
            await Services.NavigationService.ShowWindowAsync(new WindowRegister());
            this.Close();
        }


        private void txtPass_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {

                login();
                e.Handled = true;
            }
        }

        private void btnDemo_Click(object sender, RoutedEventArgs e)
        {
            GridDemoPopup.Visibility = Visibility.Visible;
            txtDemoName.Focus();
        }

        private void btnDemoIptal_Click(object sender, RoutedEventArgs e)
        {
            GridDemoPopup.Visibility = Visibility.Collapsed;
            txtDemoName.Clear();
            txtDemoPhone.Clear();
        }

        private void txtDemoName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                txtDemoPhone.Focus();
                e.Handled = true;
            }
        }

        private void txtDemoPhone_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                btnDemoBasla_Click(btnDemoBasla, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private void txtDemoPhone_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^[0-9\+\-\s\(\)]+$");
        }

        private void btnDemoBasla_Click(object sender, RoutedEventArgs e)
        {
            string isim = txtDemoName.Text?.Trim();
            if (string.IsNullOrWhiteSpace(isim))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen adınızı ve soyadınızı girin.", "Ad Soyad Zorunlu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoName.Focus();
                return;
            }

            string tel = txtDemoPhone.Text?.Trim();
            if (string.IsNullOrWhiteSpace(tel))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen telefon numaranızı girin. Demo sürümünü deneyebilmek için telefon numarası zorunludur.", "Telefon Numarası Zorunlu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoPhone.Focus();
                return;
            }

            string digitsOnly = System.Text.RegularExpressions.Regex.Replace(tel, @"\D", "");
            if (digitsOnly.Length < 10)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir telefon numarası girin (en az 10 hane olmalıdır).\nÖrn: 05xx xxx xx xx", "Geçersiz Telefon Numarası", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoPhone.Focus();
                return;
            }

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen güncel API tabanlı giriş ekranını kullanınız.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void txtUser_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                login();
                e.Handled = true;
            }
        }


        private void txtUser_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void login()
        {
            string email = txtUser.Text.Trim();
            string password = txtPass.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen tüm alanları doldurun.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen güncel API tabanlı giriş ekranını kullanınız.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
        }

       
    }
}

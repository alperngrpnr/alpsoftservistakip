using alpsoftservistakip.Helpers;
using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace alpsoftservistakip
{
    public partial class ForgotPasswordPage : Page
    {
        // ─── Durum Değişkenleri ───────────────────────────────────────────────
        private string _dogrulamaKodu = "";
        private string _kullaniciEmail = "";
        private DateTime _kodGecerlilikBitis;
        private DispatcherTimer _geriSayimTimer;
        private const int KOD_GECERLILIK_DAKIKA = 10;

        // ─── Sabit Gmail SMTP Ayarları (şifremi unuttum için) ────────────────
        // NOT: Bu e-posta ve uygulama şifresi yalnızca şifre sıfırlama için kullanılır.
        private const string SMTP_GONDEREN = "alpsoft41@gmail.com";
        private const string SMTP_SIFRE = "nfckqcrgsbmcsoif";
        private const string SMTP_DISPLAY = "AlpSoft Yazılım";

        public ForgotPasswordPage()
        {
            InitializeComponent();
            GoToStep(1);
        }

        // ══════════════════════════════════════════════════════════════════════
        // ADIM YÖNETİMİ
        // ══════════════════════════════════════════════════════════════════════

        private void GoToStep(int step)
        {
            PanelStep1.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
            PanelStep2.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
            PanelStep3.Visibility = step == 3 ? Visibility.Visible : Visibility.Collapsed;

            UpdateStepIndicator(step);
            ClearMessages();
        }

        private void UpdateStepIndicator(int step)
        {
            // Renk yardımcıları
            var aktif = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF5C721"));
            var tamamlandi = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
            var pasif = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3F4452"));
            var beyaz = Brushes.White;
            var koyu = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#13161C"));
            var gri = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C727F"));

            // Adım 1
            Step1Circle.Fill = step >= 1 ? (step == 1 ? aktif : tamamlandi) : pasif;
            Step1Text.Foreground = step == 1 ? koyu : beyaz;
            Step1Text.Text = step > 1 ? "✓" : "1";

            // Adım 2
            Step2Circle.Fill = step >= 2 ? (step == 2 ? aktif : tamamlandi) : pasif;
            Step2Text.Foreground = step == 2 ? koyu : (step > 2 ? beyaz : gri);
            Step2Text.Text = step > 2 ? "✓" : "2";

            // Adım 3
            Step3Circle.Fill = step >= 3 ? aktif : pasif;
            Step3Text.Foreground = step == 3 ? koyu : gri;
            Step3Text.Text = "3";
        }

        private void ClearMessages()
        {
            if (txtStep1Message != null) { txtStep1Message.Text = ""; txtStep1Message.Visibility = Visibility.Collapsed; }
            if (txtStep2Message != null) { txtStep2Message.Text = ""; txtStep2Message.Visibility = Visibility.Collapsed; }
            if (txtStep3Message != null) { txtStep3Message.Text = ""; txtStep3Message.Visibility = Visibility.Collapsed; }
        }

        private void ShowError(TextBlock tb, string mesaj)
        {
            tb.Text = mesaj;
            tb.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C"));
            tb.Visibility = Visibility.Visible;
        }

        private void ShowSuccess(TextBlock tb, string mesaj)
        {
            tb.Text = mesaj;
            tb.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
            tb.Visibility = Visibility.Visible;
        }

        // ══════════════════════════════════════════════════════════════════════
        // ADIM 1 — E-posta gir, doğrulama kodu gönder
        // ══════════════════════════════════════════════════════════════════════

        private async void btnSendCode_Click(object sender, RoutedEventArgs e)
        {
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(email))
            { ShowError(txtStep1Message, "Lütfen e-posta adresinizi girin."); return; }

            if (!email.Contains("@") || !email.Contains("."))
            { ShowError(txtStep1Message, "Geçerli bir e-posta adresi girin."); return; }

            btnSendCode.IsEnabled = false;
            btnSendCode.Content = "GÖNDERİLİYOR...";
            txtStep1Message.Visibility = Visibility.Collapsed;

            try
            {
                // 6 haneli rastgele kod üret
                string kod = new Random().Next(100000, 999999).ToString();
                _dogrulamaKodu = kod;
                _kullaniciEmail = email;
                _kodGecerlilikBitis = DateTime.Now.AddMinutes(KOD_GECERLILIK_DAKIKA);

                // Kodu e-posta ile gönder
                bool gonderildi = await System.Threading.Tasks.Task.Run(() => KodMailGonder(email, kod));

                if (!gonderildi)
                {
                    ShowError(txtStep1Message, "E-posta gönderilemedi. Lütfen tekrar deneyin.");
                    return;
                }

                // Adım 2'ye geç
                txtStep2Info.Text = $"Doğrulama kodu şu adrese gönderildi:\n{email}\n\nKod {KOD_GECERLILIK_DAKIKA} dakika geçerlidir.";
                GoToStep(2);
                BaslatGeriSayim();
            }
            catch (Exception ex)
            {
                ShowError(txtStep1Message, "Hata: " + ex.Message);
            }
            finally
            {
                btnSendCode.IsEnabled = true;
                btnSendCode.Content = "DOĞRULAMA KODU GÖNDER";
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // ADIM 2 — Kodu doğrula
        // ══════════════════════════════════════════════════════════════════════

        private void btnVerifyCode_Click(object sender, RoutedEventArgs e)
        {
            string girilen = txtCode.Text.Trim();

            if (string.IsNullOrWhiteSpace(girilen))
            { ShowError(txtStep2Message, "Lütfen doğrulama kodunu girin."); return; }

            if (DateTime.Now > _kodGecerlilikBitis)
            { ShowError(txtStep2Message, "Doğrulama kodunun süresi doldu. Lütfen tekrar kod isteyin."); return; }

            if (girilen != _dogrulamaKodu)
            { ShowError(txtStep2Message, "Girdiğiniz kod hatalı. Lütfen tekrar deneyin."); return; }

            // Kod doğru — Adım 3'e geç
            DurdurGeriSayim();
            GoToStep(3);
        }

        private async void btnResendCode_Click(object sender, RoutedEventArgs e)
        {
            btnResendCode.IsEnabled = false;
            txtStep2Message.Visibility = Visibility.Collapsed;

            try
            {
                string yeniKod = new Random().Next(100000, 999999).ToString();
                _dogrulamaKodu = yeniKod;
                _kodGecerlilikBitis = DateTime.Now.AddMinutes(KOD_GECERLILIK_DAKIKA);

                bool gonderildi = await System.Threading.Tasks.Task.Run(() => KodMailGonder(_kullaniciEmail, yeniKod));

                if (gonderildi)
                {
                    txtCode.Clear();
                    ShowSuccess(txtStep2Message, "Yeni doğrulama kodu gönderildi.");
                    DurdurGeriSayim();
                    BaslatGeriSayim();
                }
                else
                {
                    ShowError(txtStep2Message, "Yeniden gönderme başarısız. Lütfen tekrar deneyin.");
                }
            }
            catch (Exception ex)
            {
                ShowError(txtStep2Message, "Hata: " + ex.Message);
            }
            finally
            {
                btnResendCode.IsEnabled = true;
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // ADIM 3 — Yeni şifre belirle
        // ══════════════════════════════════════════════════════════════════════

        private async void btnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            string yeniSifre = txtNewPass.Password;
            string yeniSifreTekrar = txtNewPassConfirm.Password;

            if (string.IsNullOrWhiteSpace(yeniSifre))
            { ShowError(txtStep3Message, "Lütfen yeni şifrenizi girin."); return; }

            if (yeniSifre.Length < 6)
            { ShowError(txtStep3Message, "Şifre en az 6 karakter olmalıdır."); return; }

            if (yeniSifre != yeniSifreTekrar)
            { ShowError(txtStep3Message, "Şifreler eşleşmiyor. Lütfen tekrar kontrol edin."); return; }

            btnResetPassword.IsEnabled = false;
            btnResetPassword.Content = "GÜNCELLENİYOR...";
            txtStep3Message.Visibility = Visibility.Collapsed;

            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
                {
                    var payload = new
                    {
                        email = _kullaniciEmail,
                        passwordHash = SHA256Hash(yeniSifre)  // API SHA256 ile karşılaştırıyor
                    };

                    string json = JsonConvert.SerializeObject(payload);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync($"{ApiConfig.Api}/Auth/reset-password", content);

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "✅ Şifreniz başarıyla güncellendi!\n\nYeni şifrenizle giriş yapabilirsiniz.",
                            "Başarılı",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        NavigateToLoginPage();
                    }
                    else
                    {
                        string hataDetay = await response.Content.ReadAsStringAsync();
                        ShowError(txtStep3Message,
                            $"Şifre güncellenemedi ({(int)response.StatusCode}).\n{HataOzetCikar(hataDetay)}");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError(txtStep3Message, "Bağlantı hatası: " + ex.Message);
            }
            finally
            {
                btnResetPassword.IsEnabled = true;
                btnResetPassword.Content = "ŞİFREYİ GÜNCELLE";
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // GERİ SAYIM TIMER
        // ══════════════════════════════════════════════════════════════════════

        private void BaslatGeriSayim()
        {
            DurdurGeriSayim();
            _geriSayimTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _geriSayimTimer.Tick += GeriSayimTimer_Tick;
            _geriSayimTimer.Start();
            GeriSayimGuncelle();
        }

        private void DurdurGeriSayim()
        {
            _geriSayimTimer?.Stop();
            _geriSayimTimer = null;
            if (txtCountdown != null) txtCountdown.Text = "";
        }

        private void GeriSayimTimer_Tick(object sender, EventArgs e)
        {
            GeriSayimGuncelle();
        }

        private void GeriSayimGuncelle()
        {
            var kalan = _kodGecerlilikBitis - DateTime.Now;
            if (kalan.TotalSeconds <= 0)
            {
                DurdurGeriSayim();
                if (txtCountdown != null)
                {
                    txtCountdown.Text = "⚠ Kodun süresi doldu.";
                    txtCountdown.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C"));
                }
                return;
            }
            if (txtCountdown != null)
            {
                txtCountdown.Text = $"Kod geçerlilik süresi: {kalan.Minutes:D2}:{kalan.Seconds:D2}";
                txtCountdown.Foreground = new SolidColorBrush(
                    kalan.TotalSeconds < 60
                        ? (Color)ColorConverter.ConvertFromString("#E74C3C")
                        : (Color)ColorConverter.ConvertFromString("#6C727F"));
            }
        }
        private string SHA256Hash(string duzMetin)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(duzMetin));
                var sb = new StringBuilder();
                foreach (byte b in bytes)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ══════════════════════════════════════════════════════════════════════

        private bool KodMailGonder(string aliciEmail, string kod)
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

                var from = new MailAddress(SMTP_GONDEREN, SMTP_DISPLAY);
                var to = new MailAddress(aliciEmail);

                string body = $@"
<!DOCTYPE html>
<html>
<head>
  <style>
    body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #F8F9FA; padding: 30px 20px; color: #333; }}
    .card {{ max-width: 520px; margin: 0 auto; background: #FFFFFF; border-radius: 16px; overflow: hidden; border: 1px solid #E2E8F0; box-shadow: 0 10px 25px -5px rgba(0,0,0,0.1); }}
    .header {{ background: linear-gradient(135deg, #252B36 0%, #1A202C 100%); padding: 35px 30px; text-align: center; }}
    .header h1 {{ color: #FFF5C721; margin: 0; font-size: 30px; font-weight: 700; letter-spacing: 2px; color: #F5C721; }}
    .header p {{ color: #A0AEC0; margin: 8px 0 0; font-size: 13px; text-transform: uppercase; letter-spacing: 2px; }}
    .content {{ padding: 35px 30px; }}
    .content h2 {{ color: #2D3748; margin-top: 0; font-size: 20px; }}
    .content p {{ font-size: 15px; line-height: 1.7; color: #4A5568; }}
    .code-box {{ background: #F1F5F9; border-left: 5px solid #F5C721; border-radius: 6px; padding: 22px; text-align: center; margin: 25px 0; }}
    .code {{ font-size: 42px; font-weight: 800; letter-spacing: 12px; color: #1A202C; font-family: monospace; }}
    .note {{ font-size: 13px; color: #718096; margin-top: 20px; }}
    .footer {{ background: #F7FAFC; padding: 18px; text-align: center; border-top: 1px solid #EDF2F7; font-size: 12px; color: #A0AEC0; }}
  </style>
</head>
<body>
  <div class='card'>
    <div class='header'>
      <h1>ALPSOFT</h1>
      <p>Servis Yönetim Platformu</p>
    </div>
    <div class='content'>
      <h2>🔐 Şifre Sıfırlama Kodu</h2>
      <p>Merhaba,<br><br>
         Hesabınız (<strong>{aliciEmail}</strong>) için bir şifre sıfırlama talebi alındı.
         Aşağıdaki doğrulama kodunu uygulamaya girerek işleminize devam edebilirsiniz:</p>
      <div class='code-box'>
        <div class='code'>{kod}</div>
      </div>
      <p class='note'>
        ⏳ Bu kod <strong>{KOD_GECERLILIK_DAKIKA} dakika</strong> geçerlidir.<br>
        Eğer bu talebi siz oluşturmadıysanız, bu e-postayı dikkate almayın.
      </p>
    </div>
    <div class='footer'>
      <p>© {DateTime.Now.Year} AlpSoft Yazılım. Tüm hakları saklıdır.</p>
    </div>
  </div>
</body>
</html>";

                using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                {
                    smtp.EnableSsl = true;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(SMTP_GONDEREN, SMTP_SIFRE);
                    smtp.Timeout = 30000;

                    using (var msg = new MailMessage(from, to)
                    {
                        Subject = $"[AlpSoft] Şifre Sıfırlama Kodunuz: {kod}",
                        Body = body,
                        IsBodyHtml = true
                    })
                    {
                        smtp.Send(msg);
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // YARDIMCILAR
        // ══════════════════════════════════════════════════════════════════════

        private string HataOzetCikar(string json)
        {
            try
            {
                dynamic obj = JsonConvert.DeserializeObject(json);
                if (obj?.message != null) return obj.message.ToString();
                if (obj?.title != null) return obj.title.ToString();
            }
            catch { }
            if (!string.IsNullOrWhiteSpace(json) && json.Length < 200) return json;
            return "Sunucu hatası oluştu.";
        }

        private void BtnBackToLogin_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DurdurGeriSayim();
            NavigateToLoginPage();
        }

        private void NavigateToLoginPage()
        {
            LoginPage loginPage = new LoginPage();
            this.NavigationService?.Navigate(loginPage);
        }
    }
}

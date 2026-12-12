using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class TopluMesajAsistanWindow : Window
    {
        private readonly List<TopluMesajMusteriModel> _liste;
        private readonly string _template;
        private readonly string _companyName;
        private readonly string _googleYorumUrl;
        private int _currentIndex = 0;
        private bool _isAutoSending = false;
        private CancellationTokenSource _autoCts;

        public TopluMesajAsistanWindow(
            List<TopluMesajMusteriModel> liste, 
            string template, 
            string companyName, 
            string googleYorumUrl,
            bool autoStart = false)
        {
            InitializeComponent();
            _liste = liste ?? new List<TopluMesajMusteriModel>();
            _template = template ?? "";
            _companyName = !string.IsNullOrWhiteSpace(companyName) ? companyName : NotificationService.GetGecerliFirmaAdi();
            _googleYorumUrl = !string.IsNullOrWhiteSpace(googleYorumUrl) ? googleYorumUrl : NotificationService.GetGecerliGoogleYorumUrl();

            GuncelleMusteriGorunumu();

            this.Closed += (s, e) => DurdurOtomatikGonderim();

            if (autoStart)
            {
                this.Loaded += async (s, e) =>
                {
                    await Task.Delay(300);
                    await BaslatOtomatikGonderimAsync();
                };
            }
        }

        private void GuncelleMusteriGorunumu()
        {
            if (_currentIndex >= _liste.Count)
            {
                DurdurOtomatikGonderim();
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Tebrikler! Toplam {_liste.Count} müşteriye toplu mesaj gönderim süreci başarıyla tamamlandı.", "Gönderim Tamamlandı", MessageBoxButton.OK, MessageBoxImage.Information);
                try { DialogResult = true; } catch { Close(); }
                return;
            }

            var current = _liste[_currentIndex];
            int currentStep = _currentIndex + 1;
            int total = _liste.Count;
            int pct = (int)Math.Round(((double)_currentIndex / total) * 100);

            txtIlerlemeBilgi.Text = $"İlerleme: {currentStep} / {total}";
            txtYuzdeBilgi.Text = $"%{pct} Tamamlandı";
            pbIlerleme.Value = pct;

            txtMusteriAdi.Text = current.AdSoyad;
            txtTelefon.Text = !string.IsNullOrWhiteSpace(current.TelefonGoster) ? current.TelefonGoster : current.Telefon;
            txtCihazVeDurum.Text = $"{(!string.IsNullOrWhiteSpace(current.SonCihaz) ? current.SonCihaz : "Cihaz")} • {current.SonDurum}";
            txtAdimSayaci.Text = $"{currentStep}. Müşteri";

            txtGonderilecekMesaj.Text = FormatMessage(current);
        }

        private static readonly Random _rng = new Random();
        private static readonly string[] _hitapVaryasyonlari = new[]
        {
            "Sayın",
            "Merhaba Sayın",
            "Değerli Müşterimiz",
            "Merhabalar Sayın",
            "İyi günler Sayın"
        };
        private static readonly string[] _kapanisVaryasyonlari = new[]
        {
            "İyi günler dileriz.",
            "Sağlıklı ve mutlu günler dileriz.",
            "Hayırlı işler, iyi günler dileriz.",
            "Keyifli günler dileriz.",
            "Bizi tercih ettiğiniz için teşekkür ederiz."
        };

        private string FormatMessage(TopluMesajMusteriModel m)
        {
            if (string.IsNullOrWhiteSpace(_template)) return "";
            string yorumUrl = !string.IsNullOrWhiteSpace(_googleYorumUrl) ? _googleYorumUrl : NotificationService.GetGecerliGoogleYorumUrl();
            string msg = _template;
            msg = msg.Replace("{MusteriAdi}", !string.IsNullOrWhiteSpace(m.AdSoyad) ? m.AdSoyad : "Değerli Müşterimiz");
            msg = msg.Replace("{FirmaAdi}", _companyName);
            msg = msg.Replace("{SonCihaz}", !string.IsNullOrWhiteSpace(m.SonCihaz) ? m.SonCihaz : "Cihazınız");
            msg = msg.Replace("{Telefon}", !string.IsNullOrWhiteSpace(m.TelefonGoster) ? m.TelefonGoster : m.Telefon);
            msg = msg.Replace("{GoogleYorumUrl}", yorumUrl ?? "");

            // Anti-Ban Varyasyon: Her mesajın metin özetini (hash) benzersizleştir
            if (chkAntiSpamVaryasyon == null || chkAntiSpamVaryasyon.IsChecked == true)
            {
                int seed = Math.Abs((m.Telefon ?? m.AdSoyad ?? "").GetHashCode() + _currentIndex * 37);
                string hitap = _hitapVaryasyonlari[seed % _hitapVaryasyonlari.Length];
                if (msg.StartsWith("Sayın ", StringComparison.OrdinalIgnoreCase))
                {
                    msg = hitap + " " + msg.Substring(6);
                }

                string kapanis = _kapanisVaryasyonlari[(seed / 3) % _kapanisVaryasyonlari.Length];
                string refKod = $"{(char)('A' + (seed % 26))}{(seed % 899) + 100}";
                msg = $"{msg.TrimEnd()}\n\n{kapanis} (#{refKod})";
            }

            return msg;
        }

        private async void BtnOtomatikBaslatDurdur_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoSending)
            {
                DurdurOtomatikGonderim();
            }
            else
            {
                await BaslatOtomatikGonderimAsync();
            }
        }

        private (int minSec, int maxSec) SeciliBeklemeAraligi()
        {
            try
            {
                int idx = cmbOtoSure?.SelectedIndex ?? 1;
                switch (idx)
                {
                    case 0: return (12, 22);
                    case 1: return (18, 35);
                    case 2: return (30, 55);
                    case 3: return (45, 80);
                }
            }
            catch { }
            return (18, 35);
        }

        private void GuncelleOtoButonMetni(string text, string bgHex)
        {
            try
            {
                btnOtomatikBaslatDurdur.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex));
                if (btnOtomatikBaslatDurdur.Template?.FindName("txtBtnOtoBaslat", btnOtomatikBaslatDurdur) is TextBlock tb)
                {
                    tb.Text = text;
                }
            }
            catch { }
        }

        private async Task BaslatOtomatikGonderimAsync()
        {
            if (_isAutoSending || _currentIndex >= _liste.Count) return;

            _isAutoSending = true;
            _autoCts = new CancellationTokenSource();
            var token = _autoCts.Token;

            GuncelleOtoButonMetni("⏸ Gönderimi Duraklat", "#D97706");
            txtOtoDurum.Text = "🛡️ Anti-Ban korumalı gönderim aktif...";
            txtOtoDurum.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));

            int gonderilenBuOturumda = 0;

            try
            {
                while (_isAutoSending && _currentIndex < _liste.Count && !token.IsCancellationRequested)
                {
                    bool autoEnter = chkOtoEnter?.IsChecked == true;
                    bool antiBan = chkAntiSpamVaryasyon?.IsChecked == true;
                    var (minSec, maxSec) = SeciliBeklemeAraligi();

                    var current = _liste[_currentIndex];
                    string msg = FormatMessage(current);
                    string rawPhone = current.Telefon;

                    txtOtoDurum.Text = $"🚀 Gönderiliyor ({_currentIndex + 1}/{_liste.Count}): {current.AdSoyad}...";

                    var waRes = await NotificationService.SendWhatsAppSmartAsync(rawPhone, msg);

                    if (waRes.SentViaServer)
                    {
                        // Sunucu üzerinden arka planda direkt gönderildi; pencere odaklama/Enter basma gerekmez
                        int serverWaitMs = _rng.Next(900, 1500);
                        await Task.Delay(serverWaitMs, token);
                    }
                    else
                    {
                        // WhatsApp Masaüstü sohbetinin yüklenmesi için 2.6 - 3.8 sn arası rastgele insansı bekleme
                        int enterWaitMs = _rng.Next(2600, 3800);
                        if (autoEnter)
                        {
                            await NotificationService.TryFocusAndSendEnterToWhatsAppAsync(enterWaitMs);
                        }
                        else
                        {
                            await Task.Delay(enterWaitMs, token);
                        }
                    }

                    if (token.IsCancellationRequested || !_isAutoSending) break;

                    current.IsSent = true;
                    _currentIndex++;
                    gonderilenBuOturumda++;

                    if (_currentIndex >= _liste.Count)
                    {
                        GuncelleMusteriGorunumu();
                        break;
                    }

                    GuncelleMusteriGorunumu();

                    // Her 8 mesajda bir uzun Anti-Spam molası (65 - 110 saniye)
                    int waitSeconds;
                    bool isBatchRest = antiBan && (gonderilenBuOturumda % 8 == 0);
                    if (isBatchRest)
                    {
                        waitSeconds = _rng.Next(65, 110);
                    }
                    else
                    {
                        waitSeconds = _rng.Next(minSec, maxSec + 1);
                    }

                    for (int kalan = waitSeconds; kalan > 0; kalan--)
                    {
                        if (token.IsCancellationRequested || !_isAutoSending) break;
                        txtOtoDurum.Text = isBatchRest
                            ? $"☕ Anti-Spam Molası ({gonderilenBuOturumda} mesaj gönderildi): {kalan} sn dinleniliyor..."
                            : $"🛡️ Anti-Ban Bekleme ({_currentIndex}/{_liste.Count} tamam): Sıradaki mesaj için {kalan} sn...";
                        await Task.Delay(1000, token);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                // Kullanıcı duraklattı
            }
            catch (Exception ex)
            {
                txtOtoDurum.Text = "⚠️ Otomatik gönderim duraklatıldı: " + ex.Message;
            }
            finally
            {
                if (_isAutoSending)
                {
                    DurdurOtomatikGonderim();
                }
            }
        }

        private void DurdurOtomatikGonderim()
        {
            _isAutoSending = false;
            try
            {
                _autoCts?.Cancel();
                _autoCts?.Dispose();
                _autoCts = null;
            }
            catch { }

            GuncelleOtoButonMetni("⚡ Otomatik Tümünü Gönder", "#2563EB");
            if (txtOtoDurum != null)
            {
                txtOtoDurum.Text = "⚡ Otomatik Gönderim: Tek tek tıklamadan tüm listeyi sırayla gönderir";
                txtOtoDurum.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
            }
        }

        private async void BtnGonderVeIlerle_Click(object sender, RoutedEventArgs e)
        {
            await GonderVeIlerleAsync();
        }

        private async Task GonderVeIlerleAsync()
        {
            if (_currentIndex >= _liste.Count) return;

            var current = _liste[_currentIndex];
            string msg = FormatMessage(current);
            string rawPhone = current.Telefon;

            await NotificationService.SendWhatsAppSmartAsync(rawPhone, msg);

            current.IsSent = true;
            _currentIndex++;
            GuncelleMusteriGorunumu();
        }

        private void BtnAtla_Click(object sender, RoutedEventArgs e)
        {
            _currentIndex++;
            GuncelleMusteriGorunumu();
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            DurdurOtomatikGonderim();
            this.Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private async void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !_isAutoSending)
            {
                e.Handled = true;
                await GonderVeIlerleAsync();
            }
            else if (e.Key == Key.Escape)
            {
                if (_isAutoSending)
                {
                    DurdurOtomatikGonderim();
                }
                else
                {
                    this.Close();
                }
            }
        }
    }
}

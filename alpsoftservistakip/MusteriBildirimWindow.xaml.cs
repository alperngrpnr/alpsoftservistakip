using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Services;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class MusteriBildirimWindow : Window
    {
        private readonly NotificationContext _context;
        private NotificationTemplateType _currentTemplate = NotificationTemplateType.Tamamlandi;
        private bool _updatingFiyatBox = false;

        public Action<string> OnFiyatOnaySent { get; set; }

        public MusteriBildirimWindow(NotificationContext context, NotificationTemplateType defaultTemplate = NotificationTemplateType.Tamamlandi)
        {
            InitializeComponent();
            _context = context ?? new NotificationContext();
            _currentTemplate = defaultTemplate;

            Loaded += MusteriBildirimWindow_Loaded;
        }

        private async void MusteriBildirimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            txtMusteriAdi.Text = !string.IsNullOrWhiteSpace(_context.MusteriAdi) ? _context.MusteriAdi : "Belirtilmemiş";
            txtTelefon.Text = !string.IsNullOrWhiteSpace(_context.Telefon) ? NotificationService.FormatDisplayPhone(_context.Telefon) : "Telefon Yok";

            string srvText = !string.IsNullOrWhiteSpace(_context.ServisNo) ? $" ({_context.ServisNo})" : "";
            txtCihazVeNo.Text = $"{_context.Cihaz}{srvText}";

            // Firma bilgilerini çekelim eğer boşsa
            if (string.IsNullOrWhiteSpace(_context.FirmaAdi))
            {
                try
                {
                    _context.FirmaAdi = NotificationService.GetGecerliFirmaAdi();
                    if (string.IsNullOrWhiteSpace(_context.FirmaTelefon))
                    {
                        _context.FirmaTelefon = NotificationService.GetGecerliFirmaTelefon();
                    }
                }
                catch { }
            }

            if (string.IsNullOrWhiteSpace(_context.GoogleReviewUrl))
            {
                _context.GoogleReviewUrl = NotificationService.GetGecerliGoogleYorumUrl();
            }

            if (_context.Tutar == "Fiyat Bilgisi")
            {
                _context.Tutar = "";
            }

            _updatingFiyatBox = true;
            if (txtFiyatTeklifi != null)
            {
                txtFiyatTeklifi.Text = _context.Tutar ?? "";
            }
            _updatingFiyatBox = false;

            SelectTemplateButton(_currentTemplate);
            YukleMesajSablonu(_currentTemplate);

            // Eğer yerel GoogleYorumUrl boşsa API'den kontrol et
            if (string.IsNullOrWhiteSpace(_context.GoogleReviewUrl))
            {
                try
                {
                    using (var client = new System.Net.Http.HttpClient())
                    {
                        client.BaseAddress = new Uri(Helpers.ApiConfig.Api + "/");
                        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var res = await client.GetAsync("Settings/company");
                        if (res.IsSuccessStatusCode)
                        {
                            string json = await res.Content.ReadAsStringAsync();
                            var comp = Newtonsoft.Json.JsonConvert.DeserializeObject<CompanySettingsDto>(json);
                            if (!string.IsNullOrWhiteSpace(comp?.GoogleYorumUrl))
                            {
                                _context.GoogleReviewUrl = comp.GoogleYorumUrl.Trim();
                                var pSet = Helpers.PatronRaporSettings.Load();
                                pSet.GoogleYorumUrl = _context.GoogleReviewUrl;
                                pSet.Save();
                                YukleMesajSablonu(_currentTemplate);
                            }
                        }
                    }
                }
                catch { }
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void SablonSec_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
            {
                if (Enum.TryParse<NotificationTemplateType>(tag, out var t))
                {
                    _currentTemplate = t;
                    SelectTemplateButton(t);
                    YukleMesajSablonu(t);
                }
            }
        }

        private void SelectTemplateButton(NotificationTemplateType selectedType)
        {
            var activeBg = new SolidColorBrush(Color.FromRgb(255, 208, 38));
            var activeFg = new SolidColorBrush(Color.FromRgb(18, 20, 24));

            var normalBg = new SolidColorBrush(Color.FromRgb(30, 41, 59));
            var normalFg = new SolidColorBrush(Color.FromRgb(248, 250, 252));

            Button[] buttons = { btnSablonKabul, btnSablonFiyat, btnSablonHazir, btnSablonTeslim, btnSablonOzel };
            NotificationTemplateType[] types = { NotificationTemplateType.Kabul, NotificationTemplateType.FiyatOnay, NotificationTemplateType.Tamamlandi, NotificationTemplateType.TeslimEdildi, NotificationTemplateType.Ozel };

            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                bool isActive = (types[i] == selectedType);

                buttons[i].Background = isActive ? activeBg : normalBg;
                buttons[i].BorderThickness = new Thickness(0);
                buttons[i].Foreground = isActive ? activeFg : normalFg;
                buttons[i].FontWeight = isActive ? FontWeights.Bold : FontWeights.SemiBold;
            }

            if (pnlFiyatTeklifi != null)
            {
                pnlFiyatTeklifi.Visibility = (selectedType == NotificationTemplateType.FiyatOnay)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void TxtFiyatTeklifi_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingFiyatBox) return;
            _context.Tutar = txtFiyatTeklifi?.Text?.Trim() ?? "";
            if (_currentTemplate == NotificationTemplateType.FiyatOnay)
            {
                YukleMesajSablonu(_currentTemplate);
            }
        }

        private int ResolveKayitId()
        {
            if (_context.KayitId > 0) return _context.KayitId;
            if (!string.IsNullOrWhiteSpace(_context.ServisNo))
            {
                var m = Regex.Match(_context.ServisNo, @"\d+");
                if (m.Success && int.TryParse(m.Value, out int parsed) && parsed > 0)
                    return parsed;
            }
            return 0;
        }

        private async Task EnsureFiyatOnaySavedToDatabaseAsync()
        {
            bool isFiyatOnay = (_currentTemplate == NotificationTemplateType.FiyatOnay) ||
                               ((txtMesaj?.Text ?? "").IndexOf("/takip/onay/", StringComparison.OrdinalIgnoreCase) >= 0);
            if (!isFiyatOnay) return;

            int kayitId = ResolveKayitId();
            string yeniFiyat = _context.Tutar?.Trim() ?? "";
            if (yeniFiyat == "Fiyat Bilgisi") yeniFiyat = "";

            if (kayitId > 0)
            {
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var payload = JsonConvert.SerializeObject(new { KayitId = kayitId, FiyatBilgisi = yeniFiyat });
                        var content = new StringContent(payload, Encoding.UTF8, "application/json");
                        await client.PostAsync($"{ApiConfig.Api}/kayitlicihazlar/fiyat-onay-bekliyor", content);
                    }
                }
                catch { }
            }

            try
            {
                OnFiyatOnaySent?.Invoke(yeniFiyat);
            }
            catch { }
        }

        private void YukleMesajSablonu(NotificationTemplateType type)
        {
            txtMesaj.Text = NotificationService.GenerateMessage(type, _context);
            txtMesaj.CaretIndex = txtMesaj.Text.Length;
        }

        private void BtnYorumLinkiEkle_Click(object sender, RoutedEventArgs e)
        {
            string url = !string.IsNullOrWhiteSpace(_context.GoogleReviewUrl)
                ? _context.GoogleReviewUrl.Trim()
                : NotificationService.GetGecerliGoogleYorumUrl();

            if (string.IsNullOrWhiteSpace(url))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ayarlarda kayıtlı Google Haritalar Değerlendirme Bağlantısı bulunamadı.\nLütfen Ayarlar > Google Haritalar Değerlendirme Bağlantısı alanına linkinizi kaydedin.",
                    "Google Yorum Linki Yok", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (txtMesaj.Text.IndexOf(url, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                txtDurumBilgisi.Text = "⭐ Google yorum linki mesajın içinde zaten mevcut.";
                txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(255, 208, 38));
                return;
            }

            string ek = $"\n\n⭐ Hizmetimizden memnun kaldıysanız Google'da bizi 5 yıldızla değerlendirerek destek olur musunuz? 👇\n{url}";
            txtMesaj.Text = (txtMesaj.Text ?? "").TrimEnd() + ek;
            txtMesaj.CaretIndex = txtMesaj.Text.Length;
            txtDurumBilgisi.Text = "⭐ Google değerlendirme linki mesaja eklendi!";
            txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
        }

        private void TxtMesaj_TextChanged(object sender, TextChangedEventArgs e)
        {
            int len = txtMesaj.Text?.Length ?? 0;
            int smsCount = 1;
            if (len > 160)
            {
                smsCount = (int)Math.Ceiling((double)len / 153.0);
            }
            txtKarakterSayac.Text = $"{len} Karakter | {smsCount} SMS";
        }

        private async void BtnKopyala_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(txtMesaj.Text))
                {
                    await EnsureFiyatOnaySavedToDatabaseAsync();
                    Clipboard.SetText(txtMesaj.Text);
                    txtDurumBilgisi.Text = "📋 Mesaj metni panoya kopyalandı!";
                    txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kopyalama hatası: " + ex.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnWhatsAppGonder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_context.Telefon))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşterinin telefon numarası bulunamadı!", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await EnsureFiyatOnaySavedToDatabaseAsync();

            var waRes = await NotificationService.SendWhatsAppSmartAsync(_context.Telefon, txtMesaj.Text);
            if (waRes.Success)
            {
                txtDurumBilgisi.Text = waRes.SentViaServer
                    ? "✅ Şirket WhatsApp hattı üzerinden arka planda gönderildi."
                    : "🟢 WhatsApp başlatıldı. Mesaj hazır olarak açıldı.";
                txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"WhatsApp gönderilemedi: {waRes.ErrorMessage}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnSmsGonder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_context.Telefon))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşterinin telefon numarası bulunamadı!", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            txtDurumBilgisi.Text = "⏳ SMS gönderiliyor, lütfen bekleyin...";
            txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(255, 208, 38));

            await EnsureFiyatOnaySavedToDatabaseAsync();

            var (success, msg) = await NotificationService.SendSmsAsync(_context.Telefon, txtMesaj.Text);

            if (success)
            {
                txtDurumBilgisi.Text = "✅ " + msg;
                txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("SMS başarıyla gönderildi!", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                txtDurumBilgisi.Text = "❌ " + msg;
                txtDurumBilgisi.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "SMS Gönderim Uyarısı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}

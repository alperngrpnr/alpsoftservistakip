using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class AyarlarPage : ContentPage
{
    private readonly ApiService _apiService;
    private string _logoUrl = string.Empty;
    private string _smsApiTemplate = string.Empty;
    private IDispatcherTimer? _waPollTimer;

    public AyarlarPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            UpdateAyarLanguageButtons();
            LocalizationService.LocalizePage(this);
            await YukleAsync();
        }
        catch { }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopWaPollTimer();
    }

    private void UpdateAyarLanguageButtons()
    {
        var cur = LocalizationService.CurrentLang;
        void StyleBtn(Button b, bool active)
        {
            b.BackgroundColor = Color.FromArgb(active ? "#FFD026" : "#121722");
            b.TextColor = Color.FromArgb(active ? "#0B0F17" : "#CBD5E1");
        }
        StyleBtn(btnAyarLangTr, cur == "tr");
        StyleBtn(btnAyarLangEn, cur == "en");
        StyleBtn(btnAyarLangDe, cur == "de");
        StyleBtn(btnAyarLangSq, cur == "sq");
        StyleBtn(btnAyarLangPl, cur == "pl");
    }

    private void BtnAyarLang_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string lang)
        {
            LocalizationService.SetLanguage(lang);
            UpdateAyarLanguageButtons();
        }
    }

    private async Task YukleAsync()
    {
        var (cOk, comp, _) = await _apiService.GetAsync<CompanySettingsDto>("Settings/company");
        if (cOk && comp != null)
        {
            txtFirmaAdi.Text = comp.CompanyName ?? "";
            txtTelefon.Text = comp.Phone ?? "";
            txtAdres.Text = comp.Address ?? "";
            txtVergiDairesi.Text = comp.TaxOffice ?? "";
            txtVergiNo.Text = comp.TaxNumber ?? "";
            txtIban.Text = comp.Iban ?? "";
            txtGoogleYorum.Text = comp.GoogleYorumUrl ?? "";
            txtPatronTel.Text = comp.PatronTelefon ?? "";
            txtGunSonuSaat.Text = string.IsNullOrWhiteSpace(comp.GunSonuRaporSaati) ? "20:00" : comp.GunSonuRaporSaati;
            swGunSonuAktif.IsToggled = comp.GunSonuRaporAktif;
            _logoUrl = comp.LogoUrl ?? "";
        }

        var (sOk, sms, _) = await _apiService.GetAsync<SmsSettingsDto>("Settings/sms");
        if (sOk && sms != null)
        {
            txtSmsSaglayici.Text = sms.SmsProvider ?? "Netgsm";
            txtSmsKullanici.Text = sms.SmsUser ?? "";
            txtSmsSifre.Text = sms.SmsPassword ?? "";
            txtSmsBaslik.Text = sms.SmsHeader ?? "";
            _smsApiTemplate = sms.SmsApiUrlTemplate ?? "";
            swOtoKabul.IsToggled = sms.AutoSmsOnKabul;
            swOtoTamam.IsToggled = sms.AutoSmsOnCompleted;
        }

        if (string.IsNullOrWhiteSpace(txtWaTestTelefon.Text))
            txtWaTestTelefon.Text = !string.IsNullOrWhiteSpace(txtPatronTel.Text) ? txtPatronTel.Text : txtTelefon.Text;

        await RefreshWhatsAppStatusAsync();
    }

    private void BtnTab_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string tab) return;
        bool firma = tab == "firma";
        bool wa = tab == "wa";
        bool sms = tab == "sms";

        pnlFirma.IsVisible = firma;
        pnlWa.IsVisible = wa;
        pnlSms.IsVisible = sms;

        btnTabFirma.BackgroundColor = Color.FromArgb(firma ? "#FFD026" : "#121722");
        btnTabFirma.TextColor = Color.FromArgb(firma ? "#0B0F17" : "#94A3B8");
        btnTabWa.BackgroundColor = Color.FromArgb(wa ? "#FFD026" : "#121722");
        btnTabWa.TextColor = Color.FromArgb(wa ? "#0B0F17" : "#94A3B8");
        btnTabSms.BackgroundColor = Color.FromArgb(sms ? "#FFD026" : "#121722");
        btnTabSms.TextColor = Color.FromArgb(sms ? "#0B0F17" : "#94A3B8");
    }

    private void StopWaPollTimer()
    {
        _waPollTimer?.Stop();
        _waPollTimer = null;
    }

    private void StartWaPollTimer()
    {
        StopWaPollTimer();
        _waPollTimer = Dispatcher.CreateTimer();
        _waPollTimer.Interval = TimeSpan.FromSeconds(3);
        _waPollTimer.Tick += async (s, e) =>
        {
            if (Handler == null || Window == null)
            {
                StopWaPollTimer();
                return;
            }
            try
            {
                var (ok, st, _) = await _apiService.GetWhatsAppStatusAsync();
                if (ok && st != null && Handler != null)
                {
                    ApplyWhatsAppStatusUi(st);
                    if (st.Connected)
                    {
                        MobileActions.InvalidateWhatsAppCache();
                        StopWaPollTimer();
                    }
                }
            }
            catch { }
        };
        _waPollTimer.Start();
    }

    private async Task RefreshWhatsAppStatusAsync()
    {
        var (ok, st, err) = await _apiService.GetWhatsAppStatusAsync();
        if (ok && st != null)
        {
            ApplyWhatsAppStatusUi(st);
        }
        else
        {
            bdrWaDurum.BackgroundColor = Color.FromArgb("#334155");
            lblWaDurum.Text = "Durum Alınamadı";
            lblWaDetay.Text = err ?? string.Empty;
        }
    }

    private void ApplyWhatsAppStatusUi(ApiService.WhatsAppGatewayStatusDto st)
    {
        if (!st.GatewayConfigured)
        {
            bdrWaDurum.BackgroundColor = Color.FromArgb("#334155");
            lblWaDurum.Text = "Sunucu Köprüsü Hazır Değil";
            lblWaDurum.TextColor = Color.FromArgb("#CBD5E1");
            lblWaDetay.Text = string.IsNullOrWhiteSpace(st.Message) ? "Yerel WhatsApp kullanılmaya devam eder." : st.Message;
            btnWaBaglantiyiKes.IsVisible = false;
            return;
        }

        if (st.Connected)
        {
            bdrWaDurum.BackgroundColor = Color.FromArgb("#166534");
            lblWaDurum.Text = "🟢 Bağlı (Ortak Hat Aktif)";
            lblWaDurum.TextColor = Color.FromArgb("#86EFAC");
            lblWaDetay.Text = string.IsNullOrWhiteSpace(st.PhoneNumber)
                ? "Tüm cihazlar arka planda WhatsApp mesajı gönderebilir."
                : $"Bağlı Numara: {st.PhoneNumber} {(string.IsNullOrWhiteSpace(st.ProfileName) ? "" : $"({st.ProfileName})")}";
            pnlWaQr.IsVisible = false;
            btnWaBaglantiyiKes.IsVisible = true;
            btnWaQrBagla.Text = "QR Yenile";
        }
        else
        {
            bdrWaDurum.BackgroundColor = Color.FromArgb("#7C2D12");
            lblWaDurum.Text = "🟠 Bağlı Değil";
            lblWaDurum.TextColor = Color.FromArgb("#FDBA74");
            lblWaDetay.Text = "Bağlanana kadar telefondaki WhatsApp uygulaması açılır.";
            btnWaBaglantiyiKes.IsVisible = false;
            btnWaQrBagla.Text = "QR Oluştur / Bağla";
        }
    }

    private void ShowQrImageFromBase64(string base64)
    {
        try
        {
            int commaIdx = base64.IndexOf(',');
            if (commaIdx >= 0) base64 = base64[(commaIdx + 1)..];
            byte[] bytes = Convert.FromBase64String(base64);
            imgWaQr.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            pnlWaQr.IsVisible = true;
        }
        catch { }
    }

    private async void BtnWaQrBagla_Clicked(object? sender, EventArgs e)
    {
        btnWaQrBagla.IsEnabled = false;
        lblWaDurum.Text = "QR hazırlanıyor...";
        try
        {
            MobileActions.InvalidateWhatsAppCache();
            var (ok, qr, err) = await _apiService.ConnectWhatsAppQrAsync();
            if (!ok || qr == null)
            {
                await GlassModal.AlertAsync(this, "WhatsApp QR Hatası", err, "Tamam");
                await RefreshWhatsAppStatusAsync();
                return;
            }

            if (qr.Connected)
            {
                StopWaPollTimer();
                await RefreshWhatsAppStatusAsync();
                await GlassModal.AlertAsync(this, "Bilgi", "Şirket WhatsApp hattınız zaten bağlı ve aktif.", "Tamam");
                return;
            }

            if (!string.IsNullOrWhiteSpace(qr.QrBase64))
            {
                ShowQrImageFromBase64(qr.QrBase64);
                bdrWaDurum.BackgroundColor = Color.FromArgb("#1E3A8A");
                lblWaDurum.Text = "QR Okutulması Bekleniyor...";
                lblWaDurum.TextColor = Color.FromArgb("#93C5FD");
                lblWaDetay.Text = string.IsNullOrWhiteSpace(qr.PairingCode)
                    ? "QR kodu telefonunuzdan okutun."
                    : $"QR okutun veya Eşleştirme Kodu: {qr.PairingCode}";
                StartWaPollTimer();
            }
            else
            {
                await GlassModal.AlertAsync(this, "Uyarı", string.IsNullOrWhiteSpace(qr.Message) ? "QR kod alınamadı." : qr.Message, "Tamam");
                await RefreshWhatsAppStatusAsync();
            }
        }
        finally
        {
            btnWaQrBagla.IsEnabled = true;
        }
    }

    private async void BtnWaDurumYenile_Clicked(object? sender, EventArgs e)
    {
        btnWaDurumYenile.IsEnabled = false;
        try
        {
            MobileActions.InvalidateWhatsAppCache();
            await RefreshWhatsAppStatusAsync();
        }
        finally
        {
            btnWaDurumYenile.IsEnabled = true;
        }
    }

    private async void BtnWaBaglantiyiKes_Clicked(object? sender, EventArgs e)
    {
        bool confirm = await GlassModal.ConfirmAsync(this, "Bağlantıyı Kes", "Şirket WhatsApp oturumunu kapatmak istiyor musunuz?", "Evet, Kes", "Vazgeç");
        if (!confirm) return;

        StopWaPollTimer();
        btnWaBaglantiyiKes.IsEnabled = false;
        try
        {
            MobileActions.InvalidateWhatsAppCache();
            var (ok, _, err) = await _apiService.DisconnectWhatsAppAsync();
            pnlWaQr.IsVisible = false;
            await RefreshWhatsAppStatusAsync();
            await GlassModal.AlertAsync(this, ok ? "Bilgi" : "Uyarı", ok ? "WhatsApp bağlantısı kesildi." : err, "Tamam");
        }
        finally
        {
            btnWaBaglantiyiKes.IsEnabled = true;
        }
    }

    private async void BtnWaTestGonder_Clicked(object? sender, EventArgs e)
    {
        string tel = txtWaTestTelefon.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(tel))
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Lütfen test numarasını girin.", "Tamam");
            return;
        }

        string formatted = MobileActions.FormatPhoneForWa(tel);
        if (formatted.Length < 10)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir telefon numarası girin.", "Tamam");
            return;
        }

        btnWaTestGonder.IsEnabled = false;
        try
        {
            var (ok, _, err) = await _apiService.SendWhatsAppTestAsync(formatted);
            await GlassModal.AlertAsync(this, ok ? "Başarılı" : "Uyarı", ok ? "Test mesajı sunucu WhatsApp köprüsü üzerinden gönderildi." : err, "Tamam");
        }
        finally
        {
            btnWaTestGonder.IsEnabled = true;
        }
    }

    private async void BtnFirmaKaydet_Clicked(object? sender, EventArgs e)
    {
        var dto = new CompanySettingsDto
        {
            CompanyName = txtFirmaAdi.Text?.Trim(),
            Phone = txtTelefon.Text?.Trim(),
            Address = txtAdres.Text?.Trim(),
            TaxOffice = txtVergiDairesi.Text?.Trim(),
            TaxNumber = txtVergiNo.Text?.Trim(),
            Iban = txtIban.Text?.Trim(),
            GoogleYorumUrl = txtGoogleYorum.Text?.Trim(),
            PatronTelefon = txtPatronTel.Text?.Trim(),
            GunSonuRaporSaati = string.IsNullOrWhiteSpace(txtGunSonuSaat.Text) ? "20:00" : txtGunSonuSaat.Text.Trim(),
            GunSonuRaporAktif = swGunSonuAktif.IsToggled,
            LogoUrl = _logoUrl
        };

        var (ok, err) = await _apiService.PutAsync("Settings/company", dto);
        if (ok)
        {
            if (!string.IsNullOrWhiteSpace(dto.CompanyName))
                AppSession.CompanyName = dto.CompanyName;
            await GlassModal.AlertAsync(this, "Başarılı", "Firma bilgileri güncellendi.", "Tamam");
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void BtnSmsKaydet_Clicked(object? sender, EventArgs e)
    {
        var dto = new SmsSettingsDto
        {
            SmsProvider = txtSmsSaglayici.Text?.Trim() ?? "Netgsm",
            SmsUser = txtSmsKullanici.Text?.Trim() ?? "",
            SmsPassword = txtSmsSifre.Text?.Trim() ?? "",
            SmsHeader = txtSmsBaslik.Text?.Trim() ?? "",
            SmsApiUrlTemplate = _smsApiTemplate,
            AutoSmsOnKabul = swOtoKabul.IsToggled,
            AutoSmsOnCompleted = swOtoTamam.IsToggled
        };

        var (ok, err) = await _apiService.PutAsync("Settings/sms", dto);
        if (ok) await GlassModal.AlertAsync(this, "Başarılı", "SMS ayarları güncellendi.", "Tamam");
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private class CompanySettingsDto
    {
        public string? CompanyName { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? TaxOffice { get; set; }
        public string? TaxNumber { get; set; }
        public string? LogoUrl { get; set; }
        public string? Iban { get; set; }
        public string? GoogleYorumUrl { get; set; }
        public string? PatronTelefon { get; set; }
        public string? GunSonuRaporSaati { get; set; }
        public bool GunSonuRaporAktif { get; set; } = true;
    }

    private class SmsSettingsDto
    {
        public string? SmsProvider { get; set; }
        public string? SmsUser { get; set; }
        public string? SmsPassword { get; set; }
        public string? SmsHeader { get; set; }
        public string? SmsApiUrlTemplate { get; set; }
        public bool AutoSmsOnCompleted { get; set; }
        public bool AutoSmsOnKabul { get; set; }
    }
}

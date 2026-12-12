using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class ProfilPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly AppUpdateService _updateService;

    public ProfilPage(ApiService apiService, AppUpdateService updateService)
    {
        InitializeComponent();
        _apiService = apiService;
        _updateService = updateService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            lblKullaniciAdi.Text = AppSession.FullName;
            lblSirketAdi.Text = AppSession.CompanyName;
            lblEmail.Text = AppSession.Email;
            lblSurum.Text = $"Sürüm: v{AppUpdateService.CurrentVersionName} (Build {AppUpdateService.CurrentVersionCode})";
            btnPersonel.IsVisible = AppSession.IsAdmin || AppSession.HasPermission("PersonelYonetimi");

            swBiometric.IsToggled = await AppSession.IsBiometricEnabledAsync();
            UpdateLanguageButtons();
            LocalizationService.LocalizePage(this);
        }
        catch { }
    }

    private void UpdateLanguageButtons()
    {
        var cur = LocalizationService.CurrentLang;
        void StyleBtn(Button b, bool active)
        {
            b.BackgroundColor = Color.FromArgb(active ? "#FFD026" : "#121722");
            b.TextColor = Color.FromArgb(active ? "#0B0F17" : "#CBD5E1");
        }
        StyleBtn(btnLangTr, cur == "tr");
        StyleBtn(btnLangEn, cur == "en");
        StyleBtn(btnLangDe, cur == "de");
        StyleBtn(btnLangSq, cur == "sq");
        StyleBtn(btnLangPl, cur == "pl");
    }

    private void BtnLang_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string lang)
        {
            LocalizationService.SetLanguage(lang);
            UpdateLanguageButtons();
            lblSurum.Text = LocalizationService.T($"Sürüm: v{AppUpdateService.CurrentVersionName} (Build {AppUpdateService.CurrentVersionCode})");
        }
    }

    private async void BtnGuncelleme_Clicked(object? sender, EventArgs e)
    {
        btnGuncelleme.IsEnabled = false;
        btnGuncelleme.Text = "Kontrol ediliyor...";
        try
        {
            await _updateService.CheckAndPromptAsync(this, silentIfLatest: false);
        }
        finally
        {
            btnGuncelleme.IsEnabled = true;
            btnGuncelleme.Text = LocalizationService.T("Güncellemeleri Denetle");
        }
    }

    private async void SwBiometric_Toggled(object? sender, ToggledEventArgs e)
    {
        await AppSession.SetBiometricEnabledAsync(e.Value);
    }

    private async void BtnSubeYonetimi_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new SubeYonetimiPage(_apiService));

    private async void BtnTopluMesaj_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new TopluMesajPage(_apiService));

    private async void BtnAyarlar_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new AyarlarPage(_apiService));

    private async void BtnPersonel_Clicked(object? sender, EventArgs e)
    {
        if (!AppSession.IsAdmin && !AppSession.HasPermission("PersonelYonetimi"))
        {
            await GlassModal.AlertAsync(this, "Yetki Yetersiz", "Personel Yönetimi paneline yalnızca yönetici (Admin) veya yetkili kullanıcılar erişebilir.", "Tamam");
            return;
        }

        var (ok, users, err) = await _apiService.GetAsync<List<UserItemDto>>("Users/workers");
        if (!ok)
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            return;
        }

        var (qOk, kota, _) = await _apiService.GetAsync<QuotaDto>("Users/quota");
        var liste = users ?? new();
        string kotaBaslik = qOk && kota != null
            ? $"Personel ({kota.UsedSlots}/{kota.MaxUsers} Hak Kullanıldı)"
            : $"Personel Listesi ({liste.Count})";

        var secenekler = liste.Select(u => $"{u.FullName} ({u.Role}){(u.AllowMobileAccess ? " · Mobil Açık" : "")}").ToList();
        secenekler.Insert(0, "+ Yeni Personel Ekle");

        var secim = await GlassModal.SheetAsync(this, kotaBaslik, "Kapat", null, secenekler.ToArray());
        if (secim == "+ Yeni Personel Ekle")
        {
            var form = await GlassModal.FormAsync(this, "Yeni Personel Ekle", new[]
            {
                new GlassModal.GlassFormField { Key = "ad", Label = "Ad Soyad", IsRequired = true },
                new GlassModal.GlassFormField { Key = "email", Label = "E-posta", Keyboard = Keyboard.Email, IsRequired = true },
                new GlassModal.GlassFormField { Key = "sifre", Label = "Şifre", IsPassword = true, IsRequired = true },
                new GlassModal.GlassFormField { Key = "rol", Label = "Rol", InitialValue = "Worker", Options = new[] { "Worker", "Admin" } }
            }, "Kaydet", "İptal");
            if (form == null) return;

            var (pOk, _, pErr) = await _apiService.PostAsync<object, object>("Users/workers", new
            {
                FullName = form["ad"],
                Email = form["email"],
                Password = form["sifre"],
                Role = form["rol"]
            });
            if (pOk) await GlassModal.AlertAsync(this, "Başarılı", "Personel eklendi.", "Tamam");
            else await GlassModal.AlertAsync(this, "Hata", pErr, "Tamam");
        }
        else if (!string.IsNullOrWhiteSpace(secim) && secim != "Kapat")
        {
            var secili = liste.FirstOrDefault(u => $"{u.FullName} ({u.Role}){(u.AllowMobileAccess ? " · Mobil Açık" : "")}" == secim);
            if (secili == null) return;

            string mobilButon = secili.AllowMobileAccess
                ? "Telefonda da Kullanı Kapat (1 Hak İade)"
                : "Telefonda da Kullanı Aç (+1 Kullanıcı Hakkı)";

            var islem = await GlassModal.SheetAsync(this, $"{secili.FullName} ({secili.Email})", "Kapat",
                string.Equals(secili.Role, "Admin", StringComparison.OrdinalIgnoreCase) ? null : "Personeli Sil",
                mobilButon);

            if (islem == mobilButon)
            {
                bool yeniDurum = !secili.AllowMobileAccess;
                if (yeniDurum)
                {
                    bool onay = await GlassModal.ConfirmAsync(this,
                        "Telefonda da Kullan",
                        $"{secili.FullName} hesabı bilgisayarla aynı anda telefonda da oturum açabilecek.\n\nBu özellik kullanıcı kotanızdan 1 hak düşer. Onaylıyor musunuz?",
                        "Aç (+1 Hak)",
                        "İptal");
                    if (!onay) return;
                }

                var (tOk, _, tErr) = await _apiService.PostAsync<object, object>("Users/toggle-mobile", new
                {
                    Email = secili.Email,
                    AllowMobileAccess = yeniDurum
                });
                if (tOk)
                    await GlassModal.AlertAsync(this, "Başarılı", yeniDurum ? "Telefonda kullanım açıldı (-1 kullanıcı hakkı)." : "Telefonda kullanım kapatıldı (+1 hak iade edildi).", "Tamam");
                else
                    await GlassModal.AlertAsync(this, "Uyarı", string.IsNullOrWhiteSpace(tErr) ? "İşlem başarısız." : tErr, "Tamam");
            }
            else if (islem == "Personeli Sil")
            {
                bool onay = await GlassModal.ConfirmAsync(this, "Personeli Sil", $"{secili.FullName} ({secili.Email}) silinsin mi?", "Sil", "İptal");
                if (!onay) return;
                var (dOk, dErr) = await _apiService.DeleteAsync($"Users/workers/{Uri.EscapeDataString(secili.Email)}");
                if (dOk) await GlassModal.AlertAsync(this, "Başarılı", "Personel silindi.", "Tamam");
                else await GlassModal.AlertAsync(this, "Hata", dErr, "Tamam");
            }
        }
    }

    private async void BtnGunSonu_Clicked(object? sender, EventArgs e)
    {
        var (ok, ozet, err) = await _apiService.GetAsync<KasaOzetDto>($"Kasa/ozet?baslangic={DateTime.Today:yyyy-MM-dd}&bitis={DateTime.Today:yyyy-MM-dd}");
        if (!ok || ozet == null)
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            return;
        }

        var rapor = $"📊 *AlpSoft Gün Sonu Özeti ({DateTime.Today:dd.MM.yyyy})*\n" +
                    $"Şube: {AppSession.ActiveBranchName}\n" +
                    $"Toplam Gelir: {ozet.ToplamGelir:N2} ₺\n" +
                    $"Toplam Gider: {ozet.ToplamGider:N2} ₺\n" +
                    $"Net Kasa: {ozet.NetKasa:N2} ₺\n" +
                    $"Net Kar: {ozet.ToplamKar:N2} ₺";

        var secim = await GlassModal.SheetAsync(this, "Gün Sonu Özeti", "Kapat", null, "💬 WhatsApp ile Paylaş", "📋 Panoya Kopyala");
        if (secim == "📋 Panoya Kopyala")
            await MobileActions.CopyTextAsync(rapor, "Gün sonu özeti");
        else if (secim == "💬 WhatsApp ile Paylaş")
            await Launcher.Default.OpenAsync($"https://wa.me/?text={Uri.EscapeDataString(rapor)}");
    }

    private async void BtnHesapSil_Clicked(object? sender, EventArgs e)
    {
        bool confirm = await GlassModal.ConfirmAsync(
            this,
            "Hesap ve Veri Silme",
            "Hesabınızı ve tüm verilerinizi kalıcı olarak sildirmek için resmi hesap silme sayfasına yönlendirileceksiniz.",
            "Sayfayı Aç",
            "İptal");
        if (confirm)
        {
            try { await Launcher.Default.OpenAsync("https://alpsoftservistakip.com/hesap-silme"); } catch { }
        }
    }

    private async void BtnCikis_Clicked(object? sender, EventArgs e)
    {
        bool confirm = await GlassModal.ConfirmAsync(this, "Çıkış Yap", "Hesabınızdan çıkış yapmak istediğinize emin misiniz?", "Evet", "Hayır");
        if (confirm)
        {
            await _apiService.LogoutServerAsync();
            await AppSession.LogoutAsync();
            var bioService = Handler?.MauiContext?.Services.GetService<BiometricService>()
                ?? IPlatformApplication.Current?.Services.GetService<BiometricService>()
                ?? new BiometricService();
            var loginPage = new LoginPage(_apiService, bioService);
            if (Application.Current?.Windows.Count > 0)
                Application.Current.Windows[0].Page = new NavigationPage(loginPage);
        }
    }

    private class UserItemDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public bool AllowMobileAccess { get; set; }
    }

    private class QuotaDto
    {
        public int MaxUsers { get; set; }
        public int UsedSlots { get; set; }
    }
}

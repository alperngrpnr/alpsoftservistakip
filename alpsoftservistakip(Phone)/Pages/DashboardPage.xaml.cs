using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class DashboardPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<BranchDto> _subeler = new();

    public DashboardPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            lblKullaniciAdi.Text = AppSession.FullName;
            lblSirketAdi.Text = AppSession.CompanyName;
            btnSube.Text = $"{AppSession.ActiveBranchName} ▾";

            await LoadOzetAsync();
            _ = LoadCanliKurAsync();
            await CheckAutoGunSonuAsync();
        }
        catch { }
    }

    private async Task LoadCanliKurAsync()
    {
        try
        {
            var kur = await DovizKuruService.GetGuncelKurlarAsync();
            if (kur != null && kur.UsdSatis > 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    lblCanliKur.Text = $"USD {kur.UsdSatis:N2} ₺";
                });
            }
        }
        catch { }
    }

    private async Task CheckAutoGunSonuAsync()
    {
        try
        {
            string key = $"gun_sonu_gosterildi_{DateTime.Today:yyyyMMdd}";
            if (Preferences.Default.Get(key, false)) return;

            var (ok, comp, _) = await _apiService.GetAsync<GunSonuAyarDto>("Settings/company");
            if (!ok || comp == null || !comp.GunSonuRaporAktif) return;

            if (!TimeSpan.TryParse(string.IsNullOrWhiteSpace(comp.GunSonuRaporSaati) ? "20:00" : comp.GunSonuRaporSaati.Trim(), out var targetTime))
                targetTime = new TimeSpan(20, 0, 0);

            if (DateTime.Now.TimeOfDay < targetTime) return;

            var (rOk, ozet, _) = await _apiService.GetAsync<GunSonuOzetResp>("Muhasebe/gun-sonu-patron-ozet");
            if (!rOk || ozet == null || string.IsNullOrWhiteSpace(ozet.WhatsAppMesaj)) return;

            Preferences.Default.Set(key, true);

            bool sendWa = await GlassModal.ConfirmAsync(
                this,
                $"Otomatik Gün Sonu Raporu ({DateTime.Today:dd.MM.yyyy})",
                ozet.WhatsAppMesaj,
                "WhatsApp ile Gönder",
                "Kapat");

            if (sendWa)
                await MobileActions.OpenWhatsAppAsync(comp.PatronTelefon, ozet.WhatsAppMesaj);
        }
        catch { }
    }

    private class GunSonuAyarDto
    {
        public string? PatronTelefon { get; set; }
        public string? GunSonuRaporSaati { get; set; }
        public bool GunSonuRaporAktif { get; set; } = true;
    }

    private class GunSonuOzetResp
    {
        public string? WhatsAppMesaj { get; set; }
    }

    private async Task LoadOzetAsync()
    {
        loadingIndicator.IsRunning = true;
        loadingIndicator.IsVisible = true;
        try
        {
            var ozet = await _apiService.GetDashboardOzetAsync();
            lblBekleyen.Text = ozet.BekleyenServisler.ToString();
            lblIslemde.Text = ozet.IslemdekiServisler.ToString();
            lblBugunTamamlanan.Text = ozet.BugunTamamlanan.ToString();
            lblToplam.Text = ozet.ToplamKayit.ToString();
        }
        catch { }
        finally
        {
            loadingIndicator.IsRunning = false;
            loadingIndicator.IsVisible = false;
        }
    }

    private async void BtnSube_Clicked(object? sender, EventArgs e)
    {
        var (ok, subeler, err) = await _apiService.GetBranchesAsync();
        if (!ok)
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            return;
        }

        _subeler = subeler;
        var secenekler = new List<string> { "Tüm Şubeler" };
        secenekler.AddRange(_subeler.Select(s => s.DisplayName));

        var secim = await GlassModal.SheetAsync(this, "Şube Seç", "İptal", null, secenekler.ToArray());
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        if (secim == "Tüm Şubeler")
        {
            AppSession.ActiveBranchId = 0;
            AppSession.ActiveBranchName = "Tüm Şubeler";
        }
        else
        {
            var sube = _subeler.FirstOrDefault(s => s.DisplayName == secim);
            if (sube != null)
            {
                AppSession.ActiveBranchId = sube.BranchId;
                AppSession.ActiveBranchName = sube.BranchName;
            }
        }

        btnSube.Text = $"{AppSession.ActiveBranchName} ▾";
        await LoadOzetAsync();
    }

    private async void BtnYeniServis_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new YeniServisPage(_apiService));

    private async void BtnTumServisler_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("//servisler");

    private async void BtnDisServis_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new DisServisPage(_apiService));

    private async void BtnRandevular_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new RandevularPage(_apiService));

    private async void BtnKasa_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new KasaTakibiPage(_apiService));

    private async void BtnVeresiye_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new VeresiyeDefteriPage(_apiService));

    private async void BtnMuhasebe_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new AylikMuhasebePage(_apiService));

    private async void BtnCari_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new CariListesiPage(_apiService));

    private async void BtnToptanci_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new ToptanciListesiPage(_apiService));

    private async void BtnStok_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new StokTakibiPage(_apiService));

    private async void BtnSatis_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new StokSatisPage(_apiService));

    private async void BtnTelefon_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new TelefonEnvanterPage(_apiService));

    private async void BtnSubeYonetimi_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new SubeYonetimiPage(_apiService));

    private async void BtnTopluMesaj_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new TopluMesajPage(_apiService));

    private async void BtnDoviz_Clicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new DovizHesaplayiciPage());
}

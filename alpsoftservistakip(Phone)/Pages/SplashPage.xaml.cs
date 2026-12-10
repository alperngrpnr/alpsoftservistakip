using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class SplashPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly BiometricService _biometricService;
    private bool _basladi;

    public SplashPage(ApiService apiService, BiometricService biometricService)
    {
        InitializeComponent();
        _apiService = apiService;
        _biometricService = biometricService;
        lblSurum.Text = $"AlpSoft ERP · v{AppUpdateService.CurrentVersionName}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_basladi) return;
        _basladi = true;

        LocalizationService.LocalizePage(this);

        // Zarif kademeli açılış animasyonu
        _ = glowOuter.FadeToAsync(1, 650, Easing.CubicOut);
        _ = glowOuter.ScaleToAsync(1.06, 950, Easing.SinInOut);
        _ = glowInner.FadeToAsync(0.85, 700, Easing.CubicOut);

        await Task.WhenAll(
            pnlCenter.FadeToAsync(1, 460, Easing.CubicOut),
            pnlCenter.ScaleToAsync(1.0, 480, Easing.SpringOut),
            pnlBottom.FadeToAsync(1, 420, Easing.CubicOut)
        );

        lblYuzde.Text = "60%";
        lblDurum.Text = LocalizationService.T("Hesap ve güvenlik modülleri yükleniyor...");
        await pbYukleme.ProgressTo(0.60, 280, Easing.CubicOut);

        // Kayıtlı hesapları önceden ısıt (ancak giriş/hesap seçim ekranını ASLA atlama)
        try
        {
            _ = SavedAccountsService.LoadAccounts();
        }
        catch { }

        lblYuzde.Text = "100%";
        lblDurum.Text = LocalizationService.T("Hazır · Giriş ekranı açılıyor...");
        await pbYukleme.ProgressTo(1.0, 260, Easing.CubicOut);
        await Task.Delay(140);

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new NavigationPage(new LoginPage(_apiService, _biometricService));
        }
    }
}

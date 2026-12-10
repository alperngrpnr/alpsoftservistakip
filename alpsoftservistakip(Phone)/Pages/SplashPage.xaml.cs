using alpsoftservistakip_Phone_.Models;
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
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_basladi) return;
        _basladi = true;

        await Task.WhenAll(
            pnlCenter.FadeToAsync(1, 450, Easing.CubicOut),
            pnlCenter.ScaleToAsync(1.0, 450, Easing.CubicOut)
        );

        await pbYukleme.ProgressTo(0.45, 300, Easing.CubicOut);
        lblDurum.Text = "Oturum ve güvenlik kontrol ediliyor...";

        bool autoLogin = false;
        try
        {
            if (await AppSession.TryLoadSavedTokenAsync())
            {
                bool valid = await _apiService.SessionCheckAsync(AppSession.Token);
                bool bio = await AppSession.IsBiometricEnabledAsync();
                if (valid && !bio)
                    autoLogin = true;
                else if (!valid)
                    await AppSession.LogoutAsync();
            }
        }
        catch
        {
            await AppSession.LogoutAsync();
        }

        lblDurum.Text = autoLogin ? "Ana panel açılıyor..." : "Giriş ekranına yönlendiriliyor...";
        await pbYukleme.ProgressTo(1.0, 280, Easing.CubicOut);
        await Task.Delay(120);

        if (Application.Current?.Windows.Count > 0)
        {
            if (autoLogin)
            {
                var services = Handler?.MauiContext?.Services ?? IPlatformApplication.Current!.Services;
                Application.Current.Windows[0].Page = services.GetRequiredService<AppShell>();
            }
            else
            {
                Application.Current.Windows[0].Page = new NavigationPage(new LoginPage(_apiService, _biometricService));
            }
        }
    }
}

using alpsoftservistakip_Phone_.Services;
using alpsoftservistakip_Phone_.Pages;
using Microsoft.Extensions.Logging;
using Plugin.Fingerprint;
using ZXing.Net.Maui.Controls;

namespace alpsoftservistakip_Phone_
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // ── Servisler ────────────────────────────────────────
            builder.Services.AddSingleton<HttpClient>();
            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddSingleton<BiometricService>();
            builder.Services.AddSingleton<AppUpdateService>();

            // ── Sayfalar ─────────────────────────────────────────
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<AppShell>();
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<ServisListePage>();
            builder.Services.AddTransient<ServisDetayPage>();
            builder.Services.AddTransient<YeniServisPage>();
            builder.Services.AddTransient<DisServisPage>();
            builder.Services.AddTransient<KasaTakibiPage>();
            builder.Services.AddTransient<VeresiyeDefteriPage>();
            builder.Services.AddTransient<AylikMuhasebePage>();
            builder.Services.AddTransient<CariListesiPage>();
            builder.Services.AddTransient<ToptanciListesiPage>();
            builder.Services.AddTransient<StokTakibiPage>();
            builder.Services.AddTransient<StokSatisPage>();
            builder.Services.AddTransient<TelefonEnvanterPage>();
            builder.Services.AddTransient<RandevularPage>();
            builder.Services.AddTransient<SubeYonetimiPage>();
            builder.Services.AddTransient<TopluMesajPage>();
            builder.Services.AddTransient<ProfilPage>();
            builder.Services.AddTransient<DovizHesaplayiciPage>();
            builder.Services.AddTransient<AyarlarPage>();
            builder.Services.AddTransient<KategoriMarkaModelPage>();
            builder.Services.AddTransient<StokUrunEklePage>();
            builder.Services.AddTransient<TelefonAlimPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

#if ANDROID
            // Plugin.Fingerprint için gerekli
            CrossFingerprint.SetCurrentActivityResolver(() =>
                Microsoft.Maui.ApplicationModel.Platform.CurrentActivity!);
#endif

            return app;
        }
    }
}

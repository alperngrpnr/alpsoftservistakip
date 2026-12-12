using alpsoftservistakip_Phone_.Services;
using alpsoftservistakip_Phone_.Pages;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Handlers;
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

            ConfigureBorderlessInputs();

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
            builder.Services.AddTransient<MalAlimPage>();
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

        private static void ConfigureBorderlessInputs()
        {
            // Hiçbir Border yanlışlıkla dikdörtgen (StrokeShape=null) kalmasın
            BorderHandler.Mapper.PrependToMapping("DefaultRoundShape", (handler, view) =>
            {
                if (view is Border b && b.StrokeShape == null)
                {
                    b.StrokeShape = new RoundRectangle { CornerRadius = 16 };
                }
            });

#if IOS
            var goldTint = UIKit.UIColor.FromRGB(255, 208, 38);

            EntryHandler.Mapper.AppendToMapping("BorderlessIosEntry", (handler, view) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
                handler.PlatformView.Layer.BorderWidth = 0;
            });

            EditorHandler.Mapper.AppendToMapping("BorderlessIosEditor", (handler, view) =>
            {
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
                handler.PlatformView.Layer.BorderWidth = 0;
            });

            PickerHandler.Mapper.AppendToMapping("BorderlessIosPicker", (handler, view) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
                handler.PlatformView.Layer.BorderWidth = 0;
            });

            DatePickerHandler.Mapper.AppendToMapping("BorderlessIosDatePicker", (handler, view) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
                handler.PlatformView.Layer.BorderWidth = 0;
            });

            TimePickerHandler.Mapper.AppendToMapping("BorderlessIosTimePicker", (handler, view) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
                handler.PlatformView.Layer.BorderWidth = 0;
            });

            SearchBarHandler.Mapper.AppendToMapping("BorderlessIosSearchBar", (handler, view) =>
            {
                handler.PlatformView.SearchBarStyle = UIKit.UISearchBarStyle.Minimal;
                handler.PlatformView.BackgroundImage = new UIKit.UIImage();
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TintColor = goldTint;
            });
#elif ANDROID
            var transparentList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);

            EntryHandler.Mapper.AppendToMapping("BorderlessAndroidEntry", (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList = transparentList;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
            });

            EditorHandler.Mapper.AppendToMapping("BorderlessAndroidEditor", (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList = transparentList;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
            });

            PickerHandler.Mapper.AppendToMapping("BorderlessAndroidPicker", (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList = transparentList;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
            });

            DatePickerHandler.Mapper.AppendToMapping("BorderlessAndroidDatePicker", (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList = transparentList;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
            });

            TimePickerHandler.Mapper.AppendToMapping("BorderlessAndroidTimePicker", (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList = transparentList;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
            });
#endif
        }
    }
}

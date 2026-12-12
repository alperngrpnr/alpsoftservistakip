using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace alpsoftservistakip_Phone_
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, WindowSoftInputMode = SoftInput.AdjustResize, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            try { Plugin.Fingerprint.CrossFingerprint.SetCurrentActivityResolver(() => this); } catch { }
            try
            {
                if (Window != null && !OperatingSystem.IsAndroidVersionAtLeast(35))
                {
                    var darkColor = Android.Graphics.Color.ParseColor("#060913");
#pragma warning disable CA1422
                    Window.SetStatusBarColor(darkColor);
                    Window.SetNavigationBarColor(darkColor);
#pragma warning restore CA1422
                }
            }
            catch { }
        }
    }
}

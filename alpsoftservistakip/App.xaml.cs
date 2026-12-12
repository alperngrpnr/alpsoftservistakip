using System;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Velopack;

namespace alpsoftservistakip
{
    public partial class App : Application
    {
        public static int AktifSirketId { get; set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            try
            {
                if (alpsoftservistakip.Properties.Settings.Default.NeedsSettingsUpgrade)
                {
                    alpsoftservistakip.Properties.Settings.Default.Upgrade();
                    alpsoftservistakip.Properties.Settings.Default.NeedsSettingsUpgrade = false;
                    alpsoftservistakip.Properties.Settings.Default.Save();
                }
            }
            catch { }

            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 |
                    (SecurityProtocolType)3072 |
                    (SecurityProtocolType)12288;
                ServicePointManager.DefaultConnectionLimit = 64;
                ServicePointManager.Expect100Continue = false;
            }
            catch { }

            try
            {
                VelopackApp.Build().Run();
            }
            catch { }

            try
            {
                Helpers.LocalizationService.Initialize();
            }
            catch { }

            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("Yakalanmayan UI hatası: " + e.Exception);
            e.Handled = true;
        }

        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("Yakalanmayan Task hatası: " + e.Exception);
            e.SetObserved();
        }
    }
}

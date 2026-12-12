using System;
using System.Threading.Tasks;
using System.Windows;
using System.Net;
using Velopack;

namespace alpsoftservistakip
{
    public partial class Window11 : Window
    {
        private const string UPDATE_URL = "https://alpsoftservistakip.com/updates";

        private static string CURRENT_VERSION
        {
            get
            {
                try
                {
                    bool isStoreApp = AppDomain.CurrentDomain.BaseDirectory.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isStoreApp)
                    {
                        var mgr = new UpdateManager(UPDATE_URL);
                        if (mgr.IsInstalled && mgr.CurrentVersion != null)
                            return mgr.CurrentVersion.ToString();
                    }
                }
                catch { }

                var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                if (ver != null)
                {
                    return $"{ver.Major}.{ver.Minor}.{ver.Build}";
                }
                return "1.3.5";
            }
        }

        private double _currentProgress = 0;

        public Window11()
        {
            InitializeComponent();
            Loaded += Window_Loaded;
        }

        private void BarContainer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateVisualBar(_currentProgress);
        }

        private void SetProgress(double value, string message)
        {
            _currentProgress = Math.Max(0, Math.Min(100, value));
            StatusLabel.Text = message;
            if (PercentText != null) PercentText.Text = $"%{(int)Math.Round(_currentProgress)}";
            UpdateVisualBar(_currentProgress);
        }

        private void UpdateVisualBar(double percent)
        {
            double totalWidth = BarContainer.ActualWidth;
            if (totalWidth > 0)
                VisualBar.Width = totalWidth * (percent / 100.0);
        }

        public async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (VersionText != null)
                {
                    VersionText.Text = CURRENT_VERSION;
                }
            }
            catch { }

            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 |
                    (SecurityProtocolType)3072 |
                    (SecurityProtocolType)12288 |
                    SecurityProtocolType.Tls11 |
                    SecurityProtocolType.Tls;
            }
            catch { }

            await Task.Delay(50);
            // TLS bağlantı havuzunu önceden ısıt (Giriş ve API ekranları anında açılsın)
            _ = Task.Run(async () =>
            {
                try
                {
                    using (var warm = Services.ApiClientFactory.Create())
                    {
                        warm.Timeout = TimeSpan.FromSeconds(5);
                        await warm.GetAsync($"{UPDATE_URL}/version.txt");
                    }
                }
                catch { }
            });
            await CheckForUpdates();
        }

        public async Task CheckForUpdates()
        {
            try
            {
                await Dispatcher.InvokeAsync(() =>
                    SetProgress(10, "Güncellemeler kontrol ediliyor..."));

                bool isStoreApp = AppDomain.CurrentDomain.BaseDirectory.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isStoreApp)
                {
                    await Dispatcher.InvokeAsync(() => SetProgress(30, "Sistem başlatılıyor..."));
                    await ContinueStartup();
                    return;
                }

                var mgr = new UpdateManager(UPDATE_URL);
                if (!mgr.IsInstalled)
                {
                    await Dispatcher.InvokeAsync(() => SetProgress(30, "Sistem başlatılıyor..."));
                    await ContinueStartup();
                    return;
                }

                var newVersion = await mgr.CheckForUpdatesAsync();
                await Dispatcher.InvokeAsync(() => SetProgress(25, "Sürüm kontrol edildi..."));

                if (newVersion != null)
                {
                    await mgr.DownloadUpdatesAsync(newVersion, progress =>
                    {
                        Dispatcher.Invoke(() =>
                            SetProgress(progress, $"Yeni sürüm indiriliyor (v{newVersion.TargetFullRelease.Version}): %{progress}"));
                    });

                    await Dispatcher.InvokeAsync(() =>
                        SetProgress(100, "Güncelleme uygulanıyor, yeniden başlatılıyor..."));

                    await Task.Delay(300);
                    mgr.ApplyUpdatesAndRestart(newVersion);
                    return;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Velopack güncelleme kontrolü hatası: " + ex.Message);
            }

            await ContinueStartup();
        }

        private bool _isTransitioningToLogin = false;

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (!_isTransitioningToLogin)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { Application.Current?.Shutdown(); } catch { }
                    System.Environment.Exit(0);
                }));
            }
        }

        private async Task ContinueStartup()
        {
            int startValue = (int)_currentProgress;

            for (int i = startValue; i <= 100; i++)
            {
                await Dispatcher.InvokeAsync(() =>
                    SetProgress(i, $"Sistem hazırlanıyor... %{i}"));

                await Task.Delay(20);
            }

            _isTransitioningToLogin = true;
            new LoginHostWindow().Show();
            Close();
        }
    }
}

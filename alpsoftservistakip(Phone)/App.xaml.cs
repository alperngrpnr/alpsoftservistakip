using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_
{
    public partial class App : Application
    {
        private readonly ApiService _apiService;
        private readonly BiometricService _biometricService;
        private Exception? _initError;

        public App(ApiService apiService, BiometricService biometricService)
        {
            _apiService = apiService;
            _biometricService = biometricService;
            LocalizationService.Initialize();
            LocalizationService.Attach(this);
            TaskScheduler.UnobservedTaskException += (_, e) => e.SetObserved();
            try
            {
                InitializeComponent();
            }
            catch (Exception ex)
            {
                _initError = ex;
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            if (_initError != null)
                return BuildErrorWindow("App.InitializeComponent Hatası", _initError);

            try
            {
                var loginPage = new LoginPage(_apiService, _biometricService);
                var win = new Window(new NavigationPage(loginPage));
#if WINDOWS
                win.Width = 430;
                win.Height = 880;
                win.MinimumWidth = 380;
                win.MinimumHeight = 720;
#endif
                return win;
            }
            catch (Exception ex)
            {
                return BuildErrorWindow("LoginPage Başlatma Hatası", ex);
            }
        }

        private static Window BuildErrorWindow(string baslik, Exception ex)
        {
            var errPage = new ContentPage
            {
                BackgroundColor = Color.FromArgb("#0B0F17"),
                Content = new ScrollView
                {
                    Padding = 20,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 12,
                        Children =
                        {
                            new Label { Text = baslik, TextColor = Color.FromArgb("#EF4444"), FontSize = 18, FontAttributes = Bold },
                            new Label { Text = ex.ToString(), TextColor = Colors.White, FontSize = 12 }
                        }
                    }
                }
            };
            return new Window(errPage);
        }

        private const FontAttributes Bold = FontAttributes.Bold;
    }
}

using alpsoftservistakip_Phone_.Pages;
using alpsoftservistakip_Phone_.Services;
using Microsoft.Maui.Controls.Shapes;

namespace alpsoftservistakip_Phone_
{
    public partial class AppShell : Shell
    {
        private readonly IServiceProvider _services;

        public AppShell(IServiceProvider services)
        {
            InitializeComponent();
            _services = services;

            dashboardContent.ContentTemplate = new DataTemplate(() => _services.GetRequiredService<DashboardPage>());
            servislerContent.ContentTemplate = new DataTemplate(() => _services.GetRequiredService<ServisListePage>());
            kasaContent.ContentTemplate = new DataTemplate(() => _services.GetRequiredService<KasaTakibiPage>());
            stokContent.ContentTemplate = new DataTemplate(() => _services.GetRequiredService<StokTakibiPage>());
            profilContent.ContentTemplate = new DataTemplate(() => _services.GetRequiredService<ProfilPage>());

            lblShellVersion.Text = $"AlpSoft ERP v{AppInfo.Current.VersionString}";
            BuildFlyoutMenu();
            LocalizationService.LanguageChanged += OnLanguageChanged;
            Unloaded += (_, _) => LocalizationService.LanguageChanged -= OnLanguageChanged;
            Navigated += (_, _) =>
            {
                if (CurrentPage != null)
                    LocalizationService.LocalizePage(CurrentPage);
            };
        }

        private void OnLanguageChanged(string _)
        {
            if (Handler == null) return;
            try { MainThread.BeginInvokeOnMainThread(() => { if (Handler != null) BuildFlyoutMenu(); }); }
            catch { }
        }

        private void BuildFlyoutMenu()
        {
            flyoutMenuStack.Children.Clear();

            AddSection("GENEL", new (string Title, string Key)[]
            {
                ("Ana Panel", "dashboard")
            });

            AddSection("SERVİS İŞLEMLERİ", new (string Title, string Key)[]
            {
                ("Yeni Servis Kaydı", "yeni_servis"),
                ("Servis Listesi", "servisler"),
                ("Dış Servis", "disservis"),
                ("Randevular", "randevular")
            });

            AddSection("FİNANS & MUHASEBE", new (string Title, string Key)[]
            {
                ("Günlük Kasa", "kasa"),
                ("Veresiye & Kısmi Ödemeler", "veresiye"),
                ("Aylık Muhasebe", "muhasebe"),
                ("Cari Hesaplar", "cariler"),
                ("Toptancılar", "toptancilar")
            });

            AddSection("STOK & SATIŞ", new (string Title, string Key)[]
            {
                ("Stok Takibi", "stok"),
                ("Kategori, Marka & Model", "kategoriler"),
                ("Hızlı Satış & Geçmiş", "satis"),
                ("Telefon Envanteri", "telefon")
            });

            AddSection("YÖNETİM & ARAÇLAR", new (string Title, string Key)[]
            {
                ("Döviz Hesaplayıcı", "doviz"),
                ("Şube Yönetimi", "subeler"),
                ("Toplu Mesaj", "toplumesaj"),
                ("Firma & SMS Ayarları", "ayarlar"),
                ("Yönetim & Profil", "profil")
            });
        }

        private void AddSection(string header, (string Title, string Key)[] items)
        {
            flyoutMenuStack.Children.Add(new Label
            {
                Text = LocalizationService.T(header),
                TextColor = Color.FromArgb("#FFD026"),
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                CharacterSpacing = 1.1,
                Margin = new Thickness(4, 10, 4, 2)
            });

            var card = new Border
            {
                BackgroundColor = Color.FromArgb("#0CFFFFFF"),
                Stroke = new SolidColorBrush(Color.FromArgb("#1AFFFFFF")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Padding = new Thickness(4, 2)
            };

            var stack = new VerticalStackLayout { Spacing = 0 };
            for (int i = 0; i < items.Length; i++)
            {
                var (title, key) = items[i];
                var row = new Grid
                {
                    Padding = new Thickness(12, 10),
                    ColumnSpacing = 10,
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    }
                };

                row.Add(new BoxView
                {
                    WidthRequest = 6,
                    HeightRequest = 6,
                    CornerRadius = 3,
                    Color = Color.FromArgb("#FFD026"),
                    VerticalOptions = LayoutOptions.Center
                }, 0, 0);

                row.Add(new Label
                {
                    Text = LocalizationService.T(title),
                    TextColor = Colors.White,
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    VerticalOptions = LayoutOptions.Center
                }, 1, 0);

                row.Add(new Label
                {
                    Text = "›",
                    TextColor = Color.FromArgb("#64748B"),
                    FontSize = 16,
                    VerticalOptions = LayoutOptions.Center
                }, 2, 0);

                row.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () => await NavigateToAsync(key))
                });

                stack.Children.Add(row);

                if (i < items.Length - 1)
                {
                    stack.Children.Add(new BoxView
                    {
                        HeightRequest = 1,
                        Color = Color.FromArgb("#12FFFFFF"),
                        Margin = new Thickness(12, 0)
                    });
                }
            }

            card.Content = stack;
            flyoutMenuStack.Children.Add(card);
        }

        private async Task NavigateToAsync(string key)
        {
            try
            {
                FlyoutIsPresented = false;

                if (Navigation.NavigationStack.Count > 1)
                    await Navigation.PopToRootAsync(false);

                switch (key)
                {
                    case "dashboard":
                        await GoToAsync("///dashboard");
                        return;
                    case "servisler":
                        await GoToAsync("///servisler");
                        return;
                    case "kasa":
                        await GoToAsync("///kasa");
                        return;
                    case "stok":
                        await GoToAsync("///stok");
                        return;
                    case "profil":
                        await GoToAsync("///profil");
                        return;
                }

                Page? targetPage = key switch
                {
                    "yeni_servis" => _services.GetRequiredService<YeniServisPage>(),
                    "disservis" => _services.GetRequiredService<DisServisPage>(),
                    "randevular" => _services.GetRequiredService<RandevularPage>(),
                    "veresiye" => _services.GetRequiredService<VeresiyeDefteriPage>(),
                    "muhasebe" => _services.GetRequiredService<AylikMuhasebePage>(),
                    "cariler" => _services.GetRequiredService<CariListesiPage>(),
                    "toptancilar" => _services.GetRequiredService<ToptanciListesiPage>(),
                    "kategoriler" => _services.GetRequiredService<KategoriMarkaModelPage>(),
                    "satis" => _services.GetRequiredService<StokSatisPage>(),
                    "telefon" => _services.GetRequiredService<TelefonEnvanterPage>(),
                    "doviz" => _services.GetRequiredService<DovizHesaplayiciPage>(),
                    "subeler" => _services.GetRequiredService<SubeYonetimiPage>(),
                    "toplumesaj" => _services.GetRequiredService<TopluMesajPage>(),
                    "ayarlar" => _services.GetRequiredService<AyarlarPage>(),
                    _ => null
                };

                if (targetPage != null)
                    await Navigation.PushAsync(targetPage);
            }
            catch { }
        }
    }
}

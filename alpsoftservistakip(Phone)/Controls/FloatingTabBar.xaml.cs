using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Controls;

public partial class FloatingTabBar : ContentView
{
    private static DateTime _lastNavUtc = DateTime.MinValue;
    private static readonly string[] Routes = { "dashboard", "servisler", "kasa", "stok", "profil" };

    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(FloatingTabBar), "dashboard", propertyChanged: OnActiveTabChanged);

    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    public FloatingTabBar()
    {
        InitializeComponent();
        ApplyLanguage();
        LocalizationService.LanguageChanged += OnLanguageChanged;
        Loaded += (_, _) =>
        {
            ApplyLanguage();
            UpdateVisuals(ActiveTab);
        };
        Unloaded += (_, _) => LocalizationService.LanguageChanged -= OnLanguageChanged;
        UpdateVisuals("dashboard");
    }

    private void OnLanguageChanged(string _)
    {
        if (Handler == null) return;
        try { MainThread.BeginInvokeOnMainThread(() => { if (Handler != null) ApplyLanguage(); }); }
        catch { }
    }

    private void ApplyLanguage()
    {
        lblDashboard.Text = LocalizationService.T("Ana Sayfa");
        lblServisler.Text = LocalizationService.T("Servisler");
        lblKasa.Text = LocalizationService.T("Kasa");
        lblStok.Text = LocalizationService.T("Stok");
        lblProfil.Text = LocalizationService.T("Profil");
    }

    private static void OnActiveTabChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is FloatingTabBar bar && newValue is string tab)
            bar.UpdateVisuals(tab);
    }

    private static int GetIndex(string route)
    {
        int idx = Array.IndexOf(Routes, route?.ToLowerInvariant() ?? "dashboard");
        return idx >= 0 ? idx : 0;
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string route) return;

        // Çift tıklama / çakışma koruması (takılı kalma ihtimali olmadan 180ms debounce)
        var now = DateTime.UtcNow;
        if ((now - _lastNavUtc).TotalMilliseconds < 180) return;
        _lastNavUtc = now;

        int currentIdx = GetIndex(ActiveTab);
        int targetIdx = GetIndex(route);
        if (targetIdx == currentIdx)
        {
            try
            {
                if (Shell.Current != null && Shell.Current.Navigation.NavigationStack.Count > 1)
                    await Shell.Current.Navigation.PopToRootAsync(true);
            }
            catch { }
            UpdateVisuals(ActiveTab);
            return;
        }

        try
        {
            if (Shell.Current != null)
            {
                if (Shell.Current.Navigation.NavigationStack.Count > 1)
                    await Shell.Current.Navigation.PopToRootAsync(false);

                await Shell.Current.GoToAsync($"//{route}", animate: false);
            }
        }
        catch { }
        finally
        {
            UpdateVisuals(ActiveTab);
        }
    }

    private void UpdateVisuals(string active)
    {
        var gold = Color.FromArgb("#FFD026");
        var muted = Color.FromArgb("#94A3B8");
        int activeIdx = GetIndex(active);

        slidingIndicator.TranslationX = 0;
        Grid.SetColumn(slidingIndicator, activeIdx);

        var items = new (string key, Microsoft.Maui.Controls.Shapes.Path ico, Label lbl)[]
        {
            ("dashboard", icoDashboard, lblDashboard),
            ("servisler", icoServisler, lblServisler),
            ("kasa", icoKasa, lblKasa),
            ("stok", icoStok, lblStok),
            ("profil", icoProfil, lblProfil),
        };

        for (int i = 0; i < items.Length; i++)
        {
            bool isAct = i == activeIdx;
            items[i].ico.Fill = new SolidColorBrush(isAct ? gold : muted);
            items[i].lbl.TextColor = isAct ? gold : muted;
        }
    }
}

using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Controls;

public partial class FloatingTabBar : ContentView
{
    private static int _lastTabIndex = 0;
    private static bool _isNavigating = false;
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
        SizeChanged += (_, _) => PositionIndicatorImmediate(GetIndex(ActiveTab), animate: false);
        ApplyLanguage();
        LocalizationService.LanguageChanged += OnLanguageChanged;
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

    private void PositionIndicatorImmediate(int targetIndex, bool animate = false)
    {
        if (tabsGrid.Width <= 0) return;
        double colW = (tabsGrid.Width - 16) / 5.0; // 4px * 4 spacing = 16
        double targetX = targetIndex * (colW + 4);

        slidingIndicator.AbortAnimation("TranslateTo");
        if (animate && _lastTabIndex != targetIndex)
        {
            double fromX = _lastTabIndex * (colW + 4);
            slidingIndicator.TranslationX = fromX;
            _lastTabIndex = targetIndex;
            _ = slidingIndicator.TranslateToAsync(targetX, 0, 200, Easing.CubicOut);
        }
        else
        {
            slidingIndicator.TranslationX = targetX;
            _lastTabIndex = targetIndex;
        }
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (_isNavigating || e.Parameter is not string route) return;
        int currentIdx = GetIndex(ActiveTab);
        int targetIdx = GetIndex(route);
        if (targetIdx == currentIdx)
        {
            // Aynı sekmedeyken alt sayfadaysa köke dön
            if (Shell.Current != null && Shell.Current.Navigation.NavigationStack.Count > 1)
                await Shell.Current.Navigation.PopToRootAsync(true);
            return;
        }

        _isNavigating = true;
        try
        {
            if (tabsGrid.Width > 0)
            {
                double colW = (tabsGrid.Width - 16) / 5.0;
                double targetX = targetIdx * (colW + 4);
                slidingIndicator.AbortAnimation("TranslateTo");
                await slidingIndicator.TranslateToAsync(targetX, 0, 150, Easing.CubicOut);
            }

            _lastTabIndex = targetIdx;

            if (Shell.Current != null)
            {
                if (Shell.Current.Navigation.NavigationStack.Count > 1)
                    await Shell.Current.Navigation.PopToRootAsync(false);

                int dir = targetIdx > currentIdx ? 1 : -1;
                await Shell.Current.GoToAsync($"//{route}", animate: false);

                if (Shell.Current.CurrentPage is ContentPage targetPage)
                {
                    // Sadece sayfa gövdesini animasyonla (FloatingTabBar sabit kalsın)
                    VisualElement? body = targetPage.Content is Grid rootGrid && rootGrid.Children.Count > 0
                        ? rootGrid.Children[0] as VisualElement
                        : targetPage.Content;

                    if (body != null && body is not FloatingTabBar)
                    {
                        body.AbortAnimation("TranslateTo");
                        body.AbortAnimation("FadeTo");
                        body.TranslationX = dir * 36;
                        body.Opacity = 0.35;
                        await Task.WhenAll(
                            body.TranslateToAsync(0, 0, 210, Easing.CubicOut),
                            body.FadeToAsync(1.0, 210, Easing.CubicOut));
                        body.TranslationX = 0;
                        body.Opacity = 1.0;
                    }
                }
            }
        }
        catch { }
        finally
        {
            _isNavigating = false;
        }
    }

    private void UpdateVisuals(string active)
    {
        var gold = Color.FromArgb("#FFD026");
        var muted = Color.FromArgb("#94A3B8");

        var items = new (string key, Microsoft.Maui.Controls.Shapes.Path ico, Label lbl)[]
        {
            ("dashboard", icoDashboard, lblDashboard),
            ("servisler", icoServisler, lblServisler),
            ("kasa", icoKasa, lblKasa),
            ("stok", icoStok, lblStok),
            ("profil", icoProfil, lblProfil)
        };

        foreach (var (key, ico, lbl) in items)
        {
            bool isSelected = string.Equals(key, active, StringComparison.OrdinalIgnoreCase);
            ico.Fill = new SolidColorBrush(isSelected ? gold : muted);
            lbl.TextColor = isSelected ? gold : muted;
        }

        PositionIndicatorImmediate(GetIndex(active), animate: false);
    }
}

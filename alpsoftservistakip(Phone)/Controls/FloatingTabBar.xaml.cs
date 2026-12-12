using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Controls;

public partial class FloatingTabBar : ContentView
{
    private static int _lastTabIndex = 0;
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
        SizeChanged += (_, _) => PositionIndicator(GetIndex(ActiveTab), animate: false);
        Loaded += (_, _) =>
        {
            ApplyLanguage();
            UpdateVisuals(ActiveTab);
            PositionIndicator(GetIndex(ActiveTab), animate: true);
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
        {
            bar.UpdateVisuals(tab);
            bar.PositionIndicator(GetIndex(tab), animate: false);
        }
    }

    private static int GetIndex(string route)
    {
        int idx = Array.IndexOf(Routes, route?.ToLowerInvariant() ?? "dashboard");
        return idx >= 0 ? idx : 0;
    }

    private void PositionIndicator(int targetIndex, bool animate)
    {
        if (tabsGrid.Width <= 0) return;
        double colW = (tabsGrid.Width - 16) / 5.0; // 4px * 4 column spacing
        double targetX = targetIndex * (colW + 4);

        Grid.SetColumn(slidingIndicator, 0);
        slidingIndicator.AbortAnimation("TranslateTo");

        if (animate && _lastTabIndex != targetIndex)
        {
            double fromX = _lastTabIndex * (colW + 4);
            slidingIndicator.TranslationX = fromX;
            _lastTabIndex = targetIndex;
            _ = slidingIndicator.TranslateToAsync(targetX, 0, 220, Easing.CubicOut);
        }
        else
        {
            slidingIndicator.TranslationX = targetX;
            _lastTabIndex = targetIndex;
        }
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string route) return;

        var now = DateTime.UtcNow;
        if ((now - _lastNavUtc).TotalMilliseconds < 150) return;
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
            return;
        }

        try
        {
            PositionIndicator(targetIdx, animate: true);

            if (Shell.Current != null)
            {
                if (Shell.Current.Navigation.NavigationStack.Count > 1)
                    await Shell.Current.Navigation.PopToRootAsync(false);

                int dir = targetIdx > currentIdx ? 1 : -1;
                await Shell.Current.GoToAsync($"//{route}", animate: false);

                if (Shell.Current.CurrentPage is ContentPage targetPage)
                {
                    VisualElement? body = targetPage.Content is Grid rootGrid && rootGrid.Children.Count > 0
                        ? rootGrid.Children[0] as VisualElement
                        : targetPage.Content;

                    if (body != null && body is not FloatingTabBar)
                    {
                        body.AbortAnimation("TranslateTo");
                        body.AbortAnimation("FadeTo");
                        body.TranslationX = dir * 22;
                        body.Opacity = 0.55;
                        await Task.WhenAll(
                            body.TranslateToAsync(0, 0, 200, Easing.CubicOut),
                            body.FadeToAsync(1.0, 200, Easing.CubicOut));
                        body.TranslationX = 0;
                        body.Opacity = 1.0;
                    }
                }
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

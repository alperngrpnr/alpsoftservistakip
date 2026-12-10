using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace alpsoftservistakip_Phone_.Controls;

/// <summary>
/// Standart Android DatePicker yerine uygulamanın saydam cam temasına uygun özel takvim seçici.
/// </summary>
public class GlassDatePicker : ContentView
{
    private readonly Label _lblDate;
    private DateTime? _date = DateTime.Today;

    public static readonly BindableProperty DateProperty =
        BindableProperty.Create(nameof(Date), typeof(DateTime?), typeof(GlassDatePicker), DateTime.Today, BindingMode.TwoWay, propertyChanged: OnDateChanged);

    public DateTime? Date
    {
        get => (DateTime?)GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }

    public event EventHandler<DateChangedEventArgs>? DateSelected;

    public GlassDatePicker()
    {
        _lblDate = new Label
        {
            Text = DateTime.Today.ToString("dd.MM.yyyy"),
            TextColor = Colors.White,
            FontSize = 14,
            VerticalOptions = LayoutOptions.Center
        };

        var badge = new Label
        {
            Text = "Takvim",
            TextColor = Color.FromArgb("#FFD026"),
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        };

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            Padding = new Thickness(4, 10)
        };
        grid.Add(_lblDate, 0, 0);
        grid.Add(badge, 1, 0);

        Content = grid;
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        GestureRecognizers.Add(tap);
    }

    private static void OnDateChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picker = (GlassDatePicker)bindable;
        picker._date = (DateTime?)newValue;
        picker._lblDate.Text = (picker._date ?? DateTime.Today).ToString("dd.MM.yyyy");
        picker.DateSelected?.Invoke(picker, new DateChangedEventArgs(
            (DateTime?)oldValue ?? DateTime.Today,
            picker._date ?? DateTime.Today));
    }

    private async void OnTapped(object? sender, TappedEventArgs e)
    {
        var host = FindParentPage();
        if (host == null) return;

        var secilen = await ShowCalendarAsync(host, _date ?? DateTime.Today);
        if (secilen.HasValue)
            Date = secilen.Value;
    }

    private static Task<DateTime?> ShowCalendarAsync(Page host, DateTime initial)
    {
        var tcs = new TaskCompletionSource<DateTime?>();
        var viewMonth = new DateTime(initial.Year, initial.Month, 1);
        var trCulture = CultureInfo.GetCultureInfo("tr-TR");

        var lblMonth = new Label
        {
            TextColor = Color.FromArgb("#FFD026"),
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        var daysGrid = new Grid
        {
            ColumnSpacing = 4,
            RowSpacing = 4,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };

        ContentPage? modalPage = null;

        void RenderCalendar()
        {
            lblMonth.Text = viewMonth.ToString("MMMM yyyy", trCulture).ToUpper(trCulture);
            daysGrid.Children.Clear();
            daysGrid.RowDefinitions.Clear();

            // Gün başlıkları
            daysGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            string[] gunler = { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" };
            for (int c = 0; c < 7; c++)
            {
                daysGrid.Add(new Label
                {
                    Text = gunler[c],
                    TextColor = Color.FromArgb("#94A3B8"),
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalTextAlignment = TextAlignment.Center
                }, c, 0);
            }

            int firstDow = ((int)viewMonth.DayOfWeek + 6) % 7; // Pazartesi = 0
            int daysInMonth = DateTime.DaysInMonth(viewMonth.Year, viewMonth.Month);
            int row = 1;
            int col = firstDow;
            daysGrid.RowDefinitions.Add(new RowDefinition(new GridLength(38)));

            for (int d = 1; d <= daysInMonth; d++)
            {
                if (col > 6)
                {
                    col = 0;
                    row++;
                    daysGrid.RowDefinitions.Add(new RowDefinition(new GridLength(38)));
                }

                var curDate = new DateTime(viewMonth.Year, viewMonth.Month, d);
                bool isSelected = curDate.Date == initial.Date;
                bool isToday = curDate.Date == DateTime.Today;

                var btn = new Button
                {
                    Text = d.ToString(),
                    FontSize = 13,
                    FontAttributes = isSelected || isToday ? FontAttributes.Bold : FontAttributes.None,
                    BackgroundColor = isSelected ? Color.FromArgb("#FFD026") : (isToday ? Color.FromArgb("#28FFD026") : Color.FromArgb("#12FFFFFF")),
                    TextColor = isSelected ? Color.FromArgb("#0B0F17") : Colors.White,
                    BorderColor = isToday && !isSelected ? Color.FromArgb("#FFD026") : Colors.Transparent,
                    BorderWidth = isToday && !isSelected ? 1 : 0,
                    CornerRadius = 10,
                    Padding = 0,
                    HeightRequest = 36
                };

                btn.Clicked += async (_, _) =>
                {
                    if (modalPage != null)
                        try { await host.Navigation.PopModalAsync(animated: false); } catch { }
                    tcs.TrySetResult(curDate);
                };

                daysGrid.Add(btn, col, row);
                col++;
            }
        }

        RenderCalendar();

        var btnPrev = new Button { Text = "<", BackgroundColor = Color.FromArgb("#1CFFFFFF"), TextColor = Colors.White, CornerRadius = 10, WidthRequest = 40, HeightRequest = 36, Padding = 0 };
        var btnNext = new Button { Text = ">", BackgroundColor = Color.FromArgb("#1CFFFFFF"), TextColor = Colors.White, CornerRadius = 10, WidthRequest = 40, HeightRequest = 36, Padding = 0 };
        btnPrev.Clicked += (_, _) => { viewMonth = viewMonth.AddMonths(-1); RenderCalendar(); };
        btnNext.Clicked += (_, _) => { viewMonth = viewMonth.AddMonths(1); RenderCalendar(); };

        var headerGrid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        headerGrid.Add(btnPrev, 0, 0);
        headerGrid.Add(lblMonth, 1, 0);
        headerGrid.Add(btnNext, 2, 0);

        var btnToday = new Button { Text = "Bugün", BackgroundColor = Color.FromArgb("#22FFD026"), TextColor = Color.FromArgb("#FFD026"), BorderColor = Color.FromArgb("#55FFD026"), BorderWidth = 1, CornerRadius = 10, HeightRequest = 40, FontAttributes = FontAttributes.Bold };
        var btnCancel = new Button { Text = "İptal", BackgroundColor = Color.FromArgb("#1CFFFFFF"), TextColor = Colors.White, CornerRadius = 10, HeightRequest = 40, FontAttributes = FontAttributes.Bold };

        btnToday.Clicked += async (_, _) =>
        {
            if (modalPage != null)
                try { await host.Navigation.PopModalAsync(animated: false); } catch { }
            tcs.TrySetResult(DateTime.Today);
        };
        btnCancel.Clicked += async (_, _) =>
        {
            if (modalPage != null)
                try { await host.Navigation.PopModalAsync(animated: false); } catch { }
            tcs.TrySetResult(null);
        };

        var footer = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 10 };
        footer.Add(btnCancel, 0, 0);
        footer.Add(btnToday, 1, 0);

        var card = new Border
        {
            BackgroundColor = Color.FromArgb("#EB0E1629"),
            Stroke = new SolidColorBrush(Color.FromArgb("#36FFFFFF")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            Padding = new Thickness(18),
            MaximumWidthRequest = 380,
            VerticalOptions = LayoutOptions.Center,
            Content = new VerticalStackLayout { Spacing = 14, Children = { headerGrid, daysGrid, footer } }
        };

        modalPage = new ContentPage
        {
            BackgroundColor = Color.FromArgb("#B0040710"),
            Content = new Grid { Padding = 20, Children = { card } }
        };

        if (host.Window == null || host.Handler == null)
        {
            tcs.TrySetResult(null);
            return tcs.Task;
        }

        _ = MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try { await host.Navigation.PushModalAsync(modalPage, animated: false); }
            catch { tcs.TrySetResult(null); }
        });
        return tcs.Task;
    }

    private Page? FindParentPage()
    {
        Element? cur = Parent;
        while (cur != null)
        {
            if (cur is Page p) return p;
            cur = cur.Parent;
        }
        return Shell.Current?.CurrentPage;
    }
}

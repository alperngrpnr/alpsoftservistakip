using System.Collections;
using Microsoft.Maui.Controls.Shapes;

namespace alpsoftservistakip_Phone_.Controls;

/// <summary>
/// Standart Android Picker yerine uygulamanın saydam cam temasına uygun özel açılır seçim kutusu (ComboBox).
/// </summary>
public class GlassPicker : ContentView
{
    private readonly Label _lblText;
    private IList<string> _items = new List<string>();
    private int _selectedIndex = -1;

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(GlassPicker), "Seçiniz", propertyChanged: (b, _, _) => ((GlassPicker)b).RefreshText());

    public static readonly BindableProperty ItemsSourceProperty =
        BindableProperty.Create(nameof(ItemsSource), typeof(IList), typeof(GlassPicker), null, propertyChanged: OnItemsSourceChanged);

    public static readonly BindableProperty SelectedIndexProperty =
        BindableProperty.Create(nameof(SelectedIndex), typeof(int), typeof(GlassPicker), -1, BindingMode.TwoWay, propertyChanged: OnSelectedIndexChanged);

    public static readonly BindableProperty SelectedItemProperty =
        BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(GlassPicker), null, BindingMode.TwoWay, propertyChanged: OnSelectedItemChanged);

    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(GlassPicker), Colors.White);

    public static readonly BindableProperty TitleColorProperty =
        BindableProperty.Create(nameof(TitleColor), typeof(Color), typeof(GlassPicker), Color.FromArgb("#94A3B8"));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public IList? ItemsSource
    {
        get => (IList?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public Color TitleColor
    {
        get => (Color)GetValue(TitleColorProperty);
        set => SetValue(TitleColorProperty, value);
    }

    public event EventHandler? SelectedIndexChanged;

    public GlassPicker()
    {
        _lblText = new Label
        {
            Text = Title,
            TextColor = Color.FromArgb("#94A3B8"),
            FontSize = 14,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        var arrow = new Label
        {
            Text = "▾",
            TextColor = Color.FromArgb("#FFD026"),
            FontSize = 15,
            VerticalOptions = LayoutOptions.Center
        };

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            Padding = new Thickness(4, 10)
        };
        grid.Add(_lblText, 0, 0);
        grid.Add(arrow, 1, 0);

        Content = grid;
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnPickerTapped;
        GestureRecognizers.Add(tap);
    }

    private static void OnItemsSourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var p = (GlassPicker)bindable;
        p._items = newValue is IList list
            ? list.Cast<object?>().Select(x => x?.ToString() ?? "").ToList()
            : new List<string>();
        p.RefreshText();
    }

    private static void OnSelectedIndexChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var p = (GlassPicker)bindable;
        p._selectedIndex = (int)newValue;
        var item = (p._selectedIndex >= 0 && p._selectedIndex < p._items.Count) ? p._items[p._selectedIndex] : null;
        if (!Equals(p.SelectedItem, item))
            p.SelectedItem = item;
        p.RefreshText();
        p.SelectedIndexChanged?.Invoke(p, EventArgs.Empty);
    }

    private static void OnSelectedItemChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var p = (GlassPicker)bindable;
        var str = newValue?.ToString();
        int idx = string.IsNullOrEmpty(str) ? -1 : p._items.IndexOf(str);
        if (idx >= 0 && p.SelectedIndex != idx)
            p.SelectedIndex = idx;
        else
            p.RefreshText();
    }

    private void RefreshText()
    {
        if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
        {
            _lblText.Text = _items[_selectedIndex];
            _lblText.TextColor = TextColor;
        }
        else if (SelectedItem != null && !string.IsNullOrWhiteSpace(SelectedItem.ToString()))
        {
            _lblText.Text = SelectedItem.ToString();
            _lblText.TextColor = TextColor;
        }
        else
        {
            _lblText.Text = Title;
            _lblText.TextColor = TitleColor;
        }
    }

    private async void OnPickerTapped(object? sender, TappedEventArgs e)
    {
        if (_items.Count == 0) return;
        var host = FindParentPage();
        if (host == null) return;

        var secim = await GlassModal.SheetAsync(host, string.IsNullOrWhiteSpace(Title) ? "Seçim Yapın" : Title, "İptal", null, _items.ToArray());
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        int idx = _items.IndexOf(secim);
        if (idx >= 0)
            SelectedIndex = idx;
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

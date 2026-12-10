using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;
using System.Collections.ObjectModel;

namespace alpsoftservistakip_Phone_.Pages;

public partial class ServisListePage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly List<KayitliCihazDto> _tumServisler = new();
    private readonly ObservableCollection<KayitliCihazDto> _filtrelenmisServisler = new();
    private string _seciliDurum = "Tümü";

    public ServisListePage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
        cvServisler.ItemsSource = _filtrelenmisServisler;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        if (_tumServisler.Count == 0)
        {
            loadingIndicator.IsRunning = true;
            loadingIndicator.IsVisible = true;
        }

        try
        {
            var (success, data, _) = await _apiService.GetServisListesiAsync();
            if (success && data != null)
            {
                _tumServisler.Clear();
                _tumServisler.AddRange(data.OrderByDescending(x => x.KayitTarihi));
                FiltreUygula(searchBar.Text);
            }
        }
        finally
        {
            loadingIndicator.IsRunning = false;
            loadingIndicator.IsVisible = false;
            refreshView.IsRefreshing = false;
        }
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await LoadDataAsync();
    private void SearchBar_TextChanged(object? sender, TextChangedEventArgs e) => FiltreUygula(e.NewTextValue);

    private void BtnDurumFiltre_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string durum) return;
        _seciliDurum = durum;

        var buttons = new[] { btnTum, btnBekliyor, btnIslemde, btnTamamlandi, btnTeslim };
        foreach (var b in buttons)
        {
            bool aktif = b == btn;
            b.BackgroundColor = Color.FromArgb(aktif ? "#FFD026" : "#121722");
            b.TextColor = aktif ? Color.FromArgb("#0B0F17") : Color.FromArgb("#94A3B8");
        }
        FiltreUygula(searchBar.Text);
    }

    private void FiltreUygula(string? query)
    {
        _filtrelenmisServisler.Clear();
        IEnumerable<KayitliCihazDto> kaynak = _tumServisler;

        if (_seciliDurum != "Tümü")
            kaynak = kaynak.Where(x => string.Equals(x.ServisDurumu, _seciliDurum, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim().ToLowerInvariant();
            kaynak = kaynak.Where(x =>
                (x.IsimSoyisim?.ToLowerInvariant().Contains(q) == true) ||
                (x.CepTelefonu?.ToLowerInvariant().Contains(q) == true) ||
                (x.BayiAdi?.ToLowerInvariant().Contains(q) == true) ||
                (x.Marka?.ToLowerInvariant().Contains(q) == true) ||
                (x.Model?.ToLowerInvariant().Contains(q) == true) ||
                (x.IMEI?.ToLowerInvariant().Contains(q) == true));
        }

        foreach (var item in kaynak)
            _filtrelenmisServisler.Add(item);
    }

    private async void BtnYeni_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new YeniServisPage(_apiService));

    private async void CvServisler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not KayitliCihazDto selected) return;
        cvServisler.SelectedItem = null;
        await Navigation.PushAsync(new YeniServisPage(_apiService, selected.ID));
    }
}

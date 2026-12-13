using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class CariListesiPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<CariListeDto> _tumCariler = new();

    public CariListesiPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        refreshView.IsRefreshing = true;
        try
        {
            var (ok, liste, err) = await _apiService.GetAsync<List<CariListeDto>>("Cariler");
            if (ok && liste != null)
            {
                _tumCariler = liste.OrderByDescending(x => x.GuncelBakiye).ToList();
                lblToplamAlacak.Text = $"{_tumCariler.Where(x => x.GuncelBakiye > 0).Sum(x => x.GuncelBakiye):N2} ₺";
                Filtrele(txtAra.Text);
            }
            else if (!string.IsNullOrWhiteSpace(err))
            {
                await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private void Filtrele(string? q)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            cvCariler.ItemsSource = _tumCariler;
            return;
        }
        var s = q.Trim().ToLowerInvariant();
        cvCariler.ItemsSource = _tumCariler.Where(x =>
            (x.AdSoyadUnvan ?? "").ToLowerInvariant().Contains(s) ||
            (x.BayiAdi ?? "").ToLowerInvariant().Contains(s) ||
            (x.Telefon ?? "").ToLowerInvariant().Contains(s)).ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele(e.NewTextValue);
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void CvCariler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not CariListeDto secili) return;
        cvCariler.SelectedItem = null;
        await Navigation.PushAsync(new CariDetayPage(_apiService, secili));
    }

    private async void BtnCariEkle_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Yeni Cari Ekle", new[]
        {
            new GlassModal.GlassFormField { Key = "unvan", Label = "Ad Soyad / Unvan", Placeholder = "Örn: Ahmet Yılmaz", IsRequired = true },
            new GlassModal.GlassFormField { Key = "bayi", Label = "Bayi Adı", Placeholder = "Opsiyonel" },
            new GlassModal.GlassFormField { Key = "tel", Label = "Telefon", Placeholder = "05XX XXX XX XX", Keyboard = Keyboard.Telephone },
            new GlassModal.GlassFormField { Key = "odemeTarihi", Label = "Ödeme Tarihi (GG.AA.YYYY)", Placeholder = "Opsiyonel (Örn: 15.12.2026)" }
        }, "Kaydet", "İptal");
        if (form == null) return;

        DateTime? odemeTarihi = null;
        if (!string.IsNullOrWhiteSpace(form["odemeTarihi"]) &&
            DateTime.TryParseExact(form["odemeTarihi"].Trim(), new[] { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedDt))
        {
            odemeTarihi = parsedDt;
        }

        var dto = new CariEkleDto
        {
            AdSoyadUnvan = form["unvan"] ?? string.Empty,
            BayiAdi = form["bayi"] ?? string.Empty,
            Telefon = form["tel"] ?? string.Empty,
            YetkiliAdSoyad = form["unvan"] ?? string.Empty,
            Iban = string.Empty,
            Adres = string.Empty,
            Email = string.Empty,
            VergiNo = string.Empty,
            VergiDairesi = string.Empty,
            OdemeTarihi = odemeTarihi
        };

        var (ok, _, err) = await _apiService.PostAsync<CariEkleDto, object>("Cariler", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }
}

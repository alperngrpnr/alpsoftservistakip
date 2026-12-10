using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class DisServisPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<DisServisKayitDto> _tumListe = new();

    public DisServisPage(ApiService apiService)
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
            var (ok, data, err) = await _apiService.GetAsync<List<DisServisKayitDto>>("DisServis/liste");
            if (ok && data != null)
            {
                _tumListe = data.OrderByDescending(x => x.KayitTarihi).ToList();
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

    private void Filtrele(string? sorgu)
    {
        if (string.IsNullOrWhiteSpace(sorgu))
        {
            cvDisServis.ItemsSource = _tumListe;
            return;
        }

        var q = sorgu.Trim().ToLowerInvariant();
        cvDisServis.ItemsSource = _tumListe.Where(x =>
            (x.IsimSoyisim ?? "").ToLowerInvariant().Contains(q) ||
            (x.BayiAdi ?? "").ToLowerInvariant().Contains(q) ||
            (x.YetkiliBayi ?? "").ToLowerInvariant().Contains(q) ||
            (x.Marka ?? "").ToLowerInvariant().Contains(q) ||
            (x.Model ?? "").ToLowerInvariant().Contains(q) ||
            (x.IMEI ?? "").ToLowerInvariant().Contains(q)).ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele(e.NewTextValue);
    private async void BtnYenile_Clicked(object? sender, EventArgs e) => await YukleAsync();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void BtnEkle_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Yeni Dış Servis", new[]
        {
            new GlassModal.GlassFormField { Key = "musteri", Label = "Müşteri Ad Soyad", IsRequired = true },
            new GlassModal.GlassFormField { Key = "tel", Label = "Telefon", Keyboard = Keyboard.Telephone },
            new GlassModal.GlassFormField { Key = "bayi", Label = "Yetkili Bayi / Firma" },
            new GlassModal.GlassFormField { Key = "markaModel", Label = "Marka / Model" },
            new GlassModal.GlassFormField { Key = "ariza", Label = "Arıza / Açıklama" }
        }, "Kaydet", "İptal");
        if (form == null) return;

        var markaModel = form["markaModel"];
        var parcalar = markaModel.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var dto = new DisServisKayitDto
        {
            IsimSoyisim = form["musteri"],
            CepTelefonu = form["tel"],
            YetkiliBayi = form["bayi"],
            BayiAdi = form["bayi"],
            Marka = parcalar.Length > 0 ? parcalar[0] : markaModel,
            Model = parcalar.Length > 1 ? parcalar[1] : "",
            Ariza = form["ariza"],
            ServisDurumu = "Bekliyor",
            KayitTarihi = DateTime.Now
        };

        var (ok, _, err) = await _apiService.PostAsync<DisServisKayitDto, object>("DisServis", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void CvDisServis_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not DisServisKayitDto secili) return;
        cvDisServis.SelectedItem = null;

        var yeniDurum = await GlassModal.SheetAsync(this, 
            $"{secili.IsimSoyisim} — {secili.CihazOzet}",
            "İptal",
            null,
            "Bekliyor",
            "İşlemde",
            "Tamamlandı",
            "Teslim Edildi");

        if (string.IsNullOrWhiteSpace(yeniDurum) || yeniDurum == "İptal") return;

        secili.ServisDurumu = yeniDurum;
        var (ok, err) = await _apiService.PutAsync($"DisServis/{secili.KayitID}", secili);
        if (ok)
        {
            await YukleAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }
}

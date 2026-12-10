using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class ToptanciListesiPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<ToptanciListeDto> _liste = new();

    public ToptanciListesiPage(ApiService apiService)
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
            var (ok, data, err) = await _apiService.GetAsync<List<ToptanciListeDto>>("Toptanci/liste");
            if (ok && data != null)
            {
                _liste = data.OrderByDescending(x => x.GuncelBorc).ToList();
                lblToplamBorc.Text = $"${_liste.Where(x => x.GuncelBorc > 0).Sum(x => x.GuncelBorc):N2}";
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
            cvToptancilar.ItemsSource = _liste;
            return;
        }
        var s = q.Trim().ToLowerInvariant();
        cvToptancilar.ItemsSource = _liste.Where(x =>
            (x.FirmaAdi ?? "").ToLowerInvariant().Contains(s) ||
            (x.Telefon ?? "").ToLowerInvariant().Contains(s)).ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele(e.NewTextValue);
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void BtnToptanciEkle_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Yeni Toptancı", new[]
        {
            new GlassModal.GlassFormField { Key = "firma", Label = "Firma Adı", IsRequired = true },
            new GlassModal.GlassFormField { Key = "tel", Label = "Telefon", Keyboard = Keyboard.Telephone }
        }, "Kaydet", "İptal");
        if (form == null) return;

        var dto = new ToptanciKaydetDto { FirmaAdi = form["firma"], Telefon = form["tel"] };
        var (ok, _, err) = await _apiService.PostAsync<ToptanciKaydetDto, object>("Toptanci/kaydet", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void CvToptancilar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ToptanciListeDto secili) return;
        cvToptancilar.SelectedItem = null;
        await Navigation.PushAsync(new ToptanciDetayPage(_apiService, secili));
    }
}

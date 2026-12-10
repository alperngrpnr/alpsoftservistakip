using System.Globalization;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class DovizHesaplayiciPage : ContentPage
{
    private DovizKurlari _kurlar = new();

    public DovizHesaplayiciPage()
    {
        InitializeComponent();
        pckYon.SelectedIndex = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await YukleAsync(false);
    }

    private async Task YukleAsync(bool zorla)
    {
        _kurlar = await DovizKuruService.GetGuncelKurlarAsync(zorla);
        lblUsdSatis.Text = $"{_kurlar.UsdSatis:N2} ₺";
        lblUsdAlis.Text = $"Alış: {_kurlar.UsdAlis:N2} ₺";
        lblEurSatis.Text = $"{_kurlar.EurSatis:N2} ₺";
        lblEurAlis.Text = $"Alış: {_kurlar.EurAlis:N2} ₺";
        lblDurum.Text = _kurlar.CanliVeri
            ? $"TCMB Canlı Kur · {_kurlar.GuncellemeZamani:HH:mm}"
            : "TCMB bağlantısı yok (varsayılan kur)";
        Hesapla();
    }

    private void Hesapla()
    {
        var raw = (txtTutar.Text ?? "0").Replace(" ", "").Replace(',', '.');
        if (!decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar))
            tutar = 0;

        int idx = pckYon.SelectedIndex;
        string sonucStr = idx switch
        {
            0 => $"{(tutar * _kurlar.UsdSatis):N2} ₺",
            1 => _kurlar.UsdSatis > 0 ? $"${(tutar / _kurlar.UsdSatis):N2}" : "$0.00",
            2 => $"{(tutar * _kurlar.EurSatis):N2} ₺",
            3 => _kurlar.EurSatis > 0 ? $"€{(tutar / _kurlar.EurSatis):N2}" : "€0.00",
            _ => "0,00 ₺"
        };
        lblSonuc.Text = sonucStr;
    }

    private async void BtnYenile_Clicked(object? sender, EventArgs e) => await YukleAsync(true);
    private void PckYon_SelectedIndexChanged(object? sender, EventArgs e) => Hesapla();
    private void TxtTutar_TextChanged(object? sender, TextChangedEventArgs e) => Hesapla();

    private void BtnHizliTutar_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button b && b.CommandParameter is string val)
            txtTutar.Text = val;
    }

    private async void BtnKopyala_Clicked(object? sender, EventArgs e)
        => await MobileActions.CopyTextAsync(lblSonuc.Text ?? "", "Döviz sonucu");
}

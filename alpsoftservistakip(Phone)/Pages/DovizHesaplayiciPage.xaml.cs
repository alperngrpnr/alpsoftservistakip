using System.Globalization;
using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class DovizHesaplayiciPage : ContentPage
{
    private DovizKurlari _kurlar = new();
    private bool _yukleniyor;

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
        if (_yukleniyor) return;
        _yukleniyor = true;
        try
        {
            lblDurum.Text = LocalizationService.T("Canlı kurlar güncelleniyor...");
            _kurlar = await DovizKuruService.GetGuncelKurlarAsync(zorla);
            lblUsdSatis.Text = $"{_kurlar.UsdSatis:N2} ₺";
            lblUsdAlis.Text = $"{LocalizationService.T("Alış:")} {_kurlar.UsdAlis:N2} ₺";
            lblEurSatis.Text = $"{_kurlar.EurSatis:N2} ₺";
            lblEurAlis.Text = $"{LocalizationService.T("Alış:")} {_kurlar.EurAlis:N2} ₺";
            lblDurum.Text = _kurlar.CanliVeri
                ? $"{LocalizationService.T(_kurlar.Kaynak)} · {_kurlar.GuncellemeZamani:HH:mm:ss}"
                : LocalizationService.T("İnternet bağlantısı yok (son kur)");
            Hesapla();
        }
        finally
        {
            _yukleniyor = false;
        }
    }

    private void Hesapla()
    {
        var raw = (txtTutar.Text ?? "0").Replace(" ", "").Replace(',', '.');
        if (!decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar))
            tutar = 0;

        int idx = pckYon.SelectedIndex >= 0 ? pckYon.SelectedIndex : 0;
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

    private async void BtnYenile_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn) btn.IsEnabled = false;
        try
        {
            await YukleAsync(true);
            if (!_kurlar.CanliVeri)
                await GlassModal.AlertAsync(this, "Bağlantı Uyarısı", "Canlı kur sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin.", "Tamam");
        }
        finally
        {
            if (sender is Button b) b.IsEnabled = true;
        }
    }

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

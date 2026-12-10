using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class ToptanciDetayPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly ToptanciListeDto _toptanci;
    private ToptanciDetayDto? _detay;

    public ToptanciDetayPage(ApiService apiService, ToptanciListeDto toptanci)
    {
        InitializeComponent();
        _apiService = apiService;
        _toptanci = toptanci;
        lblFirma.Text = toptanci.FirmaAdi;
        lblTelefon.Text = $"📱 {toptanci.Telefon}";
        lblIban.Text = string.IsNullOrWhiteSpace(toptanci.IBAN) ? "IBAN: Girilmemiş" : $"IBAN: {toptanci.IBAN}";
        lblBorc.Text = toptanci.BorcStr;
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
            var (ok, data, _) = await _apiService.GetAsync<ToptanciDetayDto>($"Toptanci/{_toptanci.ID}/detay");
            if (ok && data != null)
            {
                _detay = data;
                lblFirma.Text = data.FirmaAdi;
                lblTelefon.Text = $"Tel: {data.Telefon}";
                lblIban.Text = string.IsNullOrWhiteSpace(data.IBAN) ? "IBAN: Girilmemiş" : $"IBAN: {data.IBAN}";
                lblBorc.Text = $"${data.ToplamBorc:N2}";
                cvAlimlar.ItemsSource = data.ParcaAlimlari?.OrderByDescending(x => x.IslemTarihi).ToList() ?? new();
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();
    private async void BtnAra_Clicked(object? sender, EventArgs e) => await MobileActions.CallPhoneAsync(_detay?.Telefon ?? _toptanci.Telefon);

    private async void BtnIban_Clicked(object? sender, EventArgs e)
    {
        var iban = _detay?.IBAN ?? _toptanci.IBAN;
        if (!string.IsNullOrWhiteSpace(iban))
            await MobileActions.CopyTextAsync(iban, "IBAN");
    }

    private async void BtnYeniAlim_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Parça Alımı", new[]
        {
            new GlassModal.GlassFormField { Key = "parca", Label = "Parça / Ürün Adı", IsRequired = true },
            new GlassModal.GlassFormField { Key = "adet", Label = "Adet", InitialValue = "1", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "fiyat", Label = "Birim Fiyat ($)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "odenen", Label = "Şimdi Ödenen ($)", InitialValue = "0", Keyboard = Keyboard.Numeric }
        }, "Kaydet", "İptal");
        if (form == null) return;

        if (!int.TryParse(form["adet"], out var adet) || adet <= 0) adet = 1;
        if (!decimal.TryParse(form["fiyat"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var fiyat) || fiyat <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir birim fiyat girin.", "Tamam");
            return;
        }
        decimal.TryParse(form["odenen"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var odenen);

        var (ok, _, err) = await _apiService.PostAsync<object, object>("Toptanci/parca-alimi-ekle", new
        {
            ToptanciID = _toptanci.ID,
            ParcaAdi = form["parca"],
            Adet = adet,
            BirimFiyati = fiyat,
            OdenenTutar = odenen,
            Aciklama = "Mobil Parça Alımı"
        });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void BtnOdemeYap_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Toptancı Ödemesi", new[]
        {
            new GlassModal.GlassFormField { Key = "tutar", Label = "Ödenecek Tutar ($)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "odeme", Label = "Ödeme Yöntemi", InitialValue = "Nakit", Options = new[] { "Nakit", "Kredi Kartı", "Havale / EFT" } }
        }, "Ödemeyi Kaydet", "İptal");
        if (form == null) return;

        if (!decimal.TryParse(form["tutar"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        var (ok, _, err) = await _apiService.PostAsync<ToptanciOdemeDto, object>("Muhasebe/toptanci-odeme", new ToptanciOdemeDto
        {
            ToptanciID = _toptanci.ID,
            Tutar = tutar,
            OdemeTuru = form["odeme"],
            Aciklama = "Mobil Toptancı Ödemesi"
        });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void CvAlimlar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ToptanciParcaAlimDto alim) return;
        cvAlimlar.SelectedItem = null;

        bool sil = await GlassModal.ConfirmAsync(this, "Alımı Sil", $"{alim.ParcaAdi} ({alim.TutarStr}) kaydını silmek istiyor musunuz?", "Sil", "İptal");
        if (!sil) return;
        var (ok, err) = await _apiService.DeleteAsync($"Toptanci/parcaalim/{alim.ID}");
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void BtnToptanciSil_Clicked(object? sender, EventArgs e)
    {
        bool sil = await GlassModal.ConfirmAsync(this, "Toptancıyı Sil", $"{_toptanci.FirmaAdi} silinsin mi?", "Sil", "İptal");
        if (!sil) return;
        var (ok, err) = await _apiService.DeleteAsync($"Toptanci/{_toptanci.ID}");
        if (ok) await Navigation.PopAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }
}

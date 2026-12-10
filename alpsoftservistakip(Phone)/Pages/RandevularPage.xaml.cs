using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class RandevularPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<RandevuItemDto> _liste = new();

    public RandevularPage(ApiService apiService)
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
            var (ok, liste, err) = await _apiService.GetAsync<List<RandevuItemDto>>("randevu/liste");
            if (ok && liste != null)
            {
                _liste = liste;
                Filtrele();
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

    private void Filtrele()
    {
        var q = txtAra.Text?.Trim().ToLowerInvariant();
        cvRandevular.ItemsSource = string.IsNullOrWhiteSpace(q)
            ? _liste
            : _liste.Where(x =>
                (x.MusteriAdi ?? "").ToLowerInvariant().Contains(q) ||
                (x.Telefon ?? "").ToLowerInvariant().Contains(q) ||
                (x.CihazOzet ?? "").ToLowerInvariant().Contains(q)).ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void BtnLinkKopyala_Clicked(object? sender, EventArgs e)
    {
        var link = $"{ApiService.WEB_URL}/randevu?companyId={AppSession.CompanyId}";
        await MobileActions.CopyTextAsync(link, "Randevu linki");
    }

    private async void CvRandevular_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not RandevuItemDto secili) return;
        cvRandevular.SelectedItem = null;

        var secim = await GlassModal.SheetAsync(this, 
            $"{secili.MusteriAdi} ({secili.TarihSaat})",
            "Kapat",
            "İptal Et",
            "✅ Onayla",
            "🔧 Servise Dönüştür",
            "💬 WhatsApp Mesaj",
            "📞 Ara");

        if (string.IsNullOrWhiteSpace(secim) || secim == "Kapat") return;

        if (secim == "📞 Ara")
        {
            await MobileActions.CallPhoneAsync(secili.Telefon);
            return;
        }
        if (secim == "💬 WhatsApp Mesaj")
        {
            await MobileActions.OpenWhatsAppAsync(secili.Telefon,
                $"Merhaba {secili.MusteriAdi}, {secili.TarihSaat} tarihli randevunuzla ilgili ulaşmaktayız.");
            return;
        }
        if (secim == "🔧 Servise Dönüştür")
        {
            var dto = new CreateKayitliCihazDto
            {
                IsimSoyisim = secili.MusteriAdi,
                CepTelefonu = secili.Telefon,
                Marka = secili.Marka,
                Model = secili.Model,
                CihazTuru = string.IsNullOrWhiteSpace(secili.Cihaz) ? "Cep Telefonu" : secili.Cihaz,
                Ariza = string.IsNullOrWhiteSpace(secili.IslemTuru) ? secili.Notlar : $"{secili.IslemTuru} - {secili.Notlar}",
                ServisDurumu = "Bekliyor",
                KayitTarihi = DateTime.Now
            };
            var (okS, errS) = await _apiService.CreateServisAsync(dto);
            if (!okS)
            {
                await GlassModal.AlertAsync(this, "Hata", errS, "Tamam");
                return;
            }
            await _apiService.PostAsync<object, object>("randevu/durum-guncelle", new { Id = secili.Id, Durum = "Servise Dönüştürüldü" });
            await GlassModal.AlertAsync(this, "Başarılı", "Randevu servis kaydına dönüştürüldü.", "Tamam");
            await YukleAsync();
            return;
        }

        string yeniDurum = secim == "✅ Onayla" ? "Onaylandı" : "İptal Edildi";
        var (ok, _, err) = await _apiService.PostAsync<object, object>("randevu/durum-guncelle", new { Id = secili.Id, Durum = yeniDurum });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }
}

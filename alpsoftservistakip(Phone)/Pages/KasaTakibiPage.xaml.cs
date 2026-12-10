using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class KasaTakibiPage : ContentPage
{
    private readonly ApiService _apiService;
    private DateTime? _baslangic = DateTime.Today;
    private DateTime? _bitis = DateTime.Today;

    public KasaTakibiPage(ApiService apiService)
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
            string qs = (_baslangic.HasValue && _bitis.HasValue)
                ? $"?baslangic={_baslangic.Value:yyyy-MM-dd}&bitis={_bitis.Value:yyyy-MM-dd}"
                : "";

            var ozetTask = _apiService.GetAsync<KasaOzetDto>($"Kasa/ozet{qs}");
            var listTask = _apiService.GetAsync<List<KasaHareketDto>>($"Kasa/hareketler{qs}");

            await Task.WhenAll(ozetTask, listTask);

            var (okOzet, ozet, _) = ozetTask.Result;
            if (okOzet && ozet != null)
            {
                lblGelir.Text = $"{ozet.ToplamGelir:N2} ₺";
                lblGider.Text = $"{ozet.ToplamGider:N2} ₺";
                lblNetKasa.Text = $"{ozet.NetKasa:N2} ₺";
                lblNakit.Text = $"{ozet.NakitNet:N0} ₺";
                lblKart.Text = $"{ozet.KartNet:N0} ₺";
                lblHavale.Text = $"{ozet.HavaleNet:N0} ₺";
                lblKar.Text = $"{ozet.ToplamKar:N0} ₺";
            }

            var (okList, liste, _) = listTask.Result;
            if (okList && liste != null)
                cvHareketler.ItemsSource = liste.OrderByDescending(x => x.Tarih).ToList();
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private async void BtnHizliTarih_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string mod) return;

        foreach (var b in new[] { btnBugun, btnDun, btnHafta, btnAy, btnTumu })
        {
            bool aktif = b == btn;
            b.BackgroundColor = Color.FromArgb(aktif ? "#FFD026" : "#121722");
            b.TextColor = aktif ? Color.FromArgb("#0B0F17") : Color.FromArgb("#94A3B8");
        }

        (_baslangic, _bitis) = mod switch
        {
            "Bugun" => (DateTime.Today, DateTime.Today),
            "Dun" => (DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)),
            "Hafta" => (DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + 1), DateTime.Today),
            "Ay" => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today),
            _ => ((DateTime?)null, (DateTime?)null)
        };

        await YukleAsync();
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();
    private async void BtnGelirEkle_Clicked(object? sender, EventArgs e) => await HareketEkleAsync("Gelir");
    private async void BtnGiderEkle_Clicked(object? sender, EventArgs e) => await HareketEkleAsync("Gider");

    private async void BtnSenkronize_Clicked(object? sender, EventArgs e)
    {
        var (ok, _, err) = await _apiService.PostAsync<object, object>("Kasa/senkronize-et", null);
        if (ok)
        {
            await YukleAsync();
            await GlassModal.AlertAsync(this, "Tamam", "Kasa kayıtları senkronize edildi.", "Tamam");
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void BtnDoviz_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new DovizHesaplayiciPage());
    }

    private async void CvHareketler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not KasaHareketDto secili) return;
        cvHareketler.SelectedItem = null;

        var secim = await GlassModal.SheetAsync(this, 
            $"{secili.BaslikStr} ({secili.TutarStr})",
            "Kapat",
            "Hareketi Sil",
            secili.ReferansID.HasValue ? "İlgili Servisi Aç" : "Detayları Gör");

        if (secim == "Hareketi Sil")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Sil", "Bu kasa hareketini silmek istiyor musunuz?", "Sil", "İptal");
            if (!onay) return;
            var (ok, err) = await _apiService.DeleteAsync($"Kasa/hareket/{secili.ID}");
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "İlgili Servisi Aç" && secili.ReferansID.HasValue)
        {
            await Navigation.PushAsync(new YeniServisPage(_apiService, secili.ReferansID.Value));
        }
        else if (secim == "Detayları Gör")
        {
            await GlassModal.AlertAsync(this, "Hareket Detayı",
                $"Tarih: {secili.Tarih:dd.MM.yyyy HH:mm}\nTip: {secili.IslemTipi}\nKategori: {secili.Kategori}\nTutar: {secili.Tutar:N2} ₺\nMaliyet: {secili.Maliyet:N2} ₺\nKar: {secili.Kar:N2} ₺\nAçıklama: {secili.Aciklama}",
                "Tamam");
        }
    }

    private async Task HareketEkleAsync(string tip)
    {
        var form = await GlassModal.FormAsync(this, $"Yeni {tip} Ekle", new[]
        {
            new GlassModal.GlassFormField { Key = "tutar", Label = "Tutar (₺)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "odeme", Label = "Ödeme Yöntemi", InitialValue = "Nakit", Options = new[] { "Nakit", "Kredi Kartı", "Havale / EFT" } },
            new GlassModal.GlassFormField { Key = "aciklama", Label = "Açıklama", Placeholder = tip == "Gelir" ? "Örn: Ek gelir" : "Örn: Ofis gideri" }
        }, "Kaydet", "İptal");
        if (form == null) return;

        if (!decimal.TryParse(form["tutar"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        var dto = new KasaHareketEkleDto
        {
            IslemTipi = tip,
            Kategori = tip == "Gelir" ? "Manuel Gelir" : "Genel Gider",
            Tutar = tutar,
            OdemeTuru = form["odeme"],
            Aciklama = form["aciklama"],
            Tarih = _baslangic ?? DateTime.Today
        };

        var (ok, _, err) = await _apiService.PostAsync<KasaHareketEkleDto, object>("Kasa/hareket", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }
}

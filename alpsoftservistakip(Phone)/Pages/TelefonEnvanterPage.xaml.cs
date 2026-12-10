using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class TelefonEnvanterPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<TelefonEnvanterDto> _liste = new();
    private int _durumFiltre = 0; // 0 = Stokta, 1 = Satıldı

    public TelefonEnvanterPage(ApiService apiService)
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
            var (ok, data, err) = await _apiService.GetAsync<List<TelefonEnvanterDto>>("TelefonEnvanter/envanter");
            if (ok && data != null)
            {
                _liste = data.OrderByDescending(x => x.AlisBaslamaTarihi).ToList();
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
        var filtered = _liste.Where(x => x.AlisDurumu == _durumFiltre);
        if (!string.IsNullOrWhiteSpace(q))
        {
            filtered = filtered.Where(x =>
                (x.Marka ?? "").ToLowerInvariant().Contains(q) ||
                (x.Model ?? "").ToLowerInvariant().Contains(q) ||
                (x.IMEI ?? "").ToLowerInvariant().Contains(q));
        }
        cvTelefonlar.ItemsSource = filtered.ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private void BtnStokta_Clicked(object? sender, EventArgs e)
    {
        _durumFiltre = 0;
        btnStokta.BackgroundColor = Color.FromArgb("#FFD026");
        btnStokta.TextColor = Color.FromArgb("#0B0F17");
        btnSatilan.BackgroundColor = Color.FromArgb("#121722");
        btnSatilan.TextColor = Color.FromArgb("#94A3B8");
        Filtrele();
    }

    private void BtnSatilan_Clicked(object? sender, EventArgs e)
    {
        _durumFiltre = 1;
        btnSatilan.BackgroundColor = Color.FromArgb("#FFD026");
        btnSatilan.TextColor = Color.FromArgb("#0B0F17");
        btnStokta.BackgroundColor = Color.FromArgb("#121722");
        btnStokta.TextColor = Color.FromArgb("#94A3B8");
        Filtrele();
    }

    private async void BtnYeniAlim_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new TelefonAlimPage(_apiService));

    private async void CvTelefonlar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TelefonEnvanterDto tel) return;
        cvTelefonlar.SelectedItem = null;

        var secim = tel.AlisDurumu == 0
            ? await GlassModal.SheetAsync(this, $"{tel.Baslik} ({tel.FiyatStr})", "Kapat", "🗑️ Sil", "💰 Telefonu Sat", "ℹ️ Detaylar")
            : await GlassModal.SheetAsync(this, $"{tel.Baslik} (Satıldı)", "Kapat", "🗑️ Sil", "ℹ️ Detaylar");

        if (secim == "💰 Telefonu Sat")
        {
            var form = await GlassModal.FormAsync(this, "Telefon Satışı", new[]
            {
                new GlassModal.GlassFormField { Key = "musteri", Label = "Alıcı Müşteri Ad Soyad", IsRequired = true },
                new GlassModal.GlassFormField { Key = "tutar", Label = "Satış Tutarı (₺)", InitialValue = tel.SatisHiyati.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), Keyboard = Keyboard.Numeric, IsRequired = true },
                new GlassModal.GlassFormField { Key = "odeme", Label = "Ödeme Yöntemi", InitialValue = "Nakit", Options = new[] { "Nakit", "Kredi Kartı", "Havale / EFT" } }
            }, "Satışı Tamamla", "İptal");
            if (form == null) return;
            if (!decimal.TryParse(form["tutar"].Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
            {
                await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir satış tutarı girin.", "Tamam");
                return;
            }

            var (ok, _, err) = await _apiService.PostAsync<object, object>("TelefonEnvanter/satis", new
            {
                EnvanterKayitId = tel.EnvanterKayitId,
                SatisMusteriAdSoyad = form["musteri"],
                SatisFiyati = tutar,
                OdemeTuru = form["odeme"],
                SatisTarihi = DateTime.Now
            });
            if (ok) { await GlassModal.AlertAsync(this, "Başarılı", "Telefon satışı tamamlandı.", "Tamam"); await YukleAsync(); }
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "ℹ️ Detaylar")
        {
            await GlassModal.AlertAsync(this, tel.Baslik, $"IMEI: {tel.IMEI}\nHafıza/Renk: {tel.Hafiza} {tel.Renk}\nAlış: {tel.AlisHiyati:N2} ₺\nSatış: {tel.SatisHiyati:N2} ₺\nDurum: {tel.DurumStr}", "Tamam");
        }
        else if (secim == "🗑️ Sil")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Sil", $"{tel.Baslik} envanterden silinsin mi?", "Sil", "İptal");
            if (!onay) return;
            var (ok, err) = await _apiService.DeleteAsync($"TelefonEnvanter/{tel.EnvanterKayitId}");
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }
}

using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class TopluMesajPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<TopluMesajMusteriDto> _liste = new();

    public TopluMesajPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try { await YukleAsync(); } catch { }
    }

    private async Task YukleAsync()
    {
        refreshView.IsRefreshing = true;
        try
        {
            var (ok, liste, _) = await _apiService.GetAsync<List<TopluMesajMusteriDto>>("kayitlicihazlar/toplu-mesaj-musteriler?days=365&includeCariler=true&includeCustomers=true");
            if (ok && liste != null)
            {
                _liste = liste;
                Filtrele();
            }
        }
        catch { }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private void Filtrele()
    {
        var q = txtAra.Text?.Trim().ToLowerInvariant();
        cvMusteriler.ItemsSource = string.IsNullOrWhiteSpace(q)
            ? _liste
            : _liste.Where(x => (x.AdSoyad ?? "").ToLowerInvariant().Contains(q) || (x.Telefon ?? "").ToLowerInvariant().Contains(q)).ToList();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();
    private async void BtnYenile_Clicked(object? sender, EventArgs e) => await YukleAsync();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void CvMusteriler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TopluMesajMusteriDto m) return;
        cvMusteriler.SelectedItem = null;

        var norm = MobileActions.FormatPhoneForWa(m.Telefon);
        if (string.IsNullOrWhiteSpace(norm))
        {
            await Controls.GlassModal.AlertAsync(this, "Uyarı", "Geçerli telefon numarası bulunamadı.");
            return;
        }

        var mesaj = (txtMesaj.Text ?? "").Replace("{AD}", m.AdSoyad);
        var (ok, _, err) = await _apiService.PostAsync<object, object>("Settings/send-sms", new { Phone = norm, Message = mesaj });
        if (ok)
            await Controls.GlassModal.AlertAsync(this, "SMS Gönderildi", $"{m.AdSoyad} ({m.Telefon}) numarasına SMS gönderildi.");
        else
            await Controls.GlassModal.AlertAsync(this, "SMS Gönderilemedi", string.IsNullOrWhiteSpace(err) ? "SMS ayarlarınızı kontrol edin." : err);
    }

    private class TopluMesajMusteriDto
    {
        public string AdSoyad { get; set; } = "";
        public string Telefon { get; set; } = "";
    }
}

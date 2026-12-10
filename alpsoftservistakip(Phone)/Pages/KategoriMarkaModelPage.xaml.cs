using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class KategoriMarkaModelPage : ContentPage
{
    private readonly ApiService _apiService;
    private string _aktifTab = "kat";
    private List<KategoriDto> _kategoriler = new();
    private List<MarkaDto> _markalar = new();
    private List<ModelDto> _modeller = new();
    private int _filtreMarkaId = 0;

    public KategoriMarkaModelPage(ApiService apiService)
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
            var (kOk, katlar, _) = await _apiService.GetAsync<List<KategoriDto>>("Stok/kategoriler");
            if (kOk && katlar != null) _kategoriler = katlar;

            var (mOk, markalar, _) = await _apiService.GetAsync<List<MarkaDto>>("Stok/markalar");
            if (mOk && markalar != null) _markalar = markalar;

            var (mdOk, modeller, _) = await _apiService.GetAsync<List<ModelDto>>("Stok/modeller");
            if (mdOk && modeller != null) _modeller = modeller;

            Filtrele();
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private void Filtrele()
    {
        var q = txtAra.Text?.Trim().ToLowerInvariant() ?? "";

        if (_aktifTab == "kat")
        {
            cvListe.ItemsSource = _kategoriler
                .Where(k => string.IsNullOrEmpty(q) || k.Ad.ToLowerInvariant().Contains(q))
                .Select(k => new ListeSatir { Id = k.EffectiveId, Baslik = k.Ad, Tip = "kat" })
                .ToList();
        }
        else if (_aktifTab == "marka")
        {
            cvListe.ItemsSource = _markalar
                .Where(m => string.IsNullOrEmpty(q) || (m.MarkaAd ?? "").ToLowerInvariant().Contains(q))
                .Select(m => new ListeSatir { Id = m.Id, Baslik = m.MarkaAd ?? "", Tip = "marka" })
                .ToList();
        }
        else
        {
            var markaMap = _markalar.ToDictionary(m => m.Id, m => m.MarkaAd ?? "");
            cvListe.ItemsSource = _modeller
                .Where(md => (_filtreMarkaId == 0 || md.MarkaId == _filtreMarkaId) &&
                             (string.IsNullOrEmpty(q) || (md.ModelAd ?? "").ToLowerInvariant().Contains(q)))
                .Select(md => new ListeSatir
                {
                    Id = md.Id,
                    Baslik = md.ModelAd ?? "",
                    AltBilgi = markaMap.TryGetValue(md.MarkaId, out var ma) ? $"Marka: {ma}" : "",
                    Tip = "model"
                })
                .ToList();
        }
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private void BtnTab_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string tab) return;
        _aktifTab = tab;

        foreach (var (b, k) in new[] { (btnTabKat, "kat"), (btnTabMarka, "marka"), (btnTabModel, "model") })
        {
            bool akt = k == tab;
            b.BackgroundColor = Color.FromArgb(akt ? "#FFD026" : "#121722");
            b.TextColor = Color.FromArgb(akt ? "#0B0F17" : "#94A3B8");
        }

        btnMarkaFiltre.IsVisible = tab == "model";
        Filtrele();
    }

    private async void BtnMarkaFiltre_Clicked(object? sender, EventArgs e)
    {
        var secenekler = new List<string> { "Tümü" };
        secenekler.AddRange(_markalar.Select(m => m.MarkaAd ?? "").Where(a => !string.IsNullOrWhiteSpace(a)));

        var secim = await GlassModal.SheetAsync(this, "Markaya Göre Filtrele", "İptal", null, secenekler.ToArray());
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        if (secim == "Tümü")
        {
            _filtreMarkaId = 0;
            btnMarkaFiltre.Text = "Marka Filtresi: Tümü ▾";
        }
        else
        {
            var m = _markalar.FirstOrDefault(x => x.MarkaAd == secim);
            _filtreMarkaId = m?.Id ?? 0;
            btnMarkaFiltre.Text = $"Marka: {secim} ▾";
        }
        Filtrele();
    }

    private async void BtnEkle_Clicked(object? sender, EventArgs e)
    {
        if (_aktifTab == "kat")
        {
            var ad = await GlassModal.PromptAsync(this, "Yeni Kategori", "Kategori Adı:", "Kaydet", "İptal");
            if (string.IsNullOrWhiteSpace(ad)) return;
            var (ok, _, err) = await _apiService.PostAsync<object, object>("Stok/KategoriEkle", new { KategoriAd = ad.Trim() });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (_aktifTab == "marka")
        {
            var ad = await GlassModal.PromptAsync(this, "Yeni Marka", "Marka Adı:", "Kaydet", "İptal");
            if (string.IsNullOrWhiteSpace(ad)) return;
            var (ok, _, err) = await _apiService.PostAsync<object, object>("Stok/MarkaEkle", new { MarkaAd = ad.Trim() });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else
        {
            if (_markalar.Count == 0)
            {
                await GlassModal.AlertAsync(this, "Uyarı", "Önce en az bir marka eklemelisiniz.", "Tamam");
                return;
            }

            var seciliMarka = _filtreMarkaId > 0
                ? _markalar.FirstOrDefault(m => m.Id == _filtreMarkaId)?.MarkaAd ?? _markalar[0].MarkaAd ?? ""
                : _markalar[0].MarkaAd ?? "";

            var form = await GlassModal.FormAsync(this, "Yeni Model Ekle", new[]
            {
                new GlassModal.GlassFormField { Key = "marka", Label = "Marka", InitialValue = seciliMarka, Options = _markalar.Select(m => m.MarkaAd ?? "").ToArray() },
                new GlassModal.GlassFormField { Key = "model", Label = "Model Adı", Placeholder = "Örn: Galaxy S24", IsRequired = true }
            }, "Kaydet", "İptal");
            if (form == null) return;

            var marka = _markalar.FirstOrDefault(m => m.MarkaAd == form["marka"]);
            if (marka == null) return;

            var (ok, _, err) = await _apiService.PostAsync<object, object>("Stok/ModelEkle", new
            {
                ModelAd = form["model"],
                MarkaId = marka.Id
            });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void CvListe_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ListeSatir satir) return;
        cvListe.SelectedItem = null;

        bool sil = await GlassModal.ConfirmAsync(this, "Sil", $"'{satir.Baslik}' silinsin mi?", "Sil", "İptal");
        if (!sil) return;

        string endpoint = satir.Tip switch
        {
            "kat" => $"Stok/Kategoriler/{satir.Id}",
            "marka" => $"Stok/Markalar/{satir.Id}",
            _ => $"Stok/Modeller/{satir.Id}"
        };

        var (ok, err) = await _apiService.DeleteAsync(endpoint);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    public sealed class ListeSatir
    {
        public int Id { get; set; }
        public string Baslik { get; set; } = "";
        public string AltBilgi { get; set; } = "";
        public string Tip { get; set; } = "";
        public bool HasAltBilgi => !string.IsNullOrWhiteSpace(AltBilgi);
    }

    public sealed class KategoriDto
    {
        public int Id { get; set; }
        public int ID { get; set; }
        public string KategoriAd { get; set; } = "";
        public string KategoriAdi { get; set; } = "";
        public int EffectiveId => Id > 0 ? Id : ID;
        public string Ad => !string.IsNullOrWhiteSpace(KategoriAd) ? KategoriAd : KategoriAdi;
    }

    public sealed class MarkaDto
    {
        public int Id { get; set; }
        public string? MarkaAd { get; set; }
    }

    public sealed class ModelDto
    {
        public int Id { get; set; }
        public string? ModelAd { get; set; }
        public int MarkaId { get; set; }
    }
}

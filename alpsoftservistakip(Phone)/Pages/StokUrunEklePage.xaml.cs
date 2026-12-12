using System.Globalization;
using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class StokUrunEklePage : ContentPage
{
    private readonly ApiService _apiService;
    private List<KategoriMarkaModelPage.KategoriDto> _kategoriler = new();
    private List<KategoriMarkaModelPage.MarkaDto> _markalar = new();
    private List<KategoriMarkaModelPage.ModelDto> _tumModeller = new();
    private List<StokTedarikciDto> _tedarikciler = new();

    public StokUrunEklePage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await YukleSeceneklerAsync();
    }

    private async Task YukleSeceneklerAsync()
    {
        var (kOk, katlar, _) = await _apiService.GetAsync<List<KategoriMarkaModelPage.KategoriDto>>("Stok/kategoriler");
        if (kOk && katlar != null)
        {
            _kategoriler = katlar;
            var katAdlari = _kategoriler.Select(k => k.Ad).Where(a => !string.IsNullOrWhiteSpace(a)).ToList();
            if (katAdlari.Count == 0) katAdlari.Add("Genel");
            selKategori.ItemsSource = katAdlari;
            selKategori.SelectedItem = katAdlari[0];
        }

        var (mOk, markalar, _) = await _apiService.GetAsync<List<KategoriMarkaModelPage.MarkaDto>>("Stok/markalar");
        if (mOk && markalar != null)
        {
            _markalar = markalar;
            var markaAdlari = _markalar.Select(m => m.MarkaAd ?? "").Where(a => !string.IsNullOrWhiteSpace(a)).ToList();
            selMarka.ItemsSource = markaAdlari;
        }

        var (mdOk, modeller, _) = await _apiService.GetAsync<List<KategoriMarkaModelPage.ModelDto>>("Stok/modeller");
        if (mdOk && modeller != null)
            _tumModeller = modeller;

        var birlesik = new List<StokTedarikciDto>();
        var eklenenler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var (tOk, tedList, _) = await _apiService.GetAsync<List<StokTedarikciDto>>("Stok/Tedarikciler");
        if (tOk && tedList != null)
        {
            foreach (var t in tedList)
            {
                if (string.IsNullOrWhiteSpace(t.TedarikciAdi)) continue;
                var ad = t.TedarikciAdi.Trim();
                if (eklenenler.Add(ad))
                    birlesik.Add(new StokTedarikciDto { TedarikciID = t.TedarikciID, TedarikciAdi = ad });
            }
        }

        var (topOk, topList, _) = await _apiService.GetAsync<List<ToptanciListeDto>>("Toptanci/liste");
        if (topOk && topList != null)
        {
            foreach (var top in topList)
            {
                if (string.IsNullOrWhiteSpace(top.FirmaAdi)) continue;
                var ad = top.FirmaAdi.Trim();
                if (eklenenler.Add(ad))
                    birlesik.Add(new StokTedarikciDto { TedarikciID = 0, TedarikciAdi = ad });
            }
        }

        _tedarikciler = birlesik.OrderBy(x => x.TedarikciAdi, StringComparer.CurrentCultureIgnoreCase).ToList();
        selTedarikci.ItemsSource = _tedarikciler.Select(t => t.TedarikciAdi).ToList();
    }

    private void SelMarka_Changed(object? sender, EventArgs e)
    {
        var seciliMarkaAd = selMarka.SelectedItem?.ToString();
        var marka = _markalar.FirstOrDefault(m => m.MarkaAd == seciliMarkaAd);
        if (marka == null)
        {
            selModel.ItemsSource = Array.Empty<string>();
            selModel.SelectedItem = null;
            return;
        }

        var uygunModeller = _tumModeller
            .Where(md => md.MarkaId == marka.Id)
            .Select(md => md.ModelAd ?? "")
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .ToList();

        selModel.ItemsSource = uygunModeller;
        selModel.SelectedItem = uygunModeller.FirstOrDefault();
    }

    private async void BtnBarkod_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new BarcodeScannerPage(kod =>
        {
            MainThread.BeginInvokeOnMainThread(() => txtBarkod.Text = kod.Trim());
        }));
    }

    private void BtnOtoBarkod_Clicked(object? sender, EventArgs e)
    {
        var rnd = new Random();
        var sb = new System.Text.StringBuilder("869");
        for (int i = 0; i < 9; i++)
            sb.Append(rnd.Next(0, 10));

        string first12 = sb.ToString();
        int sum = 0;
        for (int i = 0; i < 12; i++)
        {
            int digit = first12[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }
        int checkDigit = (10 - (sum % 10)) % 10;
        txtBarkod.Text = first12 + checkDigit.ToString();
    }

    private async void BtnKaydet_Clicked(object? sender, EventArgs e)
    {
        var urunAdi = txtUrunAdi.Text?.Trim();
        if (string.IsNullOrWhiteSpace(urunAdi))
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Ürün adı zorunludur.", "Tamam");
            return;
        }

        if (!int.TryParse(txtStok.Text?.Trim(), out var stok)) stok = 1;
        decimal.TryParse((txtAlis.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var alis);
        decimal.TryParse((txtSatis.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var satis);

        int? tedarikciId = null;
        string tedarikciAdi = string.Empty;
        if (selTedarikci.SelectedIndex >= 0 && selTedarikci.SelectedIndex < _tedarikciler.Count)
        {
            var ted = _tedarikciler[selTedarikci.SelectedIndex];
            if (ted.TedarikciID > 0) tedarikciId = ted.TedarikciID;
            tedarikciAdi = ted.TedarikciAdi;
        }

        var dto = new StokUrunKaydetDto
        {
            UrunAdi = urunAdi,
            Barkod = txtBarkod.Text?.Trim() ?? "",
            Kategori = string.IsNullOrWhiteSpace(selKategori.SelectedItem?.ToString()) ? "Genel" : selKategori.SelectedItem!.ToString()!,
            Marka = selMarka.SelectedItem?.ToString() ?? "",
            Model = selModel.SelectedItem?.ToString() ?? "",
            MevcutStok = stok,
            AlisFiyati = alis,
            SatisFiyati = satis,
            ToptanciID = tedarikciId,
            ToptanciAdi = tedarikciAdi
        };

        var (ok, _, err) = await _apiService.PostAsync<StokUrunKaydetDto, object>("Stok/urun-kaydet", dto);
        if (ok)
        {
            await GlassModal.AlertAsync(this, "Başarılı", "Stok ürünü kaydedildi.", "Tamam");
            await Navigation.PopAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }
}

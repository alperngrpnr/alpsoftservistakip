using System.Globalization;
using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class MalAlimPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly int _preselectUrunId;
    private List<StokUrunListeDto> _urunler = new();
    private List<StokTedarikciDto> _tedarikciler = new();
    private List<ToptanciListeDto> _toptancilar = new();
    private decimal _usdKur = 38.50m;
    private bool _yuklendi;

    public MalAlimPage(ApiService apiService, int preselectUrunId = 0)
    {
        InitializeComponent();
        _apiService = apiService;
        _preselectUrunId = preselectUrunId;
        pckOdemeDurumu.SelectedIndex = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_yuklendi) return;
        _yuklendi = true;
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        var urunTask = _apiService.GetAsync<List<StokUrunListeDto>>("Stok/Listele");
        var tedTask = _apiService.GetAsync<List<StokTedarikciDto>>("Stok/Tedarikciler");
        var topTask = _apiService.GetAsync<List<ToptanciListeDto>>("Toptanci/liste");
        var kurTask = DovizKuruService.GetGuncelKurlarAsync();

        await Task.WhenAll(urunTask, tedTask, topTask, kurTask);

        var kurlar = kurTask.Result;
        if (kurlar != null && kurlar.UsdSatis > 0)
            _usdKur = kurlar.UsdSatis;
        lblKurBilgi.Text = $"Kur: {_usdKur:N2} ₺";

        var (uOk, uList, _) = urunTask.Result;
        if (uOk && uList != null)
        {
            _urunler = uList.OrderBy(x => x.UrunAdi).ToList();
            pckUrun.ItemsSource = _urunler.Select(u => $"{u.UrunAdi} ({u.MevcutStok} ad.)").ToList();
            if (_preselectUrunId > 0)
            {
                int idx = _urunler.FindIndex(u => u.UrunID == _preselectUrunId);
                if (idx >= 0) pckUrun.SelectedIndex = idx;
            }
        }

        // Hem Stok Tedarikçilerini hem Toptancı Yönetimi kayıtlarını birleştir
        var birlesik = new List<StokTedarikciDto>();
        var eklenenler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var (tOk, tedList, _) = tedTask.Result;
        if (tOk && tedList != null)
        {
            foreach (var t in tedList)
            {
                if (string.IsNullOrWhiteSpace(t.TedarikciAdi)) continue;
                var ad = t.TedarikciAdi.Trim();
                if (eklenenler.Add(ad))
                    birlesik.Add(new StokTedarikciDto { TedarikciID = t.TedarikciID, TedarikciAdi = ad, Telefon = t.Telefon });
            }
        }

        var (topOk, topList, _) = topTask.Result;
        _toptancilar = topOk && topList != null ? topList : new();
        if (topOk && topList != null)
        {
            foreach (var top in topList)
            {
                if (string.IsNullOrWhiteSpace(top.FirmaAdi)) continue;
                var ad = top.FirmaAdi.Trim();
                if (eklenenler.Add(ad))
                    birlesik.Add(new StokTedarikciDto { TedarikciID = 0, TedarikciAdi = ad, Telefon = top.Telefon });
            }
        }

        _tedarikciler = birlesik.OrderBy(x => x.TedarikciAdi, StringComparer.CurrentCultureIgnoreCase).ToList();
        var secenekler = _tedarikciler.Select(x => x.TedarikciAdi).ToList();
        secenekler.Add("+ Yeni Tedarikçi Yaz");
        pckTedarikci.ItemsSource = secenekler;
        if (_tedarikciler.Count == 0)
        {
            pckTedarikci.SelectedIndex = 0;
            pnlYeniTedarikci.IsVisible = true;
        }
    }

    private void PckUrun_Changed(object? sender, EventArgs e)
    {
        if (pckUrun.SelectedIndex < 0 || pckUrun.SelectedIndex >= _urunler.Count) return;
        var u = _urunler[pckUrun.SelectedIndex];
        lblUrunBilgi.Text = $"Mevcut Stok: {u.MevcutStok} Adet · Son Alış: ${u.AlisFiyati:N2}";
        txtAlisUsd.Text = u.AlisFiyati.ToString("0.##", CultureInfo.InvariantCulture);
        txtSatisUsd.Text = u.SatisFiyati.ToString("0.##", CultureInfo.InvariantCulture);

        if (!string.IsNullOrWhiteSpace(u.ToptanciAdi))
        {
            int tIdx = _tedarikciler.FindIndex(t => string.Equals(t.TedarikciAdi, u.ToptanciAdi.Trim(), StringComparison.OrdinalIgnoreCase));
            if (tIdx >= 0) pckTedarikci.SelectedIndex = tIdx;
        }
        HesaplaToplam();
    }

    private void PckTedarikci_Changed(object? sender, EventArgs e)
    {
        bool yeniMod = pckTedarikci.SelectedItem?.ToString() == "+ Yeni Tedarikçi Yaz";
        pnlYeniTedarikci.IsVisible = yeniMod;
    }

    private void BtnYeniTedarikci_Clicked(object? sender, EventArgs e)
    {
        pnlYeniTedarikci.IsVisible = true;
        pckTedarikci.SelectedItem = "+ Yeni Tedarikçi Yaz";
        txtYeniTedarikci.Focus();
    }

    private void PckOdemeDurumu_Changed(object? sender, EventArgs e)
    {
        pnlOdenen.IsVisible = pckOdemeDurumu.SelectedItem?.ToString() == "Kısmi Ödeme";
    }

    private void Hesapla_TextChanged(object? sender, TextChangedEventArgs e) => HesaplaToplam();

    private void HesaplaToplam()
    {
        if (!int.TryParse(txtAdet.Text?.Trim(), out var adet) || adet < 0) adet = 0;
        decimal.TryParse((txtAlisUsd.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var birim);
        decimal toplamUsd = Math.Round(adet * birim, 2);
        decimal toplamTl = Math.Round(toplamUsd * _usdKur, 2);
        lblToplam.Text = $"${toplamUsd:N2} (~{toplamTl:N2} ₺)";
    }

    private async void BtnBarkod_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new BarcodeScannerPage(kod =>
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                var k = kod.Trim();
                int idx = _urunler.FindIndex(u =>
                    string.Equals(u.Barkod?.Trim(), k, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(u.UrunKodu?.Trim(), k, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                    pckUrun.SelectedIndex = idx;
                else
                    await GlassModal.AlertAsync(this, "Bulunamadı", $"'{k}' barkodlu ürün bulunamadı.", "Tamam");
            });
        }));
    }

    private async void BtnKaydet_Clicked(object? sender, EventArgs e)
    {
        if (pckUrun.SelectedIndex < 0 || pckUrun.SelectedIndex >= _urunler.Count)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Lütfen ürün seçin.", "Tamam");
            return;
        }
        var urun = _urunler[pckUrun.SelectedIndex];

        if (!int.TryParse(txtAdet.Text?.Trim(), out var adet) || adet <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir adet girin.", "Tamam");
            return;
        }

        if (!decimal.TryParse((txtAlisUsd.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var birimAlis) || birimAlis < 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir birim alış fiyatı ($) girin.", "Tamam");
            return;
        }

        decimal? yeniSatis = null;
        if (decimal.TryParse((txtSatisUsd.Text ?? "").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var sFiyat) && sFiyat >= 0)
            yeniSatis = sFiyat;

        int? tedarikciId = null;
        string tedarikciAdi = string.Empty;
        if (pnlYeniTedarikci.IsVisible)
        {
            tedarikciAdi = txtYeniTedarikci.Text?.Trim() ?? string.Empty;
        }
        else if (pckTedarikci.SelectedIndex >= 0 && pckTedarikci.SelectedIndex < _tedarikciler.Count)
        {
            var t = _tedarikciler[pckTedarikci.SelectedIndex];
            if (t.TedarikciID > 0) tedarikciId = t.TedarikciID;
            tedarikciAdi = t.TedarikciAdi;
        }

        string odemeDurumu = pckOdemeDurumu.SelectedItem?.ToString() ?? "Peşin Ödendi";
        decimal toplam = Math.Round(adet * birimAlis, 2);
        decimal odenen = odemeDurumu == "Açık Hesap" ? 0m : toplam;
        if (odemeDurumu == "Kısmi Ödeme")
        {
            decimal.TryParse((txtOdenenUsd.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out odenen);
            odenen = Math.Clamp(odenen, 0m, toplam);
        }

        var dto = new StokMalAlimDto
        {
            UrunID = urun.UrunID,
            Adet = adet,
            BirimAlisFiyati = birimAlis,
            YeniSatisFiyati = yeniSatis,
            ToptanciID = tedarikciId,
            ToptanciAdi = tedarikciAdi,
            OdemeDurumu = odemeDurumu,
            ToptanciHesabinaIsle = false,
            OdenenTutar = odenen,
            BranchID = AppSession.ActiveBranchId > 0 ? AppSession.ActiveBranchId : null,
            Aciklama = txtNot.Text?.Trim() ?? string.Empty
        };

        btnKaydet.IsEnabled = false;
        try
        {
            var (ok, _, err) = await _apiService.PostAsync<StokMalAlimDto, object>("Stok/MalAlimGirisi", dto);
            if (ok)
            {
                if (!string.IsNullOrWhiteSpace(tedarikciAdi))
                {
                    var eslesenTop = _toptancilar.FirstOrDefault(x =>
                        string.Equals(x.FirmaAdi?.Trim(), tedarikciAdi.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (eslesenTop != null && eslesenTop.ID > 0)
                    {
                        await _apiService.PostAsync<object, object>("Toptanci/parca-alimi-ekle", new
                        {
                            ToptanciID = eslesenTop.ID,
                            ParcaAdi = urun.UrunAdi,
                            Adet = adet,
                            BirimFiyati = birimAlis,
                            OdenenTutar = odenen,
                            Aciklama = string.IsNullOrWhiteSpace(dto.Aciklama)
                                ? "Stok Mal Alımı"
                                : $"Stok Mal Alımı - {dto.Aciklama}"
                        });
                    }
                }

                await GlassModal.AlertAsync(this, "Başarılı", $"{urun.UrunAdi} için +{adet} adet mal alımı kaydedildi.", "Tamam");
                await Navigation.PopAsync();
            }
            else
            {
                await GlassModal.AlertAsync(this, "Hata", string.IsNullOrWhiteSpace(err) ? "Mal alımı kaydedilemedi." : err, "Tamam");
            }
        }
        finally
        {
            btnKaydet.IsEnabled = true;
        }
    }
}

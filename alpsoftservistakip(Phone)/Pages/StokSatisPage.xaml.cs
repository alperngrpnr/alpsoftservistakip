using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class StokSatisPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<StokUrunListeDto> _urunler = new();
    private readonly List<SatisKalemDto> _sepet = new();
    private CariListeDto? _seciliCari;

    private bool _openHistory;

    public StokSatisPage(ApiService apiService) : this(apiService, false) { }

    public StokSatisPage(ApiService apiService, bool openHistory)
    {
        InitializeComponent();
        _apiService = apiService;
        _openHistory = openHistory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_openHistory)
        {
            _openHistory = false;
            BtnTabGecmis_Clicked(null, EventArgs.Empty);
        }
        else
        {
            await YukleUrunlerAsync();
        }
    }

    private async Task YukleUrunlerAsync()
    {
        var (ok, liste, _) = await _apiService.GetAsync<List<StokUrunListeDto>>("Stok/Listele");
        if (ok && liste != null)
        {
            _urunler = liste.Where(x => x.MevcutStok > 0).ToList();
            Filtrele();
        }
    }

    private async Task YukleGecmisAsync()
    {
        pnlGecmis.IsRefreshing = true;
        try
        {
            var filtre = new { Baslangic = DateTime.Today.AddDays(-30), Bitis = DateTime.Today.AddDays(1) };
            var (ok, liste, _) = await _apiService.PostAsync<object, List<SatisListeDto>>("Satis/Listele", filtre);
            if (ok && liste != null)
                cvGecmis.ItemsSource = liste.OrderByDescending(x => x.Tarih).ToList();
        }
        finally
        {
            pnlGecmis.IsRefreshing = false;
        }
    }

    private void Filtrele()
    {
        var q = txtUrunAra.Text?.Trim().ToLowerInvariant();
        cvUrunler.ItemsSource = string.IsNullOrWhiteSpace(q)
            ? _urunler
            : _urunler.Where(x => (x.UrunAdi ?? "").ToLowerInvariant().Contains(q) || (x.Barkod ?? "").ToLowerInvariant().Contains(q)).ToList();
    }

    private void TxtUrunAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();

    private async void BtnBarkodTara_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new BarcodeScannerPage(kod =>
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                var temiz = kod.Trim();
                var secili = _urunler.FirstOrDefault(x =>
                    string.Equals(x.Barkod?.Trim(), temiz, StringComparison.OrdinalIgnoreCase));

                if (secili != null)
                {
                    SepeteEkle(secili);
                    await GlassModal.AlertAsync(this, "Barkod Okundu", $"{secili.UrunAdi} sepete eklendi.", "Tamam");
                }
                else
                {
                    txtUrunAra.Text = temiz;
                    await GlassModal.AlertAsync(this, "Ürün Bulunamadı", $"'{temiz}' barkodlu ürün stokta bulunamadı.", "Tamam");
                }
            });
        }));
    }

    private void SepeteEkle(StokUrunListeDto secili)
    {
        var mevcut = _sepet.FirstOrDefault(x => x.UrunId == secili.UrunID);
        if (mevcut != null)
            mevcut.Miktar += 1;
        else
            _sepet.Add(new SatisKalemDto
            {
                UrunId = secili.UrunID,
                UrunAdi = secili.UrunAdi,
                Miktar = 1,
                BirimSatisFiyati = secili.SatisFiyati
            });

        GuncelleSepet();
    }

    private void CvUrunler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not StokUrunListeDto secili) return;
        cvUrunler.SelectedItem = null;
        SepeteEkle(secili);
    }

    private void GuncelleSepet()
    {
        lblSepetOzet.Text = $"Sepet: {_sepet.Sum(x => x.Miktar):0} adet";
        lblSepetToplam.Text = $"{_sepet.Sum(x => x.Toplam):N2} ₺";
    }

    private async void BtnCariSec_Clicked(object? sender, EventArgs e)
    {
        if (_seciliCari != null)
        {
            bool degistir = await GlassModal.ConfirmAsync(this, "Cari Seçimi",
                $"Seçili cari: {_seciliCari.AdSoyadUnvan}\nCariyi değiştirmek veya kaldırmak ister misiniz?",
                "Cari Değiştir", "Cariyi Kaldır");
            if (!degistir)
            {
                _seciliCari = null;
                GuncelleCariUi();
                return;
            }
        }

        var secilen = await SecCariAsync();
        if (secilen != null)
        {
            _seciliCari = secilen;
            GuncelleCariUi();
        }
    }

    private async Task<CariListeDto?> SecCariAsync()
    {
        var (cOk, cariler, _) = await _apiService.GetAsync<List<CariListeDto>>("Cariler");
        if (!cOk || cariler == null || cariler.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Cari Bulunamadı", "Cari satış için önce bir cari müşteri eklemelisiniz.", "Tamam");
            return null;
        }
        var secenekler = cariler.Take(40).Select(c => $"{c.AdSoyadUnvan} ({c.Telefon})").ToArray();
        var secilenAd = await GlassModal.SheetAsync(this, "Cari Seçin", "İptal", null, secenekler);
        if (string.IsNullOrWhiteSpace(secilenAd) || secilenAd == "İptal") return null;
        int idx = Array.IndexOf(secenekler, secilenAd);
        return idx >= 0 ? cariler[idx] : null;
    }

    private void GuncelleCariUi()
    {
        if (_seciliCari == null)
        {
            lblSeciliCari.Text = "Müşteri Seçilmedi (Peşin Satış)";
            lblSeciliCari.TextColor = Color.FromArgb("#CBD5E1");
            btnCariSecTemizle.Text = "Cari Seç";
        }
        else
        {
            lblSeciliCari.Text = $"{_seciliCari.AdSoyadUnvan} (Carisine İşlenecek)";
            lblSeciliCari.TextColor = Color.FromArgb("#FFD026");
            btnCariSecTemizle.Text = "Değiştir";
        }
    }

    private async void BtnSatisTamamla_Clicked(object? sender, EventArgs e)
    {
        if (_sepet.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Sepetiniz boş.", "Tamam");
            return;
        }

        CariListeDto? seciliCari = _seciliCari;
        string odeme;
        decimal? kasaTutarTl = null;

        if (seciliCari != null)
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Cari Satış Onayı",
                $"Toplam {_sepet.Sum(x => x.Toplam):N2} ₺ tutarındaki satış '{seciliCari.AdSoyadUnvan}' carisine borç olarak işlenecek (kasaya ödeme alındığında girer). Onaylıyor musunuz?",
                "Satışı Onayla", "İptal");
            if (!onay) return;
            odeme = "Veresiye";
            kasaTutarTl = 0m;
        }
        else
        {
            odeme = await GlassModal.SheetAsync(this, "Ödeme Yöntemi", "İptal", null, "Nakit", "Kredi Kartı", "Havale / EFT", "Veresiye (Cari)");
            if (string.IsNullOrWhiteSpace(odeme) || odeme == "İptal") return;

            if (odeme.StartsWith("Veresiye"))
            {
                odeme = "Veresiye";
                seciliCari = await SecCariAsync();
                if (seciliCari == null) return;
                kasaTutarTl = 0m;
            }
        }

        var dto = new SatisTamamlaDto
        {
            MusteriId = seciliCari?.CariID,
            OdemeTuru = odeme,
            Aciklama = seciliCari != null ? $"Mobil Cari Satış ({seciliCari.AdSoyadUnvan})" : "Mobil Hızlı Satış",
            KasaTutarTl = kasaTutarTl,
            BranchId = AppSession.ActiveBranchId > 0 ? AppSession.ActiveBranchId : null,
            Kalemler = _sepet.ToList()
        };

        var kalemlerKopya = _sepet.ToList();
        var toplam = _sepet.Sum(x => x.Toplam);
        var (ok, _, err) = await _apiService.PostAsync<SatisTamamlaDto, object>("Satis/Tamamla", dto);
        if (ok)
        {
            if (seciliCari != null && seciliCari.CariID > 0 && toplam > 0)
            {
                await _apiService.PostAsync<CariHareketEkleDto, object>("Cariler/hareket", new CariHareketEkleDto
                {
                    CariID = seciliCari.CariID,
                    IslemTipi = "Borc",
                    Tutar = toplam,
                    OdemeTuru = odeme,
                    Aciklama = $"Mobil Satış ({string.Join(", ", kalemlerKopya.Select(k => $"{k.UrunAdi} x{k.Miktar:0}"))})",
                    VadeTarihi = DateTime.Today.AddDays(15)
                });
            }

            _sepet.Clear();
            _seciliCari = null;
            GuncelleSepet();
            GuncelleCariUi();
            bool fisAc = await GlassModal.ConfirmAsync(this, "Satış Tamamlandı", "Müşteriye göndermek için satış fişini görüntülemek ister misiniz?", "Fişi Aç / Paylaş", "Tamam");
            await YukleUrunlerAsync();
            if (fisAc)
            {
                var fis = new FisBelgeModel
                {
                    BelgeTipi = "SATIŞ FİŞİ",
                    BelgeNo = $"STS-{DateTime.Now:HHmmss}",
                    Tarih = DateTime.Now,
                    MusteriAdi = seciliCari?.AdSoyadUnvan ?? "Perakende Müşteri",
                    OdemeBilgisi = $"Ödeme: {odeme}",
                    ToplamBaslik = "GENEL TOPLAM",
                    ToplamTutar = $"{toplam:N2} ₺",
                    Kalemler = kalemlerKopya.Select(k => new FisKalem
                    {
                        Baslik = k.UrunAdi,
                        AltBilgi = $"{k.Miktar:0} adet × {k.BirimSatisFiyati:N2} ₺",
                        SagDeger = $"{k.Toplam:N2} ₺"
                    }).ToList()
                };
                await Navigation.PushAsync(new FisOnizlemePage(fis));
            }
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private void BtnTabSatis_Clicked(object? sender, EventArgs e)
    {
        pnlSatis.IsVisible = true;
        pnlGecmis.IsVisible = false;
        btnTabSatis.BackgroundColor = Color.FromArgb("#FFD026");
        btnTabSatis.TextColor = Color.FromArgb("#0B0F17");
        btnTabGecmis.BackgroundColor = Color.FromArgb("#121722");
        btnTabGecmis.TextColor = Color.FromArgb("#94A3B8");
    }

    private async void BtnTabGecmis_Clicked(object? sender, EventArgs e)
    {
        pnlSatis.IsVisible = false;
        pnlGecmis.IsVisible = true;
        btnTabGecmis.BackgroundColor = Color.FromArgb("#FFD026");
        btnTabGecmis.TextColor = Color.FromArgb("#0B0F17");
        btnTabSatis.BackgroundColor = Color.FromArgb("#121722");
        btnTabSatis.TextColor = Color.FromArgb("#94A3B8");
        await YukleGecmisAsync();
    }

    private void BtnSepetTemizle_Clicked(object? sender, EventArgs e)
    {
        _sepet.Clear();
        GuncelleSepet();
    }

    private async void CvGecmis_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not SatisListeDto secili) return;
        cvGecmis.SelectedItem = null;

        var secim = secili.IadeEdildi
            ? await GlassModal.SheetAsync(this, $"{secili.UrunAdi} ({secili.ToplamStr})", "Kapat", null, "Fişi Görüntüle / Paylaş")
            : await GlassModal.SheetAsync(this, $"{secili.UrunAdi} ({secili.ToplamStr})", "Kapat", "Satışı İade Al", "Fişi Görüntüle / Paylaş");

        if (secim == "Fişi Görüntüle / Paylaş")
        {
            var fis = new FisBelgeModel
            {
                BelgeTipi = secili.IadeEdildi ? "İADE EDİLMİŞ SATIŞ FİŞİ" : "SATIŞ FİŞİ",
                BelgeNo = $"STS-{(secili.SatisId > 0 ? secili.SatisId : secili.Id):D5}",
                Tarih = secili.Tarih,
                MusteriAdi = string.IsNullOrWhiteSpace(secili.CariAdi) ? "Perakende Müşteri" : secili.CariAdi,
                OdemeBilgisi = string.IsNullOrWhiteSpace(secili.OdemeSekli) ? "Nakit" : $"Ödeme: {secili.OdemeSekli}",
                ToplamBaslik = "SATIŞ TOPLAMI",
                ToplamTutar = secili.ToplamStr,
                Kalemler = new List<FisKalem>
                {
                    new() { Baslik = secili.UrunAdi, AltBilgi = $"{secili.Miktar:0.##} adet · Birim: {secili.BirimSatisFiyati:N2} ₺", SagDeger = secili.ToplamStr }
                }
            };
            await Navigation.PushAsync(new FisOnizlemePage(fis));
            return;
        }

        if (secim != "Satışı İade Al") return;

        var neden = await GlassModal.PromptAsync(this, "İade Nedeni", "İade nedeni (opsiyonel):", "Onayla", "İptal") ?? "Müşteri İadesi";
        var (ok, _, err) = await _apiService.PostAsync<object, object>($"Satis/IadeAl/{secili.Id}", new { IadeNedeni = neden });
        if (ok)
        {
            await GlassModal.AlertAsync(this, "Başarılı", "Satış iade alındı.", "Tamam");
            await YukleGecmisAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void PnlGecmis_Refreshing(object? sender, EventArgs e) => await YukleGecmisAsync();
}

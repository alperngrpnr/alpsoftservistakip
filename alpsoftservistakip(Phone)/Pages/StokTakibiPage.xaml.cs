using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class StokTakibiPage : ContentPage
{
    private readonly ApiService _apiService;
    private List<StokUrunListeDto> _tumUrunler = new();
    private List<StokMalAlimKayitDto> _tumAlimlar = new();
    private string _filtre = "Tum";
    private string _anaTab = "stok";

    public StokTakibiPage(ApiService apiService)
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
            if (_anaTab == "stok")
            {
                var (ok, liste, err) = await _apiService.GetAsync<List<StokUrunListeDto>>("Stok/Listele");
                if (ok && liste != null)
                {
                    _tumUrunler = liste;
                    Filtrele();
                }
                else if (!string.IsNullOrWhiteSpace(err))
                {
                    await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
                }
            }
            else
            {
                var (ok, liste, err) = await _apiService.GetAsync<List<StokMalAlimKayitDto>>("Stok/MalAlimlari");
                if (ok && liste != null)
                {
                    _tumAlimlar = liste.OrderByDescending(x => x.AlimTarihi).ToList();
                    Filtrele();
                }
                else if (!string.IsNullOrWhiteSpace(err))
                {
                    await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
                }
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private void Filtrele()
    {
        var q = txtAra.Text?.Trim().ToLowerInvariant() ?? "";

        if (_anaTab == "stok")
        {
            IEnumerable<StokUrunListeDto> kaynak = _tumUrunler;
            if (_filtre == "Kritik") kaynak = kaynak.Where(x => x.IsKritik);
            else if (_filtre == "Stokta") kaynak = kaynak.Where(x => x.MevcutStok > 0);

            if (!string.IsNullOrWhiteSpace(q))
            {
                kaynak = kaynak.Where(x =>
                    (x.UrunAdi ?? "").ToLowerInvariant().Contains(q) ||
                    (x.Barkod ?? "").ToLowerInvariant().Contains(q) ||
                    (x.Marka ?? "").ToLowerInvariant().Contains(q) ||
                    (x.Model ?? "").ToLowerInvariant().Contains(q) ||
                    (x.ToptanciAdi ?? "").ToLowerInvariant().Contains(q));
            }

            cvStok.ItemsSource = kaynak.ToList();
        }
        else
        {
            IEnumerable<StokMalAlimKayitDto> kaynak = _tumAlimlar;
            if (!string.IsNullOrWhiteSpace(q))
            {
                kaynak = kaynak.Where(x =>
                    (x.UrunAdi ?? "").ToLowerInvariant().Contains(q) ||
                    (x.TedarikciAdi ?? "").ToLowerInvariant().Contains(q) ||
                    (x.Barkod ?? "").ToLowerInvariant().Contains(q) ||
                    (x.Aciklama ?? "").ToLowerInvariant().Contains(q));
            }

            cvAlimlar.ItemsSource = kaynak.ToList();
        }
    }

    private async void BtnAnaTab_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string tab) return;
        _anaTab = tab;

        bool stok = tab == "stok";
        btnTabStok.BackgroundColor = Color.FromArgb(stok ? "#FFD026" : "#121722");
        btnTabStok.TextColor = Color.FromArgb(stok ? "#0B0F17" : "#94A3B8");
        btnTabAlimlar.BackgroundColor = Color.FromArgb(!stok ? "#FFD026" : "#121722");
        btnTabAlimlar.TextColor = Color.FromArgb(!stok ? "#0B0F17" : "#94A3B8");

        pnlStokFiltre.IsVisible = stok;
        cvStok.IsVisible = stok;
        cvAlimlar.IsVisible = !stok;

        await YukleAsync();
    }

    private void TxtAra_TextChanged(object? sender, TextChangedEventArgs e) => Filtrele();

    private async void BtnBarkodTara_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new BarcodeScannerPage(kod =>
        {
            MainThread.BeginInvokeOnMainThread(() => txtAra.Text = kod.Trim());
        }));
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private void BtnFiltre_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string mod) return;
        _filtre = mod;
        foreach (var (b, idleColor) in new[] { (btnTum, "#94A3B8"), (btnStokta, "#10B981"), (btnKritik, "#F59E0B") })
        {
            bool aktif = b == btn;
            b.BackgroundColor = Color.FromArgb(aktif ? "#FFD026" : "#121722");
            b.TextColor = Color.FromArgb(aktif ? "#0B0F17" : idleColor);
        }
        Filtrele();
    }

    private async void BtnMalAlim_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new MalAlimPage(_apiService));

    private async void BtnSatis_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new StokSatisPage(_apiService));

    private async void BtnSatisGecmisi_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new StokSatisPage(_apiService, openHistory: true));

    private async void BtnKategoriler_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new KategoriMarkaModelPage(_apiService));

    private async void CvAlimlar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not StokMalAlimKayitDto kayit) return;
        cvAlimlar.SelectedItem = null;

        string detay = $"Ürün: {kayit.UrunAdi}\n" +
                       $"Tedarikçi: {kayit.TedarikciGoster}\n" +
                       $"Miktar: {kayit.Adet} Adet × ${kayit.BirimAlisFiyati:N2}\n" +
                       $"Toplam: ${kayit.ToplamTutar:N2}\n" +
                       $"Durum: {kayit.OdemeDurumu} (Kalan: ${kayit.KalanBorc:N2})\n" +
                       $"Tarih: {kayit.TarihStr}" +
                       (string.IsNullOrWhiteSpace(kayit.Aciklama) ? "" : $"\nNot: {kayit.Aciklama}");

        if (kayit.BorcVarMi)
        {
            bool ode = await GlassModal.ConfirmAsync(this, "Mal Alım Detayı", detay, "Borcu Ödendi İşaretle", "Kapat");
            if (ode)
            {
                var (ok, _, err) = await _apiService.PostAsync<object, object>($"Stok/MalAlimBorcKapat/{kayit.AlimID}", new { });
                if (ok) await YukleAsync();
                else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            }
        }
        else
        {
            await GlassModal.AlertAsync(this, "Mal Alım Detayı", detay, "Tamam");
        }
    }

    private async void CvStok_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not StokUrunListeDto urun) return;
        cvStok.SelectedItem = null;

        var secim = await GlassModal.SheetAsync(this,
            $"{urun.UrunAdi} ({urun.StokStr} · {urun.FiyatStr})",
            "İptal",
            "🗑️ Ürünü Sil",
            "📥 Mal Alımı Yap",
            "➕ Stok +1 Artır",
            "➖ Stok -1 Azalt",
            "✏️ Fiyat / Stok Düzenle",
            "🚚 Şubeye Transfer Et");

        if (secim == "📥 Mal Alımı Yap")
        {
            await Navigation.PushAsync(new MalAlimPage(_apiService, urun.UrunID));
        }
        else if (secim == "➕ Stok +1 Artır")
        {
            await GuncelleUrunAsync(urun, urun.MevcutStok + 1, urun.SatisFiyati);
        }
        else if (secim == "➖ Stok -1 Azalt")
        {
            await GuncelleUrunAsync(urun, Math.Max(0, urun.MevcutStok - 1), urun.SatisFiyati);
        }
        else if (secim == "✏️ Fiyat / Stok Düzenle")
        {
            var form = await GlassModal.FormAsync(this, "Stok & Fiyat Düzenle", new[]
            {
                new GlassModal.GlassFormField { Key = "stok", Label = "Yeni Stok Adedi", InitialValue = urun.MevcutStok.ToString(), Keyboard = Keyboard.Numeric, IsRequired = true },
                new GlassModal.GlassFormField { Key = "fiyat", Label = "Yeni Satış Fiyatı (₺)", InitialValue = urun.SatisFiyati.ToString("0.##", CultureInfo.InvariantCulture), Keyboard = Keyboard.Numeric, IsRequired = true }
            }, "Kaydet", "İptal");
            if (form == null) return;
            if (!int.TryParse(form["stok"], out var yeniStok)) return;
            if (!decimal.TryParse(form["fiyat"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var yeniFiyat)) return;
            await GuncelleUrunAsync(urun, yeniStok, yeniFiyat);
        }
        else if (secim == "🚚 Şubeye Transfer Et")
        {
            var (bOk, subeler, _) = await _apiService.GetBranchesAsync();
            if (!bOk || subeler.Count < 2)
            {
                await GlassModal.AlertAsync(this, "Bilgi", "Transfer için en az 2 şube gereklidir.", "Tamam");
                return;
            }
            var hedefAd = await GlassModal.SheetAsync(this, "Hedef Şube", "İptal", null, subeler.Select(s => s.DisplayName).ToArray());
            var hedef = subeler.FirstOrDefault(s => s.DisplayName == hedefAd);
            if (hedef == null) return;
            var adetStr = await GlassModal.PromptAsync(this, "Transfer Adedi", "Kaç adet transfer edilsin?", "Gönder", "İptal", initialValue: "1", keyboard: Keyboard.Numeric);
            if (!int.TryParse(adetStr, out var adet) || adet <= 0) return;

            var (tOk, _, tErr) = await _apiService.PostAsync<object, object>("Branch/transfer", new
            {
                SourceBranchId = AppSession.ActiveBranchId,
                TargetBranchId = hedef.BranchId,
                ProductId = urun.UrunID,
                Quantity = adet,
                Note = "Mobil Transfer"
            });
            if (tOk) { await GlassModal.AlertAsync(this, "Başarılı", "Transfer gönderildi.", "Tamam"); await YukleAsync(); }
            else await GlassModal.AlertAsync(this, "Hata", tErr, "Tamam");
        }
        else if (secim == "🗑️ Ürünü Sil")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Ürünü Sil", $"{urun.UrunAdi} silinsin mi?", "Sil", "İptal");
            if (!onay) return;
            var (ok, err) = await _apiService.DeleteAsync($"Stok/urun-sil/{urun.UrunID}");
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async Task GuncelleUrunAsync(StokUrunListeDto urun, int yeniStok, decimal yeniFiyat)
    {
        var dto = new StokUrunKaydetDto
        {
            UrunID = urun.UrunID,
            UrunAdi = urun.UrunAdi,
            Barkod = urun.Barkod,
            Marka = urun.Marka,
            Model = urun.Model,
            Kategori = string.IsNullOrWhiteSpace(urun.Kategori) ? "Genel" : urun.Kategori,
            MevcutStok = yeniStok,
            AlisFiyati = urun.AlisFiyati,
            SatisFiyati = yeniFiyat,
            KritikStokSeviyesi = urun.KritikStokSeviyesi,
            ToptanciID = urun.ToptanciID,
            ToptanciAdi = urun.ToptanciAdi
        };
        var (ok, _, err) = await _apiService.PostAsync<StokUrunKaydetDto, object>("Stok/urun-kaydet", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void BtnUrunEkle_Clicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new StokUrunEklePage(_apiService));
}

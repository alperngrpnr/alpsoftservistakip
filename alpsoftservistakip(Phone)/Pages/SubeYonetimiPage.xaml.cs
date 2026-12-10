using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class SubeYonetimiPage : ContentPage
{
    private readonly ApiService _apiService;
    private string _aktifTab = "subeler";
    private List<SubeOzetItem> _subeler = new();
    private int _seciliStokBranchId = 0;

    public SubeYonetimiPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        lblAktifSube.Text = AppSession.ActiveBranchName;
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        refreshView.IsRefreshing = true;
        try
        {
            var (ok, subeler, err) = await _apiService.GetAsync<List<SubeOzetItem>>("Branch/summary");
            if (ok && subeler != null)
            {
                _subeler = subeler;
                cvSubeler.ItemsSource = _subeler;
                if (_seciliStokBranchId == 0 && _subeler.Count > 0)
                {
                    var aktif = _subeler.FirstOrDefault(s => s.BranchId == AppSession.ActiveBranchId) ?? _subeler[0];
                    _seciliStokBranchId = aktif.BranchId;
                    btnStokSubeSec.Text = $"{aktif.BranchName} ▾";
                }
            }
            else if (!string.IsNullOrWhiteSpace(err))
            {
                await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
            }

            if (_aktifTab == "stoklar" && _seciliStokBranchId > 0)
            {
                var (sOk, stoklar, _) = await _apiService.GetAsync<List<SubeStokItem>>($"Branch/stocks?branchId={_seciliStokBranchId}");
                if (sOk) cvStoklar.ItemsSource = stoklar;
            }
            else if (_aktifTab == "transferler")
            {
                var (tOk, transferler, _) = await _apiService.GetAsync<List<SubeTransferItem>>("Branch/transfers?limit=50");
                if (tOk) cvTransferler.ItemsSource = transferler;
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void BtnTab_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string tab) return;
        _aktifTab = tab;

        foreach (var (b, key) in new[] { (btnTabSubeler, "subeler"), (btnTabStoklar, "stoklar"), (btnTabTransferler, "transferler") })
        {
            bool akt = key == tab;
            b.BackgroundColor = Color.FromArgb(akt ? "#FFD026" : "#121722");
            b.TextColor = Color.FromArgb(akt ? "#0B0F17" : "#94A3B8");
        }

        cvSubeler.IsVisible = tab == "subeler";
        pnlStoklar.IsVisible = tab == "stoklar";
        cvTransferler.IsVisible = tab == "transferler";

        await YukleAsync();
    }

    private async void BtnStokSubeSec_Clicked(object? sender, EventArgs e)
    {
        if (_subeler.Count == 0) return;
        var secim = await GlassModal.SheetAsync(this, "Şube Seçin", "İptal", null, _subeler.Select(s => s.BranchName).ToArray());
        var sube = _subeler.FirstOrDefault(s => s.BranchName == secim);
        if (sube == null) return;
        _seciliStokBranchId = sube.BranchId;
        btnStokSubeSec.Text = $"{sube.BranchName} ▾";
        await YukleAsync();
    }

    private async void BtnYeniSube_Clicked(object? sender, EventArgs e)
    {
        var ad = await GlassModal.PromptAsync(this, "Yeni Şube", "Şube Adı:", "Oluştur", "İptal");
        if (string.IsNullOrWhiteSpace(ad)) return;
        var (ok, err) = await _apiService.CreateBranchAsync(ad.Trim());
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void BtnTransferYap_Clicked(object? sender, EventArgs e)
    {
        if (_subeler.Count < 2)
        {
            await GlassModal.AlertAsync(this, "Bilgi", "Stok transferi için en az 2 şube gereklidir.", "Tamam");
            return;
        }

        var (uOk, urunler, _) = await _apiService.GetAsync<List<StokUrunListeDto>>("Stok/urunler");
        if (!uOk || urunler == null || urunler.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Bilgi", "Transfer edilecek stok ürünü bulunamadı.", "Tamam");
            return;
        }

        var form = await GlassModal.FormAsync(this, "Şubeler Arası Stok Transferi", new[]
        {
            new GlassModal.GlassFormField { Key = "kaynak", Label = "Kaynak Şube", InitialValue = _subeler[0].BranchName, Options = _subeler.Select(s => s.BranchName).ToArray() },
            new GlassModal.GlassFormField { Key = "hedef", Label = "Hedef Şube", InitialValue = _subeler[1].BranchName, Options = _subeler.Select(s => s.BranchName).ToArray() },
            new GlassModal.GlassFormField { Key = "urun", Label = "Ürün Adı (veya Barkod)", Placeholder = urunler[0].UrunAdi, InitialValue = urunler[0].UrunAdi, IsRequired = true },
            new GlassModal.GlassFormField { Key = "adet", Label = "Adet", InitialValue = "1", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "not", Label = "Not", Placeholder = "Opsiyonel" }
        }, "Transfer Gönder", "İptal");
        if (form == null) return;

        var kaynak = _subeler.FirstOrDefault(s => s.BranchName == form["kaynak"]);
        var hedef = _subeler.FirstOrDefault(s => s.BranchName == form["hedef"]);
        if (kaynak == null || hedef == null || kaynak.BranchId == hedef.BranchId)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Kaynak ve hedef şube farklı olmalıdır.", "Tamam");
            return;
        }

        var urunQ = form["urun"].Trim();
        var urun = urunler.FirstOrDefault(u =>
            string.Equals(u.UrunAdi, urunQ, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Barkod, urunQ, StringComparison.OrdinalIgnoreCase) ||
            (u.UrunAdi ?? "").Contains(urunQ, StringComparison.OrdinalIgnoreCase));

        if (urun == null)
        {
            await GlassModal.AlertAsync(this, "Bulunamadı", $"'{urunQ}' ile eşleşen ürün bulunamadı.", "Tamam");
            return;
        }

        if (!int.TryParse(form["adet"], out var adet) || adet <= 0) adet = 1;

        var (tOk, _, tErr) = await _apiService.PostAsync<object, object>("Branch/transfer", new
        {
            SourceBranchId = kaynak.BranchId,
            TargetBranchId = hedef.BranchId,
            ProductId = urun.UrunID,
            Quantity = adet,
            Note = string.IsNullOrWhiteSpace(form["not"]) ? "Mobil Transfer" : form["not"]
        });

        if (tOk)
        {
            await GlassModal.AlertAsync(this, "Başarılı", $"{urun.UrunAdi} ({adet} adet) transfer edildi.", "Tamam");
            await YukleAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", tErr, "Tamam");
        }
    }

    private async void CvSubeler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not SubeOzetItem sube) return;
        cvSubeler.SelectedItem = null;

        var secim = await GlassModal.SheetAsync(this,
            sube.DisplayName,
            "İptal",
            "Şubeyi Sil",
            "Aktif Şube Yap",
            "Merkez Şube Yap",
            "Adını Düzenle");

        if (secim == "Aktif Şube Yap")
        {
            AppSession.ActiveBranchId = sube.BranchId;
            AppSession.ActiveBranchName = sube.BranchName;
            lblAktifSube.Text = AppSession.ActiveBranchName;
            await GlassModal.AlertAsync(this, "Tamam", $"Aktif şube '{sube.BranchName}' olarak ayarlandı.", "Tamam");
        }
        else if (secim == "Merkez Şube Yap")
        {
            var (ok, _, err) = await _apiService.PostAsync<object, object>($"Branch/{sube.BranchId}/set-merkez", null);
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "Adını Düzenle")
        {
            var yeniAd = await GlassModal.PromptAsync(this, "Şube Düzenle", "Yeni Şube Adı:", "Kaydet", "İptal", initialValue: sube.BranchName);
            if (string.IsNullOrWhiteSpace(yeniAd)) return;
            var (ok, err) = await _apiService.PutAsync($"Branch/{sube.BranchId}", new CreateBranchDto { BranchName = yeniAd.Trim() });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "Şubeyi Sil")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Şubeyi Sil", $"{sube.BranchName} şubesi silinsin mi?", "Sil", "İptal");
            if (!onay) return;
            var (ok, err) = await _apiService.DeleteAsync($"Branch/{sube.BranchId}");
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void CvTransferler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not SubeTransferItem tr) return;
        cvTransferler.SelectedItem = null;

        if (!tr.Status.Contains("Bekl", StringComparison.OrdinalIgnoreCase))
        {
            await GlassModal.AlertAsync(this, tr.UrunAdi, $"{tr.RouteStr}\nAdet: {tr.Quantity}\nDurum: {tr.Status}\nNot: {tr.Note}", "Tamam");
            return;
        }

        bool onay = await GlassModal.ConfirmAsync(this, "Transfer Teslim Al", $"{tr.UrunAdi} ({tr.Quantity} adet)\n{tr.RouteStr}\n\nTeslim alındı olarak onaylansın mı?", "Teslim Al", "İptal");
        if (!onay) return;

        var (ok, _, err) = await _apiService.PostAsync<object, object>("Branch/receive-transfer", new { TransferId = tr.TransferId });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    public sealed class SubeOzetItem
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public bool IsMerkez { get; set; }
        public int ActiveServiceCount { get; set; }
        public int TotalStockCount { get; set; }
        public decimal TotalStockValue { get; set; }
        public int TransferCount { get; set; }
        public string DisplayName => IsMerkez ? $"{BranchName} (Merkez)" : BranchName;
        public string StockValueStr => $"Toplam Stok Değeri: {TotalStockValue:N2} ₺";
    }

    public sealed class SubeStokItem
    {
        public int ProductId { get; set; }
        public string UrunAdi { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public decimal SatisFiyati { get; set; }
    }

    public sealed class SubeTransferItem
    {
        public int TransferId { get; set; }
        public string SourceBranchName { get; set; } = string.Empty;
        public string TargetBranchName { get; set; } = string.Empty;
        public string UrunAdi { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime TransferDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public string RouteStr => $"{SourceBranchName} → {TargetBranchName}";
    }
}

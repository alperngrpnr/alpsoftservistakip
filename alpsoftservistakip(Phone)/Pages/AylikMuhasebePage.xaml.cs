using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class AylikMuhasebePage : ContentPage
{
    private readonly ApiService _apiService;
    private bool _hazir;
    private AylikMuhasebeOzetDto? _ozet;
    private string _aktifTab = "Gunluk";

    private static readonly string[] Aylar =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    };

    public AylikMuhasebePage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;

        pckAy.ItemsSource = Aylar;
        pckAy.SelectedIndex = DateTime.Today.Month - 1;

        var yillar = Enumerable.Range(DateTime.Today.Year - 3, 5).Select(y => y.ToString()).ToList();
        pckYil.ItemsSource = yillar;
        pckYil.SelectedItem = DateTime.Today.Year.ToString();
        _hazir = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        if (!_hazir) return;
        refreshView.IsRefreshing = true;
        try
        {
            int ay = (pckAy.SelectedIndex >= 0 ? pckAy.SelectedIndex + 1 : DateTime.Today.Month);
            int yil = int.TryParse(pckYil.SelectedItem?.ToString(), out var y) ? y : DateTime.Today.Year;
            var branchParam = AppSession.ActiveBranchId > 0 ? $"&branchId={AppSession.ActiveBranchId}" : "";

            var (ok, ozet, err) = await _apiService.GetAsync<AylikMuhasebeOzetDto>($"Muhasebe/aylik?yil={yil}&ay={ay}{branchParam}");
            if (ok && ozet != null)
            {
                _ozet = ozet;
                lblGelir.Text = $"{ozet.ToplamGelir:N2} ₺";
                lblNetKar.Text = $"{ozet.NetKar:N2} ₺";
                lblGider.Text = $"{(ozet.ToptanciGideri + ozet.DigerGiderler):N2} ₺";
                lblAlacak.Text = $"{(ozet.ToplamCariAlacak + ozet.ToplamVeresiyeAlacak):N2} ₺";
                ListeyiDoldur();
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

    private void ListeyiDoldur()
    {
        if (_ozet == null) return;

        var satirlar = _aktifTab switch
        {
            "Toptanci" => _ozet.ToptanciAlimlari.Select(x => new MuhasebeRow
            {
                Baslik = $"{x.ToptanciAdi} · {x.ParcaAdi}",
                SagUst = $"{x.ToplamTutarTl:N2} ₺",
                SagUstRenk = x.BorcluTutar > 0 ? "#EF4444" : "#10B981",
                AltSol = $"{x.Adet} adet · {x.IslemTarihi:dd.MM.yyyy}",
                AltSag = x.BorcluTutar > 0 ? $"Borç: {x.BorcluTutar:N2} ₺" : "Ödendi"
            }).ToList(),
            "Gider" => _ozet.DigerGiderlerListesi.Select(x => new MuhasebeRow
            {
                Baslik = x.Kategori,
                SagUst = $"-{x.Tutar:N2} ₺",
                SagUstRenk = "#EF4444",
                AltSol = x.Aciklama,
                AltSag = $"{x.IslemTarihi:dd.MM.yyyy} · {x.OdemeTuru}"
            }).ToList(),
            "Cari" => _ozet.CariAlacaklar.Select(x => new MuhasebeRow
            {
                Baslik = x.Baslik,
                SagUst = $"{x.GuncelBakiye:N2} ₺",
                SagUstRenk = "#F59E0B",
                AltSol = x.Telefon,
                AltSag = "Cari Alacak"
            }).ToList(),
            "Veresiye" => _ozet.VeresiyeAlacaklar.Select(x => new MuhasebeRow
            {
                Baslik = x.CustomerName,
                SagUst = $"{x.TotalDebt:N2} ₺",
                SagUstRenk = "#F59E0B",
                AltSol = x.Phone,
                AltSag = "WhatsApp Hatırlat →",
                Phone = x.Phone,
                Tutar = x.TotalDebt
            }).ToList(),
            _ => _ozet.GunlukDöküm.OrderByDescending(x => x.Tarih).Select(x => new MuhasebeRow
            {
                Baslik = x.TarihStr,
                SagUst = x.NetStr,
                SagUstRenk = x.NetRenk,
                AltSol = $"Gelir: {x.GelirStr}",
                AltSag = $"Gider: {x.GiderStr}"
            }).ToList()
        };

        cvListe.ItemsSource = satirlar;
    }

    private void Tab_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string tab) return;
        _aktifTab = tab;

        foreach (var b in new[] { tabGunluk, tabToptanci, tabGiderler, tabCariler, tabVeresiye })
        {
            bool aktif = b == btn;
            b.BackgroundColor = Color.FromArgb(aktif ? "#FFD026" : "#121722");
            b.TextColor = aktif ? Color.FromArgb("#0B0F17") : Color.FromArgb("#94A3B8");
        }
        ListeyiDoldur();
    }

    private async void BtnOncekiAy_Clicked(object? sender, EventArgs e) => await AyDegistirAsync(-1);
    private async void BtnSonrakiAy_Clicked(object? sender, EventArgs e) => await AyDegistirAsync(1);

    private async Task AyDegistirAsync(int delta)
    {
        int ay = pckAy.SelectedIndex + 1 + delta;
        int yil = int.TryParse(pckYil.SelectedItem?.ToString(), out var y) ? y : DateTime.Today.Year;
        if (ay < 1) { ay = 12; yil--; }
        else if (ay > 12) { ay = 1; yil++; }

        _hazir = false;
        pckAy.SelectedIndex = ay - 1;
        if (pckYil.ItemsSource is List<string> list && list.Contains(yil.ToString()))
            pckYil.SelectedItem = yil.ToString();
        _hazir = true;
        await YukleAsync();
    }

    private async void BtnToptanciOdeme_Clicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new ToptanciListesiPage(_apiService));

    private async void BtnGiderEkle_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Yeni Gider Ekle", new[]
        {
            new GlassModal.GlassFormField { Key = "kategori", Label = "Gider Kategorisi", InitialValue = "Kira", Options = new[] { "Kira", "Fatura", "Personel", "Yemek / Ulaşım", "Malzeme", "Diğer" } },
            new GlassModal.GlassFormField { Key = "tutar", Label = "Tutar (₺)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "odeme", Label = "Ödeme Yöntemi", InitialValue = "Nakit", Options = new[] { "Nakit", "Kredi Kartı", "Havale / EFT" } },
            new GlassModal.GlassFormField { Key = "aciklama", Label = "Açıklama", Placeholder = "Opsiyonel" }
        }, "Kaydet", "İptal");
        if (form == null) return;

        if (!decimal.TryParse(form["tutar"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        var (ok, _, err) = await _apiService.PostAsync<object, object>("Muhasebe/gider-ekle", new
        {
            Kategori = form["kategori"],
            Tutar = tutar,
            Aciklama = string.IsNullOrWhiteSpace(form["aciklama"]) ? form["kategori"] : form["aciklama"],
            OdemeTuru = form["odeme"],
            IslemTarihi = DateTime.Now
        });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void CvListe_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not MuhasebeRow row) return;
        cvListe.SelectedItem = null;
        if (_aktifTab == "Veresiye" && !string.IsNullOrWhiteSpace(row.Phone))
        {
            await MobileActions.OpenWhatsAppAsync(row.Phone, $"Sayın {row.Baslik}, {row.Tutar:N2} ₺ veresiye bakiyenizi hatırlatmak isteriz.");
        }
    }

    private async void PckTarih_SelectedIndexChanged(object? sender, EventArgs e) => await YukleAsync();
    private async void BtnYenile_Clicked(object? sender, EventArgs e) => await YukleAsync();
    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private class MuhasebeRow
    {
        public string Baslik { get; set; } = "";
        public string SagUst { get; set; } = "";
        public string SagUstRenk { get; set; } = "#FFFFFF";
        public string AltSol { get; set; } = "";
        public string AltSag { get; set; } = "";
        public string Phone { get; set; } = "";
        public decimal Tutar { get; set; }
    }
}

using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class CariDetayPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly CariListeDto _cari;
    private List<CariHareketDto> _tumHareketler = new();
    private string _filtre = "Tumu";
    private decimal _guncelBakiye;

    public CariDetayPage(ApiService apiService, CariListeDto cari)
    {
        InitializeComponent();
        _apiService = apiService;
        _cari = cari;
        _guncelBakiye = cari.GuncelBakiye;
        lblBaslik.Text = cari.Baslik;
        lblTelefon.Text = $"📱 {cari.Telefon}";
        lblBakiye.Text = cari.BakiyeStr;
        lblOdemeTarihi.Text = cari.OdemeTarihi.HasValue ? $"Ödeme: {cari.OdemeTarihi:dd.MM.yyyy}" : "";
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
            var (ok, hareketler, _) = await _apiService.GetAsync<List<CariHareketDto>>($"Cariler/{_cari.CariID}/hareketler");
            if (ok && hareketler != null)
            {
                _tumHareketler = hareketler.OrderByDescending(x => x.IslemTarihi).ToList();
                FiltreUygula();
            }

            var (okDetay, guncel, _) = await _apiService.GetAsync<CariListeDto>($"Cariler/{_cari.CariID}");
            if (okDetay && guncel != null)
            {
                _guncelBakiye = guncel.GuncelBakiye;
                _cari.OdemeTarihi = guncel.OdemeTarihi;
                lblBakiye.Text = $"{guncel.GuncelBakiye:N2} ₺";
                lblOdemeTarihi.Text = guncel.OdemeTarihi.HasValue ? $"Ödeme: {guncel.OdemeTarihi:dd.MM.yyyy}" : "";
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private void FiltreUygula()
    {
        IEnumerable<CariHareketDto> q = _tumHareketler;
        if (_filtre == "Bugun") q = q.Where(x => x.IslemTarihi.Date == DateTime.Today);
        else if (_filtre == "Hafta") q = q.Where(x => x.IslemTarihi.Date >= DateTime.Today.AddDays(-7));
        else if (_filtre == "Ay") q = q.Where(x => x.IslemTarihi.Month == DateTime.Today.Month && x.IslemTarihi.Year == DateTime.Today.Year);
        cvHareketler.ItemsSource = q.ToList();
    }

    private void BtnFiltre_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string f) return;
        _filtre = f;
        foreach (var b in new[] { btnTumu, btnBugun, btnHafta, btnAy })
        {
            bool aktif = b == btn;
            b.BackgroundColor = Color.FromArgb(aktif ? "#FFD026" : "#121722");
            b.TextColor = aktif ? Color.FromArgb("#0B0F17") : Color.FromArgb("#94A3B8");
        }
        FiltreUygula();
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();
    private async void BtnTahsilatAl_Clicked(object? sender, EventArgs e) => await HareketEkleAsync("Tahsilat");
    private async void BtnBorcEkle_Clicked(object? sender, EventArgs e) => await HareketEkleAsync("Borç");
    private async void BtnAra_Clicked(object? sender, EventArgs e) => await MobileActions.CallPhoneAsync(_cari.Telefon);

    private async void BtnWhatsAppEkstre_Clicked(object? sender, EventArgs e)
    {
        var ekstreUrl = $"https://alpsoftservistakip.com/ekstre?id={_cari.CariID}&lang={LocalizationService.CurrentLang}";
        var secim = await GlassModal.SheetAsync(this, "Cari Hesap Ekstresi", "İptal", null,
            "Görsel Ekstre Kartı (PNG / Paylaş)",
            "WhatsApp ile Ekstre Gönder",
            "Ekstreyi Tarayıcıda / PDF Aç",
            "Ekstre Linkini Paylaş");

        if (secim == "Görsel Ekstre Kartı (PNG / Paylaş)")
        {
            var kalemler = _tumHareketler.Take(12).Select(h => new FisKalem
            {
                Baslik = $"{h.IslemTipi} · {h.TarihStr}",
                AltBilgi = string.IsNullOrWhiteSpace(h.Aciklama) ? h.OdemeTuru : h.Aciklama,
                SagDeger = h.IsOdendi ? $"✓ {h.TutarStr}" : (h.IsSifirlama ? h.TutarStr : ((h.IsTahsilat ? "- " : "+ ") + h.TutarStr)),
                DegerRenk = (h.IsTahsilat || h.IsOdendi) ? "#16A34A" : (h.IsSifirlama ? "#64748B" : "#DC2626")
            }).ToList();

            var fis = new FisBelgeModel
            {
                BelgeTipi = "CARİ HESAP EKSTRESİ",
                BelgeNo = $"CARI-{_cari.CariID:D5}",
                Tarih = DateTime.Now,
                MusteriAdi = _cari.Baslik,
                MusteriTel = _cari.Telefon,
                OdemeBilgisi = $"Son {_tumHareketler.Count} hareket",
                VadeBilgisi = _cari.OdemeTarihi.HasValue ? $"Ödeme Tarihi: {_cari.OdemeTarihi:dd.MM.yyyy}" : "",
                ToplamBaslik = "GÜNCEL BAKİYE",
                ToplamTutar = $"{_guncelBakiye:N2} ₺",
                WebPdfUrl = $"{ekstreUrl}&pdf=true",
                WhatsAppMesaj = $"Sayın {_cari.Baslik},\n\nGüncel Cari Bakiyeniz: {_guncelBakiye:N2} ₺\nDetaylı Ekstreniz:\n{ekstreUrl}",
                Kalemler = kalemler
            };
            await Navigation.PushAsync(new FisOnizlemePage(fis));
        }
        else if (secim == "WhatsApp ile Ekstre Gönder")
        {
            var msg = $"Sayın {_cari.Baslik},\n\nGüncel Cari Bakiyeniz: {_guncelBakiye:N2} ₺\n\nDetaylı Cari Hesap Ekstreniz:\n{ekstreUrl}";
            await MobileActions.OpenWhatsAppAsync(_cari.Telefon, msg);
        }
        else if (secim == "Ekstreyi Tarayıcıda / PDF Aç")
        {
            await Launcher.Default.OpenAsync($"{ekstreUrl}&pdf=true");
        }
        else if (secim == "Ekstre Linkini Paylaş")
        {
            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = $"{_cari.Baslik} - Cari Ekstresi",
                Text = $"Sayın {_cari.Baslik}, Güncel Bakiyeniz: {_guncelBakiye:N2} ₺",
                Uri = ekstreUrl
            });
        }
    }

    private async void BtnIslemler_Clicked(object? sender, EventArgs e)
    {
        var secim = await GlassModal.SheetAsync(this, "Cari İşlemleri", "İptal", "Cariyi Sil", "✏️ Cari Düzenle", "🔄 Bakiyeyi Sıfırla");
        if (secim == "✏️ Cari Düzenle")
        {
            var form = await GlassModal.FormAsync(this, "Cari Düzenle", new[]
            {
                new GlassModal.GlassFormField { Key = "unvan", Label = "Ad Soyad / Unvan", InitialValue = _cari.AdSoyadUnvan, IsRequired = true },
                new GlassModal.GlassFormField { Key = "tel", Label = "Telefon", InitialValue = _cari.Telefon, Keyboard = Keyboard.Telephone },
                new GlassModal.GlassFormField { Key = "odemeTarihi", Label = "Ödeme Tarihi (GG.AA.YYYY)", InitialValue = _cari.OdemeTarihi?.ToString("dd.MM.yyyy") ?? "", Placeholder = "Örn: 15.12.2026" }
            }, "Kaydet", "İptal");
            if (form == null) return;

            DateTime? yeniOdemeTarihi = null;
            if (!string.IsNullOrWhiteSpace(form["odemeTarihi"]) &&
                DateTime.TryParseExact(form["odemeTarihi"].Trim(), new[] { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                yeniOdemeTarihi = dt;
            }

            var (ok, err) = await _apiService.PutAsync($"Cariler/{_cari.CariID}", new
            {
                AdSoyadUnvan = form["unvan"],
                BayiAdi = _cari.BayiAdi,
                Telefon = form["tel"],
                YetkiliAdSoyad = form["unvan"],
                OdemeTarihi = yeniOdemeTarihi
            });
            if (ok)
            {
                _cari.AdSoyadUnvan = form["unvan"];
                _cari.Telefon = form["tel"];
                _cari.OdemeTarihi = yeniOdemeTarihi;
                lblBaslik.Text = _cari.Baslik;
                lblTelefon.Text = $"📱 {_cari.Telefon}";
                lblOdemeTarihi.Text = yeniOdemeTarihi.HasValue ? $"Ödeme: {yeniOdemeTarihi:dd.MM.yyyy}" : "";
            }
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "🔄 Bakiyeyi Sıfırla")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Bakiyeyi Sıfırla", "Bu carinin bakiyesi sıfırlanacak. Emin misiniz?", "Evet", "İptal");
            if (!onay) return;
            var (ok, _, err) = await _apiService.PostAsync<object, object>($"Cariler/{_cari.CariID}/sifirla", null);
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "Cariyi Sil")
        {
            bool onay = await GlassModal.ConfirmAsync(this, "Cariyi Sil", "Bu cari hesabı silmek istiyor musunuz?", "Sil", "İptal");
            if (!onay) return;
            var (ok, err) = await _apiService.DeleteAsync($"Cariler/{_cari.CariID}");
            if (ok) await Navigation.PopAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void CvHareketler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not CariHareketDto secili) return;
        cvHareketler.SelectedItem = null;

        var secim = secili.IsOdendi
            ? await GlassModal.SheetAsync(this,
                $"{secili.IslemTipi} · {secili.TutarStr}",
                "İptal",
                "Hareketi Sil",
                "↩️ Ödendi Geri Al")
            : await GlassModal.SheetAsync(this,
                $"{secili.IslemTipi} · {secili.TutarStr}",
                "İptal",
                "Hareketi Sil",
                "✅ Ödendi İşaretle",
                "💰 Kısmi Ödeme Al");

        if (secim == "Hareketi Sil")
        {
            var (ok, err) = await _apiService.DeleteAsync($"Cariler/hareket/{secili.HareketID}");
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "↩️ Ödendi Geri Al")
        {
            bool onay = await GlassModal.ConfirmAsync(
                this,
                "Ödendi İşaretini Geri Al",
                $"{secili.Aciklama} ({secili.TutarStr}) tekrar ödenmemiş 'Borçlandırma' durumuna geri alınsın mı?",
                "Geri Al",
                "İptal");
            if (!onay) return;
            var (ok, _, err) = await _apiService.PostAsync<object, object>("Cariler/hareket/toplu-odendi", new
            {
                HareketIds = new[] { secili.HareketID },
                OdendiMi = false,
                KasayaEkle = false
            });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "✅ Ödendi İşaretle")
        {
            var (ok, _, err) = await _apiService.PostAsync<object, object>("Cariler/hareket/toplu-odendi", new { HareketIds = new[] { secili.HareketID } });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
        else if (secim == "💰 Kısmi Ödeme Al")
        {
            var tutarStr = await GlassModal.PromptAsync(this, "Kısmi Ödeme", "Ödenen Tutar (₺):", "Kaydet", "İptal", keyboard: Keyboard.Numeric);
            if (!decimal.TryParse((tutarStr ?? "").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
                return;
            var (ok, _, err) = await _apiService.PostAsync<object, object>("Cariler/hareket/kismi-odeme", new { HareketId = secili.HareketID, OdenenTutar = tutar, OdemeTuru = "Nakit" });
            if (ok) await YukleAsync();
            else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async Task HareketEkleAsync(string tip)
    {
        var fields = new List<GlassModal.GlassFormField>
        {
            new() { Key = "tutar", Label = "Tutar (₺)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new() { Key = "aciklama", Label = "Açıklama", Placeholder = tip == "Tahsilat" ? "Tahsilat açıklaması" : "İşlem / borç açıklaması" },
            new() { Key = "vade", Label = "Ödeme / Vade Tarihi (GG.AA.YYYY)", Placeholder = "Opsiyonel (Örn: 20.12.2026)" }
        };
        if (tip == "Tahsilat")
            fields.Insert(1, new() { Key = "odeme", Label = "Ödeme Yöntemi", InitialValue = "Nakit", Options = new[] { "Nakit", "Kredi Kartı", "Havale / EFT" } });

        var form = await GlassModal.FormAsync(this, $"Cari {tip} Ekle", fields, "Kaydet", "İptal");
        if (form == null) return;

        if (!decimal.TryParse(form["tutar"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        DateTime? vade = null;
        if (!string.IsNullOrWhiteSpace(form["vade"]) &&
            DateTime.TryParseExact(form["vade"].Trim(), new[] { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var vdt))
        {
            vade = vdt;
        }

        var dto = new CariHareketEkleDto
        {
            CariID = _cari.CariID,
            IslemTipi = tip,
            Tutar = tutar,
            OdemeTuru = form.TryGetValue("odeme", out var od) ? od : "Nakit",
            Aciklama = form["aciklama"],
            VadeTarihi = vade
        };

        var (ok, _, err) = await _apiService.PostAsync<CariHareketEkleDto, object>("Cariler/hareket", dto);
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }
}

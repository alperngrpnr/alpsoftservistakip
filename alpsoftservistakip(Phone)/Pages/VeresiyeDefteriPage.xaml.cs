using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class VeresiyeDefteriPage : ContentPage
{
    private readonly ApiService _apiService;
    private bool _kismiModu;

    public VeresiyeDefteriPage(ApiService apiService)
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
            var ozetTask = _apiService.GetAsync<VeresiyeOzetDto>("Veresiye/ozet");
            if (_kismiModu)
            {
                var kismiTask = _apiService.GetAsync<List<KismiOdemeApiDto>>("Veresiye/kismi-odemeler");
                await Task.WhenAll(ozetTask, kismiTask);

                var (okOzet, ozet, _) = ozetTask.Result;
                if (okOzet && ozet != null)
                {
                    lblToplamBorc.Text = $"{ozet.ToplamAcikBorc:N2} ₺";
                    lblBuAyTahsilat.Text = $"{ozet.BuAyTahsilat:N2} ₺";
                }

                var (okKismi, kismiListe, _) = kismiTask.Result;
                if (okKismi && kismiListe != null)
                {
                    cvBorclar.ItemsSource = kismiListe.Select(k => new DebtLedgerItemDto
                    {
                        DebtID = k.DebtID,
                        CustomerID = k.CustomerID,
                        CariID = k.CariID,
                        Kaynak = k.Kaynak == "Cari Hesap" ? "Cari Kısmi Ödeme" : "Hizmet Kısmi Ödeme",
                        CustomerName = k.MusteriAdi,
                        Phone = k.Telefon,
                        TotalAmount = k.ToplamTutar,
                        PaidAmount = k.OdenenTutar,
                        RemainingBalance = k.KalanBorc,
                        DueDate = k.VadeTarihi,
                        Description = string.IsNullOrWhiteSpace(k.Aciklama) ? (k.Kaynak == "Cari Hesap" ? "Cari Kısmi Ödeme" : "Kısmi Ödeme") : k.Aciklama,
                        RefTag = k.RefTag,
                        Status = "Kısmi"
                    }).ToList();
                }
            }
            else
            {
                var listTask = _apiService.GetAsync<List<DebtLedgerItemDto>>("Veresiye/debts?sadeceBorclular=true");
                await Task.WhenAll(ozetTask, listTask);

                var (okOzet, ozet, _) = ozetTask.Result;
                if (okOzet && ozet != null)
                {
                    lblToplamBorc.Text = $"{ozet.ToplamAcikBorc:N2} ₺";
                    lblBuAyTahsilat.Text = $"{ozet.BuAyTahsilat:N2} ₺";
                }

                var (okList, liste, _) = listTask.Result;
                if (okList && liste != null)
                {
                    cvBorclar.ItemsSource = liste;
                }
            }
        }
        finally
        {
            refreshView.IsRefreshing = false;
        }
    }

    private async void BtnTabVeresiye_Clicked(object? sender, EventArgs e)
    {
        _kismiModu = false;
        btnTabVeresiye.BackgroundColor = Color.FromArgb("#FFD026");
        btnTabVeresiye.TextColor = Color.FromArgb("#0B0F17");
        btnTabKismi.BackgroundColor = Color.FromArgb("#121722");
        btnTabKismi.TextColor = Color.FromArgb("#94A3B8");
        await YukleAsync();
    }

    private async void BtnTabKismi_Clicked(object? sender, EventArgs e)
    {
        _kismiModu = true;
        btnTabKismi.BackgroundColor = Color.FromArgb("#FFD026");
        btnTabKismi.TextColor = Color.FromArgb("#0B0F17");
        btnTabVeresiye.BackgroundColor = Color.FromArgb("#121722");
        btnTabVeresiye.TextColor = Color.FromArgb("#94A3B8");
        await YukleAsync();
    }

    private async void RefreshView_Refreshing(object? sender, EventArgs e) => await YukleAsync();

    private async void BtnYeniBorc_Clicked(object? sender, EventArgs e)
    {
        var form = await GlassModal.FormAsync(this, "Yeni Veresiye Borcu", new[]
        {
            new GlassModal.GlassFormField { Key = "ad", Label = "Müşteri Ad Soyad", IsRequired = true },
            new GlassModal.GlassFormField { Key = "tel", Label = "Telefon", Keyboard = Keyboard.Telephone },
            new GlassModal.GlassFormField { Key = "tutar", Label = "Tutar (₺)", Keyboard = Keyboard.Numeric, IsRequired = true },
            new GlassModal.GlassFormField { Key = "aciklama", Label = "Açıklama", InitialValue = "Veresiye Kaydı" }
        }, "Kaydet", "İptal");
        if (form == null) return;

        if (!decimal.TryParse(form["tutar"].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        var (okCust, custId, errCust) = await _apiService.PostAsync<object, int>("Veresiye/customers/get-or-create", new { FullName = form["ad"], Phone = form["tel"] });
        if (!okCust)
        {
            await GlassModal.AlertAsync(this, "Hata", errCust, "Tamam");
            return;
        }

        var (ok, _, err) = await _apiService.PostAsync<object, object>("Veresiye/debts", new
        {
            CustomerID = custId,
            TotalAmount = tutar,
            Description = string.IsNullOrWhiteSpace(form["aciklama"]) ? "Veresiye Kaydı" : form["aciklama"],
            DueDate = DateTime.Today.AddDays(7)
        });
        if (ok) await YukleAsync();
        else await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
    }

    private async void CvBorclar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not DebtLedgerItemDto secili) return;
        cvBorclar.SelectedItem = null;

        var secim = await GlassModal.SheetAsync(this, 
            $"{secili.CustomerName} · Kalan: {secili.RemainingBalance:N2} ₺",
            "İptal",
            null,
            "💰 Tahsilat Al",
            "💬 WhatsApp Hatırlatma",
            "📄 WhatsApp Ekstre",
            "📞 Ara");

        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        if (secim == "📞 Ara")
        {
            await MobileActions.CallPhoneAsync(secili.Phone);
            return;
        }
        if (secim == "💬 WhatsApp Hatırlatma")
        {
            var msg = $"Sayın {secili.CustomerName},\n{secili.Description} işleminizden kalan {secili.RemainingBalance:N2} ₺ bakiyenizi hatırlatmak isteriz. İyi günler dileriz.";
            await MobileActions.OpenWhatsAppAsync(secili.Phone, msg);
            return;
        }
        if (secim == "📄 WhatsApp Ekstre")
        {
            var msg = $"Sayın {secili.CustomerName},\nToplam Tutar: {secili.TotalAmount:N2} ₺\nÖdenen: {secili.PaidAmount:N2} ₺\nKalan Bakiye: {secili.RemainingBalance:N2} ₺\n{secili.VadeStr}";
            await MobileActions.OpenWhatsAppAsync(secili.Phone, msg);
            return;
        }

        if (secili.CariID > 0 && secili.DebtID <= 0)
        {
            await Navigation.PushAsync(new CariDetayPage(_apiService, new CariListeDto
            {
                CariID = secili.CariID,
                AdSoyadUnvan = secili.CustomerName,
                Telefon = secili.Phone,
                GuncelBakiye = secili.RemainingBalance
            }));
            return;
        }

        if (secili.IsPaid)
        {
            await GlassModal.AlertAsync(this, "Bilgi", "Bu borç zaten tamamen ödenmiş.", "Tamam");
            return;
        }

        var tutarStr = await GlassModal.PromptAsync(this, 
            $"Tahsilat — {secili.CustomerName}",
            $"Kalan Borç: {secili.RemainingBalance:N2} ₺\nTahsil edilecek tutar:",
            "Devam",
            "İptal",
            initialValue: secili.RemainingBalance.ToString("0.##", CultureInfo.InvariantCulture),
            keyboard: Keyboard.Numeric);

        if (string.IsNullOrWhiteSpace(tutarStr)) return;
        if (!decimal.TryParse(tutarStr.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) || tutar <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir tutar girin.", "Tamam");
            return;
        }

        var odemeTuru = await GlassModal.SheetAsync(this, "Ödeme Yöntemi", "İptal", null, "Nakit", "Kredi Kartı", "Havale / EFT");
        if (string.IsNullOrWhiteSpace(odemeTuru) || odemeTuru == "İptal") return;

        var dto = new VeresiyeTahsilatDto
        {
            DebtID = secili.DebtID,
            CustomerID = secili.CustomerID,
            Tutar = tutar,
            OdemeTuru = odemeTuru,
            Aciklama = "Mobil Tahsilat"
        };

        var (ok, _, err) = await _apiService.PostAsync<VeresiyeTahsilatDto, object>("Veresiye/tahsilat", dto);
        if (ok)
        {
            await GlassModal.AlertAsync(this, "Başarılı", "Tahsilat kaydedildi.", "Tamam");
            await YukleAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private class KismiOdemeApiDto
    {
        public string Kaynak { get; set; } = "";
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public int CariID { get; set; }
        public string MusteriAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanBorc { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public string Aciklama { get; set; } = "";
        public string RefTag { get; set; } = "";
    }
}

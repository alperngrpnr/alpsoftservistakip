using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class ServisDetayPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly int _servisId;
    private KayitliCihazDto? _kayit;

    public ServisDetayPage(ApiService apiService, int servisId)
    {
        InitializeComponent();
        _apiService = apiService;
        _servisId = servisId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SyncPickerTranslations();
        await LoadDetayAsync();
    }

    private void SyncPickerTranslations()
    {
        int dIdx = pckDurum.SelectedIndex;
        pckDurum.ItemsSource = LocalizationService.ServiceStatusKeys.Select(LocalizationService.T).ToList();
        if (dIdx >= 0 && dIdx < LocalizationService.ServiceStatusKeys.Length)
            pckDurum.SelectedIndex = dIdx;

        int oIdx = pckOdemeTuru.SelectedIndex;
        pckOdemeTuru.ItemsSource = LocalizationService.PaymentTypeKeys.Select(LocalizationService.T).ToList();
        if (oIdx >= 0 && oIdx < LocalizationService.PaymentTypeKeys.Length)
            pckOdemeTuru.SelectedIndex = oIdx;
    }

    private string GetSelectedDurumKey()
    {
        int idx = pckDurum.SelectedIndex;
        return idx >= 0 && idx < LocalizationService.ServiceStatusKeys.Length
            ? LocalizationService.ServiceStatusKeys[idx]
            : (_kayit?.ServisDurumu ?? "Bekliyor");
    }

    private string GetSelectedOdemeKey()
    {
        int idx = pckOdemeTuru.SelectedIndex;
        return idx >= 0 && idx < LocalizationService.PaymentTypeKeys.Length
            ? LocalizationService.PaymentTypeKeys[idx]
            : "Nakit";
    }

    private async Task LoadDetayAsync()
    {
        loadingIndicator.IsRunning = true;
        loadingIndicator.IsVisible = true;
        contentLayout.IsVisible = false;

        try
        {
            var (success, data, error) = await _apiService.GetServisDetayAsync(_servisId);
            if (success && data != null)
            {
                _kayit = data;
                lblKayitNo.Text = $"SRV-{data.ID:D6}";
                lblMusteri.Text = data.IsimSoyisim;
                lblBayi.Text = $"{LocalizationService.T("Bayi / Cari:")} {data.BayiAdi}";
                lblBayi.IsVisible = !string.IsNullOrWhiteSpace(data.BayiAdi);
                lblTarih.Text = data.KayitTarihi.ToString("dd.MM.yyyy");
                lblTelefon.Text = $"📱 {data.CepTelefonu}";

                lblMarkaModel.Text = $"{data.CihazTuru} · {data.Marka} {data.Model}".Trim(' ', '·');
                lblImei.Text = string.IsNullOrWhiteSpace(data.IMEI) ? LocalizationService.T("IMEI: Girilmemiş") : $"IMEI: {data.IMEI}";
                lblAriza.Text = data.Ariza;

                int durumIdx = Array.FindIndex(LocalizationService.ServiceStatusKeys, s => string.Equals(s, data.ServisDurumu, StringComparison.OrdinalIgnoreCase));
                pckDurum.SelectedIndex = durumIdx >= 0 ? durumIdx : 0;
                txtYapilanIslem.Text = data.YapilanIslem;
                txtEkBilgi.Text = data.EkBilgiler;
                txtFiyat.Text = data.FiyatBilgisi;
                int odemeIdx = Array.FindIndex(LocalizationService.PaymentTypeKeys, p => string.Equals(p, data.OdemeTuru, StringComparison.OrdinalIgnoreCase));
                pckOdemeTuru.SelectedIndex = odemeIdx >= 0 ? odemeIdx : 0;

                if (data.OdenenTutar.HasValue)
                    txtOdenenTutar.Text = data.OdenenTutar.Value.ToString("0.##", CultureInfo.InvariantCulture);

                pnlKismi.IsVisible = GetSelectedOdemeKey() == "Kısmi Ödeme";
                contentLayout.IsVisible = true;
            }
            else
            {
                await GlassModal.AlertAsync(this, "Hata", error, "Tamam");
                await Navigation.PopAsync();
            }
        }
        finally
        {
            loadingIndicator.IsRunning = false;
            loadingIndicator.IsVisible = false;
        }
    }

    private void PckOdemeTuru_SelectedIndexChanged(object? sender, EventArgs e)
    {
        pnlKismi.IsVisible = GetSelectedOdemeKey() == "Kısmi Ödeme";
    }

    private async void BtnGuncelle_Clicked(object? sender, EventArgs e)
    {
        if (_kayit == null) return;

        var odemeTuru = GetSelectedOdemeKey();
        decimal? odenen = _kayit.OdenenTutar;
        if (odemeTuru == "Kısmi Ödeme" &&
            decimal.TryParse((txtOdenenTutar.Text ?? "").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var od))
        {
            odenen = od;
        }

        var durum = GetSelectedDurumKey();
        var dto = new CreateKayitliCihazDto
        {
            BayiAdi = _kayit.BayiAdi,
            IsimSoyisim = _kayit.IsimSoyisim,
            CepTelefonu = _kayit.CepTelefonu,
            Adres = _kayit.Adres,
            EPosta = _kayit.EPosta,
            ServisTeknisyen = string.IsNullOrWhiteSpace(_kayit.ServisTeknisyen) ? AppSession.FullName : _kayit.ServisTeknisyen,
            ServisDurumu = durum,
            CihazTuru = _kayit.CihazTuru,
            Marka = _kayit.Marka,
            Model = _kayit.Model,
            IMEI = _kayit.IMEI,
            EkBilgiler = txtEkBilgi.Text?.Trim() ?? string.Empty,
            Ariza = _kayit.Ariza,
            YapilanIslem = txtYapilanIslem.Text?.Trim() ?? string.Empty,
            FiyatBilgisi = txtFiyat.Text?.Trim() ?? string.Empty,
            Yeni = _kayit.Yeni,
            Eski = _kayit.Eski,
            TamirGormus = _kayit.TamirGormus,
            Garantili = _kayit.Garantili,
            Garantisiz = _kayit.Garantisiz,
            ServisGarantili = _kayit.ServisGarantili,
            YedeklemeYapilsin = _kayit.YedeklemeYapilsin,
            KayitTarihi = _kayit.KayitTarihi,
            TeslimTarihi = durum == "Teslim Edildi" ? (_kayit.TeslimTarihi ?? DateTime.Now) : _kayit.TeslimTarihi,
            OdemeTuru = odemeTuru,
            SonOdemeTarihi = _kayit.SonOdemeTarihi,
            BranchID = _kayit.BranchID,
            OdenenTutar = odenen,
            PesinOdemeYontemi = odemeTuru == "Kısmi Ödeme" ? "Nakit" : _kayit.PesinOdemeYontemi
        };

        btnGuncelle.IsEnabled = false;
        try
        {
            var (success, error) = await _apiService.UpdateServisAsync(_servisId, dto);
            if (success)
            {
                await GlassModal.AlertAsync(this, "Başarılı", "Servis kaydı güncellendi.", "Tamam");
                await LoadDetayAsync();
            }
            else
            {
                await GlassModal.AlertAsync(this, "Hata", error, "Tamam");
            }
        }
        finally
        {
            btnGuncelle.IsEnabled = true;
        }
    }

    private async void BtnAra_Clicked(object? sender, EventArgs e)
        => await MobileActions.CallPhoneAsync(_kayit?.CepTelefonu);

    private async void BtnImeiKopyala_Clicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_kayit?.IMEI))
            await MobileActions.CopyTextAsync(_kayit.IMEI, "IMEI");
    }

    private async void BtnWhatsAppTakip_Clicked(object? sender, EventArgs e)
    {
        if (_kayit == null) return;
        var link = $"{ApiService.WEB_URL}/takip/SRV-{_kayit.ID:D6}";
        var msg = $"Merhaba {_kayit.IsimSoyisim},\n{_kayit.Marka} {_kayit.Model} cihazınızın servis durumunu buradan takip edebilirsiniz:\n{link}";
        await MobileActions.OpenWhatsAppAsync(_kayit.CepTelefonu, msg);
    }

    private async void BtnFisOnizle_Clicked(object? sender, EventArgs e)
    {
        if (_kayit == null) return;
        var link = $"{ApiService.WEB_URL}/takip/SRV-{_kayit.ID:D6}";
        var kalemler = new List<FisKalem>
        {
            new() { Baslik = $"{_kayit.CihazTuru} · {_kayit.Marka} {_kayit.Model}".Trim(), AltBilgi = string.IsNullOrWhiteSpace(_kayit.IMEI) ? "IMEI belirtilmedi" : $"IMEI: {_kayit.IMEI}", SagDeger = _kayit.ServisDurumu ?? "Bekliyor", DegerRenk = "#2563EB" },
            new() { Baslik = "Arıza / Şikayet", AltBilgi = string.IsNullOrWhiteSpace(_kayit.Ariza) ? "-" : _kayit.Ariza },
            new() { Baslik = "Yapılan İşlem", AltBilgi = string.IsNullOrWhiteSpace(_kayit.YapilanIslem) ? "-" : _kayit.YapilanIslem }
        };
        var fis = new FisBelgeModel
        {
            BelgeTipi = "SERVİS KAYIT FİŞİ",
            BelgeNo = $"SRV-{_kayit.ID:D6}",
            Tarih = _kayit.KayitTarihi,
            MusteriAdi = _kayit.IsimSoyisim,
            MusteriTel = _kayit.CepTelefonu,
            MusteriAltBilgi = _kayit.BayiAdi ?? "",
            OdemeBilgisi = string.IsNullOrWhiteSpace(_kayit.OdemeTuru) ? "Belirtilmedi" : $"Ödeme: {_kayit.OdemeTuru}",
            VadeBilgisi = _kayit.SonOdemeTarihi.HasValue ? $"Vade: {_kayit.SonOdemeTarihi:dd.MM.yyyy}" : "",
            ToplamBaslik = "SERVİS TUTARI",
            ToplamTutar = string.IsNullOrWhiteSpace(_kayit.FiyatBilgisi) ? "0,00 ₺" : $"{_kayit.FiyatBilgisi} ₺",
            AltNot = $"Online Takip: {link}",
            WhatsAppMesaj = $"Sayın {_kayit.IsimSoyisim},\nServis Fişiniz: SRV-{_kayit.ID:D6}\nCihaz: {_kayit.Marka} {_kayit.Model}\nTutar: {_kayit.FiyatBilgisi} ₺\nCanlı Takip: {link}",
            Kalemler = kalemler
        };
        await Navigation.PushAsync(new FisOnizlemePage(fis));
    }

    private async void BtnFiyatOnay_Clicked(object? sender, EventArgs e)
    {
        if (_kayit == null) return;
        var fiyat = string.IsNullOrWhiteSpace(txtFiyat.Text) ? _kayit.FiyatBilgisi : txtFiyat.Text.Trim();
        if (string.IsNullOrWhiteSpace(fiyat))
        {
            fiyat = await GlassModal.PromptAsync(this, "Fiyat Onayı", "Onaylanacak fiyat (₺):", "Gönder", "İptal", keyboard: Keyboard.Numeric) ?? "";
            if (string.IsNullOrWhiteSpace(fiyat)) return;
        }

        await _apiService.PostAsync<object, object>("kayitlicihazlar/fiyat-onay-bekliyor", new { KayitId = _kayit.ID, Fiyat = fiyat });
        var link = $"{ApiService.WEB_URL}/takip/onay/SRV-{_kayit.ID:D6}";
        var msg = $"Merhaba {_kayit.IsimSoyisim},\n{_kayit.Marka} {_kayit.Model} cihazınız için tahmini işlem ücreti {fiyat} ₺ olarak belirlenmiştir. Onaylamak için:\n{link}";
        await MobileActions.OpenWhatsAppAsync(_kayit.CepTelefonu, msg);
    }

    private async void BtnSubeDegistir_Clicked(object? sender, EventArgs e)
    {
        var (ok, subeler, err) = await _apiService.GetBranchesAsync();
        if (!ok || subeler.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Bilgi", string.IsNullOrWhiteSpace(err) ? "Şube bulunamadı." : err, "Tamam");
            return;
        }

        var secim = await GlassModal.SheetAsync(this, "Yeni Şube Seç", "İptal", null, subeler.Select(s => s.DisplayName).ToArray());
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        var sube = subeler.FirstOrDefault(s => s.DisplayName == secim);
        if (sube == null) return;

        var (putOk, putErr) = await _apiService.PutAsync<object>($"kayitlicihazlar/{_servisId}/sube/{sube.BranchId}", null);
        if (putOk)
        {
            await GlassModal.AlertAsync(this, "Başarılı", $"Cihaz '{sube.BranchName}' şubesine taşındı.", "Tamam");
            await LoadDetayAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", putErr, "Tamam");
        }
    }

    private async void BtnDisServis_Clicked(object? sender, EventArgs e)
    {
        if (_kayit == null) return;
        var bayi = await GlassModal.PromptAsync(this, "Dış Servise Taşı", "Gönderilecek Yetkili Bayi / Firma:", "Taşı", "İptal");
        if (string.IsNullOrWhiteSpace(bayi)) return;

        var (ok, _, err) = await _apiService.PostAsync<object, object>("DisServis/tasima", new { KayitId = _kayit.ID, YetkiliBayi = bayi.Trim() });
        if (ok)
        {
            await GlassModal.AlertAsync(this, "Başarılı", "Cihaz dış servise taşındı.", "Tamam");
            await Navigation.PopAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }

    private async void BtnSil_Clicked(object? sender, EventArgs e)
    {
        bool onay = await GlassModal.ConfirmAsync(this, "Kayıt Sil", "Bu servis kaydını kalıcı olarak silmek istiyor musunuz?", "Evet, Sil", "İptal");
        if (!onay) return;

        var (ok, err) = await _apiService.DeleteAsync($"kayitlicihazlar/{_servisId}");
        if (ok)
        {
            await GlassModal.AlertAsync(this, "Silindi", "Servis kaydı silindi.", "Tamam");
            await Navigation.PopAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }
}

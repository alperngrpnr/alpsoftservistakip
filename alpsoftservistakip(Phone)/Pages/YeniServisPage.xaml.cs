using alpsoftservistakip_Phone_.Controls;
using System.Globalization;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class YeniServisPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly int _kayitId;
    private List<BranchDto> _subeler = new();
    private List<ToptanciListeDto> _toptancilar = new();
    private readonly List<ServisParcaItemDto> _parcalar = new();
    private decimal _usdKur = 38.50m;
    private bool _verilerYuklendi;

    public YeniServisPage(ApiService apiService) : this(apiService, 0) { }

    public YeniServisPage(ApiService apiService, int kayitId)
    {
        InitializeComponent();
        _apiService = apiService;
        _kayitId = kayitId;

        dpKayitTarihi.Date = DateTime.Today;
        tpKayitSaati.Time = DateTime.Now.TimeOfDay;
        pckCihazTuru.SelectedIndex = 0;
        pckServisDurumu.SelectedIndex = 0;
        pckOdemeTuru.SelectedIndex = 0;
        pckPesinYontem.SelectedIndex = 0;
        txtTeknisyen.Text = AppSession.FullName;
        dpVadeTarihi.Date = DateTime.Today.AddDays(7);
        GuncelleVadeOzet();
        pckToptanci.EmptyTapped += PckToptanci_EmptyTapped;

        if (_kayitId > 0)
        {
            Title = $"Servis #SRV-{_kayitId:D6}";
            lblServisNo.Text = $"Servis: SRV-{_kayitId:D6}";
            btnKaydet.Text = "Değişiklikleri Kaydet";
            pnlDuzenlemeAksiyonlari.IsVisible = true;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_verilerYuklendi) return;
        _verilerYuklendi = true;
        await LoadBaslangicVerileriAsync();
    }

    private async Task LoadBaslangicVerileriAsync()
    {
        try
        {
            var noTask = _apiService.GetAsync<string>("kayitlicihazlar/siradaki-no");
            var subeTask = _apiService.GetBranchesAsync();
            var topTask = _apiService.GetAsync<List<ToptanciListeDto>>("Toptanci/liste");
            var kurTask = DovizKuruService.GetGuncelKurlarAsync();

            await Task.WhenAll(noTask, subeTask, topTask, kurTask);

            var (okNo, rawNo, _) = noTask.Result;
            if (okNo && !string.IsNullOrWhiteSpace(rawNo))
            {
                var digits = new string(rawNo.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out var no) && no > 0)
                    lblServisNo.Text = $"Sıradaki: SRV-{no:D6}";
            }

            var (okSube, subeler, _) = subeTask.Result;
            if (okSube && subeler.Count > 0)
            {
                _subeler = subeler;
                pckSube.ItemsSource = _subeler.Select(s => s.DisplayName).ToList();
                int idx = _subeler.FindIndex(s => s.BranchId == AppSession.ActiveBranchId);
                if (idx < 0) idx = _subeler.FindIndex(s => s.IsMerkez);
                pckSube.SelectedIndex = idx >= 0 ? idx : 0;
            }

            var (okTop, topListe, _) = topTask.Result;
            if (okTop && topListe != null)
            {
                _toptancilar = topListe.Where(t => !string.IsNullOrWhiteSpace(t.FirmaAdi)).ToList();
                pckToptanci.ItemsSource = _toptancilar.Select(t => t.FirmaAdi).ToList();
            }

            // Canlı TCMB / piyasa dolar kuruyla güncelle
            var kurlar = kurTask.Result;
            if (kurlar != null && kurlar.UsdSatis > 0)
                _usdKur = kurlar.UsdSatis;

            lblKurBilgi.Text = kurlar != null && kurlar.CanliVeri
                ? $"Kur: {_usdKur:N2} ₺ ({kurlar.Kaynak})"
                : $"Kur: {_usdKur:N2} ₺";
            GuncelleMaliyetOzet();

            if (_kayitId > 0)
                await LoadMevcutKayitAsync();
        }
        catch { }
    }

    private async Task LoadMevcutKayitAsync()
    {
        loadingIndicator.IsRunning = true;
        loadingIndicator.IsVisible = true;
        try
        {
            var (ok, d, err) = await _apiService.GetServisDetayAsync(_kayitId);
            if (!ok || d == null)
            {
                await GlassModal.AlertAsync(this, "Hata", string.IsNullOrWhiteSpace(err) ? "Servis kaydı yüklenemedi." : err, "Tamam");
                await Navigation.PopAsync();
                return;
            }

            lblServisNo.Text = $"Servis: SRV-{d.ID:D6}";
            dpKayitTarihi.Date = d.KayitTarihi.Date;
            tpKayitSaati.Time = d.KayitTarihi.TimeOfDay;

            if (d.BranchID.HasValue && _subeler.Count > 0)
            {
                int sIdx = _subeler.FindIndex(s => s.BranchId == d.BranchID.Value);
                if (sIdx >= 0) pckSube.SelectedIndex = sIdx;
            }

            txtMusteriAdi.Text = d.IsimSoyisim;
            txtTelefon.Text = d.CepTelefonu;
            txtBayiAdi.Text = d.BayiAdi;
            txtEPosta.Text = d.EPosta;
            txtAdres.Text = d.Adres;

            if (!string.IsNullOrWhiteSpace(d.CihazTuru))
                pckCihazTuru.SelectedItem = d.CihazTuru;
            txtMarka.Text = d.Marka;
            txtModel.Text = d.Model;
            txtImei.Text = d.IMEI;

            chkYeni.IsChecked = d.Yeni;
            chkEski.IsChecked = d.Eski;
            chkTamirGormus.IsChecked = d.TamirGormus;
            chkGarantili.IsChecked = d.Garantili;
            chkGarantisiz.IsChecked = d.Garantisiz;
            chkServisGarantili.IsChecked = d.ServisGarantili;
            chkYedekleme.IsChecked = d.YedeklemeYapilsin;

            if (!string.IsNullOrWhiteSpace(d.ServisDurumu))
                pckServisDurumu.SelectedItem = d.ServisDurumu;
            txtTeknisyen.Text = d.ServisTeknisyen;
            txtAriza.Text = d.Ariza;
            txtYapilanIslem.Text = d.YapilanIslem;
            txtEkBilgiler.Text = d.EkBilgiler;

            txtFiyat.Text = d.FiyatBilgisi;
            if (!string.IsNullOrWhiteSpace(d.OdemeTuru))
                pckOdemeTuru.SelectedItem = d.OdemeTuru;
            if (d.OdenenTutar.HasValue)
                txtOdenenTutar.Text = d.OdenenTutar.Value.ToString("0.##", CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(d.PesinOdemeYontemi))
                pckPesinYontem.SelectedItem = d.PesinOdemeYontemi;
            if (d.SonOdemeTarihi.HasValue)
            {
                dpVadeTarihi.Date = d.SonOdemeTarihi.Value.Date;
                GuncelleVadeOzet();
            }

            _parcalar.Clear();
            if (d.Parcalar != null && d.Parcalar.Count > 0)
                _parcalar.AddRange(d.Parcalar);
            RenderParcalar();
            GuncelleKalanBorc();
        }
        finally
        {
            loadingIndicator.IsRunning = false;
            loadingIndicator.IsVisible = false;
        }
    }

    // ── Müşteri & Bayi Seçimi ──────────────────────────────────────────────

    private async void BtnMusteriAra_Clicked(object? sender, EventArgs e)
    {
        var sorgu = await GlassModal.PromptAsync(this, "Müşteri Ara", "Ad, telefon veya bayi adı girin (tümü için boş bırakın):", "Ara", "İptal");
        if (sorgu == null) return;

        var q = sorgu.Trim();
        var sonuclar = new List<MusteriAramaItem>();

        if (q.Length >= 2)
        {
            var (ok, liste, _) = await _apiService.GetAsync<List<MusteriAramaItem>>($"kayitlicihazlar/musteri-ara?q={Uri.EscapeDataString(q)}");
            if (ok && liste != null) sonuclar.AddRange(liste);
        }

        // Ayrıca Cariler + Son Servisler içinde de ara (özellikle 0-1 harf veya caride olup servisi olmayanlar için)
        if (sonuclar.Count == 0)
        {
            var (okS, servisler, _) = await _apiService.GetServisListesiAsync();
            if (okS && servisler != null)
            {
                var ql = q.ToLowerInvariant();
                sonuclar.AddRange(servisler
                    .Where(x => !string.IsNullOrWhiteSpace(x.IsimSoyisim) &&
                                (string.IsNullOrEmpty(ql) ||
                                 x.IsimSoyisim.ToLowerInvariant().Contains(ql) ||
                                 (x.CepTelefonu ?? "").ToLowerInvariant().Contains(ql) ||
                                 (x.BayiAdi ?? "").ToLowerInvariant().Contains(ql)))
                    .GroupBy(x => new { x.IsimSoyisim, x.CepTelefonu })
                    .Select(g => g.First())
                    .Take(15)
                    .Select(x => new MusteriAramaItem
                    {
                        IsimSoyisim = x.IsimSoyisim,
                        CepTelefonu = x.CepTelefonu,
                        BayiAdi = x.BayiAdi,
                        Adres = x.Adres,
                        EPosta = x.EPosta
                    }));
            }
        }

        if (sonuclar.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Bilgi", "Eşleşen müşteri bulunamadı.", "Tamam");
            return;
        }

        var secenekler = sonuclar.Take(15).Select(m => $"{m.IsimSoyisim} · {m.CepTelefonu}").ToArray();
        var secim = await GlassModal.SheetAsync(this, "Müşteri Seç", "İptal", null, secenekler);
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        var idx = Array.IndexOf(secenekler, secim);
        if (idx >= 0)
        {
            var m = sonuclar[idx];
            txtMusteriAdi.Text = m.IsimSoyisim;
            txtTelefon.Text = m.CepTelefonu;
            txtBayiAdi.Text = m.BayiAdi;
            if (!string.IsNullOrWhiteSpace(m.Adres)) txtAdres.Text = m.Adres;
            if (!string.IsNullOrWhiteSpace(m.EPosta)) txtEPosta.Text = m.EPosta;
        }
    }

    private async void BtnBayiSec_Clicked(object? sender, EventArgs e)
    {
        var (ok, cariler, err) = await _apiService.GetAsync<List<CariListeDto>>("Cariler");
        if (!ok || cariler == null || cariler.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Bilgi", string.IsNullOrWhiteSpace(err) ? "Kayıtlı bayi/cari bulunamadı." : err, "Tamam");
            return;
        }

        var secenekler = cariler.Take(20).Select(c => c.Baslik).ToArray();
        var secim = await GlassModal.SheetAsync(this, "Bayi / Cari Seç", "İptal", null, secenekler);
        if (string.IsNullOrWhiteSpace(secim) || secim == "İptal") return;

        var idx = Array.IndexOf(secenekler, secim);
        if (idx >= 0)
        {
            var c = cariler[idx];
            txtBayiAdi.Text = string.IsNullOrWhiteSpace(c.BayiAdi) ? c.AdSoyadUnvan : c.BayiAdi;
            if (string.IsNullOrWhiteSpace(txtMusteriAdi.Text)) txtMusteriAdi.Text = c.AdSoyadUnvan;
            if (string.IsNullOrWhiteSpace(txtTelefon.Text)) txtTelefon.Text = c.Telefon;
        }
    }

    // ── Toptancı & Parça Maliyetleri ───────────────────────────────────────

    private async void PckToptanci_EmptyTapped(object? sender, EventArgs e)
    {
        var (okTop, topListe, err) = await _apiService.GetAsync<List<ToptanciListeDto>>("Toptanci/liste");
        if (okTop && topListe != null)
        {
            _toptancilar = topListe.Where(t => !string.IsNullOrWhiteSpace(t.FirmaAdi)).ToList();
            pckToptanci.ItemsSource = _toptancilar.Select(t => t.FirmaAdi).ToList();
        }

        if (_toptancilar.Count == 0)
        {
            await GlassModal.AlertAsync(this, "Toptancı Bulunamadı",
                string.IsNullOrWhiteSpace(err)
                    ? "Kayıtlı toptancı bulunamadı. Önce Toptancılar sayfasından toptancı ekleyin."
                    : $"Toptancılar yüklenemedi: {err}",
                "Tamam");
        }
        else
        {
            var secenekler = _toptancilar.Select(t => t.FirmaAdi).ToArray();
            var secim = await GlassModal.SheetAsync(this, "Toptancı Seçin", "İptal", null, secenekler);
            if (!string.IsNullOrWhiteSpace(secim) && secim != "İptal")
            {
                int idx = Array.IndexOf(secenekler, secim);
                if (idx >= 0) pckToptanci.SelectedIndex = idx;
            }
        }
    }

    private async void BtnParcaEkle_Clicked(object? sender, EventArgs e)
    {
        if (pckToptanci.SelectedIndex < 0 || pckToptanci.SelectedIndex >= _toptancilar.Count)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Lütfen bir toptancı seçin.", "Tamam");
            return;
        }

        var parcaAdi = txtParcaAdi.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(parcaAdi))
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Lütfen parça adını girin.", "Tamam");
            return;
        }

        if (!int.TryParse(txtParcaAdet.Text, out var adet) || adet <= 0) adet = 1;
        if (!TryParseDecimal(txtParcaFiyatUsd.Text, out var birimUsd) || birimUsd <= 0)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Geçerli bir birim fiyat ($) girin.", "Tamam");
            return;
        }

        var top = _toptancilar[pckToptanci.SelectedIndex];
        _parcalar.Add(new ServisParcaItemDto
        {
            ToptanciID = top.ID,
            ToptanciAdi = top.FirmaAdi,
            ParcaAdi = parcaAdi,
            Adet = adet,
            BirimFiyati = birimUsd
        });

        txtParcaAdi.Text = string.Empty;
        txtParcaAdet.Text = "1";
        txtParcaFiyatUsd.Text = string.Empty;

        RenderParcalar();
    }

    private void RenderParcalar()
    {
        pnlParcaListesi.Children.Clear();
        foreach (var item in _parcalar.ToList())
        {
            var rowBorder = new Border
            {
                BackgroundColor = Color.FromArgb("#0A0E17"),
                Stroke = Color.FromArgb("#1E283B"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Padding = new Thickness(12, 8)
            };

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8
            };

            var sol = new VerticalStackLayout { Spacing = 1 };
            sol.Children.Add(new Label { Text = item.ParcaAdi, TextColor = Colors.White, FontSize = 13, FontAttributes = FontAttributes.Bold });
            sol.Children.Add(new Label { Text = item.ToptanciAdi, TextColor = Color.FromArgb("#94A3B8"), FontSize = 11 });

            var fiyatLbl = new Label
            {
                Text = item.FiyatOzet,
                TextColor = Color.FromArgb("#38BDF8"),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                VerticalOptions = LayoutOptions.Center
            };

            var silBtn = new Button
            {
                Text = "Sil",
                BackgroundColor = Color.FromArgb("#22EF4444"),
                TextColor = Color.FromArgb("#FCA5A5"),
                BorderColor = Color.FromArgb("#66EF4444"),
                BorderWidth = 1,
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 8,
                HeightRequest = 32,
                Padding = new Thickness(10, 0)
            };
            silBtn.Clicked += (_, _) =>
            {
                _parcalar.Remove(item);
                RenderParcalar();
            };

            grid.Add(sol, 0, 0);
            grid.Add(fiyatLbl, 1, 0);
            grid.Add(silBtn, 2, 0);
            rowBorder.Content = grid;
            pnlParcaListesi.Children.Add(rowBorder);
        }

        GuncelleMaliyetOzet();
    }

    private void GuncelleMaliyetOzet()
    {
        lblParcaSayisi.Text = $"{_parcalar.Count} Parça";
        decimal toplamUsd = _parcalar.Sum(p => p.ToplamTutar);
        decimal toplamTl = Math.Round(toplamUsd * _usdKur, 2);
        TryParseDecimal(txtFiyat.Text, out var servisUcreti);
        decimal netKar = Math.Round(servisUcreti - toplamTl, 2);

        lblMaliyetOzet.Text = $"{_parcalar.Count} Parça: ${toplamUsd:N2} (~{toplamTl:N2} ₺) | Net Kâr: {(netKar >= 0 ? "+" : "")}{netKar:N2} ₺";
        lblMaliyetOzet.TextColor = netKar >= 0 ? Color.FromArgb("#10B981") : Color.FromArgb("#EF4444");
    }

    // ── Ödeme, Kısmi Ödeme & Vade Hesaplamaları ───────────────────────────

    private void PckOdemeTuru_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var secim = pckOdemeTuru.SelectedItem?.ToString() ?? "Nakit";
        bool kismi = secim == "Kısmi Ödeme";
        bool veresiye = secim == "Veresiye" || kismi;

        pnlKismiOdeme.IsVisible = kismi;
        pnlVade.IsVisible = veresiye;
        GuncelleKalanBorc();
    }

    private void TxtFiyat_TextChanged(object? sender, TextChangedEventArgs e)
    {
        GuncelleKalanBorc();
        GuncelleMaliyetOzet();
    }

    private void TxtOdenenTutar_TextChanged(object? sender, TextChangedEventArgs e)
        => GuncelleKalanBorc();

    private void GuncelleKalanBorc()
    {
        TryParseDecimal(txtFiyat.Text, out var ucret);
        TryParseDecimal(txtOdenenTutar.Text, out var odenen);
        var kalan = Math.Max(0, ucret - odenen);
        lblKalanBorc.Text = $"Kalan Borç: {kalan:N2} ₺";
    }

    private void BtnVadeEkle_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.CommandParameter?.ToString(), out var gun))
        {
            dpVadeTarihi.Date = DateTime.Today.AddDays(gun);
            GuncelleVadeOzet();
        }
    }

    private void DpVadeTarihi_DateSelected(object? sender, DateChangedEventArgs e)
        => GuncelleVadeOzet();

    private void GuncelleVadeOzet()
    {
        var tarih = dpVadeTarihi.Date ?? DateTime.Today.AddDays(7);
        int gunFark = (int)(tarih.Date - DateTime.Today).TotalDays;
        lblVadeOzet.Text = gunFark >= 0
            ? $"⏱️ {gunFark} gün sonra ({tarih:dd.MM.yyyy})"
            : $"⚠️ {Math.Abs(gunFark)} gün geçmiş ({tarih:dd.MM.yyyy})";
    }

    // ── Kaydet (Masaüstüyle Birebir Aynı Akış) ────────────────────────────

    private async void BtnKaydet_Clicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtMusteriAdi.Text) ||
            string.IsNullOrWhiteSpace(txtTelefon.Text) ||
            string.IsNullOrWhiteSpace(txtMarka.Text) ||
            string.IsNullOrWhiteSpace(txtModel.Text) ||
            string.IsNullOrWhiteSpace(txtAriza.Text))
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Lütfen * ile işaretli zorunlu alanları doldurun.", "Tamam");
            return;
        }

        var odemeTuru = pckOdemeTuru.SelectedItem?.ToString() ?? "Nakit";
        var servisDurumu = pckServisDurumu.SelectedItem?.ToString() ?? "Bekliyor";
        var pesinYontem = pckPesinYontem.SelectedItem?.ToString() ?? "Nakit";
        bool isVeresiye = odemeTuru == "Veresiye" || odemeTuru == "Kısmi Ödeme";
        DateTime? vadeTarihi = isVeresiye ? (dpVadeTarihi.Date ?? DateTime.Today.AddDays(7)) : null;

        TryParseDecimal(txtFiyat.Text, out var servisUcreti);
        TryParseDecimal(txtOdenenTutar.Text, out var pesinOdenen);

        if (odemeTuru == "Kısmi Ödeme" && servisUcreti > 0 && pesinOdenen >= servisUcreti)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Kısmi ödemede şimdi ödenen tutar toplam ücretten küçük olmalıdır.", "Tamam");
            return;
        }

        int? branchId = null;
        if (pckSube.SelectedIndex >= 0 && pckSube.SelectedIndex < _subeler.Count)
            branchId = _subeler[pckSube.SelectedIndex].BranchId;
        else if (AppSession.ActiveBranchId > 0)
            branchId = AppSession.ActiveBranchId;

        var kayitTarihi = (dpKayitTarihi.Date ?? DateTime.Today).Date + (tpKayitSaati.Time ?? DateTime.Now.TimeOfDay);

        btnKaydet.IsEnabled = false;
        loadingIndicator.IsRunning = true;
        loadingIndicator.IsVisible = true;

        try
        {
            var dto = new CreateKayitliCihazDto
            {
                KayitTarihi = kayitTarihi,
                TeslimTarihi = servisDurumu == "Teslim Edildi" ? DateTime.Now : null,
                IsimSoyisim = txtMusteriAdi.Text.Trim(),
                CepTelefonu = txtTelefon.Text.Trim(),
                BayiAdi = txtBayiAdi.Text?.Trim() ?? string.Empty,
                EPosta = txtEPosta.Text?.Trim() ?? string.Empty,
                Adres = txtAdres.Text?.Trim() ?? string.Empty,
                CihazTuru = pckCihazTuru.SelectedItem?.ToString() ?? "Cep Telefonu",
                Marka = txtMarka.Text.Trim(),
                Model = txtModel.Text.Trim(),
                IMEI = txtImei.Text?.Trim() ?? string.Empty,
                Ariza = txtAriza.Text.Trim(),
                YapilanIslem = txtYapilanIslem.Text?.Trim() ?? string.Empty,
                EkBilgiler = txtEkBilgiler.Text?.Trim() ?? string.Empty,
                ServisDurumu = servisDurumu,
                ServisTeknisyen = string.IsNullOrWhiteSpace(txtTeknisyen.Text) ? AppSession.FullName : txtTeknisyen.Text.Trim(),
                FiyatBilgisi = txtFiyat.Text?.Trim() ?? string.Empty,
                OdemeTuru = odemeTuru,
                SonOdemeTarihi = vadeTarihi,
                OdenenTutar = odemeTuru == "Kısmi Ödeme" ? pesinOdenen : null,
                PesinOdemeYontemi = odemeTuru == "Kısmi Ödeme" ? pesinYontem : null,
                Yeni = chkYeni.IsChecked,
                Eski = chkEski.IsChecked,
                TamirGormus = chkTamirGormus.IsChecked,
                Garantili = chkGarantili.IsChecked,
                Garantisiz = chkGarantisiz.IsChecked,
                ServisGarantili = chkServisGarantili.IsChecked,
                YedeklemeYapilsin = chkYedekleme.IsChecked,
                ToptanciID = _parcalar.Count > 0 ? _parcalar[0].ToptanciID : 0,
                ParcaAdi = _parcalar.Count > 0 ? string.Join(", ", _parcalar.Select(x => x.ParcaAdi)) : string.Empty,
                ParcaAdet = _parcalar.Count > 0 ? _parcalar.Sum(x => x.Adet) : 1,
                ParcaBirimFiyati = _parcalar.Count > 0 ? _parcalar.Sum(x => x.ToplamTutar) : 0,
                Parcalar = _parcalar.ToList(),
                BranchId = branchId,
                BranchID = branchId
            };

            int targetId = _kayitId;
            if (_kayitId > 0)
            {
                var (upOk, upErr) = await _apiService.UpdateServisAsync(_kayitId, dto);
                if (!upOk)
                {
                    await GlassModal.AlertAsync(this, "Hata", upErr, "Tamam");
                    return;
                }
            }
            else
            {
                var (success, createdId, error) = await _apiService.CreateServisWithIdAsync(dto);
                if (!success)
                {
                    await GlassModal.AlertAsync(this, "Hata", error, "Tamam");
                    return;
                }
                targetId = createdId;
            }

            // Veresiye & Kısmi Ödeme entegrasyonu (masaüstüyle birebir aynı)
            if (targetId > 0 && isVeresiye && servisUcreti > 0)
            {
                try
                {
                    string srvNo = $"SRV-{targetId:D6}";
                    var (okCust, custRaw, _) = await _apiService.PostAsync<object, string>("Veresiye/customers/get-or-create", new
                    {
                        FullName = dto.IsimSoyisim,
                        Phone = dto.CepTelefonu
                    });

                    int custId = ParseIntFromResponse(custRaw);
                    if (okCust && custId > 0)
                    {
                        string aciklama = $"Servis Borcu: {srvNo} ({dto.Marka} {dto.Model} - {dto.Ariza})";
                        await _apiService.PostAsync<object, object>("Veresiye/debts/by-ref", new
                        {
                            CustomerId = custId,
                            Tutar = servisUcreti,
                            Aciklama = aciklama,
                            RefTag = srvNo,
                            DueDate = vadeTarihi
                        });

                        await _apiService.PutAsync($"Veresiye/cihaz-son-odeme/{targetId}", new { SonOdemeTarihi = vadeTarihi });

                        if (odemeTuru == "Kısmi Ödeme" && pesinOdenen > 0 && pesinOdenen < servisUcreti)
                        {
                            await _apiService.PostAsync<object, object>("Veresiye/tahsilat-by-ref", new
                            {
                                RefTag = srvNo,
                                TahsilatTutari = pesinOdenen,
                                OdemeTuru = pesinYontem,
                                KalanVadeTarihi = vadeTarihi
                            });
                        }
                    }
                }
                catch { }
            }
            else if (_kayitId > 0 && !isVeresiye)
            {
                try
                {
                    await _apiService.DeleteAsync($"Veresiye/debts/by-ref?refTag={Uri.EscapeDataString($"SRV-{_kayitId:D6}")}");
                    await _apiService.PutAsync($"Veresiye/cihaz-son-odeme/{_kayitId}", new { SonOdemeTarihi = (DateTime?)null });
                }
                catch { }
            }

            string basariMesaj = _kayitId > 0
                ? $"Servis kaydı (SRV-{_kayitId:D6}) başarıyla güncellendi."
                : (targetId > 0
                    ? $"Yeni servis kaydı (SRV-{targetId:D6}) başarıyla oluşturuldu."
                    : "Yeni servis kaydı başarıyla oluşturuldu.");

            if (odemeTuru == "Kısmi Ödeme" && servisUcreti > 0)
            {
                basariMesaj += $"\n\nPeşin ({pesinYontem}): {pesinOdenen:N2} ₺\nKalan Borç: {(servisUcreti - pesinOdenen):N2} ₺";
            }

            await GlassModal.AlertAsync(this, "Başarılı", basariMesaj, "Tamam");

            if (targetId > 0 && (servisDurumu == "Tamamlandı" || servisDurumu == "Teslim Edildi" || servisDurumu == "Fiyat Onayı Bekliyor"))
            {
                bool wa = await GlassModal.ConfirmAsync(this, "Müşteri Bildirimi", "Müşteriye WhatsApp üzerinden takip linki göndermek ister misiniz?", "Gönder", "Hayır");
                if (wa)
                {
                    var link = $"{ApiService.WEB_URL}/takip/SRV-{targetId:D6}";
                    await MobileActions.OpenWhatsAppAsync(dto.CepTelefonu,
                        $"Merhaba {dto.IsimSoyisim},\n{dto.Marka} {dto.Model} cihazınız servis kaydına alınmıştır (Durum: {servisDurumu}).\nTakip linki: {link}");
                }
            }

            await Navigation.PopAsync();
        }
        finally
        {
            btnKaydet.IsEnabled = true;
            loadingIndicator.IsRunning = false;
            loadingIndicator.IsVisible = false;
        }
    }

    private static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var clean = text.Trim().Replace("₺", "").Replace("$", "").Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    private static int ParseIntFromResponse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        if (int.TryParse(raw.Trim(), out var direct)) return direct;
        try
        {
            var obj = Newtonsoft.Json.Linq.JObject.Parse(raw);
            var tok = obj["customerId"] ?? obj["CustomerId"] ?? obj["CustomerID"] ?? obj["id"] ?? obj["ID"];
            if (tok != null) return tok.ToObject<int>();
        }
        catch { }
        return 0;
    }

    // ── Düzenleme Modu Hızlı Aksiyonlar ────────────────────────────────────

    private async void BtnAra_Clicked(object? sender, EventArgs e)
        => await MobileActions.CallPhoneAsync(txtTelefon.Text);

    private async void BtnTakipLinki_Clicked(object? sender, EventArgs e)
    {
        if (_kayitId <= 0) return;
        var link = $"{ApiService.WEB_URL}/takip/SRV-{_kayitId:D6}";
        var msg = $"Merhaba {txtMusteriAdi.Text},\n{txtMarka.Text} {txtModel.Text} cihazınızın servis durumunu buradan takip edebilirsiniz:\n{link}";
        await MobileActions.OpenWhatsAppAsync(txtTelefon.Text, msg);
    }

    private async void BtnFiyatOnay_Clicked(object? sender, EventArgs e)
    {
        if (_kayitId <= 0) return;
        var fiyat = txtFiyat.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(fiyat))
        {
            fiyat = await GlassModal.PromptAsync(this, "Fiyat Onayı", "Onaylanacak fiyat (₺):", "Gönder", "İptal", keyboard: Keyboard.Numeric) ?? "";
            if (string.IsNullOrWhiteSpace(fiyat)) return;
        }

        await _apiService.PostAsync<object, object>("kayitlicihazlar/fiyat-onay-bekliyor", new { KayitId = _kayitId, Fiyat = fiyat });
        var link = $"{ApiService.WEB_URL}/takip/onay/SRV-{_kayitId:D6}";
        var msg = $"Merhaba {txtMusteriAdi.Text},\n{txtMarka.Text} {txtModel.Text} cihazınız için tahmini işlem ücreti {fiyat} ₺ olarak belirlenmiştir. Onaylamak için:\n{link}";
        await MobileActions.OpenWhatsAppAsync(txtTelefon.Text, msg);
    }

    private async void BtnDisServis_Clicked(object? sender, EventArgs e)
    {
        if (_kayitId <= 0) return;
        var bayi = await GlassModal.PromptAsync(this, "Dış Servise Taşı", "Gönderilecek Yetkili Bayi / Firma:", "Taşı", "İptal");
        if (string.IsNullOrWhiteSpace(bayi)) return;

        var (ok, _, err) = await _apiService.PostAsync<object, object>("DisServis/tasima", new { KayitId = _kayitId, YetkiliBayi = bayi.Trim() });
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
        if (_kayitId <= 0) return;
        bool onay = await GlassModal.ConfirmAsync(this, "Kayıt Sil", $"SRV-{_kayitId:D6} kaydını kalıcı olarak silmek istiyor musunuz?", "Evet, Sil", "İptal");
        if (!onay) return;

        var (ok, err) = await _apiService.DeleteAsync($"kayitlicihazlar/{_kayitId}");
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

    private class MusteriAramaItem
    {
        public string IsimSoyisim { get; set; } = "";
        public string CepTelefonu { get; set; } = "";
        public string BayiAdi { get; set; } = "";
        public string Adres { get; set; } = "";
        public string EPosta { get; set; } = "";
    }
}

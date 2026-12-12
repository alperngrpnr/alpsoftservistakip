using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace alpsoftservistakip
{
    public partial class PageStokSatis : Page
    {
        private readonly List<SepetKalemi> _sepet = new List<SepetKalemi>();

        public PageStokSatis()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await CarileriGetir();
            cmbOdeme.SelectedIndex = 0;
            await ComboBoxlariDoldur();
        }

        private async void FiltreDegisti(object sender, SelectionChangedEventArgs e)
        {
            // Burada dgPopupUrunler'i SQL sorgusuyla veya 
            // daha önce çektiğin listeyi süzerek güncelle
            await StokListesiniGetir();
        }

        private async Task StokListesiniGetir()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    StokFiltreDto filtre =
                        new StokFiltreDto
                        {
                            MarkaId =
                                cmbFiltreMarka.SelectedValue != null
                                ? (int?)Convert.ToInt32(
                                    cmbFiltreMarka.SelectedValue)
                                : null,

                            KategoriId =
                                cmbFiltreKategori.SelectedValue != null
                                ? (int?)Convert.ToInt32(
                                    cmbFiltreKategori.SelectedValue)
                                : null,

                            ModelId =
                                cmbFiltreModel.SelectedValue != null
                                ? (int?)Convert.ToInt32(
                                    cmbFiltreModel.SelectedValue)
                                : null
                        };

                    string json =
                        Newtonsoft.Json.JsonConvert
                        .SerializeObject(filtre);

                    StringContent content =
                        new StringContent(
                            json,
                            System.Text.Encoding.UTF8,
                            "application/json");

                    HttpResponseMessage response =
                        await client.PostAsync(
                            (ApiConfig.Api + "/Stok/FiltreliListe"),
                            content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Ürünler alınamadı.");

                        return;
                    }

                    string sonuc =
                        await response.Content.ReadAsStringAsync();

                    List<StokUrunListeDto> liste =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<StokUrunListeDto>>(sonuc);

                    dgPopupUrunler.ItemsSource = liste;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Liste hatası: " + ex.Message);
            }
        }
        private async Task ComboBoxlariDoldur()
        {
            try
            {
                using (HttpClient client =
                    global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers
                        .AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    HttpResponseMessage response =
                        await client.GetAsync(
                            (ApiConfig.Api + "/Stok/FiltreVerileri"));

                    if (!response.IsSuccessStatusCode)
                        return;

                    string json =
                        await response.Content
                        .ReadAsStringAsync();

                    FiltreVerileriDto veri =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<FiltreVerileriDto>(
                            json);

                    cmbFiltreMarka.ItemsSource =
                        veri.Markalar;
                    cmbFiltreMarka.DisplayMemberPath =
                        "MarkaAd";
                    cmbFiltreMarka.SelectedValuePath =
                        "Id";

                    cmbFiltreKategori.ItemsSource =
                        veri.Kategoriler;
                    cmbFiltreKategori.DisplayMemberPath =
                        "KategoriAd";
                    cmbFiltreKategori.SelectedValuePath =
                        "Id";

                    cmbFiltreModel.ItemsSource =
                        veri.Modeller;
                    cmbFiltreModel.DisplayMemberPath =
                        "ModelAd";
                    cmbFiltreModel.SelectedValuePath =
                        "Id";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Veri çekme hatası: "
                    + ex.Message);
            }
        }
        private async Task CarileriGetir()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    HttpResponseMessage response =
                        await client.GetAsync(
                            (ApiConfig.Api + "/cariler"));

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Cariler alınamadı.",
                            "Hata",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    string json =
                        await response.Content.ReadAsStringAsync();

                    List<CariListeDto> liste =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<CariListeDto>>(json);

                    cmbCariler.ItemsSource = liste;

                    cmbCariler.DisplayMemberPath =
                        "AdSoyadUnvan";

                    cmbCariler.SelectedValuePath =
                        "CariID";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Cariler yüklenirken hata oluştu: "
                    + ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void txtBarkodAra_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                UrunuSepeteEkle(txtBarkodAra.Text.Trim());
                txtBarkodAra.Clear();
            }
        }

        private async void btnDetayliArama_Click(object sender, RoutedEventArgs e)
        {
            PopupDetayliArama.Visibility = Visibility.Visible;
            txtPopupArama.Clear();
            await PopupUrunleriGetir();
            txtPopupArama.Focus();
        }

        private void btnPopupKapat_Click(object sender, RoutedEventArgs e)
        {
            PopupDetayliArama.Visibility = Visibility.Collapsed;
        }

        private async void txtPopupArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            await PopupUrunleriGetir(txtPopupArama.Text.Trim());
        }

        private async Task PopupUrunleriGetir(string kelime = "")
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    string url =
                        (ApiConfig.Api + "/Stok/Urunler");

                    if (!string.IsNullOrWhiteSpace(kelime))
                    {
                        url += "?arama=" +
                            Uri.EscapeDataString(kelime);
                    }

                    HttpResponseMessage response =
                        await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Ürünler alınamadı.",
                            "Hata",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    string json =
                        await response.Content.ReadAsStringAsync();

                    List<StokUrunListeDto> liste =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<StokUrunListeDto>>(json);

                    dgPopupUrunler.ItemsSource = liste;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Ürünler yüklenirken hata oluştu: " +
                    ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void dgPopupUrunler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgPopupUrunler.SelectedItem is StokUrunListeDto urun)
            {
                SepeteUrunDtoEkle(urun.UrunID, urun.UrunAdi, urun.SatisFiyati);
                PopupDetayliArama.Visibility = Visibility.Collapsed;
                return;
            }

            if (dgPopupUrunler.SelectedItem is DataRowView row)
            {
                string barkod = row["Barkod"]?.ToString();
                if (string.IsNullOrEmpty(barkod)) barkod = row["UrunKodu"]?.ToString();

                if (!string.IsNullOrEmpty(barkod))
                {
                    UrunuSepeteEkle(barkod);
                    PopupDetayliArama.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void SepeteUrunDtoEkle(int urunId, string urunAdi, decimal satisFiyati)
        {
            var mevcut = _sepet.FirstOrDefault(x => x.UrunID == urunId);
            if (mevcut != null)
            {
                mevcut.Adet += 1;
            }
            else
            {
                _sepet.Add(new SepetKalemi
                {
                    UrunID = urunId,
                    UrunAdi = urunAdi,
                    BirimFiyat = satisFiyati,
                    Adet = 1
                });
            }

            SepetGuncelle();
        }

        private async void UrunuSepeteEkle(string barkod)
        {
            if (string.IsNullOrWhiteSpace(barkod))
                return;

            try
            {
                using (HttpClient client =
                    global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers
                        .AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    HttpResponseMessage response =
                        await client.GetAsync(
                            (ApiConfig.Api + "/Stok/Barkod/")
                            + Uri.EscapeDataString(
                                barkod));

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Ürün bulunamadı.",
                            "Uyarı",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    string json =
                        await response.Content
                        .ReadAsStringAsync();

                    StokUrunSecDto urun =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject
                        <StokUrunSecDto>(json);

                    SepeteUrunDtoEkle(urun.UrunID, urun.UrunAdi, urun.SatisFiyati);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SepetGuncelle()
        {
            dgSepet.ItemsSource = null;
            dgSepet.ItemsSource = _sepet.Select(x => new
            {
                x.UrunID,
                x.UrunAdi,
                x.Adet,
                x.BirimFiyat,
                Tutar = x.Adet * x.BirimFiyat
            }).ToList();

            decimal toplam = _sepet.Sum(x => x.Adet * x.BirimFiyat);
            lblToplam.Text = "$" + toplam.ToString("N2");
        }

        private void btnSepetSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int urunId)
            {
                var item = _sepet.FirstOrDefault(x => x.UrunID == urunId);
                if (item != null)
                {
                    _sepet.Remove(item);
                    SepetGuncelle();
                }
            }
        }

        private void cmbOdeme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pnlVeresiyeVade == null) return;
            string secilen = (cmbOdeme.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            bool isVeresiye = secilen.IndexOf("Veresiye", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isKismi = secilen.IndexOf("Kısmi", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isVeresiye || isKismi)
            {
                pnlVeresiyeVade.Visibility = Visibility.Visible;
                if (!dpVeresiyeVade.SelectedDate.HasValue)
                    dpVeresiyeVade.SelectedDate = DateTime.Today.AddDays(15);
            }
            else
            {
                pnlVeresiyeVade.Visibility = Visibility.Collapsed;
            }

            if (pnlKismiSatis != null)
            {
                pnlKismiSatis.Visibility = isKismi ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private async void btnSatisTamamla_Click(
     object sender,
     RoutedEventArgs e)
        {
            if (_sepet.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Sepet boş.",
                    "Uyarı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                int? musteriId = null;

                if (cmbCariler.SelectedValue != null)
                {
                    musteriId =
                        Convert.ToInt32(
                            cmbCariler.SelectedValue);
                }

                string odeme =
                    (cmbOdeme.SelectedItem as ComboBoxItem)
                    ?.Content?.ToString()
                    ?? "Nakit";

                if ((odeme == "Veresiye" || odeme == "Kısmi Ödeme") && (!musteriId.HasValue || musteriId.Value <= 0))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        $"{odeme} satış yapabilmek için lütfen 'Müşteri / Cari' alanından bir cari müşteri seçiniz.",
                        "Cari Seçimi Zorunlu",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                decimal pesinOdenenTl = 0;
                string pesinOdemeYontemi = "Nakit";
                decimal kur = await DovizKuruHelper.GetUsdRateAsync();
                decimal toplamUsd = _sepet.Sum(x => x.Adet * x.BirimFiyat);
                decimal kasaTutarTl = Math.Round(toplamUsd * kur, 2);

                if (odeme == "Kısmi Ödeme")
                {
                    string ham = (txtKismiOdenenTl?.Text ?? "").Trim().Replace(",", ".");
                    if (!decimal.TryParse(ham, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pesinOdenenTl) || pesinOdenenTl <= 0)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kısmi ödeme için geçerli bir peşin ödeme tutarı (₺) giriniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    if (pesinOdenenTl >= kasaTutarTl)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Peşin ödenen tutar ({pesinOdenenTl:N2} ₺), toplam satış tutarından ({kasaTutarTl:N2} ₺) küçük olmalıdır. Tamamını tahsil ediyorsanız Nakit/Kart seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    pesinOdemeYontemi = (cmbKismiOdemeYontemi?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";
                }
                int? seciliSubeId = Class1.AktifSubeId > 0 ? Class1.AktifSubeId : (int?)null;

                string aciklama = txtAciklama.Text;
                if (string.IsNullOrWhiteSpace(aciklama))
                {
                    aciklama = $"Perakende Satış (${toplamUsd:N2} × {kur:N2} ₺)";
                }
                else if (!aciklama.Contains("$"))
                {
                    aciklama = $"{aciklama} (${toplamUsd:N2} × {kur:N2} ₺)";
                }

                SatisTamamlaDto model =
                    new SatisTamamlaDto
                    {
                        MusteriId = musteriId,
                        OdemeTuru = odeme,
                        Aciklama = aciklama,
                        BranchId = seciliSubeId,
                        Kur = kur,
                        KasaTutarTl = kasaTutarTl,
                        Kalemler = new List<SatisKalemDto>()
                    };

                foreach (var item in _sepet)
                {
                    model.Kalemler.Add(
                        new SatisKalemDto
                        {
                            UrunID = item.UrunID,
                            Adet = item.Adet,
                            BirimFiyat = item.BirimFiyat
                        });
                }

                using (HttpClient client =
                    global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers
                        .AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    string json =
                        Newtonsoft.Json.JsonConvert
                        .SerializeObject(model);

                    StringContent content =
                        new StringContent(
                            json,
                            System.Text.Encoding.UTF8,
                            "application/json");

                    HttpResponseMessage response =
                        await client.PostAsync(
                            (ApiConfig.Api + "/Satis/Tamamla"),
                            content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Satış kaydedilemedi.",
                            "Hata",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    string sonucJson =
                        await response.Content
                        .ReadAsStringAsync();

                    SatisTamamlaSonucDto sonuc =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<SatisTamamlaSonucDto>(
                            sonucJson);

                    if (musteriId.HasValue && musteriId.Value > 0)
                    {
                        try
                        {
                            DateTime? vadeTarihi = (odeme == "Veresiye" || odeme == "Kısmi Ödeme")
                                ? (dpVeresiyeVade?.SelectedDate ?? DateTime.Today.AddDays(15))
                                : (DateTime?)null;

                            var borcHareket = new CariHareketEkleDto
                            {
                                CariID = musteriId.Value,
                                IslemTipi = "Borc",
                                Tutar = kasaTutarTl,
                                OdemeTuru = odeme,
                                Aciklama = $"Satış: {sonuc.FisNo} ({aciklama})",
                                VadeTarihi = vadeTarihi
                            };
                            var borcContent = new StringContent(
                                Newtonsoft.Json.JsonConvert.SerializeObject(borcHareket),
                                System.Text.Encoding.UTF8,
                                "application/json");
                            await client.PostAsync(ApiConfig.Api + "/Cariler/hareket", borcContent);

                            if (odeme == "Kısmi Ödeme" && pesinOdenenTl > 0)
                            {
                                var tahsilatHareket = new CariHareketEkleDto
                                {
                                    CariID = musteriId.Value,
                                    IslemTipi = "Tahsilat",
                                    Tutar = pesinOdenenTl,
                                    OdemeTuru = pesinOdemeYontemi,
                                    Aciklama = $"Peşinat ({sonuc.FisNo})"
                                };
                                var tahContent = new StringContent(
                                    Newtonsoft.Json.JsonConvert.SerializeObject(tahsilatHareket),
                                    System.Text.Encoding.UTF8,
                                    "application/json");
                                await client.PostAsync(ApiConfig.Api + "/Cariler/hareket", tahContent);
                            }
                            else if (odeme != "Veresiye" && odeme != "Kısmi Ödeme" && kasaTutarTl > 0)
                            {
                                var tahsilatHareket = new CariHareketEkleDto
                                {
                                    CariID = musteriId.Value,
                                    IslemTipi = "Tahsilat",
                                    Tutar = kasaTutarTl,
                                    OdemeTuru = odeme,
                                    Aciklama = $"Satış Tahsilatı ({sonuc.FisNo})"
                                };
                                var tahContent = new StringContent(
                                    Newtonsoft.Json.JsonConvert.SerializeObject(tahsilatHareket),
                                    System.Text.Encoding.UTF8,
                                    "application/json");
                                await client.PostAsync(ApiConfig.Api + "/Cariler/hareket", tahContent);
                            }
                        }
                        catch (Exception cEx)
                        {
                            Console.WriteLine("Cari hareket ekleme hatasi: " + cEx.Message);
                        }
                    }

                    if (odeme == "Veresiye" || odeme == "Kısmi Ödeme")
                    {
                        try
                        {
                            var seciliCari = cmbCariler.SelectedItem as CariListeDto;
                            string cariAd = seciliCari?.AdSoyadUnvan ?? "Veresiye Cari";
                            string cariTel = seciliCari?.Telefon ?? "";
                            int custId = await VeresiyeService.GetOrCreateCustomerByNamePhoneAsync(cariAd, cariTel);
                            if (custId > 0)
                            {
                                DateTime? vade = dpVeresiyeVade?.SelectedDate ?? DateTime.Today.AddDays(15);
                                await VeresiyeService.AddVeresiyeBorcAsync(
                                    custId,
                                    kasaTutarTl,
                                    $"{odeme} Satış: {sonuc.FisNo} ({aciklama})",
                                    sonuc.FisNo,
                                    dueDate: vade);

                                if (odeme == "Kısmi Ödeme" && pesinOdenenTl > 0)
                                {
                                    await VeresiyeService.TahsilatByRefAsync(sonuc.FisNo, pesinOdenenTl, pesinOdemeYontemi, vade);
                                }
                            }
                        }
                        catch (Exception vEx)
                        {
                            Console.WriteLine("Veresiye defterine ekleme hatasi: " + vEx.Message);
                        }
                    }

                    if (odeme == "Kısmi Ödeme")
                    {
                        decimal kalanBorc = Math.Max(0, kasaTutarTl - pesinOdenenTl);
                        DateTime vadeGoster = dpVeresiyeVade?.SelectedDate ?? DateTime.Today.AddDays(15);
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            $"✅ Kısmi ödemeli satış tamamlandı.\n\n• Toplam Tutar: {kasaTutarTl:N2} ₺\n• Peşin Alınan ({pesinOdemeYontemi}): {pesinOdenenTl:N2} ₺\n• Kalan Borç: {kalanBorc:N2} ₺\n• Kalan Ödeme Tarihi: {vadeGoster:dd.MM.yyyy}",
                            "Satış Tamamlandı",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    else
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Satış tamamlandı.",
                            "Bilgi",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }

                    FisOnizlemeGoster(
                        sonuc.FisNo,
                        sonuc.ToplamTutar);

                    _sepet.Clear();

                    if (Window.GetWindow(this)
                        is Window3 window)
                    {
                        window.ShowOverlayPage(
                            new PageStokTakibi());
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Satış kaydı sırasında hata: "
                    + ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void FisOnizlemeGoster(string fisNo, decimal toplam)
        {
            var fisData = new
            {
                SirketAdi = Services.NotificationService.GetGecerliFirmaAdi(),
                FisNo = fisNo,
                Tarih = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                Toplam = toplam,
                Kalemler = _sepet.Select(x => new
                {
                    x.UrunAdi,
                    x.Adet,
                    Tutar = x.Adet * x.BirimFiyat
                }).ToList()
            };

            var fis = new Controls.SatisFisi { DataContext = fisData };
            WpfPrintService.ShowPrintPreview(fis, $"Satış Fişi - {fisNo}");
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is Window3 window)
            {
                window.GoBack();
            }
        }

        private sealed class SepetKalemi
        {
            public int UrunID { get; set; }
            public string UrunAdi { get; set; }
            public decimal BirimFiyat { get; set; }
            public int Adet { get; set; }
        }
    }
}

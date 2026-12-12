using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Data.SqlClient;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using alpsoftservistakip.ViewModels;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageCariDetay : Page
    {
        private int _cariId;
        private string _sayfaModu = ""; // Borçlandırma veya Tahsilat belirlemek için
        private bool _suppressDateEvents = false;
        private DateTime? _initBaslangic;
        private DateTime? _initBitis;

        public PageCariDetay(int cariId, DateTime? baslangic = null, DateTime? bitis = null)
        {
            InitializeComponent();
            _cariId = cariId;
            _initBaslangic = baslangic;
            _initBitis = bitis;
            this.Loaded += PageCariDetay_Loaded;
            this.IsVisibleChanged += PageCariDetay_IsVisibleChanged;
        }

        private async void PageCariDetay_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsVisible)
            {
                await CariBilgileriniDoldur();
                await CariHareketleriniGetir(dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
            }
        }

        private async void PageCariDetay_Loaded(object sender, RoutedEventArgs e)
        {
            if (_initBaslangic.HasValue || _initBitis.HasValue)
            {
                _suppressDateEvents = true;
                if (dpBaslangic != null) dpBaslangic.SelectedDate = _initBaslangic;
                if (dpBitis != null) dpBitis.SelectedDate = _initBitis;
                _suppressDateEvents = false;
                _initBaslangic = null;
                _initBitis = null;
            }
            await CariBilgileriniDoldur();
            await CariHareketleriniGetir(dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
        }

        private async Task CariBilgileriniDoldur()
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var response = await client.GetAsync($"{ApiConfig.Api}/Cariler/{_cariId}");
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari bilgileri yüklenemedi: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<CariDetayDto>(json);
                    
                    string unvan = dto.AdSoyadUnvan ?? "";
                    decimal bakiye = dto.GuncelBakiye;

                    txtMusteriAdi.Text = unvan + " - Cari Hesabı";
                    txtGuncelBakiye.Text = bakiye.ToString("N2", new System.Globalization.CultureInfo("tr-TR")) + " ₺";

                    txtYetkiliAdSoyad.Text = !string.IsNullOrWhiteSpace(dto.YetkiliAdSoyad) ? dto.YetkiliAdSoyad : "-";
                    txtTelefon.Text = !string.IsNullOrWhiteSpace(dto.Telefon) ? dto.Telefon : "-";
                    txtEmail.Text = !string.IsNullOrWhiteSpace(dto.Email) ? dto.Email : "-";
                    txtIban.Text = !string.IsNullOrWhiteSpace(dto.Iban) ? dto.Iban : "-";
                    if (txtOdemeTarihi != null) txtOdemeTarihi.Text = dto.OdemeTarihi.HasValue ? dto.OdemeTarihi.Value.ToString("dd.MM.yyyy") : "-";
                    txtAdres.Text = !string.IsNullOrWhiteSpace(dto.Adres) ? dto.Adres : "-";

                    if (bakiye > 0)
                    {
                        txtGuncelBakiye.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C")); // Kırmızı
                        txtDurum.Text = "(Müşteri Borçlu)";
                    }
                    else if (bakiye < 0)
                    {
                        txtGuncelBakiye.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2ECC71")); // Yeşil
                        txtDurum.Text = "(Müşteri Alacaklı / Size Fazla Ödeme Yaptı)";
                    }
                    else
                    {
                        txtGuncelBakiye.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#718096")); // Gri
                        txtDurum.Text = "(Hesap Sıfırlandı)";
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari bilgileri yüklenemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task CariHareketleriniGetir(DateTime? baslangic = null, DateTime? bitis = null)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    string url = $"{ApiConfig.Api}/Cariler/{_cariId}/hareketler?";
                    if (baslangic.HasValue)
                        url += $"baslangic={baslangic.Value:yyyy-MM-dd}&";
                    if (bitis.HasValue)
                        url += $"bitis={bitis.Value:yyyy-MM-dd}&";
                        
                    var response = await client.GetAsync(url);
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hareketler yüklenemedi: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var list = JsonConvert.DeserializeObject<List<CariHareketDto>>(json) ?? new List<CariHareketDto>();
                    
                    dgHareketler.ItemsSource = list;
                    HesaplaVeGosterIsHacmiOzeti(list, baslangic, bitis);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hareketler yüklenemedi: " + ex.Message);
            }
        }

        private static bool IsSifirlamaHareketi(CariHareketDto h)
        {
            if (h == null) return true;
            string tip = h.IslemTipi ?? "";
            string acik = h.Aciklama ?? "";
            return tip.IndexOf("Sıfırlama", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   tip.IndexOf("Sifirlama", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   acik.IndexOf("Hesap tamamen sıfırlandı", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void HesaplaVeGosterIsHacmiOzeti(List<CariHareketDto> list, DateTime? baslangic, DateTime? bitis)
        {
            var tr = new System.Globalization.CultureInfo("tr-TR");
            var gecerliHareketler = (list ?? new List<CariHareketDto>()).Where(h => !IsSifirlamaHareketi(h)).ToList();

            // Yapılan işler: Hem ödenmemiş "Borçlandırma" kayıtları hem de "Ödendi" olarak işaretlenmiş iş kayıtları
            var yapilanIsler = gecerliHareketler.Where(h =>
                h.IsBorc ||
                h.IsOdendi ||
                ((h.IslemTipi ?? "").IndexOf("Borc", StringComparison.OrdinalIgnoreCase) >= 0 && !h.IsTahsilat)).ToList();

            decimal toplamIsTutari = yapilanIsler.Sum(h => h.Tutar);
            int toplamIsSayisi = yapilanIsler.Count;

            // Tahsil edilen / ödenenler: "Ödendi" olan işler + "Tahsilat" kayıtları
            var odemeler = gecerliHareketler.Where(h => h.IsOdendi || h.IsTahsilat).ToList();
            decimal toplamOdemeTutari = odemeler.Sum(h => h.Tutar);

            // Seçili dönemde kalan açık borç
            decimal donemKalanBorc = gecerliHareketler
                .Where(h => h.IsBorc || ((h.IslemTipi ?? "").IndexOf("Borc", StringComparison.OrdinalIgnoreCase) >= 0 && !h.IsOdendi && !h.IsTahsilat))
                .Sum(h => h.Tutar);

            if (txtToplamIsTutari != null)
                txtToplamIsTutari.Text = toplamIsTutari.ToString("N2", tr) + " ₺";
            if (txtToplamIsSayisi != null)
                txtToplamIsSayisi.Text = $"{toplamIsSayisi} İşlem";
            if (txtToplamOdemeTutari != null)
                txtToplamOdemeTutari.Text = toplamOdemeTutari.ToString("N2", tr) + " ₺";
            if (txtDonemKalanBorc != null)
                txtDonemKalanBorc.Text = donemKalanBorc.ToString("N2", tr) + " ₺";

            if (txtToplamIsBaslik != null)
            {
                if (baslangic.HasValue && bitis.HasValue)
                    txtToplamIsBaslik.Text = $" ({baslangic.Value:dd.MM.yyyy} - {bitis.Value:dd.MM.yyyy})";
                else if (baslangic.HasValue)
                    txtToplamIsBaslik.Text = $" ({baslangic.Value:dd.MM.yyyy} ve sonrası)";
                else if (bitis.HasValue)
                    txtToplamIsBaslik.Text = $" ({bitis.Value:dd.MM.yyyy} öncesi)";
                else
                    txtToplamIsBaslik.Text = " (Tüm Zamanlar)";
            }
        }

        private async void TarihFiltresi_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressDateEvents) return;
            await CariHareketleriniGetir(dpBaslangic.SelectedDate, dpBitis.SelectedDate);
        }

        private async void btnHizliTarih_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
            {
                _suppressDateEvents = true;
                DateTime bugun = DateTime.Today;
                switch (tag)
                {
                    case "Bugun":
                        dpBaslangic.SelectedDate = bugun;
                        dpBitis.SelectedDate = bugun;
                        break;
                    case "BuHafta":
                        int diff = (7 + (bugun.DayOfWeek - DayOfWeek.Monday)) % 7;
                        dpBaslangic.SelectedDate = bugun.AddDays(-1 * diff);
                        dpBitis.SelectedDate = bugun;
                        break;
                    case "BuAy":
                        dpBaslangic.SelectedDate = new DateTime(bugun.Year, bugun.Month, 1);
                        dpBitis.SelectedDate = bugun;
                        break;
                    case "BuYil":
                        dpBaslangic.SelectedDate = new DateTime(bugun.Year, 1, 1);
                        dpBitis.SelectedDate = bugun;
                        break;
                }
                _suppressDateEvents = false;
                await CariHareketleriniGetir(dpBaslangic.SelectedDate, dpBitis.SelectedDate);
            }
        }

        private async void btnFiltreTemizle_Click(object sender, RoutedEventArgs e)
        {
            _suppressDateEvents = true;
            dpBaslangic.SelectedDate = null;
            dpBitis.SelectedDate = null;
            _suppressDateEvents = false;
            await CariHareketleriniGetir();
        }

        private void btnBorclandir_Click(object sender, RoutedEventArgs e)
        {
            _sayfaModu = "Borçlandırma";
            txtPopupBaslik.Text = "Hesaba Borç Ekle (Satış/Hizmet Fişi)";
            txtPopupBaslik.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C"));
            pnlPopupOdemeTuru.Visibility = Visibility.Collapsed;
            if (dpPopupVadeTarihi != null) dpPopupVadeTarihi.SelectedDate = null;
            PanelYeniIslem.Visibility = Visibility.Visible;
            txtIslemTutar.Clear();
            txtIslemAciklama.Clear();
        }

        private void btnTahsilat_Click(object sender, RoutedEventArgs e)
        {
            _sayfaModu = "Tahsilat";
            txtPopupBaslik.Text = "Hesaba Tahsilat Ekle (Ödeme / Kasa Girişi)";
            txtPopupBaslik.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2ECC71"));
            pnlPopupOdemeTuru.Visibility = Visibility.Visible;
            cmbPopupOdemeTuru.SelectedIndex = 0;
            if (dpPopupVadeTarihi != null) dpPopupVadeTarihi.SelectedDate = null;
            PanelYeniIslem.Visibility = Visibility.Visible;
            txtIslemTutar.Clear();
            txtIslemAciklama.Clear();
        }

        private void btnPopupIptal_Click(object sender, RoutedEventArgs e)
        {
            PanelYeniIslem.Visibility = Visibility.Collapsed;
        }

        private async void btnPopupKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtIslemTutar.Text, out decimal tutar) || tutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir tutar girin (örn: 1500.50 veya 1500,50)", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string aciklama = txtIslemAciklama.Text.Trim();
            string odemeTuru = (cmbPopupOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";

            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var dto = new CariHareketEkleDto 
                    {
                        CariID = _cariId,
                        IslemTipi = _sayfaModu,
                        Tutar = tutar,
                        Aciklama = aciklama,
                        OdemeTuru = odemeTuru,
                        VadeTarihi = (_sayfaModu == "Tahsilat" && dpPopupVadeTarihi != null) ? dpPopupVadeTarihi.SelectedDate : null
                    };
                    
                    var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Cariler/hareket", content);
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem kaydedilirken hata oluştu: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                PanelYeniIslem.Visibility = Visibility.Collapsed;
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarıyla eklendi ve Bakiye güncellendi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);

                // Sayfayı yenile (Bakiyeyi ve Listeyi)
                await CariBilgileriniDoldur();
                await CariHareketleriniGetir();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem kaydedilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCariDuzenle_Click(object sender, RoutedEventArgs e)
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.ShowOverlayPage(new PageCariEkle(_cariId));
            }
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.GoBack();
            }
        }

        private async void btnCariSil_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu müşteriyi (Cariyi) ve tüm işlem geçmişini kalıcı olarak silmek istediğinize emin misiniz? Bu işlem geri alınamaz!", "Cariyi Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var response = await client.DeleteAsync($"{ApiConfig.Api}/Cariler/{_cariId}");
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başarısız: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri ve tüm hesap hareketleri başarıyla silindi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                // Silme işlemi bitince listeye geri dön
                btnGeri_Click(null, null);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSifirla_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşterinin güncel bakiyesini tamamen sıfırlamak (Temizlemek) istediğinize emin misiniz? Bu işlem geri alınamaz.", "Onay", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var content = new StringContent("", Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Cariler/{_cariId}/sifirla", content);
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        if (err != null && err.IndexOf("zaten sıfır", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşterinin güncel bakiyesi zaten sıfır.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                            await CariBilgileriniDoldur();
                            await CariHareketleriniGetir();
                            return;
                        }

                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Sıfırlama işlemi başarısız: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri bakiyesi başarıyla sıfırlandı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                
                await CariBilgileriniDoldur();
                await CariHareketleriniGetir();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Sıfırlama sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnFisYazdir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var hareketler = dgHareketler.ItemsSource as List<CariHareketDto> ?? new List<CariHareketDto>();
                decimal bakiye = 0;
                string cleanBakiye = (txtGuncelBakiye.Text ?? "").Replace("$", "").Replace("₺", "").Replace("TL", "").Replace("tl", "").Trim();
                decimal.TryParse(cleanBakiye, System.Globalization.NumberStyles.Any, new System.Globalization.CultureInfo("tr-TR"), out bakiye);

                CariFisAyarWindow ayarWindow = new CariFisAyarWindow(
                    _cariId,
                    txtMusteriAdi.Text,
                    bakiye,
                    txtDurum.Text,
                    hareketler,
                    dpBaslangic.SelectedDate,
                    dpBitis.SelectedDate,
                    telefon: txtTelefon?.Text?.Trim() ?? ""
                );
                ayarWindow.Owner = Window.GetWindow(this);
                ayarWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Fiş ayarlama penceresi açılırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnWhatsAppEkstre_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string rawTel = txtTelefon?.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(rawTel) || rawTel == "-")
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu cariye ait kayıtlı bir telefon numarası bulunamadı!\nLütfen 'Cariyi Düzenle' butonundan geçerli bir telefon numarası giriniz.", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var hareketler = dgHareketler.ItemsSource as List<CariHareketDto> ?? new List<CariHareketDto>();
                decimal bakiye = 0;
                string cleanBakiye = (txtGuncelBakiye.Text ?? "").Replace("$", "").Replace("₺", "").Replace("TL", "").Replace("tl", "").Trim();
                decimal.TryParse(cleanBakiye, System.Globalization.NumberStyles.Any, new System.Globalization.CultureInfo("tr-TR"), out bakiye);

                string unvan = (txtMusteriAdi.Text ?? "").Replace(" - Cari Hesabı", "").Trim();
                if (string.IsNullOrWhiteSpace(unvan)) unvan = "Musteri";

                string sirketKisa = NotificationService.GetGecerliFirmaAdi();
                string iletisim = NotificationService.GetGecerliFirmaTelefon();

                // 1. Resmi A4 Kurumsal PDF Belgesi Üret
                string pdfPath = PdfExportService.GenerateCariEkstrePdf(
                    unvan,
                    bakiye,
                    txtDurum?.Text ?? "",
                    hareketler,
                    belgeBasligi: "CARİ HESAP EKSTRESİ",
                    sirketAdi: sirketKisa,
                    sirketTelefon: iletisim,
                    cariId: _cariId
                );

                // 2. Önce sunucu WhatsApp köprüsü (bağlıysa direkt PDF gönderir), değilse yerel WhatsApp + pano
                var waRes = await NotificationService.SendWhatsAppMediaSmartAsync(rawTel, pdfPath, $"Sayın {unvan}, cari hesap ekstreniz ektedir.");
                if (!waRes.Success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp gönderilemedi: " + waRes.ErrorMessage, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Kullanıcıya net bilgilendirme sun
                string dosyaAdi = System.IO.Path.GetFileName(pdfPath);
                string bildirim = waRes.SentViaServer
                    ? $"✅ CARİ HESAP EKSTRESİ WHATSAPP İLE GÖNDERİLDİ!\n\n" +
                      $"Dosya Adı: {dosyaAdi}\n\n" +
                      "Şirket WhatsApp hattınız üzerinden PDF belgesi doğrudan müşteriye iletildi.\n\n" +
                      "PDF belgesini şimdi görüntülemek ister misiniz?"
                    : "📄 PDF EKSTRESİ BELGE OLARAK HAZIRLANDI!\n\n" +
                      $"Dosya Adı: {dosyaAdi}\n\n" +
                      "🟢 WhatsApp açıldı ve PDF belgesi panoya kopyalandı.\n" +
                      "📋 WhatsApp sohbet penceresinde 'Ctrl + V' (Yapıştır) yaparak PDF belgesini tek tıkla gönderebilirsiniz.\n" +
                      "(WhatsApp metin kutusuna hiçbir mesaj yazılmamıştır, sadece belge gönderilir.)\n\n" +
                      "PDF belgesini şimdi açmak ister misiniz?";

                var res = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(bildirim, "PDF Belgesi", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    PdfExportService.OpenPdf(pdfPath);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp ekstresi gönderilirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSecilenIslemiSil_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var hareketler = dgHareketler.ItemsSource as List<CariHareketDto>;
                CariHareketDto seciliHareket = null;

                if (hareketler != null)
                {
                    seciliHareket = hareketler.Find(h => h.Secili);
                }

                if (seciliHareket == null && dgHareketler.SelectedItem is CariHareketDto item)
                {
                    seciliHareket = item;
                }

                if (seciliHareket == null)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen tablodan silmek istediğiniz işlemi seçin veya 'Seç' kutusunu işaretleyin.", "İşlem Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await HareketSilOnaylaAsync(seciliHareket);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başlatılırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSatirSil_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is CariHareketDto dto)
                {
                    await HareketSilOnaylaAsync(dto);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task HareketSilOnaylaAsync(CariHareketDto dto)
        {
            if (dto == null) return;

            string mesaj = $"Seçilen {dto.IslemTipi} işlemini silmek istediğinize emin misiniz?\n\n" +
                           $"Tarih: {dto.IslemTarihi:dd.MM.yyyy HH:mm}\n" +
                           $"Tutar: {dto.Tutar:N2} ₺\n" +
                           $"Açıklama: {dto.Aciklama}\n\n" +
                           "Not: Bu işlem silindiğinde müşterinin cari bakiyesi otomatik olarak yeniden hesaplanacaktır.";

            var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(mesaj, "İşlemi Sil", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var response = await client.DeleteAsync($"{ApiConfig.Api}/Cariler/hareket/{dto.HareketID}");

                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem silinemedi: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarıyla silindi ve cari bakiyesi güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

                await CariBilgileriniDoldur();
                await CariHareketleriniGetir(dpBaslangic.SelectedDate, dpBitis.SelectedDate);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem silinirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgHareketler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject dep)
            {
                // Buton veya CheckBox'a tıklandıysa çift tıklama ile servis açma
                if (dep is Button || dep is CheckBox) return;

                var row = ItemsControl.ContainerFromElement(dgHareketler, dep) as DataGridRow;
                if (row == null) return;
            }

            if (dgHareketler.SelectedItem is CariHareketDto secili)
            {
                ServisKaydiniAc(secili);
            }
        }

        private void btnServisDetay_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is CariHareketDto dto)
            {
                ServisKaydiniAc(dto);
            }
        }

        private async void ServisKaydiniAc(CariHareketDto dto)
        {
            if (dto == null) return;

            int kayitId = 0;

            // 1. Açıklama içinden SRV numarasını ara
            string acik = dto.Aciklama ?? "";
            var match = Regex.Match(acik, @"SRV-(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success) match = Regex.Match(acik, @"Ref:Servis#(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success) match = Regex.Match(acik, @"Servis\s*#?(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success) match = Regex.Match(acik, @"Servis\s*No:?\s*(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success) match = Regex.Match(acik, @"SRV\s*(\d+)", RegexOptions.IgnoreCase);

            if (match.Success && int.TryParse(match.Groups[1].Value, out int parsedId) && parsedId > 0)
            {
                kayitId = parsedId;
            }

            // 2. API üzerinden servis kaydı çöz
            if (kayitId <= 0 && (dto.HareketID > 0 || _cariId > 0))
            {
                try
                {
                    using (var client = ApiClientFactory.Create())
                    {
                        var resp = await client.GetAsync($"{ApiConfig.Api}/Cariler/servis-coz?hareketId={dto.HareketID}&cariId={_cariId}");
                        if (resp.IsSuccessStatusCode)
                        {
                            var json = await resp.Content.ReadAsStringAsync();
                            dynamic obj = JsonConvert.DeserializeObject(json);
                            if (obj?.kayitId != null) kayitId = (int)obj.kayitId;
                        }
                    }
                }
                catch { }
            }

            if (kayitId > 0)
            {
                Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault() ?? Window.GetWindow(this) as Window3;
                if (mainWindow != null)
                {
                    PageKayitOlustur detay = new PageKayitOlustur();
                    if (detay.DataContext is PageKayitOlusturViewModel vm)
                    {
                        vm.CarregarKayit(kayitId);
                    }
                    mainWindow.ShowOverlayPage(detay, isRoot: false);
                }
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"Bu hesap hareketi doğrudan bir servis kaydına bağlı değil.\n\nİşlem Tipi: {dto.IslemTipi}\nTutar: {dto.Tutar:N2} ₺\nAçıklama: {dto.Aciklama}",
                    "Servis Kaydı Bulunamadı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void chkSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox chk && dgHareketler.ItemsSource is IEnumerable<CariHareketDto> list)
            {
                bool isChecked = chk.IsChecked == true;
                foreach (var item in list)
                {
                    item.Secili = isChecked;
                }
            }
        }

        private async void btnSecileniOdendiYap_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var hareketler = dgHareketler.ItemsSource as List<CariHareketDto>;
                List<CariHareketDto> secilenler = new List<CariHareketDto>();

                if (hareketler != null)
                {
                    secilenler = hareketler.Where(h => h.Secili).ToList();
                }

                if (secilenler.Count == 0 && dgHareketler.SelectedItem is CariHareketDto item)
                {
                    secilenler.Add(item);
                }

                if (secilenler.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen 'Ödendi' olarak işaretlemek istediğiniz işlemin solundaki kutucuğu işaretleyin veya tablodan satırı seçin.", "Kayıt Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await HareketleriOdendiYapOnaylaAsync(secilenler);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başlatılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSecileniGeriAl_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var hareketler = dgHareketler.ItemsSource as List<CariHareketDto>;
                List<CariHareketDto> secilenler = new List<CariHareketDto>();

                if (hareketler != null)
                {
                    secilenler = hareketler.Where(h => h.Secili).ToList();
                }

                if (secilenler.Count == 0 && dgHareketler.SelectedItem is CariHareketDto item)
                {
                    secilenler.Add(item);
                }

                var odendiKayitlar = secilenler.Where(h => h.IsOdendi).ToList();
                if (odendiKayitlar.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        "Geri almak için 'Ödendi' durumundaki en az bir kaydın solundaki kutucuğu işaretleyin veya tablodan seçin.",
                        "Ödenmiş Kayıt Seçilmedi",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                string geriAlMesaj = (odendiKayitlar.Count == 1)
                    ? $"Bu kayıt ('{odendiKayitlar[0].Aciklama}' - {odendiKayitlar[0].Tutar:N2} ₺) tekrar ödenmemiş 'Borçlandırma' durumuna geri alınsın mı?"
                    : $"Seçilen {odendiKayitlar.Count} adet 'Ödendi' kayıt tekrar ödenmemiş 'Borçlandırma' durumuna geri alınsın mı?";

                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    geriAlMesaj,
                    "Ödendi İşaretini Geri Al",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (onay == MessageBoxResult.Yes)
                {
                    await HareketDurumuGuncelleAsync(odendiKayitlar, odendiMi: false, kasayaEkle: false);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geri alma sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSatirOdendi_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is CariHareketDto dto)
                {
                    await HareketleriOdendiYapOnaylaAsync(new List<CariHareketDto> { dto }, kismiOdemeModu: false);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Satır işlemi hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnSatirKismiOdeme_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is CariHareketDto dto)
                {
                    if (dto.IsOdendi)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu işlem zaten tamamen ödenmiş durumda.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    await HareketleriOdendiYapOnaylaAsync(new List<CariHareketDto> { dto }, kismiOdemeModu: true);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kısmi ödeme işlemi hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task HareketleriOdendiYapOnaylaAsync(List<CariHareketDto> secilenler, bool kismiOdemeModu = false)
        {
            if (secilenler == null || secilenler.Count == 0) return;

            // Eğer seçilenlerin tümü zaten Ödendi ise, tekrar Borçlandırma durumuna alma seçeneği sun
            bool hepsiZatenOdendi = secilenler.All(h => h.IsOdendi);
            if (hepsiZatenOdendi)
            {
                string geriAlMesaj = (secilenler.Count == 1)
                    ? $"Bu kayıt ('{secilenler[0].Aciklama}' - {secilenler[0].Tutar:N2} ₺) zaten 'Ödendi' olarak işaretlenmiş.\n\nDurumunu tekrar ödenmemiş 'Borçlandırma' olarak geri almak istiyor musunuz?"
                    : $"Seçilen {secilenler.Count} adet kayıt zaten 'Ödendi' olarak işaretlenmiş.\n\nBu kayıtları tekrar ödenmemiş 'Borçlandırma' durumuna geri almak istiyor musunuz?";

                var geriAlOnay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(geriAlMesaj, "Ödenmiş Kaydı Geri Al", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (geriAlOnay == MessageBoxResult.Yes)
                {
                    await HareketDurumuGuncelleAsync(secilenler, odendiMi: false, kasayaEkle: false);
                }
                return;
            }

            var borcKayitlari = secilenler.Where(h => !h.IsOdendi).ToList();
            if (borcKayitlari.Count == 0) return;

            decimal toplamTutar = borcKayitlari.Sum(h => h.Tutar);
            string cariAdi = txtMusteriAdi?.Text ?? "Cari Hesap";
            string ozet = borcKayitlari.Count == 1
                ? (borcKayitlari[0].Aciklama ?? "Cari İşlem")
                : $"{borcKayitlari.Count} adet borç işlemi";

            string varsayilanOdeme = "Nakit";
            if (borcKayitlari.Any(x => x.Aciklama != null && (x.Aciklama.IndexOf("Havale", StringComparison.OrdinalIgnoreCase) >= 0 || x.Aciklama.IndexOf("EFT", StringComparison.OrdinalIgnoreCase) >= 0)))
                varsayilanOdeme = "Havale/EFT";
            else if (borcKayitlari.Any(x => x.Aciklama != null && x.Aciklama.IndexOf("Kart", StringComparison.OrdinalIgnoreCase) >= 0))
                varsayilanOdeme = "Kredi Kartı";

            var odemeWin = new CariOdemeAlWindow(cariAdi, ozet, toplamTutar, varsayilanOdeme, kismiOdemeModu);
            odemeWin.Owner = Window.GetWindow(this);
            if (odemeWin.ShowDialog() != true) return;

            if (odemeWin.IsKismiOdeme)
            {
                await KismiOdemeKaydetAsync(borcKayitlari, odemeWin.OdenenTutar, odemeWin.OdemeTuru, odemeWin.KasayaEkle, odemeWin.KalanVadeTarihi);
            }
            else
            {
                await HareketDurumuGuncelleAsync(borcKayitlari, odendiMi: true, kasayaEkle: odemeWin.KasayaEkle, seciliOdemeTuru: odemeWin.OdemeTuru);
            }
        }

        private async Task KismiOdemeKaydetAsync(List<CariHareketDto> hareketler, decimal odenenTutar, string odemeTuru, bool kasayaEkle, DateTime? kalanVadeTarihi)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var reqObj = new
                    {
                        CariID = _cariId,
                        HareketIds = hareketler.Select(h => h.HareketID).ToList(),
                        OdenenTutar = odenenTutar,
                        OdemeTuru = odemeTuru,
                        KasayaEkle = kasayaEkle,
                        KalanVadeTarihi = kalanVadeTarihi,
                        Aciklama = hareketler.Count == 1 ? hareketler[0].Aciklama : $"{hareketler.Count} adet işlem kısmi tahsilatı"
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(reqObj), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Cariler/hareket/kismi-odeme", content);
                    if (!response.IsSuccessStatusCode)
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kısmi ödeme kaydedilemedi:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                decimal toplam = hareketler.Sum(h => h.Tutar);
                decimal kalan = toplam > odenenTutar ? toplam - odenenTutar : 0;
                string vadeBilgi = kalanVadeTarihi.HasValue ? $"\n• Kalan Ödeme Tarihi: {kalanVadeTarihi.Value:dd.MM.yyyy}" : "";
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"✅ {odenenTutar:N2} ₺ kısmi ödeme alındı ({odemeTuru}).\n• Kalan Borç: {kalan:N2} ₺{vadeBilgi}",
                    "Kısmi Ödeme Başarılı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await CariBilgileriniDoldur();
                await CariHareketleriniGetir();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kısmi ödeme sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task HareketDurumuGuncelleAsync(List<CariHareketDto> hareketler, bool odendiMi, bool kasayaEkle, string seciliOdemeTuru = null)
        {
            if (hareketler == null || hareketler.Count == 0) return;

            var hareketIds = hareketler.Select(h => h.HareketID).ToList();
            bool apiSuccess = false;

            string genelOdemeTuru = !string.IsNullOrWhiteSpace(seciliOdemeTuru) ? seciliOdemeTuru : "Nakit";
            if (string.IsNullOrWhiteSpace(seciliOdemeTuru) &&
                hareketler.Any(x => x.Aciklama != null && (x.Aciklama.IndexOf("Havale", StringComparison.OrdinalIgnoreCase) >= 0 || x.Aciklama.IndexOf("EFT", StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                genelOdemeTuru = "Havale/EFT";
            }

            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var reqObj = new
                    {
                        HareketIds = hareketIds,
                        OdendiMi = odendiMi,
                        KasayaEkle = kasayaEkle,
                        OdemeTuru = genelOdemeTuru
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(reqObj), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Cariler/hareket/toplu-odendi", content);

                    if (response.IsSuccessStatusCode)
                    {
                        apiSuccess = true;
                    }
                }
            }
            catch
            {
                apiSuccess = false;
            }

            if (!apiSuccess)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem API üzerinden kaydedilemedi. Lütfen bağlantınızı kontrol edin.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string basariMesaj = odendiMi
                ? $"Seçilen {hareketler.Count} adet kayıt başarıyla 'Ödendi' olarak işaretlendi ve cari bakiyesinden düşüldü." + (kasayaEkle ? "\nKasa'ya 'Nakit Gelir' kaydı eklendi." : "")
                : $"Seçilen {hareketler.Count} adet kayıt tekrar 'Borçlandırma' durumuna alındı ve cari bakiyesine eklendi.";

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(basariMesaj, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

            // Bilgileri ve listeyi tazele
            await CariBilgileriniDoldur();
            await CariHareketleriniGetir(dpBaslangic.SelectedDate, dpBitis.SelectedDate);
        }
    }
}



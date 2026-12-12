using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace alpsoftservistakip
{
    public partial class PageRandevular : Page
    {
        private List<RandevuItemDto> _allRandevular = new List<RandevuItemDto>();
        private bool _isLoaded = false;

        public PageRandevular()
        {
            InitializeComponent();
            _isLoaded = true;
            this.Loaded += async (s, e) => await RandevulariYukleAsync();
        }

        private async Task RandevulariYukleAsync()
        {
            try
            {
                int companyId = Class1.AktifKullanici?.SirketID ?? 1;
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.BaseUrl + "/");
                    if (!string.IsNullOrWhiteSpace(Class1.JwtToken))
                        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(6);

                    string url = $"api/randevu/liste?companyId={companyId}";
                    var res = await client.GetAsync(url);
                    if (res.IsSuccessStatusCode)
                    {
                        string json = await res.Content.ReadAsStringAsync();
                        _allRandevular = JsonConvert.DeserializeObject<List<RandevuItemDto>>(json) ?? new List<RandevuItemDto>();
                        FiltreleVeGoster();
                    }
                }
            }
            catch (Exception ex)
            {
                // Sessiz hata
            }
        }

        private void FiltreleVeGoster()
        {
            if (!_isLoaded || dgRandevular == null) return;

            string todayStr = DateTime.Today.ToString("dd.MM.yyyy");

            if (_allRandevular == null) _allRandevular = new List<RandevuItemDto>();

            // İstatistikleri güncelle
            if (txtBugunSayisi != null)
                txtBugunSayisi.Text = _allRandevular.Count(r => r != null && r.RandevuTarihi == todayStr).ToString();
            if (txtBekleyenSayisi != null)
                txtBekleyenSayisi.Text = _allRandevular.Count(r => r != null && r.IsBekliyor).ToString();
            if (txtOnaylananSayisi != null)
                txtOnaylananSayisi.Text = _allRandevular.Count(r => r != null && r.IsOnaylandi).ToString();
            if (txtToplamSayisi != null)
                txtToplamSayisi.Text = _allRandevular.Count(r => r != null).ToString();

            // Tarih temizleme butonunu güncelle
            if (btnTarihTemizle != null)
                btnTarihTemizle.Visibility = dpTarihSec?.SelectedDate != null ? Visibility.Visible : Visibility.Collapsed;

            IEnumerable<RandevuItemDto> list = _allRandevular;

            // 1. Tarih / Durum Filtreleri
            if (dpTarihSec?.SelectedDate != null)
            {
                string seciliTarih = dpTarihSec.SelectedDate.Value.ToString("dd.MM.yyyy");
                list = list.Where(r => r != null && r.RandevuTarihi == seciliTarih);
            }
            else if (rbBugun?.IsChecked == true)
            {
                list = list.Where(r => r != null && r.RandevuTarihi == todayStr);
            }
            else if (rbBekleyen?.IsChecked == true)
            {
                list = list.Where(r => r != null && (r.IsBekliyor || r.Durum == "Bekliyor"));
            }

            // 2. Arama Filtresi (Büyük/Küçük harf duyarsız Türkçe arama)
            if (!string.IsNullOrWhiteSpace(txtArama?.Text))
            {
                string q = txtArama.Text.Trim();
                list = list.Where(r =>
                    r != null && (
                        TurkishStringHelper.Contains(r.MusteriAdi, q) ||
                        TurkishStringHelper.Contains(r.Telefon, q) ||
                        TurkishStringHelper.Contains(r.Cihaz, q) ||
                        TurkishStringHelper.Contains(r.Marka, q) ||
                        TurkishStringHelper.Contains(r.Model, q) ||
                        TurkishStringHelper.Contains(r.IslemTuru, q) ||
                        TurkishStringHelper.Contains(r.Notlar, q) ||
                        TurkishStringHelper.Contains(r.Durum, q)
                    )
                );
            }

            var finalList = list
                .Where(r => r != null)
                .OrderBy(r => r.RandevuTarihiRaw ?? "")
                .ThenBy(r => r.RandevuSaati ?? "")
                .ToList();

            dgRandevular.ItemsSource = finalList;

            // Boş durum kontrolü
            if (pnlBosDurum != null)
            {
                pnlBosDurum.Visibility = finalList.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                dgRandevular.Visibility = finalList.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void Filtre_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;
            if (dpTarihSec != null && dpTarihSec.SelectedDate != null)
            {
                dpTarihSec.SelectedDate = null;
            }
            FiltreleVeGoster();
        }

        private void dpTarihSec_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            if (dpTarihSec?.SelectedDate != null)
            {
                if (rbBugun != null) rbBugun.IsChecked = false;
                if (rbBekleyen != null) rbBekleyen.IsChecked = false;
                if (rbTumu != null) rbTumu.IsChecked = false;
            }
            FiltreleVeGoster();
        }

        private void btnTarihTemizle_Click(object sender, RoutedEventArgs e)
        {
            if (dpTarihSec != null) dpTarihSec.SelectedDate = null;
            if (rbBugun != null) rbBugun.IsChecked = true;
            FiltreleVeGoster();
        }

        private void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblAramaPlaceholder != null)
                lblAramaPlaceholder.Visibility = string.IsNullOrEmpty(txtArama?.Text) ? Visibility.Visible : Visibility.Collapsed;
            if (btnAramaTemizle != null)
                btnAramaTemizle.Visibility = string.IsNullOrEmpty(txtArama?.Text) ? Visibility.Collapsed : Visibility.Visible;
            FiltreleVeGoster();
        }

        private void btnAramaTemizle_Click(object sender, RoutedEventArgs e)
        {
            if (txtArama != null) txtArama.Text = string.Empty;
        }

        private void btnFiltreSifirla_Click(object sender, RoutedEventArgs e)
        {
            if (txtArama != null) txtArama.Text = string.Empty;
            if (dpTarihSec != null) dpTarihSec.SelectedDate = null;
            if (rbTumu != null) rbTumu.IsChecked = true;
            FiltreleVeGoster();
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await RandevulariYukleAsync();
        }

        private void btnAyarlar_Click(object sender, RoutedEventArgs e)
        {
            var win = new RandevuAyarWindow();
            if (win.ShowDialog() == true)
            {
                // Ayarlar kaydedildiğinde
            }
        }

        private void btnLinkKopyala_Click(object sender, RoutedEventArgs e)
        {
            int companyId = Class1.AktifKullanici?.SirketID ?? 1;
            string link = $"{ApiConfig.WebTakipUrl}/randevu?servis={companyId}";
            try
            {
                Clipboard.SetText(link);
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Dükkanınıza Özel Randevu Linki Kopyalandı:\n\n{link}\n\nBu linki müşterilerinize gönderdiğinizde doğrudan sizin dükkanınız ve çalışma saatleriniz seçili olarak açılır.", "Web Randevu Linki", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Randevu Linkiniz: {link}", "Web Randevu Linki", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void btnServiseCevir_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is RandevuItemDto randevu)
            {
                var ask = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"{randevu.MusteriAdi} isimli müşterinin randevusu ({randevu.Cihaz} - {randevu.IslemTuru}) servis kaydına aktarılsın mı?",
                    "Servis Kaydına Dönüştür",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (ask == MessageBoxResult.Yes)
                {
                    // 1. Randevu Durumunu Güncelle
                    await DurumGuncelleAsync(randevu.Id, "Servise Dönüştürüldü");
                    randevu.Durum = "Servise Dönüştürüldü";
                    FiltreleVeGoster();

                    // 2. PageKayitOlustur'u önceden doldurulmuş bilgilerle aç
                    var page = new PageKayitOlustur(randevu.MusteriAdi, randevu.Telefon, randevu.Marka, randevu.Model, randevu.IslemTuru, randevu.Notlar);

                    // Window3 OverlayHost üzerinden aç
                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is Window3 win3)
                        {
                            win3.ShowOverlayPage(page);
                            break;
                        }
                    }
                }
            }
        }

        private async void btnWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is RandevuItemDto randevu)
            {
                string sirketAdi = Services.NotificationService.GetGecerliFirmaAdi();
                string mesaj = $"Merhaba Sn. {randevu.MusteriAdi}, {randevu.RandevuTarihi} saat {randevu.RandevuSaati} tarihli {randevu.Cihaz} cihazınız için servis randevunuz oluşturulmuştur. Belirtilen saatte servisimize bekleriz. - {sirketAdi}";

                var res = await Services.NotificationService.SendWhatsAppSmartAsync(randevu.Telefon, mesaj);
                if (res.Success && res.SentViaServer)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Randevu bilgilendirmesi şirket WhatsApp hattınızdan {randevu.MusteriAdi} kişisine gönderildi.", "WhatsApp Gönderildi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else if (!res.Success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp gönderilemedi: " + res.ErrorMessage, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private async void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is RandevuItemDto randevu)
            {
                var ask = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{randevu.MusteriAdi} randevusunu iptal etmek istediğinize emin misiniz?", "Randevu İptali", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ask == MessageBoxResult.Yes)
                {
                    await DurumGuncelleAsync(randevu.Id, "İptal Edildi");
                    randevu.Durum = "İptal Edildi";
                    FiltreleVeGoster();
                }
            }
        }

        private async Task DurumGuncelleAsync(int id, string yeniDurum)
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.BaseUrl + "/");
                    if (!string.IsNullOrWhiteSpace(Class1.JwtToken))
                        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(5);

                    var payload = new { id = id, durum = yeniDurum };
                    var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                    await client.PostAsync("api/randevu/durum-guncelle", content);
                }
            }
            catch { }
        }
    }
}

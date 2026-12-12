using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageCariListesi : Page
    {
        private bool _suppressDateEvents = false;

        public PageCariListesi()
        {
            InitializeComponent();
            this.Loaded += PageCariListesi_Loaded;
            this.IsVisibleChanged += PageCariListesi_IsVisibleChanged;
        }

        private bool _ilkYuklemeYapildi = false;
        private int _yuklemeSayaci = 0;
        private System.Threading.CancellationTokenSource _aramaCts;

        private async void PageCariListesi_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // İlk açılışta Loaded zaten yükler; sadece sayfaya geri dönüldüğünde yenile
            if (this.IsVisible && _ilkYuklemeYapildi)
            {
                await CarileriGetirAsync(txtArama?.Text ?? "", dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
            }
        }

        private async void PageCariListesi_Loaded(object sender, RoutedEventArgs e)
        {
            if (_ilkYuklemeYapildi) return;
            _ilkYuklemeYapildi = true;
            await CarileriGetirAsync(txtArama?.Text ?? "", dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
        }

        private async Task CarileriGetirAsync(string aramaMetni = "", DateTime? baslangic = null, DateTime? bitis = null)
        {
            int buYukleme = ++_yuklemeSayaci;
            try
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(true, "⏳ Cari hesaplar yükleniyor...", "Bakiye ve işlem özetleri getiriliyor...");
                List<CariListeDto> list = null;

                using (var client = alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    var queryParams = new List<string>();
                    if (!string.IsNullOrWhiteSpace(aramaMetni))
                        queryParams.Add($"arama={Uri.EscapeDataString(aramaMetni)}");
                    if (baslangic.HasValue)
                        queryParams.Add($"baslangic={baslangic.Value:yyyy-MM-dd}");
                    if (bitis.HasValue)
                        queryParams.Add($"bitis={bitis.Value:yyyy-MM-dd}");

                    string url = $"{ApiConfig.Api}/Cariler" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");

                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        list = JsonConvert.DeserializeObject<List<CariListeDto>>(json);
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cariler yüklenirken hata oluştu: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                if (list == null) list = new List<CariListeDto>();

                // Daha yeni bir istek başladıysa eski sonucu ekrana basma
                if (buYukleme != _yuklemeSayaci) return;

                dgCariler.ItemsSource = list;
                GuncelleOzetKartlari(list, baslangic, bitis);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cariler yüklenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (buYukleme == _yuklemeSayaci)
                    (Window.GetWindow(this) as Window3)?.SetLoading(false);
            }
        }

        private void GuncelleOzetKartlari(List<CariListeDto> list, DateTime? baslangic, DateTime? bitis)
        {
            var tr = new CultureInfo("tr-TR");
            decimal toplamIs = list?.Sum(x => x.ToplamIsTutari) ?? 0;
            int toplamSayi = list?.Sum(x => x.ToplamIsSayisi) ?? 0;
            decimal toplamOdeme = list?.Sum(x => x.ToplamOdemeTutari) ?? 0;
            decimal toplamBakiye = list?.Sum(x => x.GuncelBakiye) ?? 0;

            if (txtOzetToplamIsTutari != null)
                txtOzetToplamIsTutari.Text = toplamIs.ToString("N2", tr) + " ₺";
            if (txtOzetToplamIsSayisi != null)
                txtOzetToplamIsSayisi.Text = $"{toplamSayi} İşlem";
            if (txtOzetToplamOdeme != null)
                txtOzetToplamOdeme.Text = toplamOdeme.ToString("N2", tr) + " ₺";
            if (txtOzetToplamBakiye != null)
                txtOzetToplamBakiye.Text = toplamBakiye.ToString("N2", tr) + " ₺";

            if (txtTarihEtiketi != null)
            {
                if (baslangic.HasValue && bitis.HasValue)
                    txtTarihEtiketi.Text = $" ({baslangic.Value:dd.MM.yyyy} - {bitis.Value:dd.MM.yyyy})";
                else if (baslangic.HasValue)
                    txtTarihEtiketi.Text = $" ({baslangic.Value:dd.MM.yyyy} ve sonrası)";
                else if (bitis.HasValue)
                    txtTarihEtiketi.Text = $" ({bitis.Value:dd.MM.yyyy} öncesi)";
                else
                    txtTarihEtiketi.Text = " (Tüm Zamanlar)";
            }
        }

        private async void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            _aramaCts?.Cancel();
            _aramaCts = new System.Threading.CancellationTokenSource();
            var token = _aramaCts.Token;
            try
            {
                // Kullanıcı yazmayı bırakana kadar bekle (her tuşta API çağırma)
                await Task.Delay(350, token);
            }
            catch (TaskCanceledException) { return; }

            string metin = txtArama.Text;
            await CarileriGetirAsync(metin, dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
        }

        private async void TarihFiltresi_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressDateEvents) return;
            await CarileriGetirAsync(txtArama?.Text ?? "", dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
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
                await CarileriGetirAsync(txtArama?.Text ?? "", dpBaslangic?.SelectedDate, dpBitis?.SelectedDate);
            }
        }

        private async void btnTemizle_Click(object sender, RoutedEventArgs e)
        {
            _suppressDateEvents = true;
            txtArama.Text = "";
            if (dpBaslangic != null) dpBaslangic.SelectedDate = null;
            if (dpBitis != null) dpBitis.SelectedDate = null;
            _suppressDateEvents = false;
            await CarileriGetirAsync();
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.GoBack();
            }
        }

        private void btnYeniCari_Click(object sender, RoutedEventArgs e)
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.ShowOverlayPage(new PageCariEkle());
            }
        }

        private void dgCariler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgCariler.SelectedItem is CariListeDto row)
            {
                int cariId = row.CariID;

                Window mevcutPencere = Window.GetWindow(this);
                if (mevcutPencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageCariDetay(cariId, dpBaslangic?.SelectedDate, dpBitis?.SelectedDate));
                }
            }
        }

        private void btnSatirDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is CariListeDto row)
            {
                Window mevcutPencere = Window.GetWindow(this);
                if (mevcutPencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageCariEkle(row.CariID));
                }
            }
        }

        private void menuDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if (dgCariler.SelectedItem is CariListeDto row)
            {
                Window mevcutPencere = Window.GetWindow(this);
                if (mevcutPencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageCariEkle(row.CariID));
                }
            }
        }

        private void menuDetay_Click(object sender, RoutedEventArgs e)
        {
            if (dgCariler.SelectedItem is CariListeDto row)
            {
                Window mevcutPencere = Window.GetWindow(this);
                if (mevcutPencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageCariDetay(row.CariID, dpBaslangic?.SelectedDate, dpBitis?.SelectedDate));
                }
            }
        }
    }
}


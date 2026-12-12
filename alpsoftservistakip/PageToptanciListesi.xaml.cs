using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageToptanciListesi : Page
    {
        private bool _alimGecmisiModu = false;
        private bool _suppressDateEvents = false;

        public PageToptanciListesi()
        {
            InitializeComponent();
            this.Loaded += async (s, e) => await YukleVeriAsync(txtArama?.Text ?? "");
            this.IsVisibleChanged += async (s, e) =>
            {
                if (this.IsVisible)
                {
                    await YukleVeriAsync(txtArama?.Text ?? "");
                }
            };
        }

        private async void BtnMod_Click(object sender, RoutedEventArgs e)
        {
            string tag = (sender as Button)?.Tag as string;
            _alimGecmisiModu = tag == "alimlari";

            btnModToptancilar.Background = _alimGecmisiModu ? Brushes.Transparent : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026"));
            btnModToptancilar.Foreground = _alimGecmisiModu ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D1017"));
            btnModAlimGecmisi.Background = _alimGecmisiModu ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")) : Brushes.Transparent;
            btnModAlimGecmisi.Foreground = _alimGecmisiModu ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D1017")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));

            dgToptancilar.Visibility = _alimGecmisiModu ? Visibility.Collapsed : Visibility.Visible;
            dgAlimGecmisi.Visibility = _alimGecmisiModu ? Visibility.Visible : Visibility.Collapsed;

            await YukleVeriAsync(txtArama?.Text ?? "");
        }

        private async void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressDateEvents || !IsLoaded) return;
            UpdateQuickDatePills(null);
            await YukleVeriAsync(txtArama?.Text ?? "");
        }

        private void UpdateQuickDatePills(string activeTag)
        {
            var pills = new[]
            {
                (btnTarihBugun, "bugun"),
                (btnTarihHafta, "hafta"),
                (btnTarihAy, "ay"),
                (btnTarihTumu, "tumu")
            };
            foreach (var (btn, tag) in pills)
            {
                if (btn == null) continue;
                bool active = tag == activeTag;
                btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(active ? "#FFD026" : "#1E293B"));
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(active ? "#121418" : "#CBD5E1"));
            }
        }

        private async void BtnHizliTarih_Click(object sender, RoutedEventArgs e)
        {
            string tag = (sender as Button)?.Tag as string;
            UpdateQuickDatePills(tag);
            _suppressDateEvents = true;
            try
            {
                var today = DateTime.Today;
                if (tag == "bugun")
                {
                    dpBaslangic.SelectedDate = today;
                    dpBitis.SelectedDate = today;
                }
                else if (tag == "hafta")
                {
                    int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                    dpBaslangic.SelectedDate = today.AddDays(-diff);
                    dpBitis.SelectedDate = today;
                }
                else if (tag == "ay")
                {
                    dpBaslangic.SelectedDate = new DateTime(today.Year, today.Month, 1);
                    dpBitis.SelectedDate = today;
                }
                else
                {
                    dpBaslangic.SelectedDate = null;
                    dpBitis.SelectedDate = null;
                }
            }
            finally
            {
                _suppressDateEvents = false;
            }
            await YukleVeriAsync(txtArama?.Text ?? "");
        }

        private async Task YukleVeriAsync(string aramaMetni = "")
        {
            try
            {
                if (txtSayfaBaslik != null)
                {
                    txtSayfaBaslik.Text = Class1.AktifSubeId > 0
                        ? $"Toptancı Yönetimi - {Class1.AktifSubeAdi}"
                        : "Toptancı Yönetimi (Tüm Şubeler)";
                }

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());

                    var queryParams = new List<string>();
                    if (!string.IsNullOrWhiteSpace(aramaMetni))
                        queryParams.Add($"arama={Uri.EscapeDataString(aramaMetni)}");
                    if (Class1.AktifSubeId > 0)
                        queryParams.Add($"branchId={Class1.AktifSubeId}");
                    if (dpBaslangic?.SelectedDate != null)
                        queryParams.Add($"baslangic={dpBaslangic.SelectedDate.Value:yyyy-MM-dd}");
                    if (dpBitis?.SelectedDate != null)
                        queryParams.Add($"bitis={dpBitis.SelectedDate.Value:yyyy-MM-dd}");

                    string qs = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";

                    if (_alimGecmisiModu)
                    {
                        var response = await client.GetAsync($"{ApiConfig.Api}/Toptanci/alimlari-listele{qs}");
                        if (!response.IsSuccessStatusCode)
                        {
                            var err = await response.Content.ReadAsStringAsync();
                            LocalizationService.ShowMessage($"Alım geçmişi yüklenirken hata: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var json = await response.Content.ReadAsStringAsync();
                        var rows = JsonConvert.DeserializeObject<List<ToptanciAlimGecmisiDto>>(json) ?? new List<ToptanciAlimGecmisiDto>();
                        dgAlimGecmisi.ItemsSource = rows;

                        int topAdet = rows.Where(x => x.ParcaAdi != "ÖDEME").Sum(x => x.Adet);
                        decimal topTutar = rows.Sum(x => x.ToplamTutar);
                        decimal topBorc = rows.Sum(x => x.BorcluTutar);
                        if (txtDonemOzeti != null)
                            txtDonemOzeti.Text = $"Dönem: {rows.Count} İşlem • {topAdet} Adet • Toplam: ${topTutar:N2} • Borç Etkisi: ${topBorc:N2}";
                    }
                    else
                    {
                        var response = await client.GetAsync($"{ApiConfig.Api}/Toptanci/liste{qs}");
                        if (!response.IsSuccessStatusCode)
                        {
                            var err = await response.Content.ReadAsStringAsync();
                            LocalizationService.ShowMessage($"Veriler yüklenirken hata: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var json = await response.Content.ReadAsStringAsync();
                        var list = JsonConvert.DeserializeObject<List<ToptanciListeDto>>(json) ?? new List<ToptanciListeDto>();
                        dgToptancilar.ItemsSource = list;

                        int topAdet = list.Sum(x => x.DonemAlimSayisi);
                        decimal topAlim = list.Sum(x => x.DonemAlisTutar);
                        decimal topBorc = list.Sum(x => x.GuncelBorc);
                        if (txtDonemOzeti != null)
                            txtDonemOzeti.Text = $"Seçili Dönem Alım: {topAdet} Adet (${topAlim:N2}) • Toplam Borç: ${topBorc:N2}";
                    }
                }
            }
            catch (Exception ex)
            {
                LocalizationService.ShowMessage($"Veriler yüklenirken hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgAlimGecmisi_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgAlimGecmisi.SelectedItem is ToptanciAlimGecmisiDto row)
            {
                Window pencere = Window.GetWindow(this);
                if (pencere is Window3 window3)
                    window3.ShowOverlayPage(new PageToptanciDetay(row.ToptanciID));
            }
        }

        private async void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            string metin = txtArama.Text;
            await YukleVeriAsync(metin);
        }

        private async void btnTemizle_Click(object sender, RoutedEventArgs e)
        {
            _suppressDateEvents = true;
            try
            {
                txtArama.Text = "";
                dpBaslangic.SelectedDate = null;
                dpBitis.SelectedDate = null;
            }
            finally
            {
                _suppressDateEvents = false;
            }
            await YukleVeriAsync();
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.GoBack();
            }
        }

        private void btnYeniToptanci_Click(object sender, RoutedEventArgs e)
        {
            Window pencere = Window.GetWindow(this);
            if (pencere is Window3 window3)
            {
                window3.ShowOverlayPage(new PageToptanciEkle(null, () => YukleVeriAsync()));
            }
        }

        private void dgToptancilar_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgToptancilar.SelectedItem is ToptanciListeDto row)
            {
                int toptanciId = row.ID;
                Window pencere = Window.GetWindow(this);
                if (pencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageToptanciDetay(toptanciId));
                }
            }
        }

        private void menuDetay_Click(object sender, RoutedEventArgs e)
        {
            if (dgToptancilar.SelectedItem is ToptanciListeDto row)
            {
                Window pencere = Window.GetWindow(this);
                if (pencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageToptanciDetay(row.ID));
                }
            }
        }

        private void menuDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if (dgToptancilar.SelectedItem is ToptanciListeDto row)
            {
                Window pencere = Window.GetWindow(this);
                if (pencere is Window3 window3)
                {
                    window3.ShowOverlayPage(new PageToptanciEkle(row.ID, () => YukleVeriAsync(txtArama?.Text ?? "")));
                }
            }
        }

        private async void menuSil_Click(object sender, RoutedEventArgs e)
        {
            if (dgToptancilar.SelectedItem is ToptanciListeDto row)
            {
                await ToptanciSilAsync(row);
            }
        }

        private async void btnSatirSil_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is ToptanciListeDto row)
            {
                await ToptanciSilAsync(row);
            }
        }

        private async Task ToptanciSilAsync(ToptanciListeDto toptanci)
        {
            if (toptanci == null) return;

            MessageBoxResult onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"'{toptanci.FirmaAdi}' isimli toptancıyı ve tüm alım/ödeme geçmişini kalıcı olarak silmek istediğinize emin misiniz? Bu işlem geri alınamaz!",
                "Toptancıyı Sil",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.DeleteAsync($"{ApiConfig.Api}/Toptanci/{toptanci.ID}");

                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başarısız: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Toptancı başarıyla silindi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                await YukleVeriAsync(txtArama?.Text ?? "");
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}



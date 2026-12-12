using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using alpsoftservistakip.ViewModels;
using Newtonsoft.Json;
using System.Linq;
using System.Text.RegularExpressions;
using System.Data.SqlClient;

namespace alpsoftservistakip
{
    public partial class PageKasaTakibi : Page
    {
        private bool _isUpdatingDates = false;
        private readonly System.Threading.SemaphoreSlim _loadLock = new System.Threading.SemaphoreSlim(1, 1);

        public PageKasaTakibi()
        {
            InitializeComponent();
            Loaded += PageKasaTakibi_Loaded;
        }

        private async void PageKasaTakibi_Loaded(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            dpBaslangic.SelectedDate = DateTime.Today;
            dpBitis.SelectedDate = DateTime.Today;
            _isUpdatingDates = false;

            // 1. Önce kasa verilerini derhal yükle (kullanıcı beklemesin)
            await VerileriYukleAsync();
            _ = GuncelKuruGosterAsync();

            // 2. Eksik servis senkronizasyonunu arka planda sessizce yap (UI kilitlenmesin)
            _ = Task.Run(async () =>
            {
                try
                {
                    int aktarilan = await KasaDataService.SenkronizeEtAsync();
                    if (aktarilan > 0)
                    {
                        await Dispatcher.InvokeAsync(async () => await VerileriYukleAsync());
                    }
                }
                catch { }
            });
        }

        private async Task GuncelKuruGosterAsync()
        {
            try
            {
                var kurlar = await DovizKuruHelper.GetGuncelKurlarAsync();
                if (kurlar != null && kurlar.UsdSatis > 0)
                {
                    txtHeaderDovizBilgi.Text = string.Format(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), "Döviz: $ {0:N2} ₺", kurlar.UsdSatis);
                }
            }
            catch { }
        }

        private void BtnDovizHesapla_Click(object sender, RoutedEventArgs e)
        {
            var win = new DovizHesaplayiciWindow();
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
            _ = GuncelKuruGosterAsync();
        }

        private void BtnGeri_Click(object sender, RoutedEventArgs e)
        {
            Window3 mainWindow = Window.GetWindow(this) as Window3;
            mainWindow?.GoBack();
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            await VerileriYukleAsync();
        }

        private async void BtnGelirEkle_Click(object sender, RoutedEventArgs e)
        {
            var win = new KasaHareketEkleWindow(defaultGelir: true);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true && win.IsSuccess)
            {
                await VerileriYukleAsync();
            }
        }

        private async void BtnGiderEkle_Click(object sender, RoutedEventArgs e)
        {
            var win = new KasaHareketEkleWindow(defaultGelir: false);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true && win.IsSuccess)
            {
                await VerileriYukleAsync();
            }
        }

        #region Quick Date Filters
        private async void BtnBugun_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            dpBaslangic.SelectedDate = DateTime.Today;
            dpBitis.SelectedDate = DateTime.Today;
            _isUpdatingDates = false;
            await VerileriYukleAsync();
        }

        private async void BtnDun_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            dpBaslangic.SelectedDate = DateTime.Today.AddDays(-1);
            dpBitis.SelectedDate = DateTime.Today.AddDays(-1);
            _isUpdatingDates = false;
            await VerileriYukleAsync();
        }

        private async void BtnBuHafta_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            int diff = (7 + (DateTime.Today.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime monday = DateTime.Today.AddDays(-1 * diff);
            dpBaslangic.SelectedDate = monday;
            dpBitis.SelectedDate = DateTime.Today;
            _isUpdatingDates = false;
            await VerileriYukleAsync();
        }

        private async void BtnBuAy_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            DateTime ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpBaslangic.SelectedDate = ayBasi;
            dpBitis.SelectedDate = DateTime.Today;
            _isUpdatingDates = false;
            await VerileriYukleAsync();
        }

        private async void BtnTumu_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            dpBaslangic.SelectedDate = new DateTime(2020, 1, 1);
            dpBitis.SelectedDate = DateTime.Today.AddDays(30);
            _isUpdatingDates = false;
            await VerileriYukleAsync();
        }

        private async void DpTarih_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingDates) return;
            await VerileriYukleAsync();
        }

        private async void CmbTipFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            await VerileriYukleAsync();
        }

        private System.Threading.CancellationTokenSource _aramaCts;

        private async void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            _aramaCts?.Cancel();
            _aramaCts = new System.Threading.CancellationTokenSource();
            var token = _aramaCts.Token;
            try
            {
                await Task.Delay(350, token);
            }
            catch (TaskCanceledException) { return; }

            await VerileriYukleAsync();
        }
        #endregion

        public async Task VerileriYukleAsync()
        {
            if (!await _loadLock.WaitAsync(0))
            {
                // Zaten bir veri yükleme işlemi devam ediyor
                return;
            }

            try
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(true, "⏳ Günlük kasa yükleniyor...", "Gelir, gider ve kâr verileri getiriliyor...");
                DateTime baslangic = dpBaslangic.SelectedDate ?? DateTime.Today;
                DateTime bitis = dpBitis.SelectedDate ?? DateTime.Today;

                string tip = (cmbTipFiltre.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tümü";
                string arama = txtArama.Text.Trim();

                // 1. Özet ve Hareket Listesini Paralel Olarak Al (API veya SQL)
                var ozetTask = KasaDataService.GetOzetAsync(baslangic, bitis);
                var dtoListTask = KasaDataService.GetHareketlerAsync(baslangic, bitis, tip, arama);

                await Task.WhenAll(ozetTask, dtoListTask);

                var ozet = await ozetTask;
                if (ozet != null)
                {
                    txtToplamGelir.Text = "+ " + ozet.ToplamGelir.ToString("N2") + " ₺";
                    txtToplamGider.Text = "- " + ozet.ToplamGider.ToString("N2") + " ₺";

                    txtGelirAdet.Text = $"{ozet.GelirSayisi} işlem";
                    txtGiderAdet.Text = $"{ozet.GiderSayisi} işlem";

                    txtNetKasa.Text = (ozet.NetKasa >= 0 ? "+ " : "") + ozet.NetKasa.ToString("N2") + " ₺";
                    txtNetKasa.Foreground = ozet.NetKasa >= 0
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                    pnlNetKasaBorder.BorderBrush = ozet.NetKasa >= 0
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                    txtToplamCiro.Text = ozet.ToplamCiro.ToString("N2") + " ₺";
                    
                    bool isSingleDay = dpBaslangic.SelectedDate.HasValue && dpBitis.SelectedDate.HasValue && dpBaslangic.SelectedDate.Value.Date == dpBitis.SelectedDate.Value.Date;
                    if (lblNetKarBaslik != null)
                    {
                        lblNetKarBaslik.Text = isSingleDay ? "GÜNLÜK NET KÂR" : "NET KÂR";
                    }

                    // Net kar gösterimi
                    txtToplamKar.Text = (ozet.ToplamKar >= 0 ? "+ " : "") + ozet.ToplamKar.ToString("N2") + " ₺";
                    txtToplamKar.Foreground = ozet.ToplamKar >= 0
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                    pnlNetKarBorder.BorderBrush = ozet.ToplamKar >= 0
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                    if (ozet.BrutKar > 0 || ozet.ToplamGider > 0)
                    {
                        txtNetKarDetay.Text = $"Brüt: {ozet.BrutKar:N2} ₺ | Gider: {ozet.ToplamGider:N2} ₺";
                    }
                    else
                    {
                        txtNetKarDetay.Text = "Ciro - Maliyet - Giderler";
                    }

                    txtNakitNet.Text = (ozet.NakitNet >= 0 ? "+" : "") + ozet.NakitNet.ToString("N2") + " ₺";
                    txtKartNet.Text = (ozet.KartNet >= 0 ? "+" : "") + ozet.KartNet.ToString("N2") + " ₺";
                    txtHavaleNet.Text = (ozet.HavaleNet >= 0 ? "+" : "") + ozet.HavaleNet.ToString("N2") + " ₺";
                }

                var dtoList = await dtoListTask;

                var rows = new ObservableCollection<KasaHareketRowModel>();
                if (dtoList != null)
                {
                    foreach (var item in dtoList)
                    {
                        rows.Add(new KasaHareketRowModel
                        {
                            ID = item.ID,
                            Tarih = item.Tarih,
                            IslemTipi = item.IslemTipi,
                            Kategori = item.Kategori,
                            Tutar = item.Tutar,
                            OdemeTuru = item.OdemeTuru,
                            Aciklama = item.Aciklama,
                            ReferansTipi = item.ReferansTipi,
                            ReferansID = item.ReferansID,
                            Maliyet = item.Maliyet,
                            Kar = item.Kar,
                            Isim = item.Isim
                        });
                    }
                }

                dgKasa.ItemsSource = rows;
                pnlBosDurum.Visibility = (rows.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kasa verileri yüklenirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(false);
                _loadLock.Release();
            }
        }

        private async void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null && int.TryParse(btn.Tag.ToString(), out int hareketId))
            {
                var dialogResult = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Bu kasa hareketini silmek istediğinize emin misiniz?",
                    "Kasa Hareketi Silme",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (dialogResult != MessageBoxResult.Yes) return;

                try
                {
                    bool silindi = await KasaDataService.HareketSilAsync(hareketId);
                    if (silindi)
                    {
                        await VerileriYukleAsync();
                    }
                    else
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi gerçekleştirilemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem silinirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnSenkronizeEt_Click(object sender, RoutedEventArgs e)
        {
            await SenkronizeEtAsync(showNotification: true);
            await VerileriYukleAsync();
        }

        public async Task SenkronizeEtAsync(bool showNotification)
        {
            try
            {
                int toplam = await KasaDataService.SenkronizeEtAsync();

                if (showNotification)
                {
                    if (toplam > 0)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Toplam {toplam} yeni işlem başarıyla kasaya aktarıldı.", "Senkronizasyon Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kasaya aktarılacak yeni bir işlem bulunamadı (tüm tamamlanan ve teslim edilen işlemler zaten kasada mevcut).", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                if (showNotification)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Senkronizasyon sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void dgKasa_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject dep)
            {
                // Buton veya CheckBox'a tıklandıysa çift tıklama ile servis açma
                if (dep is Button || dep is System.Windows.Controls.Primitives.ButtonBase) return;

                var row = ItemsControl.ContainerFromElement(dgKasa, dep) as DataGridRow;
                if (row == null) return;
            }

            if (dgKasa.SelectedItem is KasaHareketRowModel secili)
            {
                ServisKaydiniAc(secili);
            }
        }

        private void BtnDetay_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is KasaHareketRowModel row)
            {
                ServisKaydiniAc(row);
            }
        }

        private async void ServisKaydiniAc(KasaHareketRowModel row)
        {
            if (row == null) return;

            int kayitId = 0;

            // 1. Doğrudan ReferansID Servis ise
            if (string.Equals(row.ReferansTipi, "Servis", StringComparison.OrdinalIgnoreCase) && row.ReferansID.HasValue && row.ReferansID.Value > 0)
            {
                kayitId = row.ReferansID.Value;
            }

            // 2. Açıklama veya Kategori içinde Ref:Servis#123 veya SRV-123 veya Servis #123
            if (kayitId <= 0)
            {
                string text = (row.Aciklama ?? "") + " " + (row.Kategori ?? "");
                var m = Regex.Match(text, @"SRV-(\d+)", RegexOptions.IgnoreCase);
                if (!m.Success)
                    m = Regex.Match(text, @"Ref:Servis#(\d+)", RegexOptions.IgnoreCase);
                if (!m.Success)
                    m = Regex.Match(text, @"Servis\s*#?(\d+)", RegexOptions.IgnoreCase);
                if (!m.Success)
                    m = Regex.Match(text, @"Servis\s*No:?\s*(\d+)", RegexOptions.IgnoreCase);
                if (!m.Success)
                    m = Regex.Match(text, @"SRV\s*(\d+)", RegexOptions.IgnoreCase);

                if (m.Success && int.TryParse(m.Groups[1].Value, out int parsedId) && parsedId > 0)
                {
                    kayitId = parsedId;
                }
            }

            // 3. Kalan referanslar için API üzerinden servis ID çöz
            if (kayitId <= 0)
            {
                kayitId = await ResolveServiceFromApiAsync(row);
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
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Servis #{kayitId} bulundu ancak ana pencere referansı alınamadı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"Bu kasa hareketi bir servis kaydına bağlı değil.\n\nİşlem Tipi: {row.IslemTipi}\nKategori: {row.Kategori}\nTutar: {row.TutarFormatli}\nAçıklama: {row.Aciklama}",
                    "Servis Kaydı Bulunamadı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private static async Task<int> ResolveServiceFromApiAsync(KasaHareketRowModel row)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    string url = $"{ApiConfig.Api}/Kasa/servis-coz?kasaId={row.ID}" +
                                 $"&referansTipi={Uri.EscapeDataString(row.ReferansTipi ?? "")}" +
                                 $"&referansId={row.ReferansID ?? 0}" +
                                 $"&isim={Uri.EscapeDataString(row.Isim ?? "")}" +
                                 $"&aciklama={Uri.EscapeDataString(row.Aciklama ?? "")}";
                    var resp = await client.GetAsync(url);
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        dynamic obj = Newtonsoft.Json.JsonConvert.DeserializeObject(json);
                        return obj?.kayitId != null ? (int)obj.kayitId : 0;
                    }
                }
            }
            catch { }
            return 0;
        }
    }
}

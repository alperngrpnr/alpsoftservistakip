using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace alpsoftservistakip
{
    public partial class PageSatisGecmisi : Page
    {
        public class SatisKaydi
        {
            public int Id { get; set; } // DetayID
            public int SatisId { get; set; }
            public int UrunId { get; set; }
            public string TarihFormatlı { get; set; }
            public string Saat { get; set; }
            public string CariAdi { get; set; }
            public bool IsPerakende => string.IsNullOrWhiteSpace(CariAdi) || CariAdi.Contains("Perakende");
            public string UrunAdi { get; set; }
            public decimal Miktar { get; set; }
            public decimal BirimFiyati { get; set; }
            public decimal Toplam { get; set; }
            public string OdemeŞekli { get; set; }
            public string Not { get; set; }
            public bool IadeEdildi { get; set; }
            public DateTime? IadeTarihi { get; set; }
            public string IadeNedeni { get; set; }

            public decimal Kur { get; set; }
            public string BirimFiyatiTlGoster => Kur > 0 ? $"≈ {(BirimFiyati * Kur):N2} ₺" : "";
            public string ToplamTlGoster => Kur > 0 ? (IadeEdildi ? $"≈ -{(Toplam * Kur):N2} ₺" : $"≈ {(Toplam * Kur):N2} ₺") : "";
            public string ToplamGoster => IadeEdildi ? $"-${Toplam:N2}" : $"${Toplam:N2}";

            // Cari Badge Stilleri
            public string CariBadgeBg => IsPerakende ? "#172033" : "#262112";
            public string CariBadgeBorder => IsPerakende ? "#2B3B5B" : "#785E0A";
            public string CariBadgeFg => IsPerakende ? "#93C5FD" : "#FFD026";
            public string CariIcon => IsPerakende ? "🛒" : "🏢";

            // Ödeme Badge Stilleri
            public string OdemeBadgeBg
            {
                get
                {
                    if (string.Equals(OdemeŞekli, "Kredi Kartı", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "Kart", StringComparison.OrdinalIgnoreCase)) return "#1E1B4B";
                    if (string.Equals(OdemeŞekli, "Havale", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "EFT", StringComparison.OrdinalIgnoreCase)) return "#1E293B";
                    return "#064E3B"; // Nakit
                }
            }
            public string OdemeBadgeBorder
            {
                get
                {
                    if (string.Equals(OdemeŞekli, "Kredi Kartı", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "Kart", StringComparison.OrdinalIgnoreCase)) return "#4338CA";
                    if (string.Equals(OdemeŞekli, "Havale", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "EFT", StringComparison.OrdinalIgnoreCase)) return "#334155";
                    return "#059669";
                }
            }
            public string OdemeBadgeFg
            {
                get
                {
                    if (string.Equals(OdemeŞekli, "Kredi Kartı", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "Kart", StringComparison.OrdinalIgnoreCase)) return "#C7D2FE";
                    if (string.Equals(OdemeŞekli, "Havale", StringComparison.OrdinalIgnoreCase) || string.Equals(OdemeŞekli, "EFT", StringComparison.OrdinalIgnoreCase)) return "#93C5FD";
                    return "#34D399";
                }
            }

            // Toplam Badge Stilleri
            public string ToplamBadgeBg => IadeEdildi ? "#2D1214" : "#064E3B";
            public string ToplamBadgeBorder => IadeEdildi ? "#7F1D1D" : "#059669";
            public string ToplamBadgeFg => IadeEdildi ? "#F87171" : "#34D399";
            public string ToplamBadgeSubFg => IadeEdildi ? "#FCA5A5" : "#A7F3D0";

            // Ürün Stilleri
            public string UrunAdiFg => IadeEdildi ? "#94A3B8" : "#FFD026";
            public TextDecorationCollection UrunAdiDecoration => IadeEdildi ? TextDecorations.Strikethrough : null;

            // İade Görünürlükleri
            public Visibility IadeButonVisibility => IadeEdildi ? Visibility.Collapsed : Visibility.Visible;
            public Visibility IadeRozetVisibility => IadeEdildi ? Visibility.Visible : Visibility.Collapsed;
        }

        private bool _isFiltering = false;
        private decimal _guncelDolarKuru = 0;

        private async Task<decimal> DolarKurunuAlAsync()
        {
            if (_guncelDolarKuru > 0) return _guncelDolarKuru;

            try
            {
                var kurlar = await DovizKuruHelper.GetGuncelKurlarAsync();
                if (kurlar != null && kurlar.UsdSatis > 0)
                {
                    _guncelDolarKuru = kurlar.UsdSatis;
                    return _guncelDolarKuru;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Dolar kuru alınamadı: " + ex.Message);
            }

            _guncelDolarKuru = 38.50m;
            return _guncelDolarKuru;
        }

        public PageSatisGecmisi()
        {
            InitializeComponent();
            Page_Loaded();
        }

        private async void Page_Loaded()
        {
            // Başlangıç - Bugünü göster
            _isFiltering = true;
            dpBitis.SelectedDate = DateTime.Today;
            dpBaslangic.SelectedDate = DateTime.Today;
            _isFiltering = false;
            await SatislariYukle();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            Window3 mainWindow = Window.GetWindow(this) as Window3;
            mainWindow?.GoBack();
        }

        private async void btnBugunu_Click(object sender, RoutedEventArgs e)
        {
            _isFiltering = true;
            dpBaslangic.SelectedDate = DateTime.Today;
            dpBitis.SelectedDate = DateTime.Today;
            _isFiltering = false;
            await SatislariYukle();
        }

        private async void btnTumunu_Click(object sender, RoutedEventArgs e)
        {
            _isFiltering = true;
            dpBaslangic.SelectedDate = null;
            dpBitis.SelectedDate = null;
            _isFiltering = false;
            await SatislariYukle();
        }

        private async void TarihDegisti(object sender, SelectionChangedEventArgs e)
        {
            if (_isFiltering) return;
            await SatislariYukle();
        }

        private async void txtAra_TextChanged(object sender, TextChangedEventArgs e)
        {
            await SatislariYukle();
        }

        private async void btnFiltrele_Click(object sender, RoutedEventArgs e)
        {
            await SatislariYukle();
        }

        private async Task SatislariYukle()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    DateTime baslangic =
                        dpBaslangic.SelectedDate ??
                        new DateTime(1753, 1, 1);

                    DateTime bitis =
                        dpBitis.SelectedDate ??
                        new DateTime(9999, 12, 31);

                    if (dpBitis.SelectedDate.HasValue)
                    {
                        bitis = bitis
                            .AddDays(1)
                            .AddTicks(-1);
                    }

                    SatisListeFiltreDto filtre =
                        new SatisListeFiltreDto
                        {
                            Baslangic = baslangic,
                            Bitis = bitis,
                            Ara = txtAra.Text.Trim()
                        };

                    string jsonIcerik =
                        Newtonsoft.Json.JsonConvert
                        .SerializeObject(filtre);

                    StringContent content =
                        new StringContent(
                            jsonIcerik,
                            System.Text.Encoding.UTF8,
                            "application/json");

                    HttpResponseMessage response =
                                await client.PostAsync(
                            (ApiConfig.Api + "/Satis/Listele"),
                            content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Satışlar alınamadı.",
                            "Hata",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    string json =
                        await response.Content.ReadAsStringAsync();

                    List<SatisListeDto> liste =
                        Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<SatisListeDto>>(json);

                    ObservableCollection<SatisKaydi> satirlar =
                        new ObservableCollection<SatisKaydi>();

                    decimal kur = await DolarKurunuAlAsync();
                    if (lblCanliKur != null)
                    {
                        lblCanliKur.Text = $"TCMB Kuru: 1 $ = {kur:N2} ₺";
                    }

                    decimal toplamSatis = 0;
                    decimal toplamOdenen = 0;
                    int aktifIslemSayisi = 0;

                    foreach (SatisListeDto item in liste)
                    {
                        string cari = item.CariAdi ?? "Perakende Müşteri";
                        if (cari.Contains("Ayak"))
                            cari = cari.Replace("Ayak Perakende", "Perakende").Replace("Ayak ", "");

                        string notVal = item.Not ?? "";
                        if (notVal.Contains("Ayak"))
                            notVal = notVal.Replace("Ayak Perakende", "Perakende").Replace("Ayak ", "");

                        satirlar.Add(new SatisKaydi
                        {
                            Id = item.Id,
                            SatisId = item.SatisId,
                            UrunId = item.UrunId,
                            TarihFormatlı =
                                item.Tarih.ToString("dd.MM.yyyy"),

                            Saat = item.Saat,

                            CariAdi = string.IsNullOrWhiteSpace(cari)
                                ? "Perakende Müşteri"
                                : cari,

                            UrunAdi = item.UrunAdi,

                            Miktar = item.Miktar,

                            BirimFiyati =
                                item.BirimSatisFiyati,

                            Toplam = item.Toplam,

                            OdemeŞekli =
                                item.OdemeSekli,

                            Not = notVal,

                            IadeEdildi = item.IadeEdildi,
                            IadeTarihi = item.IadeTarihi,
                            IadeNedeni = item.IadeNedeni,

                            Kur = kur
                        });

                        if (!item.IadeEdildi)
                        {
                            toplamSatis += item.Toplam;
                            toplamOdenen += item.Toplam;
                            aktifIslemSayisi++;
                        }
                    }

                    dgSatislar.ItemsSource = satirlar;

                    if (pnlBosDurum != null)
                        pnlBosDurum.Visibility = (satirlar.Count == 0) ? Visibility.Visible : Visibility.Collapsed;

                    decimal toplamSatisTl = Math.Round(toplamSatis * kur, 2);
                    decimal toplamOdenenTl = Math.Round(toplamOdenen * kur, 2);
                    decimal ortSatisTl = aktifIslemSayisi > 0 ? Math.Round((toplamSatis / aktifIslemSayisi) * kur, 2) : 0;

                    txtToplamSatis.Text = "$" + toplamSatis.ToString("N2");
                    if (txtToplamSatisTl != null) txtToplamSatisTl.Text = "≈ " + toplamSatisTl.ToString("N2") + " ₺";

                    txtIslemSayisi.Text = satirlar.Count.ToString();

                    txtOrtSatis.Text = "$" + (aktifIslemSayisi > 0 ? (toplamSatis / aktifIslemSayisi).ToString("N2") : "0.00");
                    if (txtOrtSatisTl != null) txtOrtSatisTl.Text = "≈ " + ortSatisTl.ToString("N2") + " ₺";

                    txtOdenen.Text = "$" + toplamOdenen.ToString("N2");
                    if (txtOdenenTl != null) txtOdenenTl.Text = "≈ " + toplamOdenenTl.ToString("N2") + " ₺";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Satışlar yüklenirken hata oluştu:\n" +
                    ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void btnIadeAl_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is SatisKaydi kayit)
            {
                if (kayit.IadeEdildi)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu satış hareketi daha önce zaten iade alınmış.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"'{kayit.UrunAdi}' ({kayit.Miktar:N0} Adet) ürününün satışını iade almak istiyor musunuz?\n\n" +
                    $"• Ürün stoğa geri yüklenecektir.\n" +
                    $"• {(kayit.IsPerakende ? "Kasa çıkışı olarak iade bedeli kaydedilecektir." : "Cari hesabına iade işlenecektir.")}",
                    "Satış İadesi Onayı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (onay != MessageBoxResult.Yes) return;

                try
                {
                    btn.IsEnabled = false;

                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                        decimal iadeTl = Math.Round(kayit.Toplam * (kayit.Kur > 0 ? kayit.Kur : 1m), 2);
                        var iadeDto = new SatisIadeDto
                        {
                            IadeNedeni = "Müşteri Talebi / Satış İadesi",
                            IadeTutarTl = iadeTl
                        };

                        string json = Newtonsoft.Json.JsonConvert.SerializeObject(iadeDto);
                        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                        var res = await client.PostAsync(ApiConfig.Api + $"/Satis/IadeAl/{kayit.Id}", content);

                        if (!res.IsSuccessStatusCode)
                        {
                            string err = await res.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İade işlemi gerçekleştirilemedi:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            btn.IsEnabled = true;
                            return;
                        }

                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{kayit.UrunAdi}' satışı başarıyla iade alındı ve stoğa geri eklendi.", "İade Tamamlandı", MessageBoxButton.OK, MessageBoxImage.Information);
                        await SatislariYukle();
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İade işlemi sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    btn.IsEnabled = true;
                }
            }
        }

        private void btnExcelAktar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgSatislar.Items.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aktarılacak veri bulunmamaktadır.", "Uyarı",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                dgSatislar.SelectAllCells();
                dgSatislar.ClipboardCopyMode = DataGridClipboardCopyMode.IncludeHeader;
                ApplicationCommands.Copy.Execute(null, dgSatislar);
                dgSatislar.UnselectAllCells();
                string result = (string)Clipboard.GetData(DataFormats.CommaSeparatedValue);

                Microsoft.Win32.SaveFileDialog dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel CSV Formatı (*.csv)|*.csv",
                    FileName = $"SatisGecmisi_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    DefaultExt = ".csv",
                    Title = "Satış Geçmişini Dışa Aktar"
                };

                if (dialog.ShowDialog() == true)
                {
                    System.IO.File.WriteAllText(dialog.FileName, result, System.Text.Encoding.UTF8);
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veriler başarıyla aktarıldı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Excel aktarma hatası: " + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnYazdir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                PrintDialog printDialog = new PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    printDialog.PrintVisual(dgSatislar, "Satış Geçmişi Tablosu Görüntüsü");
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma işlemi tamamlandı.", "Bilgi",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma hatası: " + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

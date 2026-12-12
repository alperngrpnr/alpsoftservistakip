using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Printing;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace alpsoftservistakip
{
    public partial class WindowBarkodYazdir : Window
    {
        private readonly ObservableCollection<BarkodBasimUrun> _basimListesi = new ObservableCollection<BarkodBasimUrun>();
        private List<StokUrunListeDto> _tumStoklar = new List<StokUrunListeDto>();

        private TanexSablon _aktifSablon;
        private int _aktifSayfa = 1;
        private int _toplamSayfa = 1;
        private bool _isInitializing = true;

        public WindowBarkodYazdir(StokUrunListeDto baslangicUrun = null)
        {
            InitializeComponent();

            if (baslangicUrun != null)
            {
                _basimListesi.Add(new BarkodBasimUrun
                {
                    UrunID = baslangicUrun.UrunID,
                    Barkod = string.IsNullOrWhiteSpace(baslangicUrun.Barkod) ? baslangicUrun.UrunKodu : baslangicUrun.Barkod,
                    UrunKodu = baslangicUrun.UrunKodu,
                    UrunAdi = baslangicUrun.UrunAdi,
                    SatisFiyati = baslangicUrun.SatisFiyati,
                    MevcutStok = baslangicUrun.MevcutStok,
                    BasimAdet = baslangicUrun.MevcutStok > 0 ? (int)baslangicUrun.MevcutStok : 1,
                    Secili = true
                });
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            txtSirketBaslik.Text = Class1.AktifKullanici.SirketAdi;

            // Şablonları yükle
            var sablonlar = TanexSablon.GetHazirSablonlar();
            cmbSablonlar.ItemsSource = sablonlar;
            cmbSablonlar.SelectedIndex = 0; // Tanex TW-2040 varsayılan
            _aktifSablon = sablonlar[0];

            // Sistem yazıcılarını yükle
            try
            {
                cmbYazicilar.Items.Clear();
                var printServer = new LocalPrintServer();
                var queues = printServer.GetPrintQueues();
                string defaultQueueName = LocalPrintServer.GetDefaultPrintQueue()?.Name ?? "";
                int defaultIndex = 0;
                int idx = 0;

                foreach (var queue in queues)
                {
                    cmbYazicilar.Items.Add(queue.Name);
                    if (string.Equals(queue.Name, defaultQueueName, StringComparison.OrdinalIgnoreCase))
                        defaultIndex = idx;
                    idx++;
                }

                if (cmbYazicilar.Items.Count > 0)
                    cmbYazicilar.SelectedIndex = defaultIndex;
            }
            catch
            {
                cmbYazicilar.Items.Add("Varsayılan Yazıcı");
                cmbYazicilar.SelectedIndex = 0;
            }

            // Basım listesini bağla
            dgBasimUrunler.ItemsSource = _basimListesi;
            _basimListesi.CollectionChanged += (s, ev) =>
            {
                if (ev.NewItems != null)
                {
                    foreach (BarkodBasimUrun item in ev.NewItems)
                        item.PropertyChanged += Item_PropertyChanged;
                }
                YenileOnizleme();
            };

            foreach (var item in _basimListesi)
                item.PropertyChanged += Item_PropertyChanged;

            _isInitializing = false;

            YenileOnizleme();

            // Arka planda tüm stokları yükle (popup için)
            _ = Task.Run(async () => await TumStoklariYukle());
        }

        private void Item_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (!_isInitializing)
                YenileOnizleme();
        }

        private async Task TumStoklariYukle()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync($"{ApiConfig.Api}/Stok/Urunler");
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        _tumStoklar = JsonConvert.DeserializeObject<List<StokUrunListeDto>>(json) ?? new List<StokUrunListeDto>();
                    }
                }
            }
            catch
            {
                // Sessizce geç
            }
        }

        #region ŞABLON VE AYAR DEĞİŞİKLİKLERİ

        private void cmbSablonlar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbSablonlar.SelectedItem is TanexSablon sablon)
            {
                _aktifSablon = sablon;

                if (pnlOzelAyar != null)
                {
                    pnlOzelAyar.Visibility = sablon.Kod == "OZEL" ? Visibility.Visible : Visibility.Collapsed;
                    if (sablon.Kod == "OZEL")
                    {
                        txtSutun.Text = sablon.SutunSayisi.ToString();
                        txtSatir.Text = sablon.SatirSayisi.ToString();
                        txtEn.Text = sablon.EtiketGenislikMm.ToString(CultureInfo.InvariantCulture);
                        txtBoy.Text = sablon.EtiketYukseklikMm.ToString(CultureInfo.InvariantCulture);
                        if (txtSolBosluk != null) txtSolBosluk.Text = sablon.SolBoslukMm.ToString(CultureInfo.InvariantCulture);
                        if (txtUstBosluk != null) txtUstBosluk.Text = sablon.UstBoslukMm.ToString(CultureInfo.InvariantCulture);
                        if (txtYatayAra != null) txtYatayAra.Text = sablon.YatayAraMm.ToString(CultureInfo.InvariantCulture);
                        if (txtDikeyAra != null) txtDikeyAra.Text = sablon.DikeyAraMm.ToString(CultureInfo.InvariantCulture);
                    }
                }

                _aktifSayfa = 1;
                YenileOnizleme();
            }
        }

        private void OzelAyar_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing || _aktifSablon == null || _aktifSablon.Kod != "OZEL") return;

            if (int.TryParse(txtSutun.Text, out int sutun) && sutun > 0) _aktifSablon.SutunSayisi = sutun;
            if (int.TryParse(txtSatir.Text, out int satir) && satir > 0) _aktifSablon.SatirSayisi = satir;
            if (double.TryParse(txtEn.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double en) && en > 0) _aktifSablon.EtiketGenislikMm = en;
            if (double.TryParse(txtBoy.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double boy) && boy > 0) _aktifSablon.EtiketYukseklikMm = boy;

            if (txtSolBosluk != null && double.TryParse(txtSolBosluk.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double sol))
                _aktifSablon.SolBoslukMm = Math.Max(0, sol);
            if (txtUstBosluk != null && double.TryParse(txtUstBosluk.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double ust))
                _aktifSablon.UstBoslukMm = Math.Max(0, ust);
            if (txtYatayAra != null && double.TryParse(txtYatayAra.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double yAra))
                _aktifSablon.YatayAraMm = Math.Max(0, yAra);
            if (txtDikeyAra != null && double.TryParse(txtDikeyAra.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double dAra))
                _aktifSablon.DikeyAraMm = Math.Max(0, dAra);

            YenileOnizleme();
        }

        private void btnSifirlaKenar_Click(object sender, RoutedEventArgs e)
        {
            if (txtSolBosluk != null) txtSolBosluk.Text = "0";
            if (txtUstBosluk != null) txtUstBosluk.Text = "0";
            if (txtYatayAra != null) txtYatayAra.Text = "0";
            if (txtDikeyAra != null) txtDikeyAra.Text = "0";
        }

        private void Kalibrasyon_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
        }

        private void btnBaslangicAzalt_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtBaslangicIndex.Text, out int val) && val > 1)
            {
                txtBaslangicIndex.Text = (val - 1).ToString();
            }
        }

        private void btnBaslangicArttir_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtBaslangicIndex.Text, out int val))
            {
                int max = _aktifSablon?.ToplamEtiket ?? 100;
                if (val < max)
                    txtBaslangicIndex.Text = (val + 1).ToString();
            }
        }

        private void txtBaslangicIndex_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            YenileOnizleme();
        }

        private void TasarimAyar_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            YenileOnizleme();
        }

        private void TasarimAyar_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            YenileOnizleme();
        }

        private void cmbParaBirimi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            YenileOnizleme();
        }

        #endregion

        #region LİSTE YÖNETİMİ

        private void btnTumunuStokKadar_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _basimListesi)
            {
                item.BasimAdet = item.MevcutStok > 0 ? (int)item.MevcutStok : 1;
            }
            YenileOnizleme();
        }

        private void btnTumune1Adet_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _basimListesi)
            {
                item.BasimAdet = 1;
            }
            YenileOnizleme();
        }

        private void btnListeyiTemizle_Click(object sender, RoutedEventArgs e)
        {
            _basimListesi.Clear();
            YenileOnizleme();
        }

        private void btnSatirSil_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is BarkodBasimUrun urun)
            {
                _basimListesi.Remove(urun);
                YenileOnizleme();
            }
        }

        private void btnUrunEkle_Click(object sender, RoutedEventArgs e)
        {
            gridStokSecPopup.Visibility = Visibility.Visible;
            txtStokArama.Text = "";
            if (txtStokAramaPlaceholder != null)
                txtStokAramaPlaceholder.Visibility = Visibility.Visible;
            FiltreleStokListesi("");
            txtStokArama.Focus();
        }

        private void btnPopupVazgec_Click(object sender, RoutedEventArgs e)
        {
            gridStokSecPopup.Visibility = Visibility.Collapsed;
        }

        private void txtStokArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtStokAramaPlaceholder != null)
            {
                txtStokAramaPlaceholder.Visibility = string.IsNullOrEmpty(txtStokArama.Text) ? Visibility.Visible : Visibility.Collapsed;
            }
            FiltreleStokListesi(txtStokArama.Text);
        }

        private void FiltreleStokListesi(string arama)
        {
            if (string.IsNullOrWhiteSpace(arama))
            {
                dgStokAramaListesi.ItemsSource = _tumStoklar;
            }
            else
            {
                dgStokAramaListesi.ItemsSource = _tumStoklar.Where(u =>
                    (u.UrunAdi != null && TurkishStringHelper.Contains(u.UrunAdi, arama)) ||
                    (u.Barkod != null && TurkishStringHelper.Contains(u.Barkod, arama)) ||
                    (u.UrunKodu != null && TurkishStringHelper.Contains(u.UrunKodu, arama))
                ).ToList();
            }
        }

        private void btnPopupSecilenleriEkle_Click(object sender, RoutedEventArgs e)
        {
            var secilenler = dgStokAramaListesi.SelectedItems.Cast<StokUrunListeDto>().ToList();
            foreach (var s in secilenler)
            {
                if (!_basimListesi.Any(x => x.UrunID == s.UrunID))
                {
                    _basimListesi.Add(new BarkodBasimUrun
                    {
                        UrunID = s.UrunID,
                        Barkod = string.IsNullOrWhiteSpace(s.Barkod) ? s.UrunKodu : s.Barkod,
                        UrunKodu = s.UrunKodu,
                        UrunAdi = s.UrunAdi,
                        SatisFiyati = s.SatisFiyati,
                        MevcutStok = s.MevcutStok,
                        BasimAdet = 1,
                        Secili = true
                    });
                }
            }

            gridStokSecPopup.Visibility = Visibility.Collapsed;
            YenileOnizleme();
        }

        #endregion

        #region CANLI ÖNİZLEME MOTORU

        private void YenileOnizleme()
        {
            if (_aktifSablon == null || canvasSayfa == null) return;

            // 1. Basılacak tüm etiketlerin kuyruğunu oluştur
            List<BarkodBasimUrun> etiketKuyrugu = new List<BarkodBasimUrun>();
            foreach (var item in _basimListesi.Where(x => x.Secili && x.BasimAdet > 0))
            {
                for (int i = 0; i < item.BasimAdet; i++)
                    etiketKuyrugu.Add(item);
            }

            int baslangicPozisyonu = 1;
            if (int.TryParse(txtBaslangicIndex?.Text, out int bPos) && bPos >= 1)
                baslangicPozisyonu = bPos;

            int sayfaBasinaEtiket = _aktifSablon.ToplamEtiket;
            if (sayfaBasinaEtiket <= 0) sayfaBasinaEtiket = 1;

            // Toplam slot = (ilk sayfadaki boşluk) + etiket sayısı
            int toplamSlot = (baslangicPozisyonu - 1) + etiketKuyrugu.Count;
            _toplamSayfa = Math.Max(1, (int)Math.Ceiling((double)toplamSlot / sayfaBasinaEtiket));

            if (_aktifSayfa > _toplamSayfa) _aktifSayfa = _toplamSayfa;
            if (_aktifSayfa < 1) _aktifSayfa = 1;

            // Bilgi etiketleri güncelle
            if (pnlBosListe != null)
                pnlBosListe.Visibility = _basimListesi.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (lblBasimOzeti != null)
                lblBasimOzeti.Text = $"Toplam: {etiketKuyrugu.Count} etiket | {_toplamSayfa} sayfa gerekli";

            if (lblKagitTuru != null)
                lblKagitTuru.Text = $"{_aktifSablon.Ad} ({_aktifSablon.ToplamEtiket}'li)";

            if (lblSayfaBilgisi != null)
                lblSayfaBilgisi.Text = $"Sayfa {_aktifSayfa} / {_toplamSayfa}";

            // 2. Sayfa boyutunu ayarla
            double sayfaGenislikPx = BarcodeGenerator.MmToPixels(_aktifSablon.SayfaGenislikMm);
            double sayfaYukseklikPx = BarcodeGenerator.MmToPixels(_aktifSablon.SayfaYukseklikMm);

            borderSayfa.Width = sayfaGenislikPx;
            borderSayfa.Height = sayfaYukseklikPx;
            canvasSayfa.Width = sayfaGenislikPx;
            canvasSayfa.Height = sayfaYukseklikPx;
            canvasSayfa.Children.Clear();

            // 3. Etiketleri çiz
            double etiketEnPx = BarcodeGenerator.MmToPixels(_aktifSablon.EtiketGenislikMm);
            double etiketBoyPx = BarcodeGenerator.MmToPixels(_aktifSablon.EtiketYukseklikMm);
            double solBoslukPx = BarcodeGenerator.MmToPixels(_aktifSablon.SolBoslukMm);
            double ustBoslukPx = BarcodeGenerator.MmToPixels(_aktifSablon.UstBoslukMm);
            double araXPx = BarcodeGenerator.MmToPixels(_aktifSablon.YatayAraMm);
            double araYPx = BarcodeGenerator.MmToPixels(_aktifSablon.DikeyAraMm);

            int sayfaBaslangicSlot = (_aktifSayfa - 1) * sayfaBasinaEtiket;

            for (int r = 0; r < _aktifSablon.SatirSayisi; r++)
            {
                for (int c = 0; c < _aktifSablon.SutunSayisi; c++)
                {
                    int slotIndex = sayfaBaslangicSlot + (r * _aktifSablon.SutunSayisi + c);
                    double x = solBoslukPx + c * (etiketEnPx + araXPx);
                    double y = ustBoslukPx + r * (etiketBoyPx + araYPx);

                    FrameworkElement etiketKutusu;

                    if (slotIndex < (baslangicPozisyonu - 1))
                    {
                        // Boş / Atlanan Etiket (Kullanılmış kağıt alanı)
                        etiketKutusu = CizAtlananEtiket(etiketEnPx, etiketBoyPx, slotIndex + 1);
                    }
                    else
                    {
                        int urunIndex = slotIndex - (baslangicPozisyonu - 1);
                        if (urunIndex < etiketKuyrugu.Count)
                        {
                            // Dolu Etiket
                            etiketKutusu = CizDoluEtiket(etiketEnPx, etiketBoyPx, etiketKuyrugu[urunIndex], slotIndex + 1);
                        }
                        else
                        {
                            // Sayfanın boş kalan kısmı
                            etiketKutusu = CizKullanilmayanEtiket(etiketEnPx, etiketBoyPx, slotIndex + 1);
                        }
                    }

                    // Tıklanarak başlangıç pozisyonunu seçebilme
                    int tiklananSlot = slotIndex + 1;
                    etiketKutusu.Cursor = Cursors.Hand;
                    etiketKutusu.MouseLeftButtonDown += (s, ev) =>
                    {
                        txtBaslangicIndex.Text = tiklananSlot.ToString();
                    };

                    Canvas.SetLeft(etiketKutusu, x);
                    Canvas.SetTop(etiketKutusu, y);
                    canvasSayfa.Children.Add(etiketKutusu);
                }
            }

            // Tek etiket yakın plan önizlemesini güncelle
            BarkodBasimUrun ornekUrun = etiketKuyrugu.FirstOrDefault() ?? _basimListesi.FirstOrDefault();
            YenileTekEtiketOnizleme(ornekUrun);
        }

        private FrameworkElement CizAtlananEtiket(double width, double height, int slotNo)
        {
            Border b = new Border
            {
                Width = width,
                Height = height,
                BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(Color.FromArgb(40, 241, 245, 249)),
                SnapsToDevicePixels = true,
                ToolTip = $"Etiket #{slotNo} (Atlanan / Önceden Basılmış)"
            };

            TextBlock tb = new TextBlock
            {
                Text = $"#{slotNo}\n[Atlandı]",
                FontSize = Math.Max(8, height * 0.15),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            b.Child = tb;
            return b;
        }

        private FrameworkElement CizKullanilmayanEtiket(double width, double height, int slotNo)
        {
            Border b = new Border
            {
                Width = width,
                Height = height,
                BorderBrush = new SolidColorBrush(Color.FromArgb(60, 148, 163, 184)),
                BorderThickness = new Thickness(0.5),
                Background = Brushes.Transparent,
                SnapsToDevicePixels = true,
                ToolTip = $"Etiket #{slotNo} (Boş - Başlangıç için tıklayabilirsiniz)"
            };

            TextBlock tb = new TextBlock
            {
                Text = $"#{slotNo}",
                FontSize = Math.Max(8, height * 0.14),
                Foreground = new SolidColorBrush(Color.FromArgb(80, 148, 163, 184)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            b.Child = tb;
            return b;
        }

        private FrameworkElement CizDoluEtiket(double width, double height, BarkodBasimUrun urun, int slotNo)
        {
            Border b = new Border
            {
                Width = width,
                Height = height,
                BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                BorderThickness = new Thickness(1),
                Background = Brushes.White,
                Padding = new Thickness(3, 4, 3, 2),
                ClipToBounds = true,
                SnapsToDevicePixels = true,
                ToolTip = $"#{slotNo}: {urun.UrunAdi} ({urun.Barkod})"
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Şirket Adı
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Ürün Adı
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Barkod
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Fiyat / Kod

            int currentRow = 0;

            // 1. Şirket / Mağaza Başlığı
            if (chkBaslikGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtSirketBaslik.Text))
            {
                TextBlock tbBaslik = new TextBlock
                {
                    Text = txtSirketBaslik.Text.Trim(),
                    FontWeight = FontWeights.Bold,
                    FontSize = Math.Max(7, Math.Min(11, height * 0.12)),
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 1)
                };
                Grid.SetRow(tbBaslik, currentRow);
                g.Children.Add(tbBaslik);
            }
            currentRow++;

            // 2. Ürün Adı
            if (chkUrunAdi.IsChecked == true && !string.IsNullOrWhiteSpace(urun.UrunAdi))
            {
                TextBlock tbUrun = new TextBlock
                {
                    Text = urun.UrunAdi,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = Math.Max(7, Math.Min(10, height * 0.11)),
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 1)
                };
                Grid.SetRow(tbUrun, currentRow);
                g.Children.Add(tbUrun);
            }
            currentRow++;

            // 3. Barkod Çizgileri
            string barkodMetin = string.IsNullOrWhiteSpace(urun.Barkod) ? (urun.UrunKodu ?? "000000") : urun.Barkod;
            bool barkodNoGoster = chkBarkodNo.IsChecked == true;

            double barHeight = Math.Max(18, height * 0.45);
            double barWidth = width * 0.90;

            var barImage = BarcodeGenerator.GenerateBarcodeImage(
                barkodMetin,
                barWidth,
                barHeight,
                barkodNoGoster,
                Math.Max(7, height * 0.10)
            );

            Image img = new Image
            {
                Source = barImage,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true
            };
            RenderOptions.SetEdgeMode(img, EdgeMode.Aliased);
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
            Grid.SetRow(img, currentRow);
            g.Children.Add(img);
            currentRow++;

            // 4. Alt Bilgi (Fiyat ve/veya Stok Kodu)
            Grid altGrid = new Grid();
            altGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            altGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (chkStokKodu.IsChecked == true && !string.IsNullOrWhiteSpace(urun.UrunKodu))
            {
                TextBlock tbKod = new TextBlock
                {
                    Text = urun.UrunKodu,
                    FontSize = Math.Max(6, height * 0.09),
                    Foreground = Brushes.Gray,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(tbKod, 0);
                altGrid.Children.Add(tbKod);
            }

            if (chkFiyat.IsChecked == true)
            {
                string birim = (cmbParaBirimi.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "₺";
                string kdv = chkKdvDahil.IsChecked == true ? " (KDV Dahil)" : "";
                string fiyatMetin = $"{urun.SatisFiyati:N2} {birim}{kdv}";

                TextBlock tbFiyat = new TextBlock
                {
                    Text = fiyatMetin,
                    FontWeight = FontWeights.Bold,
                    FontSize = Math.Max(7, Math.Min(12, height * 0.13)),
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(tbFiyat, 1);
                altGrid.Children.Add(tbFiyat);
            }

            Grid.SetRow(altGrid, currentRow);
            g.Children.Add(altGrid);

            b.Child = g;
            return b;
        }

        private void btnOncekiSayfa_Click(object sender, RoutedEventArgs e)
        {
            if (_aktifSayfa > 1)
            {
                _aktifSayfa--;
                YenileOnizleme();
            }
        }

        private void btnSonrakiSayfa_Click(object sender, RoutedEventArgs e)
        {
            if (_aktifSayfa < _toplamSayfa)
            {
                _aktifSayfa++;
                YenileOnizleme();
            }
        }

        private double _currentZoom = 1.0;

        private void btnZoomIn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentZoom < 2.5)
            {
                _currentZoom += 0.15;
                ApplyZoom();
            }
        }

        private void btnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            if (_currentZoom > 0.4)
            {
                _currentZoom -= 0.15;
                ApplyZoom();
            }
        }

        private void btnZoomReset_Click(object sender, RoutedEventArgs e)
        {
            _currentZoom = 1.0;
            ApplyZoom();
            scrollPreview.ScrollToHome();
        }

        private void ApplyZoom()
        {
            if (scaleTransformSayfa != null)
            {
                scaleTransformSayfa.ScaleX = _currentZoom;
                scaleTransformSayfa.ScaleY = _currentZoom;
            }
            if (lblZoomLevel != null)
            {
                lblZoomLevel.Text = $"%{(int)Math.Round(_currentZoom * 100)}";
            }
        }

        private void YenileTekEtiketOnizleme(BarkodBasimUrun urun)
        {
            if (gridTekEtiketOnizleme == null) return;
            gridTekEtiketOnizleme.Children.Clear();
            gridTekEtiketOnizleme.RowDefinitions.Clear();

            if (urun == null)
            {
                urun = new BarkodBasimUrun
                {
                    UrunAdi = "ÖRNEK ÜRÜN TANIMI",
                    UrunKodu = "STK-1001",
                    Barkod = "8690001002003",
                    SatisFiyati = 149.90m
                };
            }

            gridTekEtiketOnizleme.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            gridTekEtiketOnizleme.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            gridTekEtiketOnizleme.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            gridTekEtiketOnizleme.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            int row = 0;

            // Şirket Başlığı
            if (chkBaslikGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtSirketBaslik.Text))
            {
                TextBlock tbBaslik = new TextBlock
                {
                    Text = txtSirketBaslik.Text.Trim(),
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(tbBaslik, row);
                gridTekEtiketOnizleme.Children.Add(tbBaslik);
            }
            row++;

            // Ürün Adı
            if (chkUrunAdi.IsChecked == true && !string.IsNullOrWhiteSpace(urun.UrunAdi))
            {
                TextBlock tbUrun = new TextBlock
                {
                    Text = urun.UrunAdi,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13,
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                Grid.SetRow(tbUrun, row);
                gridTekEtiketOnizleme.Children.Add(tbUrun);
            }
            row++;

            // Barkod Görseli
            string barkodMetin = string.IsNullOrWhiteSpace(urun.Barkod) ? (urun.UrunKodu ?? "000000") : urun.Barkod;
            bool barkodNoGoster = chkBarkodNo.IsChecked == true;

            var barImage = BarcodeGenerator.GenerateBarcodeImage(
                barkodMetin,
                280,
                52,
                barkodNoGoster,
                11
            );

            Image img = new Image
            {
                Source = barImage,
                Stretch = Stretch.Uniform,
                Height = 52,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true,
                Margin = new Thickness(0, 3, 0, 3)
            };
            RenderOptions.SetEdgeMode(img, EdgeMode.Aliased);
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
            Grid.SetRow(img, row);
            gridTekEtiketOnizleme.Children.Add(img);
            row++;

            // Alt Bilgiler: Kod ve Fiyat
            Grid altGrid = new Grid { Margin = new Thickness(4, 2, 4, 0) };
            altGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            altGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (chkStokKodu.IsChecked == true && !string.IsNullOrWhiteSpace(urun.UrunKodu))
            {
                TextBlock tbKod = new TextBlock
                {
                    Text = urun.UrunKodu,
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = Brushes.DimGray,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(tbKod, 0);
                altGrid.Children.Add(tbKod);
            }

            if (chkFiyat.IsChecked == true)
            {
                string birim = (cmbParaBirimi.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "₺";
                string kdv = chkKdvDahil.IsChecked == true ? " (KDV Dahil)" : "";
                string fiyatMetin = $"{urun.SatisFiyati:N2} {birim}{kdv}";

                TextBlock tbFiyat = new TextBlock
                {
                    Text = fiyatMetin,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(tbFiyat, 1);
                altGrid.Children.Add(tbFiyat);
            }

            Grid.SetRow(altGrid, row);
            gridTekEtiketOnizleme.Children.Add(altGrid);
        }

        #endregion

        #region BASKI MOTORU (PRINTDIALOG)

        private void btnYazdir_Click(object sender, RoutedEventArgs e)
        {
            List<BarkodBasimUrun> etiketKuyrugu = new List<BarkodBasimUrun>();
            foreach (var item in _basimListesi.Where(x => x.Secili && x.BasimAdet > 0))
            {
                for (int i = 0; i < item.BasimAdet; i++)
                    etiketKuyrugu.Add(item);
            }

            if (etiketKuyrugu.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Basılacak etiket seçilmedi veya adetler 0.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PrintDialog printDialog = new PrintDialog();

            // Seçilen yazıcıyı ata
            string seciliYazici = cmbYazicilar.SelectedItem?.ToString();
            if (!string.IsNullOrWhiteSpace(seciliYazici) && seciliYazici != "Varsayılan Yazıcı")
            {
                try
                {
                    printDialog.PrintQueue = new LocalPrintServer().GetPrintQueue(seciliYazici);
                }
                catch
                {
                    // Yazıcı bulunamazsa varsayılan ile devam et
                }
            }

            bool? dialogSonuc = printDialog.ShowDialog();
            if (dialogSonuc != true) return;

            try
            {
                int baslangicPozisyonu = 1;
                if (int.TryParse(txtBaslangicIndex?.Text, out int bPos) && bPos >= 1)
                    baslangicPozisyonu = bPos;

                // Kullanıcı ince kalibrasyon değerleri (mm)
                double kalibrasyonX = 0;
                double kalibrasyonY = 0;
                if (txtKalibrasyonX != null && double.TryParse(txtKalibrasyonX.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double kx))
                    kalibrasyonX = kx;
                if (txtKalibrasyonY != null && double.TryParse(txtKalibrasyonY.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double ky))
                    kalibrasyonY = ky;

                double kalibrasyonXPx = BarcodeGenerator.MmToPixels(kalibrasyonX);
                double kalibrasyonYPx = BarcodeGenerator.MmToPixels(kalibrasyonY);


                // Kağıt türü A4 ise yazıcı biletinde ISO A4 boyutunu sabitle (ölçekleme/Letter bozulmasını engeller)
                try
                {
                    if (printDialog.PrintTicket != null && _aktifSablon.KagitTuru == "A4")
                    {
                        printDialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4);
                        printDialog.PrintTicket.PageOrientation = PageOrientation.Portrait;
                    }
                }
                catch { }

                int sayfaBasinaEtiket = _aktifSablon.ToplamEtiket;
                int toplamSlot = (baslangicPozisyonu - 1) + etiketKuyrugu.Count;
                int basimSayfaSayisi = Math.Max(1, (int)Math.Ceiling((double)toplamSlot / sayfaBasinaEtiket));

                double sayfaGenislikPx = BarcodeGenerator.MmToPixels(_aktifSablon.SayfaGenislikMm);
                double sayfaYukseklikPx = BarcodeGenerator.MmToPixels(_aktifSablon.SayfaYukseklikMm);
                double etiketEnPx = BarcodeGenerator.MmToPixels(_aktifSablon.EtiketGenislikMm);
                double etiketBoyPx = BarcodeGenerator.MmToPixels(_aktifSablon.EtiketYukseklikMm);
                double solBoslukPx = BarcodeGenerator.MmToPixels(_aktifSablon.SolBoslukMm);
                double ustBoslukPx = BarcodeGenerator.MmToPixels(_aktifSablon.UstBoslukMm);
                double araXPx = BarcodeGenerator.MmToPixels(_aktifSablon.YatayAraMm);
                double araYPx = BarcodeGenerator.MmToPixels(_aktifSablon.DikeyAraMm);

                for (int sayfa = 1; sayfa <= basimSayfaSayisi; sayfa++)
                {
                    // Sayfa visual nesnesi oluştur
                    Canvas sayfaCanvas = new Canvas
                    {
                        Width = sayfaGenislikPx,
                        Height = sayfaYukseklikPx,
                        Background = Brushes.White,
                        ClipToBounds = false
                    };

                    // İnce kalibrasyon kaydırmasını uygulayan konteyner
                    Canvas icerikCanvas = new Canvas
                    {
                        Width = sayfaGenislikPx,
                        Height = sayfaYukseklikPx,
                        ClipToBounds = false
                    };
                    Canvas.SetLeft(icerikCanvas, kalibrasyonXPx);
                    Canvas.SetTop(icerikCanvas, kalibrasyonYPx);
                    sayfaCanvas.Children.Add(icerikCanvas);

                    int sayfaBaslangicSlot = (sayfa - 1) * sayfaBasinaEtiket;

                    for (int r = 0; r < _aktifSablon.SatirSayisi; r++)
                    {
                        for (int c = 0; c < _aktifSablon.SutunSayisi; c++)
                        {
                            int slotIndex = sayfaBaslangicSlot + (r * _aktifSablon.SutunSayisi + c);
                            if (slotIndex < (baslangicPozisyonu - 1))
                                continue; // İlk sayfadaki atlanan etiketler yazdırılmaz (boş kalır)

                            int urunIndex = slotIndex - (baslangicPozisyonu - 1);
                            if (urunIndex >= etiketKuyrugu.Count)
                                continue; // Sayfanın boş kalan kısmı basılmaz

                            double x = solBoslukPx + c * (etiketEnPx + araXPx);
                            double y = ustBoslukPx + r * (etiketBoyPx + araYPx);

                            // Baskı için temiz, kenarlıksız veya kesikli kenarlıklı etiket oluştur
                            FrameworkElement etiketVisual = CizDoluEtiket(etiketEnPx, etiketBoyPx, etiketKuyrugu[urunIndex], slotIndex + 1);
                            if (etiketVisual is Border b)
                            {
                                b.BorderThickness = new Thickness(0); // Kağıda basılırken mavi seçim çerçevesini basma
                                b.ClipToBounds = true;
                            }

                            Canvas.SetLeft(etiketVisual, x);
                            Canvas.SetTop(etiketVisual, y);
                            icerikCanvas.Children.Add(etiketVisual);
                        }
                    }

                    sayfaCanvas.Measure(new Size(sayfaGenislikPx, sayfaYukseklikPx));
                    sayfaCanvas.Arrange(new Rect(new Point(0, 0), new Size(sayfaGenislikPx, sayfaYukseklikPx)));
                    sayfaCanvas.UpdateLayout();

                    printDialog.PrintVisual(sayfaCanvas, $"Tanex Barkod - Sayfa {sayfa}/{basimSayfaSayisi}");
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"✅ {etiketKuyrugu.Count} adet etiket ({basimSayfaSayisi} sayfa) başarıyla yazıcıya gönderildi.", "Baskı Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma sırasında hata oluştu:\n" + ex.Message, "Baskı Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}

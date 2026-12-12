using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Services;
using Microsoft.Win32;

namespace alpsoftservistakip
{
    public partial class ExcelStokAktarWindow : Window
    {
        private DataTable _rawTable;
        private List<ImportStockItem> _analyzedItems = new List<ImportStockItem>();
        private string _loadedFilePath;
        private bool _isMappingUpdating = false;

        public bool IsImportSuccessful { get; private set; } = false;

        public ExcelStokAktarWindow()
        {
            InitializeComponent();

            cmbColKategori.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(Mapping_TextChanged));
            cmbColMarka.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(Mapping_TextChanged));
            cmbColStok.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(Mapping_TextChanged));
            cmbColAlisFiyati.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(Mapping_TextChanged));
        }

        private async void Mapping_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isMappingUpdating) return;
            await OnizlemeyiGuncelleAsync();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                if (e.OriginalSource is Visual visual && FindParent<Button>(visual) != null)
                    return;

                try { this.DragMove(); } catch { }
            }
        }

        private static T FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindParent<T>(parentObject);
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        #region Dosya Seçimi ve Drag & Drop

        private void BtnDosyaSec_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "İçe Aktarılacak Excel veya CSV Dosyasını Seçin",
                Filter = "Desteklenen Dosyalar (*.xlsx;*.csv)|*.xlsx;*.csv|Excel Dosyası (*.xlsx)|*.xlsx|CSV Dosyası (*.csv)|*.csv|Tüm Dosyalar (*.*)|*.*",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                DosyaYukle(dlg.FileName);
            }
        }

        private void DropZone_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                dropZone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                dropZone.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void DropZone_DragLeave(object sender, DragEventArgs e)
        {
            dropZone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155"));
            dropZone.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181D29"));
            e.Handled = true;
        }

        private void DropZone_Drop(object sender, DragEventArgs e)
        {
            dropZone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155"));
            dropZone.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181D29"));

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    DosyaYukle(files[0]);
                }
            }
            e.Handled = true;
        }

        private async void DosyaYukle(string filePath)
        {
            try
            {
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (ext != ".xlsx" && ext != ".csv" && ext != ".txt")
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir Excel (.xlsx) veya CSV (.csv) dosyası seçin.",
                        "Desteklenmeyen Dosya", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                txtDosyaAdi.Text = Path.GetFileName(filePath);
                txtDosyaDetay.Text = $"Dosya okunuyor... ({filePath})";

                _loadedFilePath = filePath;
                _rawTable = await Task.Run(() => ExcelFileReaderHelper.ReadFileToDataTable(filePath));

                if (_rawTable == null || _rawTable.Rows.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Seçilen dosyada veri satırı bulunamadı.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtDosyaDetay.Text = "Dosyada okunabilecek veri bulunamadı.";
                    return;
                }

                long fileSizeBytes = new FileInfo(filePath).Length;
                string sizeStr = fileSizeBytes > 1024 * 1024
                    ? $"{fileSizeBytes / (1024.0 * 1024.0):F1} MB"
                    : $"{fileSizeBytes / 1024.0:F0} KB";

                txtDosyaDetay.Text = $"Format: {ext.ToUpper()} • Boyut: {sizeStr} • Toplam: {_rawTable.Rows.Count} satır tespit edildi";

                // ComboBox seçeneklerini doldur
                DoldurMappingComboBoxes();

                // Akıllı eşleştirmeyi çalıştır
                AkilliEsle();

                // Önizlemeyi güncelle
                await OnizlemeyiGuncelleAsync();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Dosya okunurken bir hata oluştu:\n" + ex.Message, "Okuma Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
                txtDosyaDetay.Text = "Dosya okunamadı: " + ex.Message;
            }
        }

        #endregion

        #region Sütun Eşleştirme Mantığı

        private void DoldurMappingComboBoxes()
        {
            if (_rawTable == null) return;

            _isMappingUpdating = true;

            var columnList = new List<string> { "(Eşleme Yapılmadı)" };
            foreach (DataColumn col in _rawTable.Columns)
            {
                columnList.Add(col.ColumnName);
            }

            SetComboItems(cmbColUrunAdi, columnList);
            SetComboItems(cmbColSatisFiyati, columnList);
            SetComboItems(cmbColAlisFiyati, columnList);
            SetComboItems(cmbColStok, columnList);
            SetComboItems(cmbColBarkod, columnList);
            SetComboItems(cmbColKategori, columnList);
            SetComboItems(cmbColMarka, columnList);

            _isMappingUpdating = false;
        }

        private void SetComboItems(ComboBox cmb, List<string> items)
        {
            cmb.ItemsSource = null;
            cmb.ItemsSource = items;
            cmb.SelectedIndex = 0;
        }

        private void BtnAkilliEsle_Click(object sender, RoutedEventArgs e)
        {
            AkilliEsle();
            _ = OnizlemeyiGuncelleAsync();
        }

        private void AkilliEsle()
        {
            if (_rawTable == null) return;
            _isMappingUpdating = true;

            var cols = _rawTable.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
            var usedCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Satış Fiyatı
            string matchedSatis = FindBestMatch(cols, usedCols, new[] {
                "satış fiyatı", "satis fiyati", "satış", "satis", "fiyat", "fiyatı", "fiyati", "tutar", "perakende", "price"
            });
            SetMatched(cmbColSatisFiyati, matchedSatis, usedCols);

            // 2. Alış Fiyatı (Maliyet)
            string matchedAlis = FindBestMatch(cols, usedCols, new[] {
                "alış fiyatı", "alis fiyati", "alış", "alis", "maliyet", "girdi", "cost", "toptan"
            });
            SetMatched(cmbColAlisFiyati, matchedAlis, usedCols);

            // 3. Stok Adedi / Miktar
            string matchedStok = FindBestMatch(cols, usedCols, new[] {
                "stok adedi", "stok miktarı", "stok", "adet", "miktar", "sayı", "sayi", "quantity", "qty", "mevcut stok"
            });
            SetMatched(cmbColStok, matchedStok, usedCols);

            // 4. Barkod
            string matchedBarkod = FindBestMatch(cols, usedCols, new[] {
                "barkod", "barcode", "barkot", "ean", "gtin", "ürün kodu", "urun kodu", "kod", "code"
            });
            SetMatched(cmbColBarkod, matchedBarkod, usedCols);

            // 5. Kategori
            string matchedKat = FindBestMatch(cols, usedCols, new[] {
                "kategori", "category", "grup", "tür", "tur", "reyon"
            });
            SetMatched(cmbColKategori, matchedKat, usedCols);

            // 6. Ürün Adı (EN KRİTİK ALAN: Excel'de KARMA MODELLER, MODELLER, CİHAZ vb. ürün adıdır)
            string matchedUrun = FindBestMatch(cols, usedCols, new[] {
                "ürün adı", "urun adi", "ürün", "urun", "model", "modeller", "cihaz", "parça", "parca",
                "malzeme adı", "malzeme", "adı", "adi", "isim", "name", "başlık", "title", "tanım", "tanim",
                "açıklama", "aciklama", "stok adı", "stok adi", "çeşit", "cesit", "ürünler", "urunler"
            });

            // Eğer anahtar kelimelerle bulunamadıysa: Fiyat olarak kullanılmamış İLK sütunu kesinlikle Ürün Adı yap!
            if (string.IsNullOrEmpty(matchedUrun))
            {
                foreach (var c in cols)
                {
                    if (!usedCols.Contains(c))
                    {
                        matchedUrun = c;
                        break;
                    }
                }
            }
            SetMatched(cmbColUrunAdi, matchedUrun, usedCols);

            // 7. Marka (SADECE "marka", "brand", "üretici" içerenler; "model" buraya asla girmemeli!)
            string matchedMarka = FindBestMatch(cols, usedCols, new[] {
                "marka", "brand", "üretici", "uretici", "firma"
            });
            SetMatched(cmbColMarka, matchedMarka, usedCols);

            _isMappingUpdating = false;
        }

        private string FindBestMatch(List<string> cols, HashSet<string> usedCols, string[] keywords)
        {
            // 1. Önce tam eşleşme
            foreach (var kw in keywords)
            {
                var match = cols.FirstOrDefault(c => !usedCols.Contains(c) && c.Trim().Equals(kw, StringComparison.CurrentCultureIgnoreCase));
                if (match != null) return match;
            }

            // 2. İçeren (contains) eşleşme
            foreach (var kw in keywords)
            {
                var match = cols.FirstOrDefault(c => !usedCols.Contains(c) && c.ToLower(System.Globalization.CultureInfo.CurrentCulture)
                    .Contains(kw.ToLower(System.Globalization.CultureInfo.CurrentCulture)));
                if (match != null) return match;
            }

            return null;
        }

        private void SetMatched(ComboBox cmb, string matchedCol, HashSet<string> usedCols)
        {
            if (!string.IsNullOrEmpty(matchedCol))
            {
                cmb.SelectedItem = matchedCol;
                usedCols.Add(matchedCol);
            }
            else
            {
                cmb.SelectedIndex = 0; // (Eşleme Yapılmadı)
            }
        }

        private void Mapping_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isMappingUpdating) return;
            _ = OnizlemeyiGuncelleAsync();
        }

        private async void BtnOnizleGuncelle_Click(object sender, RoutedEventArgs e)
        {
            await OnizlemeyiGuncelleAsync();
        }

        #endregion

        #region Önizleme ve Doğrulama

        private async Task OnizlemeyiGuncelleAsync()
        {
            if (_rawTable == null || _rawTable.Rows.Count == 0) return;

            var (colUrunAdi, _) = GetColumnOrStaticValue(cmbColUrunAdi);
            var (colSatis, _) = GetColumnOrStaticValue(cmbColSatisFiyati);
            var (colAlis, staticAlis) = GetColumnOrStaticValue(cmbColAlisFiyati);
            var (colStok, staticStok) = GetColumnOrStaticValue(cmbColStok);
            var (colBarkod, _) = GetColumnOrStaticValue(cmbColBarkod);
            var (colKategori, staticKategori) = GetColumnOrStaticValue(cmbColKategori);
            var (colMarka, staticMarka) = GetColumnOrStaticValue(cmbColMarka);

            if (string.IsNullOrEmpty(colUrunAdi))
            {
                lblOnizlemeBilgi.Text = "(Lütfen 'Ürün Adı' sütununu eşleyin)";
                dgOnizleme.ItemsSource = null;
                return;
            }

            var parsedList = new List<ImportStockItem>();
            int rowNumber = 1;

            for (int i = 0; i < _rawTable.Rows.Count; i++)
            {
                DataRow dr = _rawTable.Rows[i];

                string urunAdi = !string.IsNullOrEmpty(colUrunAdi) && dr[colUrunAdi] != null ? dr[colUrunAdi].ToString().Trim() : "";
                if (string.IsNullOrWhiteSpace(urunAdi)) continue; // Tamamen boş satırları atla

                string satisStr = !string.IsNullOrEmpty(colSatis) && dr[colSatis] != null ? dr[colSatis].ToString() : "0";

                string alisStr = "0";
                if (!string.IsNullOrEmpty(colAlis) && dr[colAlis] != null) alisStr = dr[colAlis].ToString();
                else if (!string.IsNullOrEmpty(staticAlis)) alisStr = staticAlis;

                string stokStr = "1";
                if (!string.IsNullOrEmpty(colStok) && dr[colStok] != null) stokStr = dr[colStok].ToString();
                else if (!string.IsNullOrEmpty(staticStok)) stokStr = staticStok;

                string barkod = !string.IsNullOrEmpty(colBarkod) && dr[colBarkod] != null ? dr[colBarkod].ToString().Trim() : "";

                string kategori = "";
                if (!string.IsNullOrEmpty(colKategori) && dr[colKategori] != null) kategori = dr[colKategori].ToString().Trim();
                else if (!string.IsNullOrEmpty(staticKategori)) kategori = staticKategori;

                string marka = "";
                if (!string.IsNullOrEmpty(colMarka) && dr[colMarka] != null) marka = dr[colMarka].ToString().Trim();
                else if (!string.IsNullOrEmpty(staticMarka)) marka = staticMarka;

                decimal satis = ExcelFileReaderHelper.ParsePrice(satisStr);
                decimal alis = ExcelFileReaderHelper.ParsePrice(alisStr);
                int stok = ExcelFileReaderHelper.ParseQuantity(stokStr, 1);

                parsedList.Add(new ImportStockItem
                {
                    RowNumber = rowNumber++,
                    UrunAdi = urunAdi,
                    SatisFiyati = satis,
                    AlisFiyati = alis,
                    MevcutStok = stok,
                    Barkod = barkod,
                    Kategori = kategori,
                    Marka = marka
                });
            }

            // Veritabanıyla analiz et (Yeni mi, Güncellenecek mi, Hatalı mı?)
            lblOnizlemeBilgi.Text = $"Analiz ediliyor ({parsedList.Count} satır)...";
            _analyzedItems = await ExcelStokImportService.AnalyzeImportItemsAsync(parsedList);

            // Tabloya bağla
            dgOnizleme.ItemsSource = null;
            dgOnizleme.ItemsSource = _analyzedItems;

            int yeniCount = _analyzedItems.Count(x => x.Status == "YENİ");
            int guncelleCount = _analyzedItems.Count(x => x.Status == "GÜNCELLENECEK");
            int hataliCount = _analyzedItems.Count(x => x.Status == "HATALI");

            badgeYeni.Text = $"● {yeniCount} Yeni";
            badgeGuncelle.Text = $"● {guncelleCount} Güncellenecek";
            badgeHatali.Text = $"● {hataliCount} Hatalı";

            lblOnizlemeBilgi.Text = $"(Toplam {_analyzedItems.Count} ürün: {yeniCount} Yeni, {guncelleCount} Güncellenecek, {hataliCount} Hatalı)";
        }

        private (string ColumnName, string StaticValue) GetColumnOrStaticValue(ComboBox cmb)
        {
            if (cmb == null) return (null, null);

            string text = cmb.Text?.Trim();
            string selected = cmb.SelectedItem?.ToString()?.Trim();

            string candidate = !string.IsNullOrWhiteSpace(text) ? text : selected;
            if (string.IsNullOrWhiteSpace(candidate) ||
                candidate.Equals("(Eşleme Yapılmadı)", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("(Eşleme Yapılmadı / Boş)", StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            if (_rawTable != null && _rawTable.Columns.Contains(candidate))
            {
                return (candidate, null);
            }

            return (null, candidate);
        }

        #endregion

        #region Aktarımı Başlat

        private async void BtnAktarimiBaslat_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_analyzedItems == null || _analyzedItems.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Stoğa aktarılacak geçerli ürün bulunamadı. Lütfen önce bir dosya yükleyin ve sütunları eşleyin.",
                        "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int validCount = _analyzedItems.Count(x => x.IsValid);
                int yeniCount = _analyzedItems.Count(x => x.Status == "YENİ");
                int guncelleCount = _analyzedItems.Count(x => x.Status == "GÜNCELLENECEK");
                bool guncelleStratejisi = chkGuncelle.IsChecked == true;

                if (validCount == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aktarılacak geçerli satır bulunamadı. Lütfen ürün adı ve satış fiyatı sütunlarının doğru eşlendiğinden emin olun.",
                        "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string confirmMsg = $"📊 Toplam {validCount} ürün stoğa aktarılacak:\n\n" +
                                   $"• {yeniCount} adet Yeni Ürün eklenecek\n" +
                                   $"• {guncelleCount} adet Mevcut Ürün {(guncelleStratejisi ? "güncellenecek (Fiyat & Stok)" : "atlanacak")}\n\n" +
                                   "Bu işlemi başlatmak istiyor musunuz?";

                var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(confirmMsg, "Aktarımı Onaylayın", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                // UI'yi kitle
                btnAktarimiBaslat.IsEnabled = false;
                btnDosyaSec.IsEnabled = false;
                btnIptal.IsEnabled = false;
                pnlProgress.Visibility = Visibility.Visible;
                pbImport.Value = 0;

                var progress = new Progress<int>(percent =>
                {
                    pbImport.Value = percent;
                    lblProgressText.Text = $"Stoğa aktarılıyor... %{percent}";
                });

                var result = await ExcelStokImportService.ExecuteBatchImportAsync(_analyzedItems, guncelleStratejisi, progress);

                pbImport.Value = 100;
                lblProgressText.Text = "Tamamlandı!";

                string summary = $"🎉 Stok İçe Aktarımı Başarıyla Tamamlandı!\n\n" +
                                 $"✅ Eklenen Yeni Ürün: {result.InsertedCount}\n" +
                                 $"🔄 Güncellenen Ürün: {result.UpdatedCount}\n" +
                                 $"⏭️ Atlanan / Değişmeyen: {result.SkippedCount}\n";

                if (result.FailedCount > 0)
                {
                    summary += $"❌ Hatalı Satır: {result.FailedCount}\n";
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(summary, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

                IsImportSuccessful = true;
                try { DialogResult = true; } catch { Close(); }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aktarım sırasında bir hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnAktarimiBaslat.IsEnabled = true;
                btnDosyaSec.IsEnabled = true;
                btnIptal.IsEnabled = true;
            }
        }

        #endregion
    }
}

using System;
using System.Data;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class WindowCihazEtiketYazdir : Window
    {
        private readonly CihazEtiketiModel _model;
        private bool _isLoaded = false;

        public WindowCihazEtiketYazdir(CihazEtiketiModel model)
        {
            InitializeComponent();
            _model = model ?? new CihazEtiketiModel();
        }

        public WindowCihazEtiketYazdir(KayitliCihazDto dto) : this(FromDto(dto)) { }

        public WindowCihazEtiketYazdir(DataRowView row) : this(FromDataRow(row)) { }

        public WindowCihazEtiketYazdir(ServisKayitFisiData data) : this(FromFisiData(data)) { }

        private static CihazEtiketiModel FromDto(KayitliCihazDto dto)
        {
            if (dto == null) return new CihazEtiketiModel();

            string srvNo = $"SRV-{dto.ID:D6}";
            return new CihazEtiketiModel
            {
                ServisNo = srvNo,
                BayiAdi = dto.BayiAdi ?? "",
                MusteriAdi = dto.IsimSoyisim ?? "",
                Telefon = dto.CepTelefonu ?? "",
                Marka = dto.Marka ?? "",
                Model = dto.Model ?? "",
                Ariza = dto.Ariza ?? "",
                CihazSifresi = dto.EkBilgiler ?? "",
                KayitTarihi = dto.KayitTarihi != default ? dto.KayitTarihi : DateTime.Now,
                FirmaAdi = Services.NotificationService.GetGecerliFirmaAdi()
            };
        }

        private static CihazEtiketiModel FromDataRow(DataRowView row)
        {
            if (row == null) return new CihazEtiketiModel();

            int id = 0;
            if (row.Row.Table.Columns.Contains("ID") && row["ID"] != DBNull.Value)
                int.TryParse(row["ID"].ToString(), out id);

            string srvNo = id > 0 ? $"SRV-{id:D6}" : "SRV-000000";

            return new CihazEtiketiModel
            {
                ServisNo = srvNo,
                BayiAdi = row.Row.Table.Columns.Contains("BayiAdi") ? row["BayiAdi"]?.ToString() ?? "" : "",
                MusteriAdi = row.Row.Table.Columns.Contains("IsimSoyisim") ? row["IsimSoyisim"]?.ToString() ?? "" : "",
                Telefon = row.Row.Table.Columns.Contains("CepTelefonu") ? row["CepTelefonu"]?.ToString() ?? "" : "",
                Marka = row.Row.Table.Columns.Contains("Marka") ? row["Marka"]?.ToString() ?? "" : "",
                Model = row.Row.Table.Columns.Contains("Model") ? row["Model"]?.ToString() ?? "" : "",
                Ariza = row.Row.Table.Columns.Contains("Ariza") ? row["Ariza"]?.ToString() ?? "" : "",
                CihazSifresi = row.Row.Table.Columns.Contains("EkBilgiler") ? row["EkBilgiler"]?.ToString() ?? "" : "",
                KayitTarihi = row.Row.Table.Columns.Contains("KayitTarihi") && row["KayitTarihi"] != DBNull.Value 
                    ? Convert.ToDateTime(row["KayitTarihi"]) : DateTime.Now,
                FirmaAdi = Services.NotificationService.GetGecerliFirmaAdi()
            };
        }

        private static CihazEtiketiModel FromFisiData(ServisKayitFisiData data)
        {
            if (data == null) return new CihazEtiketiModel();

            string srvNo = !string.IsNullOrWhiteSpace(data.FormattedKayitNo) 
                ? data.FormattedKayitNo 
                : (data.KayitID > 0 ? $"SRV-{data.KayitID:D6}" : "SRV-000000");

            return new CihazEtiketiModel
            {
                ServisNo = srvNo,
                BayiAdi = data.BayiAdi ?? "",
                MusteriAdi = data.IsimSoyisim ?? "",
                Telefon = data.CepTelefonu ?? "",
                Marka = data.Marka ?? "",
                Model = data.Model ?? "",
                Ariza = data.Ariza ?? "",
                CihazSifresi = data.EkBilgiler ?? "",
                KayitTarihi = data.KayitTarihi != default ? data.KayitTarihi : DateTime.Now,
                FirmaAdi = Services.NotificationService.GetGecerliFirmaAdi()
            };
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            txtBaslikServisNo.Text = _model.ServisNo;

            // Barkod ve QR kod üret
            UretGorseller();

            // Etiket DataContext bağla
            ctrlEtiket.DataContext = _model;

            // Yazıcıları listele
            YukleYazicilar();

            _isLoaded = true;
        }

        private void UretGorseller()
        {
            try
            {
                // Taranabilir Code128 Barkodu
                _model.BarkodResmi = BarcodeGenerator.GenerateBarcodeImage(_model.ServisNo, 220, 36, false);

                // Canlı Takip QR Kodu
                _model.TakipUrl = ApiConfig.GetTakipUrl(_model.ServisNo);
                _model.QrKodResmi = QrCodeHelper.GetQrCodeImage(_model.TakipUrl, 160);
            }
            catch { }
        }

        private void YukleYazicilar()
        {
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
                {
                    cmbYazicilar.SelectedIndex = defaultIndex;
                    txtYaziciDurum.Text = $"Seçili: {cmbYazicilar.SelectedItem}";
                }
                else
                {
                    cmbYazicilar.Items.Add("Varsayılan Yazıcı");
                    cmbYazicilar.SelectedIndex = 0;
                    txtYaziciDurum.Text = "Sistem varsayılan yazıcısı kullanılacak";
                }
            }
            catch
            {
                cmbYazicilar.Items.Add("Varsayılan Yazıcı");
                cmbYazicilar.SelectedIndex = 0;
                txtYaziciDurum.Text = "Varsayılan yazıcı kullanılacak";
            }
        }

        private void cmbYazicilar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbYazicilar.SelectedItem != null)
                txtYaziciDurum.Text = $"Seçili: {cmbYazicilar.SelectedItem}";
        }

        private void cmbBoyutlar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbBoyutlar.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                string tag = item.Tag.ToString();
                switch (tag)
                {
                    case "40x25":
                        _model.GenislikMm = 40;
                        _model.YukseklikMm = 25;
                        break;
                    case "60x40":
                        _model.GenislikMm = 60;
                        _model.YukseklikMm = 40;
                        break;
                    case "80x50":
                        _model.GenislikMm = 80;
                        _model.YukseklikMm = 50;
                        break;
                    case "50x30":
                    default:
                        _model.GenislikMm = 50;
                        _model.YukseklikMm = 30;
                        break;
                }

                if (txtEtiketBoyutBilgi != null)
                    txtEtiketBoyutBilgi.Text = $" ({_model.GenislikMm} x {_model.YukseklikMm} mm)";
            }
        }

        private void Option_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded || _model == null) return;

            _model.BarkodGoster = chkBarkod.IsChecked == true;
            _model.QrGoster = chkQrKod.IsChecked == true;
            _model.SifreGoster = chkSifre.IsChecked == true;
            _model.ArizaGoster = chkAriza.IsChecked == true;
        }

        private void btnArtirKopya_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtKopya.Text, out int k))
                txtKopya.Text = (k + 1).ToString();
            else
                txtKopya.Text = "1";
        }

        private void btnAzaltKopya_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtKopya.Text, out int k) && k > 1)
                txtKopya.Text = (k - 1).ToString();
            else
                txtKopya.Text = "1";
        }

        private void btnZoom_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null && double.TryParse(btn.Tag.ToString(), out double scale))
            {
                previewScale.ScaleX = scale;
                previewScale.ScaleY = scale;
            }
        }

        private void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnYazdir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int kopya = 1;
                if (!int.TryParse(txtKopya.Text, out kopya) || kopya < 1)
                    kopya = 1;

                PrintDialog printDialog = new PrintDialog();

                string seciliYazici = cmbYazicilar.SelectedItem?.ToString();
                if (!string.IsNullOrWhiteSpace(seciliYazici) && seciliYazici != "Varsayılan Yazıcı")
                {
                    try
                    {
                        printDialog.PrintQueue = new LocalPrintServer().GetPrintQueue(seciliYazici);
                    }
                    catch { }
                }

                // Yazdırılacak etiket görselini oluştur
                for (int i = 0; i < kopya; i++)
                {
                    var etiketVisual = new Controls.CihazServisEtiketi
                    {
                        DataContext = _model
                    };

                    etiketVisual.Measure(new Size(_model.GenislikPx, _model.YukseklikPx));
                    etiketVisual.Arrange(new Rect(new Point(0, 0), new Size(_model.GenislikPx, _model.YukseklikPx)));
                    etiketVisual.UpdateLayout();

                    printDialog.PrintVisual(etiketVisual, $"Etiket_{_model.ServisNo}_{i + 1}");
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{kopya} adet cihaz takip etiketi başarıyla yazdırıcıya gönderildi.", 
                                "Yazdırma Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma sırasında bir hata oluştu: " + ex.Message, 
                                "Yazdırma Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

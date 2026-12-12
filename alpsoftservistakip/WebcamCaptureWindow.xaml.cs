using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class WebcamCaptureWindow : Window
    {
        private DirectShowWebcam _webcam;
        private BitmapSource _latestFrame;
        private readonly object _frameLock = new object();
        private readonly ObservableCollection<TelefonFotoDto> _captured = new ObservableCollection<TelefonFotoDto>();

        public List<TelefonFotoDto> CapturedPhotos { get; private set; } = new List<TelefonFotoDto>();

        public WebcamCaptureWindow()
        {
            InitializeComponent();
            icCekilenler.ItemsSource = _captured;
            Loaded += WebcamCaptureWindow_Loaded;
            Closed += WebcamCaptureWindow_Closed;
        }

        private void WebcamCaptureWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var devices = DirectShowWebcam.GetDevices();
                if (devices.Count == 0)
                {
                    lblKameraDurum.Text = "Bilgisayarda bağlı aktif bir kamera bulunamadı. Dosyadan yüklemeyi kullanabilirsiniz.";
                    btnCek.IsEnabled = false;
                    return;
                }

                cmbKameralar.ItemsSource = devices;
                cmbKameralar.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                lblKameraDurum.Text = "Kamera listelenemedi: " + ex.Message;
                btnCek.IsEnabled = false;
            }
        }

        private void CmbKameralar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbKameralar.SelectedItem is CameraDeviceInfo dev)
                StartCamera(dev.Index);
        }

        private void StartCamera(int index)
        {
            try
            {
                _webcam?.Dispose();
                _webcam = new DirectShowWebcam();
                _webcam.FrameReady += frame =>
                {
                    lock (_frameLock)
                    {
                        _latestFrame = frame;
                    }
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!IsLoaded) return;
                        imgCanli.Source = frame;
                        lblKameraDurum.Visibility = Visibility.Collapsed;
                    }));
                };
                lblKameraDurum.Text = "Kamera başlatılıyor...";
                lblKameraDurum.Visibility = Visibility.Visible;
                _webcam.Start(index);
                btnCek.IsEnabled = true;
            }
            catch (Exception ex)
            {
                lblKameraDurum.Text = "Kamera açılamadı: " + ex.Message;
                lblKameraDurum.Visibility = Visibility.Visible;
                btnCek.IsEnabled = false;
            }
        }

        private void BtnCek_Click(object sender, RoutedEventArgs e)
        {
            BitmapSource snap;
            lock (_frameLock)
            {
                snap = _latestFrame;
            }
            if (snap == null)
            {
                LocalizationService.ShowMessage("Henüz kamera görüntüsü alınamadı.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string base64 = ImageHelper.BitmapSourceToBase64Resized(snap, 1024, 84);
            if (string.IsNullOrEmpty(base64)) return;

            string tag = cmbEtiket.Text?.Trim();
            if (string.IsNullOrWhiteSpace(tag))
                tag = $"Kamera #{_captured.Count + 1}";

            _captured.Add(new TelefonFotoDto
            {
                Etiket = tag,
                FotoBase64 = base64,
                Sira = _captured.Count
            });
            lblCekilenBaslik.Text = $"Çekilen Fotoğraflar ({_captured.Count}) — İsterseniz Fatura / Kimlik için yeni kare çekebilirsiniz:";
            btnTamam.Content = $"✓ {_captured.Count} Fotoğrafı Ekle ve Kapat";
        }

        private void BtnTamam_Click(object sender, RoutedEventArgs e)
        {
            if (_captured.Count == 0 && _latestFrame != null)
                BtnCek_Click(sender, e);

            CapturedPhotos = new List<TelefonFotoDto>(_captured);
            bool hasPhotos = CapturedPhotos.Count > 0;
            try { DialogResult = hasPhotos; } catch { try { Close(); } catch { } }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { try { Close(); } catch { } }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void WebcamCaptureWindow_Closed(object sender, EventArgs e)
        {
            _webcam?.Dispose();
            _webcam = null;
        }
    }
}

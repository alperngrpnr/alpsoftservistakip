using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class TelefonFotoGaleriControl : UserControl
    {
        private readonly ObservableCollection<TelefonFotoDto> _photos = new ObservableCollection<TelefonFotoDto>();
        private TelefonFotoDto _activePhoto;
        private bool _syncingTag;

        public string ZoomTitle { get; set; } = "Cihaz Fotoğrafı";

        public TelefonFotoGaleriControl()
        {
            InitializeComponent();
            icThumbnails.ItemsSource = _photos;
            RefreshUi();
        }

        public void LoadPhotos(IEnumerable<TelefonFotoDto> photos, string legacyCoverBase64 = null)
        {
            _photos.Clear();
            if (photos != null)
            {
                foreach (var p in photos)
                {
                    if (p != null && !string.IsNullOrWhiteSpace(p.FotoBase64))
                    {
                        _photos.Add(new TelefonFotoDto
                        {
                            FotoId = p.FotoId,
                            Etiket = string.IsNullOrWhiteSpace(p.Etiket) ? $"Fotoğraf #{_photos.Count + 1}" : p.Etiket,
                            FotoBase64 = p.FotoBase64,
                            Sira = _photos.Count
                        });
                    }
                }
            }

            if (_photos.Count == 0 && !string.IsNullOrWhiteSpace(legacyCoverBase64))
            {
                _photos.Add(new TelefonFotoDto
                {
                    Etiket = "Cihaz Ön Yüz",
                    FotoBase64 = legacyCoverBase64,
                    Sira = 0
                });
            }

            _activePhoto = _photos.FirstOrDefault();
            RefreshUi();
        }

        public List<TelefonFotoDto> GetPhotos()
        {
            var result = new List<TelefonFotoDto>();
            int idx = 0;
            foreach (var p in _photos)
            {
                if (!string.IsNullOrWhiteSpace(p.FotoBase64))
                {
                    p.Sira = idx++;
                    result.Add(p);
                }
            }
            return result;
        }

        public string GetPrimaryBase64() => _photos.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.FotoBase64))?.FotoBase64;

        private void RefreshUi()
        {
            if (_activePhoto != null && !_photos.Contains(_activePhoto))
                _activePhoto = _photos.FirstOrDefault();

            if (_activePhoto == null && _photos.Count > 0)
                _activePhoto = _photos[0];

            lblFotoSayi.Text = $"{_photos.Count} Fotoğraf";

            if (_activePhoto != null)
            {
                imgAktif.Source = _activePhoto.PreviewImage;
                panelFotoYok.Visibility = Visibility.Collapsed;
                pnlEtiketBar.Visibility = Visibility.Visible;
                _syncingTag = true;
                cmbAktifEtiket.Text = _activePhoto.Etiket;
                _syncingTag = false;
            }
            else
            {
                imgAktif.Source = null;
                panelFotoYok.Visibility = Visibility.Visible;
                pnlEtiketBar.Visibility = Visibility.Collapsed;
            }

            svThumbnails.Visibility = _photos.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            icThumbnails.Items.Refresh();
        }

        private void AddPhotoInternal(string base64, string defaultTag = null)
        {
            if (string.IsNullOrWhiteSpace(base64)) return;
            var dto = new TelefonFotoDto
            {
                Etiket = string.IsNullOrWhiteSpace(defaultTag) ? $"Fotoğraf #{_photos.Count + 1}" : defaultTag,
                FotoBase64 = base64,
                Sira = _photos.Count
            };
            _photos.Add(dto);
            _activePhoto = dto;
        }

        private void BtnDosyadanEkle_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var ofd = new OpenFileDialog
                {
                    Title = "Fotoğraf / Belge Seç (Birden fazla seçebilirsiniz)",
                    Filter = "Resim Dosyaları (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Tüm Dosyalar (*.*)|*.*",
                    CheckFileExists = true,
                    Multiselect = true
                };

                if (ofd.ShowDialog() == true)
                {
                    foreach (var file in ofd.FileNames)
                    {
                        string base64 = ImageHelper.FileToBase64Resized(file, 960, 82);
                        AddPhotoInternal(base64);
                    }
                    RefreshUi();
                }
            }
            catch (Exception ex)
            {
                LocalizationService.ShowMessage("Fotoğraf yüklenirken hata oluştu: " + ex.Message, "Fotoğraf Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnKameradanCek_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var owner = Window.GetWindow(this);
                var camWin = new WebcamCaptureWindow { Owner = owner };
                if (camWin.ShowDialog() == true && camWin.CapturedPhotos != null)
                {
                    foreach (var cap in camWin.CapturedPhotos)
                    {
                        AddPhotoInternal(cap.FotoBase64, cap.Etiket);
                    }
                    RefreshUi();
                }
            }
            catch (Exception ex)
            {
                LocalizationService.ShowMessage("Kamera açılırken hata oluştu: " + ex.Message, "Kamera Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Preview_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_activePhoto?.PreviewImage != null)
            {
                var zoom = new FotoGoruntuleWindow(_activePhoto.PreviewImage, $"{ZoomTitle} - {_activePhoto.Etiket}");
                zoom.Owner = Window.GetWindow(this);
                zoom.ShowDialog();
            }
            else
            {
                BtnDosyadanEkle_Click(sender, e);
            }
        }

        private void Thumb_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is TelefonFotoDto item)
            {
                _activePhoto = item;
                RefreshUi();
            }
        }

        private void BtnThumbSil_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement fe && fe.DataContext is TelefonFotoDto item)
            {
                _photos.Remove(item);
                if (_activePhoto == item) _activePhoto = _photos.FirstOrDefault();
                RefreshUi();
            }
        }

        private void CmbAktifEtiket_Changed(object sender, RoutedEventArgs e)
        {
            if (_syncingTag || _activePhoto == null) return;
            _activePhoto.Etiket = string.IsNullOrWhiteSpace(cmbAktifEtiket.Text) ? "Fotoğraf" : cmbAktifEtiket.Text.Trim();
            icThumbnails.Items.Refresh();
        }

        private void CmbAktifEtiket_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingTag || _activePhoto == null) return;
            if (cmbAktifEtiket.SelectedItem is ComboBoxItem cbi && cbi.Content != null)
            {
                _activePhoto.Etiket = cbi.Content.ToString();
                icThumbnails.Items.Refresh();
            }
        }
    }
}

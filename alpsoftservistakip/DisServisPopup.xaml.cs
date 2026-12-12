using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class DisServisPopup : Window
    {
        public string YetkiliBayi => txtBayi?.Text?.Trim() ?? string.Empty;
        public string IlgiliTeknisyen => txtTeknisyen?.Text?.Trim() ?? string.Empty;
        public string DisServisYeri => YetkiliBayi;
        public string IlgiliKisi => IlgiliTeknisyen;

        private static readonly SolidColorBrush BorderNormalBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252D3D"));
        private static readonly SolidColorBrush BorderFocusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026"));
        private static readonly SolidColorBrush BgFocusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D2333"));
        private static readonly SolidColorBrush BgNormalBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181D29"));

        public DisServisPopup()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                txtBayi.Focus();
                UpdateWatermarks();
            };

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    BtnIptal_Click(this, null);
                }
            };
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void Txt_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                var bd = tb == txtBayi ? bdBayi : bdTeknisyen;
                if (bd != null)
                {
                    bd.BorderBrush = BorderFocusBrush;
                    bd.Background = BgFocusBrush;
                }
            }
        }

        private void Txt_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                var bd = tb == txtBayi ? bdBayi : bdTeknisyen;
                if (bd != null)
                {
                    bd.BorderBrush = BorderNormalBrush;
                    bd.Background = BgNormalBrush;
                }
            }
        }

        private void TxtBayi_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateWatermarks();
        }

        private void TxtTeknisyen_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateWatermarks();
        }

        private void UpdateWatermarks()
        {
            if (txtBayiWatermark != null && txtBayi != null)
                txtBayiWatermark.Visibility = string.IsNullOrEmpty(txtBayi.Text) ? Visibility.Visible : Visibility.Collapsed;

            if (txtTeknisyenWatermark != null && txtTeknisyen != null)
                txtTeknisyenWatermark.Visibility = string.IsNullOrEmpty(txtTeknisyen.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnGonder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBayi.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen Dış Servis Adı / Yeri alanını doldurunuz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtBayi.Focus();
                return;
            }

            try { DialogResult = true; } catch { Close(); }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }
    }
}

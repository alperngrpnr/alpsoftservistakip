using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace alpsoftservistakip
{
    public partial class CariOdemeAlWindow : Window
    {
        private readonly decimal _toplamBorc;

        public decimal OdenenTutar { get; private set; }
        public string OdemeTuru { get; private set; } = "Nakit";
        public bool KasayaEkle { get; private set; } = true;
        public DateTime? KalanVadeTarihi { get; private set; }
        public bool IsKismiOdeme => OdenenTutar > 0 && OdenenTutar < _toplamBorc;

        public CariOdemeAlWindow(string cariAdi, string islemOzeti, decimal toplamBorc, string varsayilanOdemeTuru = "Nakit", bool kismiOdemeModu = false)
        {
            InitializeComponent();
            _toplamBorc = toplamBorc;

            txtCariAdi.Text = string.IsNullOrWhiteSpace(cariAdi) ? "Cari Müşteri" : cariAdi;
            txtIslemOzeti.Text = string.IsNullOrWhiteSpace(islemOzeti) ? "Cari Borç Tahsilatı" : islemOzeti;
            txtToplamBorc.Text = toplamBorc.ToString("N2") + " ₺";

            dpKalanVade.SelectedDate = DateTime.Today.AddDays(7);

            foreach (ComboBoxItem item in cmbOdemeTuru.Items)
            {
                if (string.Equals(item.Content?.ToString(), varsayilanOdemeTuru, StringComparison.OrdinalIgnoreCase))
                {
                    cmbOdemeTuru.SelectedItem = item;
                    break;
                }
            }

            if (kismiOdemeModu)
            {
                txtOdenenTutar.Text = "";
                txtKalanSonrasi.Text = toplamBorc.ToString("N2") + " ₺";
                pnlKalanVade.Visibility = Visibility.Visible;
            }
            else
            {
                txtOdenenTutar.Text = toplamBorc.ToString("0.00", CultureInfo.InvariantCulture);
                GuncelleKismiPanel();
                txtOdenenTutar.SelectAll();
            }

            txtOdenenTutar.Focus();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private void btnTamaminiYaz_Click(object sender, RoutedEventArgs e)
        {
            txtOdenenTutar.Text = _toplamBorc.ToString("0.00", CultureInfo.InvariantCulture);
            GuncelleKismiPanel();
        }

        private void btnKismiOdemeModu_Click(object sender, RoutedEventArgs e)
        {
            txtOdenenTutar.Text = "";
            txtKalanSonrasi.Text = _toplamBorc.ToString("N2") + " ₺";
            pnlKalanVade.Visibility = Visibility.Visible;
            txtOdenenTutar.Focus();
        }

        private void btnVadeEkle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int gun))
            {
                dpKalanVade.SelectedDate = DateTime.Today.AddDays(gun);
            }
        }

        private void txtOdenenTutar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex(@"[^0-9,\.]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void txtOdenenTutar_TextChanged(object sender, TextChangedEventArgs e)
        {
            GuncelleKismiPanel();
        }

        private void GuncelleKismiPanel()
        {
            if (pnlKalanVade == null || txtKalanSonrasi == null) return;

            if (alpsoftservistakip.Helpers.PriceParser.TryParse(txtOdenenTutar.Text, out decimal girilen)
                && girilen > 0 && girilen < _toplamBorc)
            {
                decimal kalan = _toplamBorc - girilen;
                txtKalanSonrasi.Text = kalan.ToString("N2") + " ₺";
                pnlKalanVade.Visibility = Visibility.Visible;
            }
            else
            {
                pnlKalanVade.Visibility = Visibility.Collapsed;
            }
        }

        private void btnOnayla_Click(object sender, RoutedEventArgs e)
        {
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtOdenenTutar.Text, out decimal odenen) || odenen <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir ödeme tutarı giriniz!", "Geçersiz Tutar", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (odenen > _toplamBorc)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"Girilen tutar ({odenen:N2} ₺) seçili borç tutarından ({_toplamBorc:N2} ₺) büyüktür. Yalnızca {_toplamBorc:N2} ₺ olarak işlensin mi?",
                    "Fazla Ödeme Uyarısı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (onay != MessageBoxResult.Yes) return;
                odenen = _toplamBorc;
            }

            OdenenTutar = odenen;
            OdemeTuru = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";
            KasayaEkle = chkKasayaEkle.IsChecked == true;
            KalanVadeTarihi = (odenen < _toplamBorc) ? dpKalanVade.SelectedDate : null;

            try { DialogResult = true; } catch { Close(); }
        }
    }
}

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class VeresiyeTahsilatWindow : Window
    {
        private readonly DebtLedgerItemDto _debt;

        public VeresiyeTahsilatWindow(DebtLedgerItemDto debt)
        {
            InitializeComponent();
            _debt = debt ?? throw new ArgumentNullException(nameof(debt));
            YukleVeriler();
        }

        private void YukleVeriler()
        {
            txtMusteriAdi.Text = _debt.CustomerName;
            txtTelefon.Text = string.IsNullOrWhiteSpace(_debt.Phone) ? "Telefon belirtilmemiş" : _debt.Phone;
            txtToplamBorc.Text = _debt.TotalAmount.ToString("N2") + " ₺";
            txtOdenenTutar.Text = _debt.PaidAmount.ToString("N2") + " ₺";
            txtKalanBakiye.Text = _debt.RemainingBalance.ToString("N2") + " ₺";
            txtAciklama.Text = string.IsNullOrWhiteSpace(_debt.Description) ? "Satış / Servis Borcu" : _debt.Description;

            // Varsayılan olarak kalan bakiyeyi yaz
            txtTahsilatTutar.Text = _debt.RemainingBalance.ToString("0.00", CultureInfo.InvariantCulture);
            dpKalanVade.SelectedDate = (_debt.DueDate.HasValue && _debt.DueDate.Value.Date >= DateTime.Today)
                ? _debt.DueDate.Value.Date
                : DateTime.Today.AddDays(7);
            GuncelleKismiOdemePaneli();
            txtTahsilatTutar.Focus();
            txtTahsilatTutar.SelectAll();
        }

        private void txtTahsilatTutar_TextChanged(object sender, TextChangedEventArgs e)
        {
            GuncelleKismiOdemePaneli();
        }

        private void GuncelleKismiOdemePaneli()
        {
            if (pnlKalanVade == null || txtKalanSonrasi == null) return;

            if (alpsoftservistakip.Helpers.PriceParser.TryParse(txtTahsilatTutar.Text, out decimal girilen)
                && girilen > 0 && girilen < _debt.RemainingBalance)
            {
                decimal kalan = _debt.RemainingBalance - girilen;
                txtKalanSonrasi.Text = kalan.ToString("N2") + " ₺";
                pnlKalanVade.Visibility = Visibility.Visible;
            }
            else
            {
                pnlKalanVade.Visibility = Visibility.Collapsed;
            }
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
            txtTahsilatTutar.Text = _debt.RemainingBalance.ToString("0.00", CultureInfo.InvariantCulture);
            GuncelleKismiOdemePaneli();
        }

        private void btnKismiOdemeModu_Click(object sender, RoutedEventArgs e)
        {
            txtTahsilatTutar.Text = "";
            txtKalanSonrasi.Text = _debt.RemainingBalance.ToString("N2") + " ₺";
            pnlKalanVade.Visibility = Visibility.Visible;
            txtTahsilatTutar.Focus();
        }

        private void btnVadeEkle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int gun))
            {
                dpKalanVade.SelectedDate = DateTime.Today.AddDays(gun);
            }
        }

        private void txtTahsilatTutar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex(@"[^0-9,\.]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private async void btnTahsilatOnayla_Click(object sender, RoutedEventArgs e)
        {
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtTahsilatTutar.Text, out decimal tahsilat) || tahsilat <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir tahsilat tutarı giriniz (örn: 100.50 veya 100,50)!", "Geçersiz Tutar", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (tahsilat > _debt.RemainingBalance)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Girilen tutar ({tahsilat:N2} ₺) kalan borçtan ({_debt.RemainingBalance:N2} ₺) büyüktür. Yalnızca kalan borç kadar ({_debt.RemainingBalance:N2} ₺) tahsil edilsin mi?",
                    "Fazla Tahsilat Uyarısı", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (onay != MessageBoxResult.Yes) return;
                tahsilat = _debt.RemainingBalance;
            }

            string odemeTuru = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";
            DateTime? kalanVade = (tahsilat < _debt.RemainingBalance) ? dpKalanVade.SelectedDate : null;

            try
            {
                btnTahsilatOnayla.IsEnabled = false;

                bool basarili = await VeresiyeService.TahsilatYapAsync(
                    _debt.DebtID,
                    tahsilat,
                    odemeTuru,
                    Class1.AktifKullanici?.SirketID > 0 ? Class1.AktifKullanici.SirketID : 3,
                    kalanVade);

                if (basarili)
                {
                    decimal yeniKalan = _debt.RemainingBalance - tahsilat;
                    string vadeBilgisi = kalanVade.HasValue ? $"\n• Kalan Ödeme Tarihi: {kalanVade.Value:dd.MM.yyyy}" : "";
                    string sonucMesaji = yeniKalan <= 0
                        ? $"✅ {_debt.CustomerName} müşterisinin borcu tamamen kapandı ve 'Ödendi' olarak işaretlendi.\n\n• {tahsilat:N2} ₺ tutarı Günlük Kasaya ({odemeTuru}) gelir olarak işlendi."
                        : $"✅ {tahsilat:N2} ₺ tutarında kısmi tahsilat alındı.\n• Kalan Borç: {yeniKalan:N2} ₺{vadeBilgisi}\n• Tutar Günlük Kasaya ({odemeTuru}) gelir olarak işlendi.";

                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(sonucMesaji, "Tahsilat Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    try { DialogResult = true; } catch { Close(); }
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Tahsilat işlemi kaydedilemedi. Borç kaydı bulunamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Tahsilat işlemi sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnTahsilatOnayla.IsEnabled = true;
            }
        }
    }
}

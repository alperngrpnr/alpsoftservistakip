using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class YeniBorcEkleWindow : Window
    {
        public YeniBorcEkleWindow(int? seciliCustomerId = null)
        {
            InitializeComponent();
            MusterileriYukle(seciliCustomerId);
        }

        private async void MusterileriYukle(int? seciliCustomerId)
        {
            try
            {
                var musteriler = await VeresiyeService.GetCustomersAsync();
                cmbMusteriler.ItemsSource = musteriler;

                if (seciliCustomerId.HasValue && seciliCustomerId.Value > 0)
                {
                    cmbMusteriler.SelectedValue = seciliCustomerId.Value;
                }
                else if (musteriler.Count > 0)
                {
                    cmbMusteriler.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri listesi alınırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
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

        private void txtTutar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex(@"[^0-9,\.]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (cmbMusteriler.SelectedValue == null || !int.TryParse(cmbMusteriler.SelectedValue.ToString(), out int customerId) || customerId <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir müşteri seçiniz!", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtTutar.Text, out decimal tutar) || tutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir borç tutarı giriniz (örn: 150.50 veya 150,50)!", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string aciklama = txtAciklama.Text.Trim();
            if (string.IsNullOrWhiteSpace(aciklama)) aciklama = "Veresiye Borç Kaydı";

            try
            {
                btnKaydet.IsEnabled = false;

                bool basarili = await VeresiyeService.AddVeresiyeBorcAsync(
                    customerId,
                    tutar,
                    aciklama,
                    "Ref:ManuelVeresiye");

                if (basarili)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"✅ {tutar:N2} ₺ tutarındaki veresiye borcu başarıyla kaydedildi.", "Kayıt Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    try { DialogResult = true; } catch { Close(); }
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt oluşturulamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Borç kaydı oluşturulurken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
            }
        }
    }
}

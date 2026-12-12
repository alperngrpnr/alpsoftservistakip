using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class TelefonSatisWindow : Window
    {
        private readonly TelefonEnvanterDto _telefon;
        public bool IsSold { get; private set; } = false;

        public TelefonSatisWindow(TelefonEnvanterDto telefon)
        {
            InitializeComponent();
            _telefon = telefon ?? throw new ArgumentNullException(nameof(telefon));
            Loaded += TelefonSatisWindow_Loaded;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void TelefonSatisWindow_Loaded(object sender, RoutedEventArgs e)
        {
            lblCihazAdi.Text = _telefon.CihazAdi;
            lblIMEI.Text = $"IMEI: {_telefon.IMEI} • {(!string.IsNullOrWhiteSpace(_telefon.Renk) ? "Renk: " + _telefon.Renk : "")} • {(!string.IsNullOrWhiteSpace(_telefon.Hafiza) ? _telefon.Hafiza : "")}".Trim(' ', '•');
            lblAlisMaliyeti.Text = $"{_telefon.AlisHiyati:N2} ₺";
            txtSatisFiyati.Text = _telefon.SatisHiyati > 0 ? _telefon.SatisHiyati.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) : "0,00";
            txtMusteriAd.Focus();
            HesaplaKar();
        }

        private void txtSatisFiyati_TextChanged(object sender, TextChangedEventArgs e)
        {
            HesaplaKar();
        }

        private void HesaplaKar()
        {
            if (lblHesaplananKar == null) return;

            if (alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out decimal satis) && satis > 0)
            {
                decimal kar = satis - _telefon.AlisHiyati;
                decimal yuzde = _telefon.AlisHiyati > 0 ? (kar / _telefon.AlisHiyati) * 100 : 100;
                string sign = kar > 0 ? "+" : "";
                lblHesaplananKar.Text = $"{sign}{kar:N2} ₺ (%{yuzde:F1})";
                lblHesaplananKar.Foreground = kar >= 0 ? System.Windows.Media.Brushes.LightGreen : System.Windows.Media.Brushes.OrangeRed;
            }
            else
            {
                lblHesaplananKar.Text = "-";
            }
        }

        private void cmbOdemeTuru_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (chkKasayaEkle == null) return;
            string secilen = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (secilen == "Veresiye")
            {
                chkKasayaEkle.IsChecked = false;
                chkKasayaEkle.IsEnabled = false;
                if (pnlVeresiyeVade != null)
                {
                    pnlVeresiyeVade.Visibility = Visibility.Visible;
                    if (!dpSonOdemeTarihi.SelectedDate.HasValue)
                        dpSonOdemeTarihi.SelectedDate = DateTime.Today.AddDays(15);
                }
            }
            else
            {
                chkKasayaEkle.IsEnabled = true;
                chkKasayaEkle.IsChecked = true;
                if (pnlVeresiyeVade != null)
                    pnlVeresiyeVade.Visibility = Visibility.Collapsed;
            }
        }

        private async void btnSatisiTamamla_Click(object sender, RoutedEventArgs e)
        {
            string musteriAd = txtMusteriAd.Text?.Trim();
            if (string.IsNullOrWhiteSpace(musteriAd))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen satılan alıcı müşterinin Ad Soyad bilgisini giriniz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out decimal satisFiyati) || satisFiyati <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir Satış Fiyatı giriniz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string odeme = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";
            bool kasayaGelir = chkKasayaEkle.IsChecked == true && odeme != "Veresiye";

            var dto = new TelefonSatisDto
            {
                EnvanterKayitId = _telefon.EnvanterKayitId,
                Marka = _telefon.Marka,
                Model = _telefon.Model,
                IMEI = _telefon.IMEI,
                Hafiza = _telefon.Hafiza,
                Ram = _telefon.Ram,
                Renk = _telefon.Renk,
                AlisHiyati = _telefon.AlisHiyati,
                SatisHiyati = satisFiyati,
                SatilanAdet = _telefon.Adedi > 0 ? _telefon.Adedi : 1,
                MusteriAdSoyad = musteriAd,
                MusteriTelefonNo = txtMusteriTel.Text?.Trim(),
                MusteriTcNo = txtMusteriTc.Text?.Trim(),
                SatisTarihi = DateTime.Now,
                Notlar = txtNotlar.Text?.Trim(),
                KasayaGelirIsle = kasayaGelir,
                OdemeTuru = odeme
            };

            try
            {
                bool success = await TelefonEnvanterDataService.SatisYapAsync(dto);
                if (success)
                {
                    if (odeme == "Veresiye")
                    {
                        try
                        {
                            int custId = await VeresiyeService.GetOrCreateCustomerByNamePhoneAsync(dto.MusteriAdSoyad, dto.MusteriTelefonNo);
                            if (custId > 0)
                            {
                                string aciklama = $"Telefon Satışı: {dto.Marka} {dto.Model} (IMEI: {dto.IMEI})";
                                DateTime? vade = dpSonOdemeTarihi?.SelectedDate ?? DateTime.Today.AddDays(15);
                                await VeresiyeService.AddVeresiyeBorcAsync(custId, dto.SatisHiyati, aciklama, "TEL-" + dto.EnvanterKayitId, dueDate: vade);
                            }
                        }
                        catch (Exception vEx)
                        {
                            Console.WriteLine("Veresiye borç ekleme hatası: " + vEx.Message);
                        }
                    }

                    IsSold = true;
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Telefon satışı başarıyla tamamlandı ve envanter güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Satış işlemi gerçekleştirilemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Satış işlemi sırasında hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

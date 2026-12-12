using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class TelefonAlimWindow : Window
    {
        public bool IsSaved { get; private set; } = false;

        public TelefonAlimWindow()
        {
            InitializeComponent();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            string marka = cmbMarka.Text?.Trim();
            string model = txtModel.Text?.Trim();

            if (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen en azından Marka ve Model bilgilerini giriniz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            alpsoftservistakip.Helpers.PriceParser.TryParse(txtAlisFiyati.Text, out decimal alisFiyati);
            alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out decimal satisFiyati);
            int.TryParse(txtAdet.Text.Trim(), out int adet);
            if (adet <= 0) adet = 1;

            var dto = new TelefonAlimDto
            {
                Marka = marka,
                Model = model,
                IMEI = txtIMEI.Text?.Trim(),
                Renk = txtRenk.Text?.Trim(),
                Hafiza = (cmbHafiza.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbHafiza.Text?.Trim(),
                Ram = (cmbRam.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbRam.Text?.Trim(),
                GarantiDurumu = (cmbGaranti.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbGaranti.Text?.Trim(),
                PilSagligi = (cmbPil.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbPil.Text?.Trim(),
                KozmetikDurum = (cmbKozmetik.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbKozmetik.Text?.Trim(),
                FotoBase64 = galeriKontrol.GetPrimaryBase64(),
                Fotograflar = galeriKontrol.GetPhotos(),
                AlisHiyati = alisFiyati,
                SatisHiyati = satisFiyati,
                Adedi = adet,
                MusteriAdSoyad = txtMusteriAd.Text?.Trim(),
                MusteriTelefonNo = txtMusteriTel.Text?.Trim(),
                MusteriTcNo = txtMusteriTc.Text?.Trim(),
                Notlar = txtNotlar.Text?.Trim(),
                AlimTarihi = DateTime.Now,
                KasayaGiderIsle = chkKasadanDus.IsChecked == true,
                OdemeTuru = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit"
            };

            try
            {
                int newId = await TelefonEnvanterDataService.AlimKaydetAsync(dto);
                if (newId > 0)
                {
                    IsSaved = true;
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Telefon başarıyla envantere eklendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Telefon envantere eklenirken bir hata oluştu.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem sırasında hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

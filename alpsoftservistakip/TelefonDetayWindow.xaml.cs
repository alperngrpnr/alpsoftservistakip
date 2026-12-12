using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class TelefonDetayWindow : Window
    {
        private readonly TelefonEnvanterDto _telefon;
        public bool IsUpdated { get; private set; } = false;

        public TelefonDetayWindow(TelefonEnvanterDto telefon)
        {
            InitializeComponent();
            _telefon = telefon ?? throw new ArgumentNullException(nameof(telefon));
            Loaded += TelefonDetayWindow_Loaded;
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

        private async void TelefonDetayWindow_Loaded(object sender, RoutedEventArgs e)
        {
            txtBaslik.Text = $"{_telefon.Marka} {_telefon.Model}";
            txtAltBaslik.Text = $"Kayıt ID: #{_telefon.EnvanterKayitId} • Durum: {_telefon.DurumMetni}";

            txtMarka.Text = _telefon.Marka;
            txtModel.Text = _telefon.Model;
            txtIMEI.Text = _telefon.IMEI;
            txtRenk.Text = _telefon.Renk;
            txtHafiza.Text = _telefon.Hafiza;
            txtRam.Text = _telefon.Ram;
            txtGaranti.Text = _telefon.GarantiDurumu;
            txtPil.Text = _telefon.PilSagligi;
            txtKozmetik.Text = _telefon.KozmetikDurum;
            txtAlisFiyati.Text = _telefon.AlisHiyati.ToString("N2", CultureInfo.GetCultureInfo("tr-TR"));
            txtSatisFiyati.Text = _telefon.SatisHiyati.ToString("N2", CultureInfo.GetCultureInfo("tr-TR"));
            txtAdet.Text = _telefon.Adedi.ToString();

            txtAlisMusteriAd.Text = _telefon.AlisMusteriAdSoyad;
            txtAlisMusteriTel.Text = _telefon.AlisMusteriTelefonNo;
            txtAlisMusteriTc.Text = _telefon.AlisMusteriTcNo;
            txtNotlar.Text = _telefon.Notlar;

            // Çoklu Fotoğraf Yükle (API + Legacy kapak fotoğrafı)
            galeriKontrol.ZoomTitle = $"{_telefon.Marka} {_telefon.Model}";
            galeriKontrol.LoadPhotos(_telefon.Fotograflar, _telefon.FotoBase64);
            try
            {
                var remotePhotos = await TelefonEnvanterDataService.GetFotolarAsync(_telefon.EnvanterKayitId);
                if (remotePhotos != null && remotePhotos.Count > 0)
                    galeriKontrol.LoadPhotos(remotePhotos, _telefon.FotoBase64);
            }
            catch { }

            if (_telefon.AlisDurumu == 1) // Satıldı
            {
                panelSatisBilgisi.Visibility = Visibility.Visible;
                lblSatisMusteri.Text = !string.IsNullOrWhiteSpace(_telefon.SatisMusteriAdSoyad) ? _telefon.SatisMusteriAdSoyad : "-";
                lblSatisTarihi.Text = _telefon.SatisTarihi.HasValue ? _telefon.SatisTarihi.Value.ToString("dd.MM.yyyy HH:mm") : "-";
                lblGerceklesenSatis.Text = _telefon.SatisYapilan.HasValue ? $"{_telefon.SatisYapilan.Value:N2} ₺" : $"{_telefon.SatisHiyati:N2} ₺";
            }
        }

        private async void btnGuncelle_Click(object sender, RoutedEventArgs e)
        {
            string marka = txtMarka.Text?.Trim();
            string model = txtModel.Text?.Trim();

            if (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Marka ve Model zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            alpsoftservistakip.Helpers.PriceParser.TryParse(txtAlisFiyati.Text, out decimal alisFiyati);
            alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out decimal satisFiyati);
            int.TryParse(txtAdet.Text.Trim(), out int adet);
            if (adet <= 0) adet = 1;

            _telefon.Marka = marka;
            _telefon.Model = model;
            _telefon.IMEI = txtIMEI.Text?.Trim();
            _telefon.Renk = txtRenk.Text?.Trim();
            _telefon.Hafiza = txtHafiza.Text?.Trim();
            _telefon.Ram = txtRam.Text?.Trim();
            _telefon.GarantiDurumu = txtGaranti.Text?.Trim();
            _telefon.PilSagligi = txtPil.Text?.Trim();
            _telefon.KozmetikDurum = txtKozmetik.Text?.Trim();
            _telefon.FotoBase64 = galeriKontrol.GetPrimaryBase64();
            _telefon.Fotograflar = galeriKontrol.GetPhotos();
            _telefon.AlisHiyati = alisFiyati;
            _telefon.SatisHiyati = satisFiyati;
            _telefon.Adedi = adet;
            _telefon.AlisMusteriAdSoyad = txtAlisMusteriAd.Text?.Trim();
            _telefon.AlisMusteriTelefonNo = txtAlisMusteriTel.Text?.Trim();
            _telefon.AlisMusteriTcNo = txtAlisMusteriTc.Text?.Trim();
            _telefon.Notlar = txtNotlar.Text?.Trim();

            try
            {
                bool success = await TelefonEnvanterDataService.GuncelleAsync(_telefon);
                if (success)
                {
                    IsUpdated = true;
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cihaz bilgileri başarıyla güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Güncelleme işlemi gerçekleştirilemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

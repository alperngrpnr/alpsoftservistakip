using System;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class KasaHareketEkleWindow : Window
    {
        public bool IsSuccess { get; private set; } = false;

        public KasaHareketEkleWindow(bool defaultGelir = false)
        {
            InitializeComponent();
            if (defaultGelir)
            {
                rbGelir.IsChecked = true;
            }
            else
            {
                rbGider.IsChecked = true;
            }
            KategorileriDoldur();
        }

        private void KategorileriDoldur()
        {
            cmbKategori.Items.Clear();
            if (rbGelir.IsChecked == true)
            {
                cmbKategori.Items.Add("Servis Geliri");
                cmbKategori.Items.Add("Satış Geliri");
                cmbKategori.Items.Add("Cari Tahsilat");
                cmbKategori.Items.Add("Hizmet / Danışmanlık");
                cmbKategori.Items.Add("Diğer Gelir");
                cmbKategori.SelectedIndex = 4;
            }
            else
            {
                cmbKategori.Items.Add("Kira");
                cmbKategori.Items.Add("Elektrik / Su / Doğalgaz");
                cmbKategori.Items.Add("Personel / Maaş / Avans");
                cmbKategori.Items.Add("Çay / Mutfak / Yemek");
                cmbKategori.Items.Add("Ofis / Sarf Malzemesi");
                cmbKategori.Items.Add("Kargo / Ulaşım");
                cmbKategori.Items.Add("Genel Gider");
                cmbKategori.Items.Add("Diğer Gider");
                cmbKategori.SelectedIndex = 6;
            }
        }

        private void RbIslemTipi_Checked(object sender, RoutedEventArgs e)
        {
            if (cmbKategori != null)
            {
                KategorileriDoldur();
            }
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private void TxtTutar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Sadece rakam, virgül ve nokta kabul et
            Regex regex = new Regex(@"^[0-9.,]+$");
            e.Handled = !regex.IsMatch(e.Text);
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtTutar.Text, out decimal tutar) || tutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen 0'dan büyük geçerli bir tutar girin (örn: 100.50 veya 100,50).", "Geçersiz Tutar", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTutar.Focus();
                return;
            }

            string islemTipi = rbGelir.IsChecked == true ? "Gelir" : "Gider";
            string kategori = cmbKategori.Text.Trim();
            if (string.IsNullOrWhiteSpace(kategori))
            {
                kategori = islemTipi == "Gelir" ? "Diğer Gelir" : "Genel Gider";
            }

            string odemeTuru = (cmbOdemeTuru.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nakit";
            string aciklama = txtAciklama.Text.Trim();

            btnKaydet.IsEnabled = false;
            btnKaydet.Content = "Kaydediliyor...";

            try
            {
                var dto = new KasaHareketEkleDto
                {
                    IslemTipi = islemTipi,
                    Kategori = kategori,
                    Tutar = tutar,
                    OdemeTuru = odemeTuru,
                    Aciklama = aciklama,
                    Tarih = DateTime.Now
                };

                bool basarili = await KasaDataService.HareketEkleAsync(dto);
                if (basarili)
                {
                    IsSuccess = true;
                    try { DialogResult = true; } catch { Close(); }
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem kaydedilemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
                btnKaydet.Content = "İşlemi Kaydet";
            }
        }
    }
}

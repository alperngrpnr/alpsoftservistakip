using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using alpsoftservistakip.Helpers;

namespace alpsoftservistakip
{
    public partial class DovizHesaplayiciWindow : Window
    {
        private DovizKurlari _kurlar;
        private DispatcherTimer _copyTimer;

        public DovizHesaplayiciWindow()
        {
            InitializeComponent();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await KurlariYukleAsync(zorlaYenile: false);
            txtTutar?.Focus();
            txtTutar?.SelectAll();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnTersCevir_Click(object sender, RoutedEventArgs e)
        {
            if (rbTry.IsChecked == true)
            {
                rbUsd.IsChecked = true;
            }
            else
            {
                rbTry.IsChecked = true;
            }
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            txtKurDurum.Text = "TCMB'den güncel kurlar alınıyor...";
            await KurlariYukleAsync(zorlaYenile: true);
        }

        private async Task KurlariYukleAsync(bool zorlaYenile)
        {
            try
            {
                _kurlar = await DovizKuruHelper.GetGuncelKurlarAsync(zorlaYenile);

                if (_kurlar != null)
                {
                    txtUsdSatis.Text = string.Format(CultureInfo.GetCultureInfo("tr-TR"), "{0:N2} ₺", _kurlar.UsdSatis);
                    txtUsdAlis.Text = string.Format(CultureInfo.GetCultureInfo("tr-TR"), "{0:N2} ₺", _kurlar.UsdAlis);
                    txtUsdEfektif.Text = string.Format(CultureInfo.GetCultureInfo("tr-TR"), "{0:N2} ₺", _kurlar.UsdEfektif);

                    txtEurSatis.Text = string.Format(CultureInfo.GetCultureInfo("tr-TR"), "{0:N2} ₺", _kurlar.EurSatis);
                    txtEurAlis.Text = string.Format(CultureInfo.GetCultureInfo("tr-TR"), "{0:N2} ₺", _kurlar.EurAlis);

                    if (_kurlar.UsdSatis > 0)
                    {
                        decimal parite = _kurlar.EurSatis / _kurlar.UsdSatis;
                        txtParite.Text = parite.ToString("F4", CultureInfo.InvariantCulture);
                    }

                    txtKurDurum.Text = string.Format("TCMB • Güncelleme: {0:HH:mm} (Kur Tarihi: {1:dd.MM.yyyy})", _kurlar.GuncellemeZamani, _kurlar.Tarih);
                }
                else
                {
                    txtKurDurum.Text = "TCMB verilerine ulaşılamadı. Sabit kurlar devrede.";
                }

                Hesapla();
            }
            catch (Exception ex)
            {
                txtKurDurum.Text = "Hata: " + ex.Message;
            }
        }

        private void RbCurrency_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            if (rbUsd.IsChecked == true)
            {
                txtInputCurrencySymbol.Text = "$";
                txtResultTitle.Text = "TÜRK LİRASI (₺) KARŞILIĞI";
            }
            else if (rbEur.IsChecked == true)
            {
                txtInputCurrencySymbol.Text = "€";
                txtResultTitle.Text = "TÜRK LİRASI (₺) KARŞILIĞI";
            }
            else if (rbTry.IsChecked == true)
            {
                txtInputCurrencySymbol.Text = "₺";
                txtResultTitle.Text = "DOLAR ($) KARŞILIĞI";
            }

            Hesapla();
        }

        private void TxtTutar_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            Hesapla();
        }

        private void BtnPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Content != null)
            {
                string val = btn.Content.ToString().Replace(".", "").Trim();
                txtTutar.Text = val;
                txtTutar.CaretIndex = txtTutar.Text.Length;
            }
        }

        private void BtnTemizle_Click(object sender, RoutedEventArgs e)
        {
            txtTutar.Text = "0";
            txtTutar.Focus();
            txtTutar.SelectAll();
        }

        private void BtnKopyala_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(txtPrimaryResult.Text))
                {
                    Clipboard.SetText(txtPrimaryResult.Text);
                    txtKopyalaMesaj.Text = "Kopyalandı! ✓";

                    if (_copyTimer == null)
                    {
                        _copyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                        _copyTimer.Tick += (s, ev) =>
                        {
                            txtKopyalaMesaj.Text = "Kopyala";
                            _copyTimer.Stop();
                        };
                    }
                    _copyTimer.Stop();
                    _copyTimer.Start();
                }
            }
            catch
            {
                // Pano hatası yutulabilir
            }
        }

        private void Hesapla()
        {
            if (txtTutar == null || txtPrimaryResult == null) return;

            decimal tutar = 0;
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtTutar.Text, out tutar))
            {
                txtPrimaryResult.Text = "0,00 ₺";
                txtDetailedFormula.Text = "Geçerli bir tutar giriniz";
                return;
            }

            decimal usdRate = (_kurlar != null && _kurlar.UsdSatis > 0) ? _kurlar.UsdSatis : 48.43m;
            decimal eurRate = (_kurlar != null && _kurlar.EurSatis > 0) ? _kurlar.EurSatis : 56.28m;
            var trCulture = CultureInfo.GetCultureInfo("tr-TR");

            if (rbUsd.IsChecked == true)
            {
                // USD -> TRY
                decimal tlKarsilik = tutar * usdRate;
                decimal eurKarsilik = (eurRate > 0) ? (tlKarsilik / eurRate) : 0;

                txtPrimaryResult.Text = string.Format(trCulture, "{0:N2} ₺", tlKarsilik);
                txtDetailedFormula.Text = string.Format(trCulture, "{0:N2} $ × {1:N4} ₺ (TCMB Satış Kuru)", tutar, usdRate);

                txtSecondaryLabel.Text = "Euro (€) Karşılığı:";
                txtSecondaryResult.Text = string.Format(trCulture, "{0:N2} €", eurKarsilik);
            }
            else if (rbEur.IsChecked == true)
            {
                // EUR -> TRY
                decimal tlKarsilik = tutar * eurRate;
                decimal usdKarsilik = (usdRate > 0) ? (tlKarsilik / usdRate) : 0;

                txtPrimaryResult.Text = string.Format(trCulture, "{0:N2} ₺", tlKarsilik);
                txtDetailedFormula.Text = string.Format(trCulture, "{0:N2} € × {1:N4} ₺ (TCMB Satış Kuru)", tutar, eurRate);

                txtSecondaryLabel.Text = "Dolar ($) Karşılığı:";
                txtSecondaryResult.Text = string.Format(trCulture, "{0:N2} $", usdKarsilik);
            }
            else if (rbTry.IsChecked == true)
            {
                // TRY -> USD & EUR
                decimal usdKarsilik = (usdRate > 0) ? (tutar / usdRate) : 0;
                decimal eurKarsilik = (eurRate > 0) ? (tutar / eurRate) : 0;

                txtPrimaryResult.Text = string.Format(trCulture, "{0:N2} $", usdKarsilik);
                txtDetailedFormula.Text = string.Format(trCulture, "{0:N2} ₺ ÷ {1:N4} ₺ (Dolar Kuru)", tutar, usdRate);

                txtSecondaryLabel.Text = "Euro (€) Karşılığı:";
                txtSecondaryResult.Text = string.Format(trCulture, "{0:N2} €", eurKarsilik);
            }
        }
    }
}

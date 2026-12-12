using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class MusteriSecimWindow : Window
    {
        public MusteriAramaDto SecilenMusteri { get; private set; }

        private List<MusteriAramaDto> _tumMusteriler = new List<MusteriAramaDto>();
        private CancellationTokenSource _cts;
        private readonly string _initialSearch;
        private string _aktifFiltreKaynagi = "ALL";

        public MusteriSecimWindow(string initialSearch = "")
        {
            InitializeComponent();
            _initialSearch = initialSearch ?? "";
            Loaded += MusteriSecimWindow_Loaded;
            PreviewKeyDown += MusteriSecimWindow_PreviewKeyDown;
        }

        private async void MusteriSecimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_initialSearch))
            {
                txtArama.Text = _initialSearch.Trim();
                txtArama.CaretIndex = txtArama.Text.Length;
            }

            txtArama.Focus();
            await MusterileriGetirAsync(txtArama.Text);
        }

        private void MusteriSecimWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                try { DialogResult = false; } catch { Close(); }
                e.Handled = true;
            }
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private void BtnVazgec_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private void BtnTemizle_Click(object sender, RoutedEventArgs e)
        {
            txtArama.Text = "";
            txtArama.Focus();
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            _tumMusteriler.Clear();
            await MusterileriGetirAsync(txtArama.Text);
        }

        private async void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            string arama = txtArama.Text;
            lblWatermark.Visibility = string.IsNullOrEmpty(arama) ? Visibility.Visible : Visibility.Collapsed;
            btnTemizle.Visibility = string.IsNullOrEmpty(arama) ? Visibility.Collapsed : Visibility.Visible;

            // Debounce
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                await Task.Delay(250, token);
                if (token.IsCancellationRequested) return;

                // Önce hafızadaki listede hızlı filtrele
                if (_tumMusteriler != null && _tumMusteriler.Count > 0)
                {
                    FiltreleHafizada(arama);
                }

                // Sunucudan/veritabanından da çek
                await MusterileriGetirAsync(arama, token);
            }
            catch (TaskCanceledException)
            {
                // Normal debounce iptali
            }
        }

        private void BtnTabFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                _aktifFiltreKaynagi = btn.Tag.ToString();
                GuncelleTabGorselleri();
                FiltreleHafizada(txtArama.Text);
            }
        }

        private void GuncelleTabGorselleri()
        {
            AyarlaTabButonu(btnTabAll, _aktifFiltreKaynagi == "ALL");
            AyarlaTabButonu(btnTabCari, _aktifFiltreKaynagi == "CARI");
            AyarlaTabButonu(btnTabServis, _aktifFiltreKaynagi == "SERVIS");
            AyarlaTabButonu(btnTabVeresiye, _aktifFiltreKaynagi == "VERESIYE");
        }

        private void AyarlaTabButonu(Button btn, bool aktif)
        {
            if (btn == null) return;
            if (aktif)
            {
                btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026"));
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#121418"));
                btn.FontWeight = FontWeights.Bold;
            }
            else
            {
                btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));
                btn.FontWeight = FontWeights.SemiBold;
            }
        }

        private void GuncelleTabSayilari()
        {
            if (_tumMusteriler == null) return;

            int tumu = _tumMusteriler.Count;
            int cari = _tumMusteriler.Count(x => x.Kaynak == "Cari Rehber");
            int servis = _tumMusteriler.Count(x => x.Kaynak == "Servis Kayıtları");
            int veresiye = _tumMusteriler.Count(x => x.Kaynak == "Veresiye / Müşteri");

            if (btnTabAll != null) btnTabAll.Content = $"Tümü ({tumu})";
            if (btnTabCari != null) btnTabCari.Content = $"Cari Rehber ({cari})";
            if (btnTabServis != null) btnTabServis.Content = $"Servis Kayıtları ({servis})";
            if (btnTabVeresiye != null) btnTabVeresiye.Content = $"Veresiye / Müşteri ({veresiye})";
        }

        private void FiltreleHafizada(string arama)
        {
            if (_tumMusteriler == null) return;

            string q = (arama ?? "").Trim().ToLowerInvariant();
            string qDigits = Regex.Replace(q, @"[^\d]", "");

            var sorgu = _tumMusteriler.AsEnumerable();

            // Kaynak sekme filtresi
            if (_aktifFiltreKaynagi == "CARI")
            {
                sorgu = sorgu.Where(m => m.Kaynak == "Cari Rehber");
            }
            else if (_aktifFiltreKaynagi == "SERVIS")
            {
                sorgu = sorgu.Where(m => m.Kaynak == "Servis Kayıtları");
            }
            else if (_aktifFiltreKaynagi == "VERESIYE")
            {
                sorgu = sorgu.Where(m => m.Kaynak == "Veresiye / Müşteri");
            }

            // Arama metni filtresi
            if (!string.IsNullOrWhiteSpace(q))
            {
                sorgu = sorgu.Where(m =>
                    (!string.IsNullOrEmpty(m.AdSoyad) && m.AdSoyad.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(m.Telefon) && (
                        m.Telefon.ToLowerInvariant().Contains(q) ||
                        (!string.IsNullOrEmpty(qDigits) && qDigits.Length >= 3 && Regex.Replace(m.Telefon, @"[^\d]", "").Contains(qDigits))
                    )) ||
                    (!string.IsNullOrEmpty(m.BayiAdi) && m.BayiAdi.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(m.Email) && m.Email.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(m.Adres) && m.Adres.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(m.Kaynak) && m.Kaynak.ToLowerInvariant().Contains(q))
                );
            }

            var filtrelenmis = sorgu.ToList();
            dgMusteriler.ItemsSource = filtrelenmis;
            lblKayitSayisi.Text = $"{filtrelenmis.Count} müşteri bulundu";
            pnlDurum.Visibility = filtrelenmis.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (filtrelenmis.Count == 0)
            {
                lblDurumMesaj.Text = "Aramaya uygun müşteri bulunamadı.";
            }
        }

        private async Task MusterileriGetirAsync(string arama, CancellationToken token = default)
        {
            try
            {
                pnlDurum.Visibility = Visibility.Visible;
                lblDurumMesaj.Text = "Müşteriler aranıyor...";

                List<MusteriAramaDto> liste = null;

                // 1. Önce API dene
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.Timeout = TimeSpan.FromSeconds(5);
                        if (!string.IsNullOrWhiteSpace(Class1.JwtToken))
                        {
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        }

                        string url = $"{ApiConfig.Api}/Cariler/musteri-ara";
                        if (!string.IsNullOrWhiteSpace(arama))
                        {
                            url += $"?arama={Uri.EscapeDataString(arama.Trim())}";
                        }

                        var resp = await client.GetAsync(url, token);
                        if (resp.IsSuccessStatusCode)
                        {
                            string json = await resp.Content.ReadAsStringAsync();
                            liste = JsonConvert.DeserializeObject<List<MusteriAramaDto>>(json);
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("API musteri-ara hatası: " + ex.Message);
                }

                if (token.IsCancellationRequested) return;

                if (liste != null)
                {
                    if (string.IsNullOrWhiteSpace(arama))
                    {
                        _tumMusteriler = liste;
                    }
                    else if (_tumMusteriler == null || _tumMusteriler.Count == 0)
                    {
                        _tumMusteriler = new List<MusteriAramaDto>(liste);
                    }

                    GuncelleTabSayilari();
                    FiltreleHafizada(arama);

                    if (dgMusteriler.Items.Count > 0 && dgMusteriler.SelectedIndex < 0)
                    {
                        dgMusteriler.SelectedIndex = 0;
                    }
                }
                else
                {
                    pnlDurum.Visibility = Visibility.Visible;
                    lblDurumMesaj.Text = "Kayıt bulunamadı.";
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    pnlDurum.Visibility = Visibility.Visible;
                    lblDurumMesaj.Text = "Arama sırasında hata: " + ex.Message;
                }
            }
        }

        private void TxtArama_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down)
            {
                dgMusteriler.Focus();
                if (dgMusteriler.SelectedIndex < 0 && dgMusteriler.Items.Count > 0)
                {
                    dgMusteriler.SelectedIndex = 0;
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                SecVeKapat();
                e.Handled = true;
            }
        }

        private void DgMusteriler_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SecVeKapat();
                e.Handled = true;
            }
        }

        private void DgMusteriler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            SecVeKapat();
        }

        private void BtnSatirSec_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is MusteriAramaDto item)
            {
                SecilenMusteri = item;
                try { DialogResult = true; } catch { Close(); }
            }
        }

        private void BtnSec_Click(object sender, RoutedEventArgs e)
        {
            SecVeKapat();
        }

        private void DgMusteriler_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            btnSec.IsEnabled = dgMusteriler.SelectedItem != null;
        }

        private void SecVeKapat()
        {
            if (dgMusteriler.SelectedItem is MusteriAramaDto item)
            {
                SecilenMusteri = item;
                try { DialogResult = true; } catch { Close(); }
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen listeden bir müşteri seçin.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

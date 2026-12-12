using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageToptanciDetay : Page
    {
        private int _toptanciId;
        private bool _suppressDateEvents = false;
        private System.Collections.Generic.List<ToptanciParcaAlimDto> _allParcaAlimlar = new System.Collections.Generic.List<ToptanciParcaAlimDto>();

        public PageToptanciDetay(int toptanciId)
        {
            InitializeComponent();
            _toptanciId = toptanciId;
            this.Loaded += async (s, e) => await YukleVeriAsync();
        }

        private async void DetayFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressDateEvents || !IsLoaded) return;
            UpdateDetayQuickDatePills(null);
            await YukleVeriAsync();
        }

        private void UpdateDetayQuickDatePills(string activeTag)
        {
            var pills = new[]
            {
                (btnDetayBugun, "bugun"),
                (btnDetayHafta, "hafta"),
                (btnDetayAy, "ay"),
                (btnDetayTumu, "tumu")
            };
            foreach (var (btn, tag) in pills)
            {
                if (btn == null) continue;
                bool active = tag == activeTag;
                btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(active ? "#FFD026" : "#1E293B"));
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(active ? "#121418" : "#CBD5E1"));
            }
        }

        private async void BtnDetayHizliTarih_Click(object sender, RoutedEventArgs e)
        {
            string tag = (sender as Button)?.Tag as string;
            UpdateDetayQuickDatePills(tag);
            _suppressDateEvents = true;
            try
            {
                var today = DateTime.Today;
                if (tag == "bugun")
                {
                    dpDetayBaslangic.SelectedDate = today;
                    dpDetayBitis.SelectedDate = today;
                }
                else if (tag == "hafta")
                {
                    int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                    dpDetayBaslangic.SelectedDate = today.AddDays(-diff);
                    dpDetayBitis.SelectedDate = today;
                }
                else if (tag == "ay")
                {
                    dpDetayBaslangic.SelectedDate = new DateTime(today.Year, today.Month, 1);
                    dpDetayBitis.SelectedDate = today;
                }
                else
                {
                    dpDetayBaslangic.SelectedDate = null;
                    dpDetayBitis.SelectedDate = null;
                }
            }
            finally
            {
                _suppressDateEvents = false;
            }
            await YukleVeriAsync();
        }

        private void TxtDetayParcaAra_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyLocalParcaFilter();
        }

        private void ApplyLocalParcaFilter()
        {
            if (dgParcaAlimlar == null) return;
            string q = (txtDetayParcaAra?.Text ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(q))
            {
                dgParcaAlimlar.ItemsSource = _allParcaAlimlar;
            }
            else
            {
                dgParcaAlimlar.ItemsSource = _allParcaAlimlar.FindAll(x => (x.ParcaAdi ?? "").ToLowerInvariant().Contains(q));
            }
        }

        private async Task YukleVeriAsync()
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                    {
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
                    }

                    var queryParts = new System.Collections.Generic.List<string>();
                    if (Class1.AktifSubeId > 0)
                        queryParts.Add($"branchId={Class1.AktifSubeId}");
                    if (dpDetayBaslangic?.SelectedDate != null)
                        queryParts.Add($"baslangic={dpDetayBaslangic.SelectedDate.Value:yyyy-MM-dd}");
                    if (dpDetayBitis?.SelectedDate != null)
                        queryParts.Add($"bitis={dpDetayBitis.SelectedDate.Value:yyyy-MM-dd}");

                    string url = $"{ApiConfig.Api}/Toptanci/{_toptanciId}/detay" + (queryParts.Count > 0 ? "?" + string.Join("&", queryParts) : "");
                    var response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Veriler yüklenirken hata: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<ToptanciDetayDto>(json);

                    txtToptanciAdi.Text = dto.FirmaAdi ?? "";
                    txtTelefon.Text = dto.Telefon ?? "-";
                    txtIBAN.Text = dto.IBAN ?? "-";

                    _allParcaAlimlar = dto.ParcaAlimlari ?? new System.Collections.Generic.List<ToptanciParcaAlimDto>();
                    ApplyLocalParcaFilter();

                    txtToplamAdet.Text = $"{dto.ToplamAdet} ADET";
                    txtToplamTutar.Text = $"$ {dto.ToplamHarcanan:N2}";
                    txtToplamBorc.Text = $"$ {dto.ToplamBorc:N2}";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Veriler yüklenirken hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ─── Popup Aç/Kapat ──────────────────────────────────────────
        private void btnYeniAlimEkle_Click(object sender, RoutedEventArgs e)
        {
            // Formu sıfırla
            txtParcaAdi.Text = "";
            txtAdet.Text = "";
            txtBirimFiyat.Text = "";
            txtOdenenTutar.Text = "";
            txtAlimAciklama.Text = "";

            overlayBg.Visibility = Visibility.Visible;
            pnlAlimEkle.Visibility = Visibility.Visible;
            txtParcaAdi.Focus();
        }

        private void btnAlimIptal_Click(object sender, RoutedEventArgs e)
        {
            overlayBg.Visibility = Visibility.Collapsed;
            pnlAlimEkle.Visibility = Visibility.Collapsed;
        }

        // ─── Parça Alımı Kaydet ──────────────────────────────────────
        private async void btnAlimKaydet_Click(object sender, RoutedEventArgs e)
        {
            string parcaAdi = txtParcaAdi.Text.Trim();
            if (string.IsNullOrWhiteSpace(parcaAdi))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Parça adı zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtAdet.Text.Trim(), out int adet) || adet <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geçerli bir adet giriniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!PriceParser.TryParse(txtBirimFiyat.Text, out decimal birimFiyat) || birimFiyat < 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geçerli bir birim fiyatı giriniz (örn: 25.50 veya 25,50).", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PriceParser.TryParse(txtOdenenTutar.Text, out decimal odenenTutar);

            try
            {
                var dto = new
                {
                    ToptanciID = _toptanciId,
                    ParcaAdi   = parcaAdi,
                    Adet       = adet,
                    BirimFiyati = birimFiyat,
                    OdenenTutar = odenenTutar,
                    Aciklama   = txtAlimAciklama.Text.Trim(),
                    KayitID    = (int?)null,
                    BranchID   = Class1.AktifSubeId > 0 ? Class1.AktifSubeId : (int?)null
                };

                string json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                    {
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
                    }

                    var response = await client.PostAsync($"{ApiConfig.Api}/Toptanci/parcaalim-ekle", content);

                    if (response.IsSuccessStatusCode)
                    {
                        overlayBg.Visibility = Visibility.Collapsed;
                        pnlAlimEkle.Visibility = Visibility.Collapsed;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Parça alımı başarıyla kaydedildi.", "Başarılı",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        await YukleVeriAsync(); // Listeyi yenile
                    }
                    else
                    {
                        string errMsg = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt sırasında hata: " + errMsg, "Hata",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ─── Ödeme (Tahsilat) İşlemi ─────────────────────────────────
        private void btnOdemeYap_Click(object sender, RoutedEventArgs e)
        {
            txtSadeceOdemeTutar.Text = "";
            txtSadeceOdemeAciklama.Text = "";

            overlayBg.Visibility = Visibility.Visible;
            pnlOdemeEkle.Visibility = Visibility.Visible;
            txtSadeceOdemeTutar.Focus();
        }

        private void btnOdemeIptal_Click(object sender, RoutedEventArgs e)
        {
            overlayBg.Visibility = Visibility.Collapsed;
            pnlOdemeEkle.Visibility = Visibility.Collapsed;
        }

        private async void btnOdemeKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (!PriceParser.TryParse(txtSadeceOdemeTutar.Text, out decimal odenenTutar) || odenenTutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geçerli bir ödeme tutarı giriniz (örn: 100.50 veya 100,50).", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var dto = new
                {
                    ToptanciID = _toptanciId,
                    ParcaAdi = "ÖDEME",
                    Adet = 0,
                    BirimFiyati = 0,
                    OdenenTutar = odenenTutar,
                    Aciklama = txtSadeceOdemeAciklama.Text.Trim(),
                    BranchID = Class1.AktifSubeId > 0 ? Class1.AktifSubeId : (int?)null
                };

                string json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                    {
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
                    }

                    var response = await client.PostAsync($"{ApiConfig.Api}/Toptanci/odeme-ekle", content);

                    if (response.IsSuccessStatusCode)
                    {
                        overlayBg.Visibility = Visibility.Collapsed;
                        pnlOdemeEkle.Visibility = Visibility.Collapsed;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ödeme başarıyla eklendi.", "Başarılı",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        await YukleVeriAsync(); // Listeyi yenile
                    }
                    else
                    {
                        string errMsg = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt sırasında hata: " + errMsg, "Hata",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnAlimSil_Click(object sender, RoutedEventArgs e)
        {
            int alimId = 0;
            string malzemeAdi = "bu malzeme/alım kaydını";

            if (sender is FrameworkElement fe)
            {
                if (fe.DataContext is ToptanciParcaAlimDto dto)
                {
                    alimId = dto.ID;
                    if (!string.IsNullOrWhiteSpace(dto.ParcaAdi))
                        malzemeAdi = $"\"{dto.ParcaAdi}\" (Adet: {dto.Adet})";
                }
                else if (fe.Tag is int idInt && idInt > 0)
                {
                    alimId = idInt;
                }
                else if (fe.Tag != null && int.TryParse(fe.Tag.ToString(), out int parsed) && parsed > 0)
                {
                    alimId = parsed;
                }
            }

            if (alimId <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silinecek malzeme kaydı tespit edilemedi.", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"{malzemeAdi} silmek istediğinizden emin misiniz?\nBu işlem toptancı borç bakiyesini de güncelleyecektir.",
                "Malzeme Kaydını Sil",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                    {
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
                    }

                    var response = await client.DeleteAsync(
                        $"{ApiConfig.Api}/Toptanci/parcaalim/{alimId}");

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Malzeme kaydı başarıyla silindi.", "Başarılı",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        await YukleVeriAsync(); // Listeyi yenile
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme hatası: " + err, "Hata",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnToptanciDuzenle_Click(object sender, RoutedEventArgs e)
        {
            Window pencere = Window.GetWindow(this);
            if (pencere is Window3 window3)
            {
                window3.ShowOverlayPage(new PageToptanciEkle(_toptanciId, () => YukleVeriAsync()));
            }
        }

        private async void btnToptanciSil_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                "Bu toptancıyı ve tüm alım/ödeme geçmişini kalıcı olarak silmek istediğinize emin misiniz? Bu işlem geri alınamaz!",
                "Toptancıyı Sil",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.DeleteAsync($"{ApiConfig.Api}/Toptanci/{_toptanciId}");

                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başarısız: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Toptancı ve tüm alım hareketleri başarıyla silindi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                btnKapat_Click(null, null);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            Window pencere = Window.GetWindow(this);
            if (pencere is Window3 window3)
            {
                window3.GoBack();
            }
        }
    }
}

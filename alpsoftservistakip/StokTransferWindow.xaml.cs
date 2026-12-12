using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace alpsoftservistakip
{
    public partial class StokTransferWindow : Window
    {
        private List<BranchDto> _branches = new List<BranchDto>();
        private List<StokListeDto> _urunler = new List<StokListeDto>();
        private int? _initialBranchId;
        private int? _initialProductId;

        public StokTransferWindow(int? initialBranchId = null, int? initialProductId = null)
        {
            InitializeComponent();
            _initialBranchId = initialBranchId;
            _initialProductId = initialProductId;
            Loaded += StokTransferWindow_Loaded;
        }

        private async void StokTransferWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await SubeleriYukleAsync();
            await UrunleriYukleAsync();
            txtBarkodOku.Focus();
        }

        private void txtBarkodOku_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string barkod = txtBarkodOku.Text.Trim();
                if (!string.IsNullOrEmpty(barkod))
                {
                    var match = _urunler.FirstOrDefault(u =>
                        TurkishStringHelper.IsMatch(u.Barkod, barkod) ||
                        TurkishStringHelper.IsMatch(u.UrunKodu, barkod));

                    if (match != null)
                    {
                        txtUrunAra.Text = "";
                        cmbUrun.ItemsSource = _urunler;
                        cmbUrun.SelectedValue = match.UrunID;
                        UrunBilgiGuncelle();
                        txtMiktar.Focus();
                        txtMiktar.SelectAll();
                        lblDurum.Text = $"✓ Ürün bulundu: {match.UrunAdi}";
                    }
                    else
                    {
                        lblDurum.Text = $"'{barkod}' barkodlu ürün bulunamadı.";
                        txtBarkodOku.SelectAll();
                    }
                }
            }
        }

        private void txtUrunAra_TextChanged(object sender, TextChangedEventArgs e)
        {
            string q = txtUrunAra.Text.Trim();
            if (string.IsNullOrEmpty(q))
            {
                cmbUrun.ItemsSource = _urunler;
            }
            else
            {
                var filtered = _urunler.Where(u =>
                    (u.UrunAdi != null && TurkishStringHelper.Contains(u.UrunAdi, q)) ||
                    (u.Barkod != null && TurkishStringHelper.Contains(u.Barkod, q)) ||
                    (u.UrunKodu != null && TurkishStringHelper.Contains(u.UrunKodu, q)) ||
                    (u.Kategori != null && TurkishStringHelper.Contains(u.Kategori, q)) ||
                    (u.Marka != null && TurkishStringHelper.Contains(u.Marka, q)) ||
                    (u.Model != null && TurkishStringHelper.Contains(u.Model, q))).ToList();

                cmbUrun.ItemsSource = filtered;
                if (filtered.Count > 0)
                {
                    cmbUrun.SelectedIndex = 0;
                }
            }
            UrunBilgiGuncelle();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                this.DragMove();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch { Close(); }
        }

        private async Task SubeleriYukleAsync()
        {
            try
            {
                _branches = await BranchService.GetBranchesAsync();

                cmbKaynakSube.ItemsSource = null;
                cmbKaynakSube.ItemsSource = _branches;

                cmbHedefSube.ItemsSource = null;
                cmbHedefSube.ItemsSource = _branches;

                if (_branches.Count > 0)
                {
                    if (_initialBranchId.HasValue && _branches.Any(b => b.BranchId == _initialBranchId.Value))
                    {
                        cmbKaynakSube.SelectedValue = _initialBranchId.Value;
                    }
                    else
                    {
                        cmbKaynakSube.SelectedIndex = 0;
                    }

                    // Hedef şube olarak kaynak şubeden farklı ilk şubeyi seç
                    var hedef = _branches.FirstOrDefault(b => (int)cmbKaynakSube.SelectedValue != b.BranchId);
                    if (hedef != null)
                        cmbHedefSube.SelectedValue = hedef.BranchId;
                    else if (_branches.Count > 1)
                        cmbHedefSube.SelectedIndex = 1;
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Şubeler yüklenirken hata: " + ex.Message;
            }
        }

        private async Task UrunleriYukleAsync()
        {
            try
            {
                int branchId = cmbKaynakSube.SelectedValue != null ? Convert.ToInt32(cmbKaynakSube.SelectedValue) : 0;
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    if (!string.IsNullOrEmpty(Class1.JwtToken))
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string url = $"{alpsoftservistakip.Helpers.ApiConfig.Api}/Stok/Listele" + (branchId > 0 ? $"?branchId={branchId}" : "");
                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        _urunler = Newtonsoft.Json.JsonConvert.DeserializeObject<List<StokListeDto>>(json) ?? new List<StokListeDto>();

                        cmbUrun.ItemsSource = null;
                        cmbUrun.ItemsSource = _urunler;

                        if (_initialProductId.HasValue && _urunler.Any(u => u.UrunID == _initialProductId.Value))
                        {
                            cmbUrun.SelectedValue = _initialProductId.Value;
                        }
                        else if (_urunler.Count > 0)
                        {
                            cmbUrun.SelectedIndex = 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Ürünler yüklenirken hata: " + ex.Message;
            }
        }

        private async void cmbKaynakSube_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbKaynakSube.SelectedValue == null) return;
            int kaynakId = Convert.ToInt32(cmbKaynakSube.SelectedValue);

            // Hedef şube kaynak ile aynı ise başka bir şube seç
            if (cmbHedefSube.SelectedValue != null && Convert.ToInt32(cmbHedefSube.SelectedValue) == kaynakId)
            {
                var alt = _branches.FirstOrDefault(b => b.BranchId != kaynakId);
                if (alt != null)
                    cmbHedefSube.SelectedValue = alt.BranchId;
            }

            // Kaynak şubeye göre ürün stoklarını tazele
            await UrunleriYukleAsync();
            UrunBilgiGuncelle();
        }

        private void cmbUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UrunBilgiGuncelle();
        }

        private void UrunBilgiGuncelle()
        {
            var urun = cmbUrun.SelectedItem as StokListeDto;
            if (urun != null)
            {
                lblMevcutStok.Text = urun.MevcutStok.ToString("N0");
                lblBarkod.Text = !string.IsNullOrEmpty(urun.Barkod) ? urun.Barkod : (!string.IsNullOrEmpty(urun.UrunKodu) ? urun.UrunKodu : "-");
            }
            else
            {
                lblMevcutStok.Text = "0";
                lblBarkod.Text = "-";
            }
        }

        private void txtMiktar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, "^[0-9]+$");
        }

        private void btnTumu_Click(object sender, RoutedEventArgs e)
        {
            var urun = cmbUrun.SelectedItem as StokListeDto;
            if (urun != null && urun.MevcutStok > 0)
            {
                txtMiktar.Text = ((int)urun.MevcutStok).ToString();
            }
        }

        private async void txtYeniSube_Click(object sender, MouseButtonEventArgs e)
        {
            var dlg = new YeniSubeWindow();
            dlg.Owner = this;
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.SubeAdi))
            {
                var (success, msg) = await BranchService.CreateBranchAsync(dlg.SubeAdi);
                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yeni şube başarıyla eklendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await SubeleriYukleAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void btnTransferTamamla_Click(object sender, RoutedEventArgs e)
        {
            lblDurum.Text = "";

            if (cmbKaynakSube.SelectedValue == null)
            {
                lblDurum.Text = "Lütfen kaynak şube seçiniz.";
                return;
            }

            if (cmbHedefSube.SelectedValue == null)
            {
                lblDurum.Text = "Lütfen hedef şube seçiniz.";
                return;
            }

            int kaynakId = Convert.ToInt32(cmbKaynakSube.SelectedValue);
            int hedefId = Convert.ToInt32(cmbHedefSube.SelectedValue);

            if (kaynakId == hedefId)
            {
                lblDurum.Text = "Kaynak şube ile hedef şube aynı olamaz!";
                return;
            }

            var secilenUrun = cmbUrun.SelectedItem as StokListeDto;
            if (secilenUrun == null)
            {
                lblDurum.Text = "Lütfen transfer edilecek ürünü seçiniz.";
                return;
            }

            if (!int.TryParse(txtMiktar.Text.Trim(), out int miktar) || miktar <= 0)
            {
                lblDurum.Text = "Transfer miktarı 1 veya daha büyük bir tamsayı olmalıdır.";
                return;
            }

            if (miktar > secilenUrun.MevcutStok)
            {
                lblDurum.Text = $"Yetersiz stok! Kaynak şubede sadece {secilenUrun.MevcutStok} adet var.";
                return;
            }

            try
            {
                btnTransferTamamla.IsEnabled = false;
                btnTransferTamamla.Content = "Aktarılıyor...";

                var dto = new StockTransferRequestDto
                {
                    SourceBranchId = kaynakId,
                    TargetBranchId = hedefId,
                    ProductId = secilenUrun.UrunID,
                    Quantity = miktar,
                    Note = txtNot.Text?.Trim()
                };

                var (success, msg) = await BranchService.TransferStockAsync(dto);

                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        $"{secilenUrun.UrunAdi} ürününden {miktar} adet başarıyla hedef şubeye transfer edildi.",
                        "Transfer Başarılı",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    try { DialogResult = true; } catch { Close(); }
                }
                else
                {
                    lblDurum.Text = msg;
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Transfer Başarısız", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Hata: " + ex.Message;
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Transfer sırasında bir hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnTransferTamamla.IsEnabled = true;
                btnTransferTamamla.Content = "🔁 Transferi Gerçekleştir";
            }
        }
    }
}

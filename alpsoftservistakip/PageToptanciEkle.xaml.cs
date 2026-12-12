using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageToptanciEkle : Page
    {
        private int? _toptanciId = null;
        private Func<Task> _yenilemeFonksiyonu;

        public PageToptanciEkle(int? toptanciId = null, Func<Task> yenilemeFonksiyonu = null)
        {
            InitializeComponent();
            _toptanciId = toptanciId;
            _yenilemeFonksiyonu = yenilemeFonksiyonu;

            if (_toptanciId.HasValue)
            {
                txtUstBaslik.Text = "TOPTANCI DÜZENLE";
                txtUstAltBaslik.Text = "Mevcut toptancı bilgilerini güncelleyin ve kaydedin";
                btnKaydet.Content = "💾  TOPTANCIYI GÜNCELLE";
                _ = YukleVeriAsync();
            }

            this.Loaded += (s, e) =>
            {
                txtFirmaAdi?.Focus();
            };

            txtIBAN.TextChanged += (s, e) =>
            {
                int caret = txtIBAN.CaretIndex;
                string upper = txtIBAN.Text.ToUpper();
                if (txtIBAN.Text != upper)
                {
                    txtIBAN.Text = upper;
                    txtIBAN.CaretIndex = caret;
                }
            };
        }

        private async Task YukleVeriAsync()
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Toptanci/{_toptanciId.Value}/detay");
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Veriler yüklenirken hata: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<ToptanciDetayDto>(json);
                    
                    if (dto != null)
                    {
                        txtFirmaAdi.Text = dto.FirmaAdi ?? "";
                        txtTelefon.Text = dto.Telefon ?? "";
                        txtIBAN.Text = dto.IBAN ?? "";
                        txtAciklama.Text = dto.Aciklama ?? "";
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Veriler yüklenirken hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            string firmaAdi = txtFirmaAdi.Text.Trim();
            string telefon = txtTelefon.Text.Trim();
            string iban = txtIBAN.Text.Trim();
            string aciklama = txtAciklama.Text.Trim();

            if (string.IsNullOrWhiteSpace(firmaAdi))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen toptancı firma adını giriniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtFirmaAdi.Focus();
                return;
            }

            btnKaydet.IsEnabled = false;
            object originalContent = btnKaydet.Content;
            btnKaydet.Content = "Kaydediliyor...";

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                    {
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
                    }
                    var dto = new ToptanciKaydetDto 
                    {
                        ID = _toptanciId ?? 0,
                        FirmaAdi = firmaAdi,
                        Telefon = telefon,
                        IBAN = iban,
                        Aciklama = aciklama,
                        BranchID = Class1.AktifSubeId > 0 ? Class1.AktifSubeId : (int?)null
                    };
                    
                    var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Toptanci/kaydet", content);
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Kaydetme sırasında hata: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Toptancı bilgileri başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                
                if (_yenilemeFonksiyonu != null)
                {
                    await _yenilemeFonksiyonu();
                }

                GeriDon();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Kayıt sırasında hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
                btnKaydet.Content = originalContent;
            }
        }

        private void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            GeriDon();
        }

        private void GeriDon()
        {
            Window pencere = Window.GetWindow(this);
            if (pencere is Window3 window3)
            {
                window3.GoBack();
            }
            else if (NavigationService != null && NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
        }
    }
}




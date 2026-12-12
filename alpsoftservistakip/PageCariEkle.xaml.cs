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
    public partial class PageCariEkle : Page
    {
        private int _cariId = 0;

        public PageCariEkle() : this(0)
        {
        }

        public PageCariEkle(int cariId)
        {
            InitializeComponent();
            _cariId = cariId;
            this.Loaded += PageCariEkle_Loaded;
        }

        private async void PageCariEkle_Loaded(object sender, RoutedEventArgs e)
        {
            if (_cariId > 0)
            {
                txtBaslik.Text = "CARİ HESABI DÜZENLE";
                txtAltBaslik.Text = "Bayi/firma ismi, yetkili ad-soyadı, iletişim ve vergi bilgilerini güncelleyin.";
                txtKaydetBtn.Text = "Değişiklikleri Kaydet";

                await CariVerileriniYukleAsync();
            }
        }

        private async Task CariVerileriniYukleAsync()
        {
            try
            {
                bool yuklendi = false;

                // 1) API'den çekmeyi dene
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var response = await client.GetAsync($"{ApiConfig.Api}/Cariler/{_cariId}");
                        if (response.IsSuccessStatusCode)
                        {
                            var json = await response.Content.ReadAsStringAsync();
                            var dto = JsonConvert.DeserializeObject<CariDetayDto>(json);
                            if (dto != null)
                            {
                                string bAdi = !string.IsNullOrWhiteSpace(dto.BayiAdi) ? dto.BayiAdi : (dto.AdSoyadUnvan ?? "");
                                txtBayiAdi.Text = bAdi;
                                txtSahipAdSoyad.Text = dto.YetkiliAdSoyad ?? "";
                                txtTelefon.Text = dto.Telefon ?? "";
                                txtEmail.Text = dto.Email ?? "";
                                txtIban.Text = dto.Iban ?? "";
                                txtVergiDairesi.Text = dto.VergiDairesi ?? "";
                                txtVergiNo.Text = dto.VergiNo ?? "";
                                txtAdres.Text = dto.Adres ?? "";
                                if (dpOdemeTarihi != null) dpOdemeTarihi.SelectedDate = dto.OdemeTarihi;
                                yuklendi = true;
                            }
                        }
                    }
                }
                catch
                {
                    // Fallback to direct SQL
                }

                if (!yuklendi)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari bilgileri API üzerinden alınamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari bilgileri getirilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            string bayiAdi = txtBayiAdi.Text.Trim();
            string sahipAdSoyad = txtSahipAdSoyad.Text.Trim();
            string telefon = txtTelefon.Text.Trim();
            string email = txtEmail.Text.Trim();
            string iban = txtIban.Text.Trim();
            string vergiDairesi = txtVergiDairesi.Text.Trim();
            string vergiNo = txtVergiNo.Text.Trim();
            string adres = txtAdres.Text.Trim();

            if (string.IsNullOrWhiteSpace(bayiAdi) && string.IsNullOrWhiteSpace(sahipAdSoyad))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen en azından Bayi İsmi veya Sahibi İsim Soyismini giriniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string unvan = !string.IsNullOrWhiteSpace(bayiAdi) ? bayiAdi : sahipAdSoyad;

            // ─────────────────────────────────────────────────────────
            // 1. DÜZENLEME MODU (_cariId > 0)
            // ─────────────────────────────────────────────────────────
            if (_cariId > 0)
            {
                bool apiSuccess = false;
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var dto = new CariEkleDto
                        {
                            AdSoyadUnvan = unvan,
                            BayiAdi = bayiAdi,
                            YetkiliAdSoyad = sahipAdSoyad,
                            Telefon = telefon,
                            Email = email,
                            Iban = iban,
                            Adres = adres,
                            VergiDairesi = vergiDairesi,
                            VergiNo = vergiNo,
                            OdemeTarihi = dpOdemeTarihi?.SelectedDate
                        };

                        var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                        var response = await client.PutAsync($"{ApiConfig.Api}/Cariler/{_cariId}", content);
                        if (response.IsSuccessStatusCode)
                        {
                            apiSuccess = true;
                        }
                    }
                }
                catch
                {
                    apiSuccess = false;
                }

                if (!apiSuccess)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari güncellenemedi. Lütfen bağlantınızı kontrol edin.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari bilgileri başarıyla güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                GeriDon();
                return;
            }

            // ─────────────────────────────────────────────────────────
            // 2. YENİ CARİ EKLEME MODU (_cariId == 0)
            // ─────────────────────────────────────────────────────────
            bool insertSuccess = false;
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var dto = new CariEkleDto 
                    {
                        AdSoyadUnvan = unvan,
                        BayiAdi = bayiAdi,
                        YetkiliAdSoyad = sahipAdSoyad,
                        Telefon = telefon,
                        Email = email,
                        Iban = iban,
                        Adres = adres,
                        VergiDairesi = vergiDairesi,
                        VergiNo = vergiNo,
                        OdemeTarihi = dpOdemeTarihi?.SelectedDate
                    };
                    
                    var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Cariler", content);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        insertSuccess = true;
                    }
                }
            }
            catch
            {
                insertSuccess = false;
            }

            if (!insertSuccess)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Cari eklenemedi. Lütfen bağlantınızı kontrol edin.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bayi / Cari kart başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            GeriDon();
        }

        private void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            GeriDon();
        }

        private void txtTelefon_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            // Sadece sayılara izin ver
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, "^[0-9]+$");
        }

        private void GeriDon()
        {
            Window mevcutPencere = Window.GetWindow(this);
            if (mevcutPencere is Window3 window3)
            {
                window3.GoBack();
            }
        }
    }
}

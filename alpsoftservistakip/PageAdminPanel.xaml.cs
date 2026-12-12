using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PageAdminPanel : Page
    {
        public PageAdminPanel()
        {
            InitializeComponent();
            TabloyuGuncelle();
        }

        private async void TabloyuGuncelle()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync("Auth/liste");

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        string hata = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"HTTP {(int)response.StatusCode}\n{hata}");
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    var liste = JsonConvert.DeserializeObject<List<KullaniciListeDto>>(json) ?? new List<KullaniciListeDto>();

                    dgIsciler.ItemsSource = liste;

                    int kullaniciSayisi = liste.Count;
                    int mobilSayisi = liste.Count(u => u.AllowMobileAccess);
                    int mevcutSayi = kullaniciSayisi + mobilSayisi;
                    int lisansLimiti = Class1.AktifKullanici.MaxUsers > 0 ? Class1.AktifKullanici.MaxUsers : 3;

                    txtLisansDurum.Text = $"Lisans Kullanımı: {mevcutSayi} / {lisansLimiti} ({kullaniciSayisi} Hesap + {mobilSayisi} Mobil)";
                    double yuzde = lisansLimiti > 0 ? Math.Min(100.0, (mevcutSayi / (double)lisansLimiti) * 100.0) : 0;
                    pbLisans.Value = yuzde;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veriler yüklenirken hata oluştu: " + ex.Message);
            }
        }

        private void IsciYetki_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is KullaniciListeDto user)
            {
                if (user.IsAdmin)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yönetici (Admin) hesabı tam yetkilidir ve yetkileri sınırlandırılamaz.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var win = new PersonelYetkiWindow(user);
                win.Owner = Window.GetWindow(this);
                bool? res = win.ShowDialog();
                if (res == true || win.DegisiklikYapildi)
                {
                    TabloyuGuncelle();
                }
            }
        }

        private async void IsciMobilToggle_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn && btn.Tag is KullaniciListeDto user)) return;
            bool yeniDurum = !user.AllowMobileAccess;

            if (yeniDurum)
            {
                int kullaniciSayisi = dgIsciler.Items.Count;
                int mobilSayisi = 0;
                foreach (var item in dgIsciler.Items)
                    if (item is KullaniciListeDto k && k.AllowMobileAccess) mobilSayisi++;
                int usedSlots = kullaniciSayisi + mobilSayisi;
                int limit = Class1.AktifKullanici.MaxUsers > 0 ? Class1.AktifKullanici.MaxUsers : 3;

                if (usedSlots >= limit)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Kullanıcı lisans kotanız dolu ({usedSlots}/{limit}).\nTelefonda kullanım açabilmek için 1 boş kullanıcı hakkı gereklidir.", "Lisans Limiti", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"{user.FullName} ({user.Email}) hesabı bilgisayarla aynı anda telefonda da kullanılsın mı?\n\nBu işlem mevcut kullanıcı kotanızdan 1 hak düşer.",
                    "Telefonda da Kullan",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (onay != MessageBoxResult.Yes) return;
            }

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var payload = JsonConvert.SerializeObject(new { Email = user.Email, AllowMobileAccess = yeniDurum });
                    var content = new StringContent(payload, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync("Users/toggle-mobile", content);

                    if (response.IsSuccessStatusCode)
                    {
                        TabloyuGuncelle();
                    }
                    else
                    {
                        string hata = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarısız:\n" + hata, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string HashSifre(string sifre)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sifre));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes) builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        private async void IsciKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (Class1.AktifKullanici.ID == -1)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Demo hesapta yeni işçi ekleyemezsiniz.", "Yetkisiz İşlem", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(txtYeniAd.Text) || string.IsNullOrEmpty(txtYeniEmail.Text) || string.IsNullOrEmpty(txtYeniSifre.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen tüm alanları doldurun.");
                return;
            }

            if (Class1.AktifKullanici.MaxUsers > 0)
            {
                int kullaniciSayisi = dgIsciler.Items.Count;
                int mobilSayisi = 0;
                foreach (var item in dgIsciler.Items)
                    if (item is KullaniciListeDto k && k.AllowMobileAccess) mobilSayisi++;
                int mevcutSayi = kullaniciSayisi + mobilSayisi;
                if (mevcutSayi >= Class1.AktifKullanici.MaxUsers)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Lisans limitine ulaştınız.\nKullanılan: {mevcutSayi} / Limit: {Class1.AktifKullanici.MaxUsers} ({kullaniciSayisi} Hesap + {mobilSayisi} Mobil)\nDaha fazla personel ekleyemezsiniz.", "Lisans Limiti", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            try
            {
                var dto = new KullaniciEkleDto
                {
                    FullName = txtYeniAd.Text.Trim(),
                    Email = txtYeniEmail.Text.Trim().ToLower(),
                    PasswordHash = HashSifre(txtYeniSifre.Text.Trim())
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("Auth/kayit", content);
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        response = await client.PostAsync("Auth/ekle", content);
                    }

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşçi başarıyla eklendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                        txtYeniAd.Clear();
                        txtYeniEmail.Clear();
                        txtYeniSifre.Clear();
                        TabloyuGuncelle();
                    }
                    else
                    {
                        string hata = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt sırasında hata oluştu:\n" + hata, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message);
            }
        }

        private async void IsciSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string email)
            {
                MessageBoxResult result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{email} adresli işçiyi silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.BaseAddress = new Uri(ApiConfig.Api + "/");
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var response = await client.DeleteAsync($"Auth/sil/{Uri.EscapeDataString(email)}");

                            if (!response.IsSuccessStatusCode)
                            {
                                var err = await response.Content.ReadAsStringAsync();
                                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + err);
                                return;
                            }
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşçi başarıyla silindi.");
                            TabloyuGuncelle();
                        }
                    }
                    catch (Exception ex)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message);
                    }
                }
            }
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            // Close the overlay in Window3
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 win3)
                {
                    win3.HideOverlay();
                    break;
                }
            }
        }
    }
}

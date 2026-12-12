using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip
{
    public partial class PersonelYetkiWindow : Window
    {
        private readonly KullaniciListeDto _kullanici;
        private readonly List<CheckBox> _allCheckboxes = new List<CheckBox>();
        private bool _isInitializing = false;

        public bool DegisiklikYapildi { get; private set; } = false;

        public PersonelYetkiWindow(KullaniciListeDto kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici ?? throw new ArgumentNullException(nameof(kullanici));

            ToplaCheckboxlar();
            YukleKullaniciBilgileri();
        }

        private void ToplaCheckboxlar()
        {
            _allCheckboxes.Clear();
            _allCheckboxes.Add(chkKayitlar);
            _allCheckboxes.Add(chkKayitOlustur);
            _allCheckboxes.Add(chkDisServis);
            _allCheckboxes.Add(chkRandevular);
            _allCheckboxes.Add(chkTopluMesaj);

            _allCheckboxes.Add(chkStokTakibi);
            _allCheckboxes.Add(chkHizliSatis);
            _allCheckboxes.Add(chkTelefonEnvanter);
            _allCheckboxes.Add(chkSatisGecmisi);
            _allCheckboxes.Add(chkToptanciYonetimi);

            _allCheckboxes.Add(chkKasaTakibi);
            _allCheckboxes.Add(chkAylikMuhasebe);
            _allCheckboxes.Add(chkCariTakip);
            _allCheckboxes.Add(chkVeresiyeDefteri);
            _allCheckboxes.Add(chkDoviz);

            _allCheckboxes.Add(chkSubeYonetimi);
            _allCheckboxes.Add(chkAyarlar);
        }

        private void YukleKullaniciBilgileri()
        {
            _isInitializing = true;
            try
            {
                txtPersonelAdi.Text = !string.IsNullOrWhiteSpace(_kullanici.FullName) ? _kullanici.FullName : "İsimsiz Personel";
                txtPersonelEmail.Text = _kullanici.Email ?? "";

                string initial = !string.IsNullOrWhiteSpace(_kullanici.FullName) ? _kullanici.FullName.Substring(0, 1).ToUpper() : "P";
                txtAvatarLetter.Text = initial;

                if (_kullanici.IsAdmin)
                {
                    txtPersonelRol.Text = "Yönetici (Admin)";
                    bdRolTag.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 208, 38));
                    txtPersonelRol.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(18, 20, 24));

                    // Admin has all permissions and cannot be restricted
                    foreach (var chk in _allCheckboxes)
                    {
                        chk.IsChecked = true;
                        chk.IsEnabled = false;
                    }
                    btnKaydet.IsEnabled = false;
                    btnKaydet.ToolTip = "Yöneticilerin yetkileri kısıtlanamaz.";
                }
                else
                {
                    txtPersonelRol.Text = "Personel";

                    // If permissions is null or empty, default is all checked (unrestricted until configured)
                    if (string.IsNullOrWhiteSpace(_kullanici.Permissions))
                    {
                        foreach (var chk in _allCheckboxes) chk.IsChecked = true;
                    }
                    else
                    {
                        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var parts = _kullanici.Permissions.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var p in parts) set.Add(p.Trim());

                        chkKayitlar.IsChecked = set.Contains(YetkiSabitleri.Kayitlar);
                        chkKayitOlustur.IsChecked = set.Contains(YetkiSabitleri.KayitOlustur);
                        chkDisServis.IsChecked = set.Contains(YetkiSabitleri.DisServis);
                        chkRandevular.IsChecked = set.Contains(YetkiSabitleri.Randevular);
                        chkTopluMesaj.IsChecked = set.Contains(YetkiSabitleri.TopluMesaj);

                        chkStokTakibi.IsChecked = set.Contains(YetkiSabitleri.StokTakibi);
                        chkHizliSatis.IsChecked = set.Contains(YetkiSabitleri.HizliSatis);
                        chkTelefonEnvanter.IsChecked = set.Contains(YetkiSabitleri.TelefonEnvanter);
                        chkSatisGecmisi.IsChecked = set.Contains(YetkiSabitleri.SatisGecmisi);
                        chkToptanciYonetimi.IsChecked = set.Contains(YetkiSabitleri.ToptanciYonetimi);

                        chkKasaTakibi.IsChecked = set.Contains(YetkiSabitleri.KasaTakibi);
                        chkAylikMuhasebe.IsChecked = set.Contains(YetkiSabitleri.AylikMuhasebe);
                        chkCariTakip.IsChecked = set.Contains(YetkiSabitleri.CariTakip);
                        chkVeresiyeDefteri.IsChecked = set.Contains(YetkiSabitleri.VeresiyeDefteri);
                        chkDoviz.IsChecked = set.Contains(YetkiSabitleri.Doviz);

                        chkSubeYonetimi.IsChecked = set.Contains(YetkiSabitleri.SubeYonetimi);
                        chkAyarlar.IsChecked = set.Contains(YetkiSabitleri.Ayarlar);
                    }
                }
            }
            finally
            {
                _isInitializing = false;
                GuncelleSeciliSayisi();
            }
        }

        private void GuncelleSeciliSayisi()
        {
            if (txtSeciliSayisi == null) return;
            int count = 0;
            foreach (var chk in _allCheckboxes)
            {
                if (chk.IsChecked == true) count++;
            }
            txtSeciliSayisi.Text = $"{count} / {_allCheckboxes.Count}";
        }

        private void Yetki_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            GuncelleSeciliSayisi();
        }

        private void btnTumunuSec_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.IsAdmin) return;
            _isInitializing = true;
            foreach (var chk in _allCheckboxes) chk.IsChecked = true;
            _isInitializing = false;
            GuncelleSeciliSayisi();
        }

        private void btnTumunuKaldir_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.IsAdmin) return;
            _isInitializing = true;
            foreach (var chk in _allCheckboxes) chk.IsChecked = false;
            _isInitializing = false;
            GuncelleSeciliSayisi();
        }

        private void btnStandartPersonel_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.IsAdmin) return;
            _isInitializing = true;

            // Servis ve Stok işlemleri açık
            chkKayitlar.IsChecked = true;
            chkKayitOlustur.IsChecked = true;
            chkDisServis.IsChecked = true;
            chkRandevular.IsChecked = true;
            chkTopluMesaj.IsChecked = true;

            chkStokTakibi.IsChecked = true;
            chkHizliSatis.IsChecked = true;
            chkTelefonEnvanter.IsChecked = true;
            chkSatisGecmisi.IsChecked = true;
            chkToptanciYonetimi.IsChecked = false; // Toptancı borçları kapalı

            // Kasa ve Muhasebe KAPALI
            chkKasaTakibi.IsChecked = false;
            chkAylikMuhasebe.IsChecked = false;
            chkCariTakip.IsChecked = false;
            chkVeresiyeDefteri.IsChecked = false;
            chkDoviz.IsChecked = true;

            // Sistem
            chkSubeYonetimi.IsChecked = false;
            chkAyarlar.IsChecked = false;

            _isInitializing = false;
            GuncelleSeciliSayisi();
        }

        private void btnKasaKilitle_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.IsAdmin) return;
            _isInitializing = true;
            chkKasaTakibi.IsChecked = false;
            chkAylikMuhasebe.IsChecked = false;
            chkCariTakip.IsChecked = false;
            chkVeresiyeDefteri.IsChecked = false;
            _isInitializing = false;
            GuncelleSeciliSayisi();
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.IsAdmin)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yönetici (Admin) yetkileri kısıtlanamaz.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var selectedKeys = new List<string>();
            if (chkKayitlar.IsChecked == true) selectedKeys.Add(YetkiSabitleri.Kayitlar);
            if (chkKayitOlustur.IsChecked == true) selectedKeys.Add(YetkiSabitleri.KayitOlustur);
            if (chkDisServis.IsChecked == true) selectedKeys.Add(YetkiSabitleri.DisServis);
            if (chkRandevular.IsChecked == true) selectedKeys.Add(YetkiSabitleri.Randevular);
            if (chkTopluMesaj.IsChecked == true) selectedKeys.Add(YetkiSabitleri.TopluMesaj);

            if (chkStokTakibi.IsChecked == true) selectedKeys.Add(YetkiSabitleri.StokTakibi);
            if (chkHizliSatis.IsChecked == true) selectedKeys.Add(YetkiSabitleri.HizliSatis);
            if (chkTelefonEnvanter.IsChecked == true) selectedKeys.Add(YetkiSabitleri.TelefonEnvanter);
            if (chkSatisGecmisi.IsChecked == true) selectedKeys.Add(YetkiSabitleri.SatisGecmisi);
            if (chkToptanciYonetimi.IsChecked == true) selectedKeys.Add(YetkiSabitleri.ToptanciYonetimi);

            if (chkKasaTakibi.IsChecked == true) selectedKeys.Add(YetkiSabitleri.KasaTakibi);
            if (chkAylikMuhasebe.IsChecked == true) selectedKeys.Add(YetkiSabitleri.AylikMuhasebe);
            if (chkCariTakip.IsChecked == true) selectedKeys.Add(YetkiSabitleri.CariTakip);
            if (chkVeresiyeDefteri.IsChecked == true) selectedKeys.Add(YetkiSabitleri.VeresiyeDefteri);
            if (chkDoviz.IsChecked == true) selectedKeys.Add(YetkiSabitleri.Doviz);

            if (chkSubeYonetimi.IsChecked == true) selectedKeys.Add(YetkiSabitleri.SubeYonetimi);
            if (chkAyarlar.IsChecked == true) selectedKeys.Add(YetkiSabitleri.Ayarlar);

            string permissionsStr = string.Join(",", selectedKeys);

            try
            {
                btnKaydet.IsEnabled = false;
                btnKaydet.Content = "KAYDEDİLİYOR...";

                var dto = new
                {
                    UserId = _kullanici.Id,
                    Email = _kullanici.Email,
                    Permissions = permissionsStr
                };

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("Auth/yetki-guncelle", content);

                    if (response.IsSuccessStatusCode)
                    {
                        _kullanici.Permissions = permissionsStr;
                        DegisiklikYapildi = true;

                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            $"'{_kullanici.FullName}' adlı personelin yetkileri başarıyla güncellendi.\n\nSeçili Bölüm Sayısı: {selectedKeys.Count}",
                            "Yetkiler Kaydedildi",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        try { this.DialogResult = true; } catch { }
                        this.Close();
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yetki güncellenirken hata oluştu:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
                btnKaydet.Content = "YETKİLERİ KAYDET";
            }
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void btnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }
    }
}


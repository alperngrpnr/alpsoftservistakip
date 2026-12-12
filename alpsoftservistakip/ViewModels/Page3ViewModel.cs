using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Newtonsoft.Json;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip.ViewModels
{
    public class Page3ViewModel : BaseViewModel
    {
        private IEnumerable _isciler;
        private string _yeniAd;
        private string _yeniEmail;
        private string _yeniSifre;
        private bool _isAdminPanelVisible;
        private bool _isAdminPanelButtonVisible = true;

        public IEnumerable Isciler
        {
            get => _isciler;
            set => SetProperty(ref _isciler, value);
        }

        public string YeniAd
        {
            get => _yeniAd;
            set => SetProperty(ref _yeniAd, value);
        }

        public string YeniEmail
        {
            get => _yeniEmail;
            set => SetProperty(ref _yeniEmail, value);
        }

        public string YeniSifre
        {
            get => _yeniSifre;
            set => SetProperty(ref _yeniSifre, value);
        }

        public bool IsAdminPanelVisible
        {
            get => _isAdminPanelVisible;
            set => SetProperty(ref _isAdminPanelVisible, value);
        }

        public bool IsAdminPanelButtonVisible
        {
            get => _isAdminPanelButtonVisible;
            set => SetProperty(ref _isAdminPanelButtonVisible, value);
        }

        public ICommand IsciKaydetCommand { get; }
        public ICommand IsciSilCommand { get; }
        public ICommand AdminPanelAcCommand { get; }
        public ICommand AdminPanelKapatCommand { get; }
        public ICommand KayitlarCommand { get; }
        public ICommand KayitOlusturCommand { get; }
        public ICommand DisServisKayitlariCommand { get; }

        public Page3ViewModel()
        {
            IsciKaydetCommand = new RelayCommand(_ => IsciKaydet());
            IsciSilCommand = new RelayCommand<string>(IsciSil);
            AdminPanelAcCommand = new RelayCommand(_ => AdminPanelAc());
            AdminPanelKapatCommand = new RelayCommand(_ => AdminPanelKapat());
            KayitlarCommand = new RelayCommand(_ => Kayitlar());
            KayitOlusturCommand = new RelayCommand(_ => KayitOlustur());
            DisServisKayitlariCommand = new RelayCommand(_ => DisServisKayitlari());

            if (Class1.AktifKullanici != null && Class1.AktifKullanici.IsAdmin == false)
            {
                IsAdminPanelButtonVisible = false;
            }

            TabloyuGuncelle();
        }

        private async void TabloyuGuncelle()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Users/workers");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var list = JsonConvert.DeserializeObject<List<WorkerDto>>(json);
                        Isciler = list;
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşçi listesi yüklenemedi: " + err);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veriler yüklenirken hata oluştu: " + ex.Message);
            }
        }

        private async void IsciKaydet()
        {
            if (string.IsNullOrEmpty(YeniAd) ||
                string.IsNullOrEmpty(YeniEmail) ||
                string.IsNullOrEmpty(YeniSifre))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen tüm alanları (Ad, Email, Şifre) doldurun!");
                return;
            }

            try
            {
                var model = new WorkerCreateDto
                {
                    FullName = YeniAd.Trim(),
                    Email = YeniEmail.Trim().ToLower(),
                    Password = YeniSifre.Trim()
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var content = new StringContent(JsonConvert.SerializeObject(model), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/Users/workers", content);

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"İşçi başarıyla oluşturuldu!\nEmail: {model.Email}");
                        YeniAd = "";
                        YeniEmail = "";
                        YeniSifre = "";
                        TabloyuGuncelle();
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt sırasında hata oluştu: " + err);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt sırasında hata oluştu: " + ex.Message);
            }
        }

        private async void IsciSil(string email)
        {
            if (string.IsNullOrEmpty(email)) return;

            MessageBoxResult result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{email} adresli işçiyi silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var response = await client.DeleteAsync($"{ApiConfig.Api}/Users/workers/{Uri.EscapeDataString(email)}");
                        if (response.IsSuccessStatusCode)
                        {
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşçi başarıyla silindi.");
                            TabloyuGuncelle();
                        }
                        else
                        {
                            var err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + err);
                        }
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message);
                }
            }
        }

        private void AdminPanelAc()
        {
            IsAdminPanelVisible = true;
            TabloyuGuncelle();
        }

        private void AdminPanelKapat()
        {
            IsAdminPanelVisible = false;
        }

        private void Kayitlar()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window5 window5)
                {
                    window5.HideOverlay();
                    window5.VerileriYukle();
                    break;
                }
            }
        }

        private async void KayitOlustur()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window5 window5)
                {
                    // Overlay zaten açıksa önce kapat, sonra yeni sayfayı aç
                    window5.HideOverlay();
                    // Animasyon tamamlansın diye kısa bir bekleme (daha hızlı)
                    await System.Threading.Tasks.Task.Delay(120);
                    window5.ShowOverlayPage(new PageKayitOlustur());
                    break;
                }
            }
        }

        private async void DisServisKayitlari()
        {
            // If a Window5 host exists, hide its overlay first
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window5 window5)
                {
                    window5.HideOverlay();
                    // wait briefly so the hide animation can complete
                    await System.Threading.Tasks.Task.Delay(120);
                    break;
                }
            }

            // Open Window6 for Dış Servis Kayıtları (new record -> id = 0)
            var w = new alpsoftservistakip.Window6(0);
            w.Show();
        }
    }
}


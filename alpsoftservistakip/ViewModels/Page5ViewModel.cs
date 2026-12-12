using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Input;

namespace alpsoftservistakip.ViewModels
{
    public class Page5ViewModel : BaseViewModel
    {


        private List<KayitliCihazDto> _kayitlar;
        private string _aramaMetni = "Servis kaydı ara...";
        private DateTime? _secilenTarih;
        private bool _isAramaFocused;


        public List<KayitliCihazDto> Kayitlar
        {
            get => _kayitlar;
            set
            {
                _kayitlar = value;
                OnPropertyChanged(nameof(Kayitlar));
            }
        }

        private System.Threading.CancellationTokenSource _aramaCts;

        public string AramaMetni
        {
            get => _aramaMetni;
            set
            {
                string duzeltilmis = value;
                if (duzeltilmis != null && duzeltilmis != "Servis kaydı ara..." && duzeltilmis.Contains("*"))
                {
                    duzeltilmis = duzeltilmis.Replace('*', '-');
                }

                if (SetProperty(ref _aramaMetni, duzeltilmis))
                {
                    if (duzeltilmis != "Servis kaydı ara...")
                    {
                        _aramaCts?.Cancel();
                        _aramaCts = new System.Threading.CancellationTokenSource();
                        var token = _aramaCts.Token;

                        System.Threading.Tasks.Task.Delay(120, token).ContinueWith(t =>
                        {
                            if (!t.IsCanceled)
                            {
                                App.Current?.Dispatcher?.Invoke(() => KayitlariListele(duzeltilmis));
                            }
                        }, System.Threading.Tasks.TaskScheduler.Default);
                    }
                }
            }
        }



        public DateTime? SecilenTarih
        {
            get => _secilenTarih;
            set
            {
                if (SetProperty(ref _secilenTarih, value))
                {
                    if (value.HasValue)
                    {
                        TarihFiltrele(value.Value);
                    }
                    else
                    {
                        // Tarih seçimi kaldırıldığında tüm kayıtları göster
                        string aramaParametresi = (AramaMetni == "Servis kaydı ara..." || AramaMetni == "Arama")
                                                  ? ""
                                                  : AramaMetni;
                        KayitlariListele(aramaParametresi);
                    }
                }
            }
        }

        public bool IsAramaFocused
        {
            get => _isAramaFocused;
            set => SetProperty(ref _isAramaFocused, value);
        }

        public ICommand AramaGotFocusCommand { get; }
        public ICommand AramaLostFocusCommand { get; }
        public ICommand FiltreTemizleCommand { get; }
        public ICommand GeriDonCommand { get; }
        public ICommand KayitDetayCommand { get; }
        public ICommand FisiYazdirCommand { get; }
        public ICommand KayitSilCommand { get; }

        public Page5ViewModel()
        {
            AramaGotFocusCommand = new RelayCommand(_ => AramaGotFocus());
            AramaLostFocusCommand = new RelayCommand(_ => AramaLostFocus());
            FiltreTemizleCommand = new RelayCommand(_ => FiltreTemizle());
            GeriDonCommand = new RelayCommand(_ => GeriDon());
            KayitDetayCommand = new RelayCommand<object>(KayitDetay);
            FisiYazdirCommand = new RelayCommand<object>(FisiYazdir);
            KayitSilCommand = new RelayCommand<object>(KayitSil);

            KayitlariListele();
        }

        public async void KayitlariListele(string aramaMetni = "")
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    string branchParam = Class1.AktifSubeId > 0 ? $"&branchId={Class1.AktifSubeId}" : "";
                    string url =
                        $"{ApiConfig.Api}/KayitliCihazlar" +
                        $"?companyId={Class1.AktifKullanici.SirketID}" +
                        $"&arama={Uri.EscapeDataString(aramaMetni ?? "")}" +
                        branchParam;

                    HttpResponseMessage response =
                        await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            await response.Content.ReadAsStringAsync());
                        return;
                    }

                    string json =
                        await response.Content.ReadAsStringAsync();

                    Kayitlar =
                        JsonConvert.DeserializeObject<List<KayitliCihazDto>>(json)
                        ?? new List<KayitliCihazDto>();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "API veri çekme hatası: " + ex.Message);
            }
        }

        private async void TarihFiltrele(DateTime secilenTarih)
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    string branchParam = Class1.AktifSubeId > 0 ? $"&branchId={Class1.AktifSubeId}" : "";
                    string url =
                        $"{ApiConfig.Api}/KayitliCihazlar/tarih-filtrele" +
                        $"?tarih={secilenTarih:yyyy-MM-dd}" + branchParam;

                    HttpResponseMessage response =
                        await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            await response.Content.ReadAsStringAsync());
                        return;
                    }

                    string json =
                        await response.Content.ReadAsStringAsync();

                    Kayitlar =
                        JsonConvert.DeserializeObject<List<KayitliCihazDto>>(json)
                        ?? new List<KayitliCihazDto>();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Tarih filtreleme hatası: " + ex.Message);
            }
        }

        private void AramaGotFocus()
        {
            if (AramaMetni == "Servis kaydı ara...")
            {
                AramaMetni = "";
            }
        }

        private void AramaLostFocus()
        {
            if (string.IsNullOrWhiteSpace(AramaMetni))
            {
                AramaMetni = "Servis kaydı ara...";
            }
        }

        private void FiltreTemizle()
        {
            SecilenTarih = null;
            AramaMetni = "Servis kaydı ara...";
            KayitlariListele("");
        }

        private void GeriDon()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 window3)
                {
                    window3.HideOverlay();
                    break;
                }

            }
        }

        private void KayitDetay(object parameter)
        {
            if (parameter is KayitliCihazDto kayit)
            {
                int id = kayit.ID;

                Window3 mainWindow =
                    Application.Current.Windows
                    .OfType<Window3>()
                    .FirstOrDefault();

                if (mainWindow != null)
                {
                    PageKayitOlustur detay =
                        new PageKayitOlustur();

                    var viewModel =
                        detay.DataContext as PageKayitOlusturViewModel;

                    if (viewModel != null)
                    {
                        viewModel.CarregarKayit(id);
                    }

                    mainWindow.ShowOverlayPage(detay);
                }
            }
        }

        public void VerileriYukle()
        {
            string mevcutArama = (AramaMetni != "Servis kaydı ara...") ? AramaMetni : "";
            KayitlariListele(mevcutArama);
        }

        private void FisiYazdir(object parameter)
        {
            try
            {
                if (parameter is KayitliCihazDto dto)
                {
                    var fisiData = new Models.ServisKayitFisiData
                    {
                        KayitID = dto.ID,
                        KayitTarihi = dto.KayitTarihi,
                        IsimSoyisim = dto.IsimSoyisim ?? "",
                        CepTelefonu = dto.CepTelefonu ?? "",
                        BayiAdi = dto.BayiAdi ?? "",
                        Marka = dto.Marka ?? "",
                        Model = dto.Model ?? "",
                        Ariza = dto.Ariza ?? "",
                        ImeiNo = dto.IMEI ?? "",
                        ServisDurumu = dto.ServisDurumu ?? "",
                        IlgiliTeknisyen = dto.ServisTeknisyen ?? "",
                        EkBilgiler = dto.EkBilgiler ?? "",
                        FiyatBilgisi = dto.FiyatBilgisi ?? ""
                    };

                    var fisi = new alpsoftservistakip.Controls.ServisKayitFisi()
                    {
                        DataContext = fisiData
                    };

                    Services.WpfPrintService.ShowPrintPreview(fisi, "SERVIS_KAYIT_FISI", "SERVIS KAYIT FİŞİ ÖNİZLEMESİ");
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir kayıt seçin!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Fiş yazdırma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void KayitSil(object obj)
        {
            if (obj is KayitliCihazDto secilenCihaz)
            {
                var result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Seçili servis kaydını (ID: {secilenCihaz.ID}) silmek istediğinize emin misiniz?",
                    "Kayıt Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var response = await client.DeleteAsync($"{ApiConfig.Api}/kayitlicihazlar/{secilenCihaz.ID}");

                            if (response.IsSuccessStatusCode)
                            {
                                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt başarıyla silindi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                                string mevcutArama = (AramaMetni != "Servis kaydı ara...") ? AramaMetni : "";
                                KayitlariListele(mevcutArama);
                            }
                            else
                            {
                                string err = await response.Content.ReadAsStringAsync();
                                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başarısız: " + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}


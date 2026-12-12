using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Input;
using alpsoftservistakip;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip.ViewModels
{
    public class Window7ViewModel : BaseViewModel
    {
        private IEnumerable _veriler;
        public IEnumerable Veriler
        {
            get => _veriler;
            set => SetProperty(ref _veriler, value);
        }

        private string _aramaMetni = "İsim veya Model Ara...";
        public string AramaMetni
        {
            get => _aramaMetni;
            set
            {
                if (SetProperty(ref _aramaMetni, value))
                {
                    if (value != "İsim veya Model Ara..." && !string.IsNullOrWhiteSpace(value))
                    {
                        VerileriGetir(value);
                    }
                    else if (string.IsNullOrWhiteSpace(value) || value == "İsim veya Model Ara...")
                    {
                        VerileriGetir("");
                    }
                }
            }
        }

        private DateTime? _secilenTarih;
        public DateTime? SecilenTarih
        {
            get => _secilenTarih;
            set
            {
                if (SetProperty(ref _secilenTarih, value))
                {
                    if (value.HasValue)
                    {
                        VerileriGetirTarihFiltresi(value.Value);
                    }
                    else
                    {
                        VerileriGetir("");
                    }
                }
            }
        }

        public ICommand AramaGotFocusCommand { get; }
        public ICommand AramaLostFocusCommand { get; }
        public ICommand FiltreTemizleCommand { get; }
        public ICommand GeriDonCommand { get; }
        public ICommand KayitDetayCommand { get; }

        public Window7ViewModel()
        {
            AramaGotFocusCommand = new RelayCommand(_ => AramaGotFocus());
            AramaLostFocusCommand = new RelayCommand(_ => AramaLostFocus());
            FiltreTemizleCommand = new RelayCommand(_ => FiltreTemizle());
            GeriDonCommand = new RelayCommand(_ => GeriDon());
            KayitDetayCommand = new RelayCommand<object>(KayitDetay);

            VerileriGetir();
        }

        public async void VerileriGetir(string arama = "")
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string url = $"{ApiConfig.Api}/DisServis/liste?arama={Uri.EscapeDataString(arama ?? "")}";

                    HttpResponseMessage response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    Veriler = JsonConvert.DeserializeObject<List<DisServisKayitDto>>(json)
                              ?? new List<DisServisKayitDto>();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Beklenmeyen hata: " + ex.Message);
            }
        }

        private async void VerileriGetirTarihFiltresi(DateTime secilenTarih)
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string url = $"{ApiConfig.Api}/DisServis/tarih-filtrele?tarih={secilenTarih:yyyy-MM-dd}";

                    HttpResponseMessage response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    Veriler = JsonConvert.DeserializeObject<List<DisServisKayitDto>>(json)
                              ?? new List<DisServisKayitDto>();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Tarih filtreleme hatası: " + ex.Message);
            }
        }

        private void AramaGotFocus()
        {
            if (AramaMetni == "İsim veya Model Ara...")
            {
                AramaMetni = "";
            }
        }

        private void AramaLostFocus()
        {
            if (string.IsNullOrWhiteSpace(AramaMetni))
            {
                AramaMetni = "İsim veya Model Ara...";
            }
        }

        private void FiltreTemizle()
        {
            SecilenTarih = null;
            AramaMetni = "İsim veya Model Ara...";
            VerileriGetir("");
        }

        private void GeriDon()
        {
            Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault();
            if (mainWindow != null)
            {
                mainWindow.Show();
                mainWindow.Activate();
            }
            else
            {
                Window3 yeniWindow = new Window3();
                yeniWindow.Show();
            }
        }

        private void KayitDetay(object parameter)
        {
            int id = 0;
            if (parameter is DisServisKayitDto dto)
            {
                id = dto.KayitID;
            }
            else if (parameter is DataRowView row)
            {
                id = Convert.ToInt32(row["KayitID"]);
            }

            if (id > 0)
            {
                Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault();
                if (mainWindow != null)
                {
                    PageKayitOlustur detay = new PageKayitOlustur();
                    var vm = detay.DataContext as ViewModels.PageKayitOlusturViewModel;
                    if (vm != null)
                    {
                        vm.CarregarKayit(id);
                    }
                    mainWindow.ShowOverlayPage(detay);
                }
                else
                {
                    Window6 detay = new Window6(id);
                    detay.ShowDialog();
                }

                string aramaParametresi = (AramaMetni == "İsim veya Model Ara..." || AramaMetni == "Arama")
                                          ? ""
                                          : AramaMetni;

                VerileriGetir(aramaParametresi);
            }
        }

        public void Yenile()
        {
            string arama = AramaMetni == "Arama" || AramaMetni == "İsim veya Model Ara..." ? "" : AramaMetni;
            VerileriGetir(arama);
        }
    }
}


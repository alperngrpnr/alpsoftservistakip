using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Input;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using Newtonsoft.Json;

namespace alpsoftservistakip.ViewModels
{
    public class PageDisServisViewModel : BaseViewModel
    {
        private IEnumerable _veriler;
        private string _aramaMetni = "İsim veya Model Ara...";
        private DateTime? _secilenTarih;

        public IEnumerable Veriler
        {
            get => _veriler;
            set => SetProperty(ref _veriler, value);
        }

        public string AramaMetni
        {
            get => _aramaMetni;
            set
            {
                if (SetProperty(ref _aramaMetni, value))
                {
                    if (!string.IsNullOrWhiteSpace(value) && value != "İsim veya Model Ara...")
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
                        string aramaParametresi = (AramaMetni == "İsim veya Model Ara..." || AramaMetni == "Arama")
                                                  ? ""
                                                  : AramaMetni;
                        VerileriGetir(aramaParametresi);
                    }
                }
            }
        }

        public ICommand AramaGotFocusCommand { get; }
        public ICommand AramaLostFocusCommand { get; }
        public ICommand FiltreTemizleCommand { get; }
        public ICommand GeriDonCommand { get; }
        public ICommand KayitDetayCommand { get; }
        public ICommand FisiYazdirCommand { get; }
        public ICommand EtiketiYazdirCommand { get; }

        public PageDisServisViewModel()
        {
            AramaGotFocusCommand = new RelayCommand(_ => AramaGotFocus());
            AramaLostFocusCommand = new RelayCommand(_ => AramaLostFocus());
            FiltreTemizleCommand = new RelayCommand(_ => FiltreTemizle());
            GeriDonCommand = new RelayCommand(_ => GeriDon());
            KayitDetayCommand = new RelayCommand<object>(KayitDetay);
            FisiYazdirCommand = new RelayCommand<object>(FisiYazdir);
            EtiketiYazdirCommand = new RelayCommand<object>(EtiketiYazdir);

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

        private async void TarihFiltrele(DateTime secilenTarih)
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
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 window3)
                {
                    window3.GoBack();
                    break;
                }
                else if (window is Window5 window5)
                {
                    window5.HideOverlay();
                    break;
                }
            }
        }

        private void KayitDetay(object parameter)
        {
            if (parameter is DataRowView row)
            {
                int id = GetServisKayitId(row);

                Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault();
                if (mainWindow != null)
                {
                    PageKayitOlustur detay = new PageKayitOlustur();
                    var vm = detay.DataContext as ViewModels.PageKayitOlusturViewModel;
                    if (vm != null)
                    {
                        vm.IsFromDisServis = true;
                        if (id > 0)
                        {
                            vm.CarregarKayit(id);
                        }
                        else
                        {
                            vm.DisServisSatirindanYukle(row);
                        }
                    }
                    mainWindow.ShowOverlayPage(detay);
                }

                string aramaParametresi = (AramaMetni == "İsim veya Model Ara..." || AramaMetni == "Arama")
                                          ? ""
                                          : AramaMetni;

                VerileriGetir(aramaParametresi);
            }
        }

        private int GetServisKayitId(DataRowView row)
        {
            string[] oncelikliKolonlar = { "ServisKayitID", "ServisKayitId", "CihazKayitID", "CihazKayitId", "KaynakKayitID", "KaynakKayitId" };

            foreach (var kolon in oncelikliKolonlar)
            {
                if (row.DataView.Table.Columns.Contains(kolon) && row[kolon] != DBNull.Value)
                {
                    if (int.TryParse(row[kolon].ToString(), out int id) && id > 0)
                    {
                        return id;
                    }
                }
            }

            return 0;
        }

        private void FisiYazdir(object parameter)
        {
            try
            {
                Models.ServisKayitFisiData fisiData = null;

                if (parameter is DisServisKayitDto dto)
                {
                    fisiData = new Models.ServisKayitFisiData
                    {
                        KayitID = dto.KayitID,
                        KayitTarihi = dto.KayitTarihi,
                        IsimSoyisim = dto.IsimSoyisim ?? "",
                        CepTelefonu = dto.CepTelefonu ?? "",
                        BayiAdi = dto.BayiAdi ?? "",
                        Marka = dto.Marka ?? "",
                        Model = dto.Model ?? "",
                        Ariza = dto.Ariza ?? "",
                        ImeiNo = dto.IMEI ?? dto.ImeiNo ?? "",
                        ServisDurumu = dto.ServisDurumu ?? "",
                        IlgiliTeknisyen = dto.IlgiliTeknisyen ?? dto.ServisTeknisyen ?? "",
                        EkBilgiler = dto.EkBilgiler ?? ""
                    };
                }
                else if (parameter is DataRowView row)
                {
                    fisiData = new Models.ServisKayitFisiData
                    {
                        KayitID = Convert.ToInt32(row["KayitID"]),
                        KayitTarihi = Convert.ToDateTime(row["KayitTarihi"]),
                        IsimSoyisim = row["IsimSoyisim"]?.ToString() ?? "",
                        CepTelefonu = row["CepTelefonu"]?.ToString() ?? "",
                        BayiAdi = row["BayiAdi"]?.ToString() ?? "",
                        Marka = row["Marka"]?.ToString() ?? "",
                        Model = row["Model"]?.ToString() ?? "",
                        Ariza = row["Ariza"]?.ToString() ?? "",
                        ImeiNo = row["IMEI"]?.ToString() ?? "",
                        ServisDurumu = row["ServisDurumu"]?.ToString() ?? "",
                        IlgiliTeknisyen = row["ServisTeknisyen"]?.ToString() ?? "",
                        EkBilgiler = row["EkBilgiler"]?.ToString() ?? ""
                    };
                }

                if (fisiData != null)
                {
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

        private void EtiketiYazdir(object parameter)
        {
            try
            {
                if (parameter is DisServisKayitDto dto)
                {
                    string srvNo = dto.KayitID > 0 ? $"SRV-{dto.KayitID:D6}" : "SRV-000000";
                    var model = new Models.CihazEtiketiModel
                    {
                        ServisNo = srvNo,
                        MusteriAdi = dto.IsimSoyisim ?? "",
                        Telefon = dto.CepTelefonu ?? "",
                        Marka = dto.Marka ?? "",
                        Model = dto.Model ?? "",
                        Ariza = dto.Ariza ?? "",
                        CihazSifresi = dto.EkBilgiler ?? "",
                        KayitTarihi = dto.KayitTarihi != default ? dto.KayitTarihi : DateTime.Now,
                        FirmaAdi = Services.NotificationService.GetGecerliFirmaAdi()
                    };

                    var win = new WindowCihazEtiketYazdir(model)
                    {
                        Owner = Application.Current.MainWindow
                    };
                    win.ShowDialog();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir kayıt seçin!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Etiket yazdırma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}


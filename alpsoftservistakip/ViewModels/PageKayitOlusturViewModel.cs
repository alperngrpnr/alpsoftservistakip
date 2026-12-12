using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using alpsoftservistakip;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip.ViewModels
{
    public class PageKayitOlusturViewModel : BaseViewModel
    {
        private bool _degisiklikVar = false;
        private int _kayitId;
        private bool _yuklemeDevamEdiyor = false;
        private bool _disServisSatirKaynagi = false;
        private int _disServisAdayKayitId = 0;
        private bool _isSaving = false;

        public bool IsSaving
        {
            get => _isSaving;
            private set
            {
                if (SetProperty(ref _isSaving, value))
                {
                    OnPropertyChanged(nameof(IsNotSaving));
                    OnPropertyChanged(nameof(KaydetBtnText));
                }
            }
        }

        public bool IsNotSaving => !_isSaving;
        public string KaydetBtnText => _isSaving ? "Kaydediliyor..." : "Kaydet";

        public bool DegisiklikVar
        {
            get => _degisiklikVar;
            set => SetProperty(ref _degisiklikVar, value);
        }

        public bool YuklemeDevamEdiyor
        {
            get => _yuklemeDevamEdiyor;
            set => SetProperty(ref _yuklemeDevamEdiyor, value);
        }

        private bool _isFromDisServis = false;
        public bool IsFromDisServis
        {
            get => _isFromDisServis;
            set
            {
                if (SetProperty(ref _isFromDisServis, value))
                {
                    OnPropertyChanged(nameof(DisServisGonderVisibility));
                    OnPropertyChanged(nameof(FisiYazdirVisibility));
                }
            }
        }

        public Visibility DisServisGonderVisibility => IsFromDisServis ? Visibility.Collapsed : Visibility.Visible;
        public Visibility FisiYazdirVisibility => IsFromDisServis ? Visibility.Collapsed : Visibility.Visible;
        public Visibility KayitSilVisibility => _kayitId > 0 && !IsFromDisServis ? Visibility.Visible : Visibility.Collapsed;

        // Properties
        private string _bayiAdi;
        private string _adSoyad;
        private string _cepTelefonu;
        private string _adres;
        private string _eposta;
        private string _cihazTuru;
        private string _marka;
        private string _model;
        private string _imeiNo;
        private string _ekBilgiler;
        private string _sikayetAriza;
        private string _yapilanIslem;
        private string _fiyatBilgisi;
        private string _odemeTuru = "Nakit";
        private string _ilgiliTeknisyen;
        private string _servisDurumu = "Kabul Edildi";
        private bool _yeni;
        private bool _eski;
        private bool _tamirGormus;
        private bool _garantili;
        private bool _garantisiz;
        private bool _servisGarantili;
        private bool _yedeklemeYapilsin;
        private System.Collections.ObjectModel.ObservableCollection<string> _bayiListesi;
        private readonly Dictionary<string, BayiDetayDto> _bayiHaritasi = new Dictionary<string, BayiDetayDto>(StringComparer.OrdinalIgnoreCase);
        private System.Collections.ObjectModel.ObservableCollection<string> _tekniksijenListesi;

        // ── Toptancı & Parça ────────────────────────────────────────────────
        private System.Collections.ObjectModel.ObservableCollection<Models.ToptanciListeDto> _toptanciListesi;
        private System.Collections.ObjectModel.ObservableCollection<Models.ServisParcaItemDto> _parcaListesi = new System.Collections.ObjectModel.ObservableCollection<Models.ServisParcaItemDto>();
        private Models.ToptanciListeDto _seciliToptanci;
        private string _parcaAdi = "";
        private int _parcaAdet = 1;
        private decimal _parcaBirimFiyati = 0;

        private DateTime _kayitTarihi = DateTime.Today;
        private string _kayitSaati = DateTime.Now.ToString("HH:mm");

        public DateTime KayitTarihi
        {
            get => _kayitTarihi;
            set
            {
                if (_kayitTarihi != value)
                {
                    _kayitTarihi = value;
                    OnPropertyChanged(nameof(KayitTarihi));
                    OnPropertyChanged(nameof(KayitTarihiFormatli));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public string KayitSaati
        {
            get => _kayitSaati;
            set
            {
                if (_kayitSaati != value)
                {
                    _kayitSaati = value;
                    OnPropertyChanged(nameof(KayitSaati));
                    OnPropertyChanged(nameof(KayitTarihiFormatli));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        private int _siradakiKayitId = 0;
        public int SiradakiKayitId
        {
            get => _siradakiKayitId;
            set
            {
                if (SetProperty(ref _siradakiKayitId, value))
                {
                    OnPropertyChanged(nameof(KayitBaslik));
                    OnPropertyChanged(nameof(KayitNoBadgeVisibility));
                    OnPropertyChanged(nameof(AktifServisNo));
                }
            }
        }

        public string AktifServisNo => _kayitId > 0 ? $"SRV-{_kayitId:D6}" : (_siradakiKayitId > 0 ? $"SRV-{_siradakiKayitId:D6}" : "SRV-...");
        public string KayitBaslik => _kayitId > 0 ? $"Servis #{_kayitId:D6}" : (_siradakiKayitId > 0 ? $"Sıradaki: SRV-{_siradakiKayitId:D6}" : "Yeni Servis Kaydı");
        public string KayitTarihiFormatli => $"{KayitTarihi:dd.MM.yyyy} {KayitSaati}";
        public Visibility KayitNoBadgeVisibility => (_kayitId > 0 || _siradakiKayitId > 0) ? Visibility.Visible : Visibility.Collapsed;

        public string BayiAdi
        {
            get => _bayiAdi;
            set
            {
                if (SetProperty(ref _bayiAdi, value))
                {
                    if (!YuklemeDevamEdiyor)
                    {
                        DegisiklikVar = true;
                        OtomatikBayiBilgileriniDoldur(value);
                    }
                }
            }
        }
        public string AdSoyad { get => _adSoyad; set { SetProperty(ref _adSoyad, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string CepTelefonu { get => _cepTelefonu; set { SetProperty(ref _cepTelefonu, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string Adres { get => _adres; set { SetProperty(ref _adres, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string EPosta { get => _eposta; set { SetProperty(ref _eposta, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string CihazTuru { get => _cihazTuru; set { SetProperty(ref _cihazTuru, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string Marka { get => _marka; set { SetProperty(ref _marka, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string Model { get => _model; set { SetProperty(ref _model, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string ImeiNo { get => _imeiNo; set { SetProperty(ref _imeiNo, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string EkBilgiler { get => _ekBilgiler; set { SetProperty(ref _ekBilgiler, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string SikayetAriza { get => _sikayetAriza; set { SetProperty(ref _sikayetAriza, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string YapilanIslem { get => _yapilanIslem; set { SetProperty(ref _yapilanIslem, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string FiyatBilgisi
        {
            get => _fiyatBilgisi;
            set
            {
                if (SetProperty(ref _fiyatBilgisi, value))
                {
                    OnPropertyChanged(nameof(NetKarOzet));
                    OnPropertyChanged(nameof(NetKarGorunurluk));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }
        public string OdemeTuru
        {
            get => _odemeTuru;
            set
            {
                if (SetProperty(ref _odemeTuru, value))
                {
                    OnPropertyChanged(nameof(IsVeresiye));
                    OnPropertyChanged(nameof(IsKismiOdeme));
                    OnPropertyChanged(nameof(VeresiyeTarihVisibility));
                    OnPropertyChanged(nameof(KismiOdemeVisibility));
                    if (IsVeresiye && !_sonOdemeTarihi.HasValue)
                    {
                        SonOdemeTarihi = DateTime.Today.AddDays(15);
                    }
                    OnPropertyChanged(nameof(SonOdemeTarihiBilgiMetni));
                    OnPropertyChanged(nameof(KismiKalanTutarMetni));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public bool IsKismiOdeme => string.Equals(_odemeTuru, "Kısmi Ödeme", StringComparison.OrdinalIgnoreCase);
        public bool IsVeresiye => string.Equals(_odemeTuru, "Veresiye", StringComparison.OrdinalIgnoreCase) || IsKismiOdeme;
        public Visibility VeresiyeTarihVisibility => IsVeresiye ? Visibility.Visible : Visibility.Collapsed;
        public Visibility KismiOdemeVisibility => IsKismiOdeme ? Visibility.Visible : Visibility.Collapsed;

        private string _pesinOdenenTutarText = "";
        private decimal _ilkPesinOdenenTutar = 0;
        public string PesinOdenenTutarText
        {
            get => _pesinOdenenTutarText;
            set
            {
                if (SetProperty(ref _pesinOdenenTutarText, value))
                {
                    OnPropertyChanged(nameof(KismiKalanTutarMetni));
                }
            }
        }

        private string _pesinOdemeYontemi = "Nakit";
        public string PesinOdemeYontemi
        {
            get => _pesinOdemeYontemi;
            set => SetProperty(ref _pesinOdemeYontemi, value);
        }

        public System.Collections.ObjectModel.ObservableCollection<string> PesinOdemeYontemleri { get; } =
            new System.Collections.ObjectModel.ObservableCollection<string> { "Nakit", "Kredi Kartı", "Havale/EFT" };

        public string KismiKalanTutarMetni
        {
            get
            {
                PriceParser.TryParse(FiyatBilgisi, out decimal toplam);
                PriceParser.TryParse(PesinOdenenTutarText, out decimal pesin);
                decimal kalan = toplam > pesin ? (toplam - pesin) : 0;
                return $"Kalan Borç: {kalan:N2} ₺";
            }
        }

        private DateTime? _sonOdemeTarihi;
        public DateTime? SonOdemeTarihi
        {
            get => _sonOdemeTarihi;
            set
            {
                if (SetProperty(ref _sonOdemeTarihi, value))
                {
                    OnPropertyChanged(nameof(SonOdemeTarihiBilgiMetni));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public string SonOdemeTarihiBilgiMetni
        {
            get
            {
                if (!_sonOdemeTarihi.HasValue) return "Vade belirlenmedi";
                int gunFarki = (_sonOdemeTarihi.Value.Date - DateTime.Today).Days;
                if (gunFarki < 0) return $"{Math.Abs(gunFarki)} gün gecikmiş!";
                if (gunFarki == 0) return "Bugün son ödeme günü!";
                return $"{gunFarki} gün sonra ({_sonOdemeTarihi.Value:dd.MM.yyyy})";
            }
        }

        public RelayCommand<string> VadeAyarlaCommand => new RelayCommand<string>(gunStr =>
        {
            if (int.TryParse(gunStr, out int gun))
            {
                SonOdemeTarihi = DateTime.Today.AddDays(gun);
            }
        });

        public System.Collections.ObjectModel.ObservableCollection<string> OdemeTuruListesi { get; } = new System.Collections.ObjectModel.ObservableCollection<string> { "Nakit", "Kredi Kartı", "Havale/EFT", "Veresiye", "Kısmi Ödeme" };
        public string IlgiliTeknisyen { get => _ilgiliTeknisyen; set { SetProperty(ref _ilgiliTeknisyen, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public string ServisDurumu 
        { 
            get => _servisDurumu; 
            set 
            { 
                SetProperty(ref _servisDurumu, value); 
                if (!YuklemeDevamEdiyor) DegisiklikVar = true; 
            } 
        }
        public bool Yeni { get => _yeni; set { SetProperty(ref _yeni, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool Eski { get => _eski; set { SetProperty(ref _eski, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool TamirGormus { get => _tamirGormus; set { SetProperty(ref _tamirGormus, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool Garantili { get => _garantili; set { SetProperty(ref _garantili, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool Garantisiz { get => _garantisiz; set { SetProperty(ref _garantisiz, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool ServisGarantili { get => _servisGarantili; set { SetProperty(ref _servisGarantili, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }
        public bool YedeklemeYapilsin { get => _yedeklemeYapilsin; set { SetProperty(ref _yedeklemeYapilsin, value); if (!YuklemeDevamEdiyor) DegisiklikVar = true; } }

        public System.Collections.ObjectModel.ObservableCollection<string> BayiListesi
        {
            get => _bayiListesi;
            set => SetProperty(ref _bayiListesi, value);
        }

        public System.Collections.ObjectModel.ObservableCollection<string> TekniksijenListesi
        {
            get => _tekniksijenListesi;
            set => SetProperty(ref _tekniksijenListesi, value);
        }

        // ── Toptancı & Parça ────────────────────────────────────────────────
        public System.Collections.ObjectModel.ObservableCollection<Models.ToptanciListeDto> ToptanciListesi
        {
            get => _toptanciListesi;
            set => SetProperty(ref _toptanciListesi, value);
        }

        public Models.ToptanciListeDto SeciliToptanci
        {
            get => _seciliToptanci;
            set
            {
                if (SetProperty(ref _seciliToptanci, value))
                {
                    OnPropertyChanged(nameof(NetKarOzet));
                    OnPropertyChanged(nameof(NetKarGorunurluk));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public System.Collections.ObjectModel.ObservableCollection<Models.ServisParcaItemDto> ParcaListesi
        {
            get => _parcaListesi;
            set => SetProperty(ref _parcaListesi, value);
        }

        public string ParcaAdi
        {
            get => _parcaAdi;
            set
            {
                if (SetProperty(ref _parcaAdi, value))
                {
                    OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                    OnPropertyChanged(nameof(NetKarOzet));
                    OnPropertyChanged(nameof(NetKarGorunurluk));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public int ParcaAdet
        {
            get => _parcaAdet;
            set
            {
                if (SetProperty(ref _parcaAdet, value))
                {
                    OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                    OnPropertyChanged(nameof(NetKarOzet));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        private string _parcaBirimFiyatiMetin = "";
        public string ParcaBirimFiyatiMetin
        {
            get => _parcaBirimFiyatiMetin;
            set
            {
                if (SetProperty(ref _parcaBirimFiyatiMetin, value))
                {
                    if (PriceParser.TryParse(value, out decimal val))
                    {
                        _parcaBirimFiyati = val;
                    }
                    else if (string.IsNullOrWhiteSpace(value))
                    {
                        _parcaBirimFiyati = 0;
                    }
                    OnPropertyChanged(nameof(ParcaBirimFiyati));
                    OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                    OnPropertyChanged(nameof(NetKarOzet));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        public decimal ParcaBirimFiyati
        {
            get => _parcaBirimFiyati;
            set
            {
                if (SetProperty(ref _parcaBirimFiyati, value))
                {
                    string newStr = value == 0 ? "" : value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                    if (_parcaBirimFiyatiMetin != newStr && (!PriceParser.TryParse(_parcaBirimFiyatiMetin, out var current) || current != value))
                    {
                        _parcaBirimFiyatiMetin = newStr;
                        OnPropertyChanged(nameof(ParcaBirimFiyatiMetin));
                    }
                    OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                    OnPropertyChanged(nameof(NetKarOzet));
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                }
            }
        }

        /// <summary>Toplam parça maliyeti (USD)</summary>
        public decimal ToplamParcaMaliyeti
        {
            get
            {
                decimal total = _parcaListesi?.Sum(p => p.ToplamTutar) ?? 0;
                if ((_parcaListesi == null || _parcaListesi.Count == 0) && ParcaAdet > 0 && ParcaBirimFiyati > 0)
                {
                    total += ParcaAdet * ParcaBirimFiyati;
                }
                return total;
            }
        }

        /// <summary>Net kâr görsel özet — parça USD cinsinden gösterilir</summary>
        public string NetKarOzet
        {
            get
            {
                decimal servisUcreti = 0;
                if (!string.IsNullOrWhiteSpace(FiyatBilgisi))
                    PriceParser.TryParse(FiyatBilgisi, out servisUcreti);

                decimal toplamUsd = ToplamParcaMaliyeti;
                int count = _parcaListesi?.Count ?? 0;
                if (count == 0 && toplamUsd > 0) count = 1;

                if (toplamUsd > 0)
                {
                    decimal usdKur = DovizKuruHelper.VarsayilanUsdKur;
                    decimal maliyetTl = Math.Round(toplamUsd * usdKur, 2);
                    decimal netKar = servisUcreti - maliyetTl;
                    return $"{count} Parça: ${toplamUsd:N2} (~{maliyetTl:N2} ₺) | Net Kâr: {(netKar >= 0 ? "+" : "")}{netKar:N2} ₺";
                }
                else if (servisUcreti > 0)
                {
                    return $"Servis Ücreti: {servisUcreti:N2} ₺";
                }
                return "";
            }
        }

        public Visibility NetKarGorunurluk => !string.IsNullOrWhiteSpace(NetKarOzet) ? Visibility.Visible : Visibility.Collapsed;

        private System.Collections.ObjectModel.ObservableCollection<BranchDto> _subeler = new System.Collections.ObjectModel.ObservableCollection<BranchDto>();
        public System.Collections.ObjectModel.ObservableCollection<BranchDto> Subeler
        {
            get => _subeler;
            set => SetProperty(ref _subeler, value);
        }

        private int? _seciliSubeId;
        public int? SeciliSubeId
        {
            get => _seciliSubeId;
            set
            {
                if (SetProperty(ref _seciliSubeId, value))
                {
                    if (!YuklemeDevamEdiyor) DegisiklikVar = true;
                    OnPropertyChanged(nameof(SeciliSubeAdi));
                }
            }
        }

        public string SeciliSubeAdi
        {
            get
            {
                if (SeciliSubeId.HasValue && SeciliSubeId.Value > 0)
                {
                    var b = Subeler?.FirstOrDefault(x => x.BranchId == SeciliSubeId.Value);
                    if (b != null) return b.BranchName;
                }
                return "Şube Seçiniz";
            }
        }

        public async Task YukleSubelerAsync()
        {
            try
            {
                var list = await BranchService.GetBranchesAsync();
                Subeler = new System.Collections.ObjectModel.ObservableCollection<BranchDto>(list);
                if ((!SeciliSubeId.HasValue || SeciliSubeId.Value <= 0) && Subeler.Count > 0)
                {
                    if (Class1.AktifSubeId > 0 && Subeler.Any(x => x.BranchId == Class1.AktifSubeId))
                    {
                        SeciliSubeId = Class1.AktifSubeId;
                    }
                    else
                    {
                        var merkez = Subeler.FirstOrDefault(x => x.IsMerkez) ?? Subeler.First();
                        SeciliSubeId = merkez.BranchId;
                    }
                }
            }
            catch { }
        }

        public ICommand ParcaEkleCommand { get; }
        public ICommand ParcaSilCommand { get; }

        public ICommand KaydetCommand { get; }
        public ICommand KayitSilCommand { get; }
        public ICommand GeriDonCommand { get; }
        public ICommand ImeiSorgulaCommand { get; }
        public ICommand ServisDurumuChangedCommand { get; }
        public ICommand TelefonFormatlaCommand { get; }
        public ICommand FisiYazdirCommand { get; }
        public ICommand EtiketiYazdirCommand { get; }
        public ICommand MusteriyeBildirCommand { get; }
        public ICommand KopyalaCommand { get; }
        public ICommand DisServisGonderCommand { get; }
        public ICommand DisServiseGonderCommand => DisServisGonderCommand;
        public ICommand MusteriSecCommand { get; }

        public PageKayitOlusturViewModel() : this(0) { }

        public PageKayitOlusturViewModel(int kayitId)
        {
            _kayitId = kayitId;
            KaydetCommand = new RelayCommand(_ => Kaydet());
            KayitSilCommand = new RelayCommand(_ => KayitSil());
            GeriDonCommand = new RelayCommand(_ => GeriDon());
            ImeiSorgulaCommand = new RelayCommand(_ => ImeiSorgula());
            ServisDurumuChangedCommand = new RelayCommand<string>(ServisDurumuChanged);
            TelefonFormatlaCommand = new RelayCommand<string>(TelefonFormatla);
            MusteriSecCommand = new RelayCommand(_ => MusteriSec());
            FisiYazdirCommand = new RelayCommand(_ => FisiYazdir());
            EtiketiYazdirCommand = new RelayCommand(_ => EtiketiYazdir());
            MusteriyeBildirCommand = new RelayCommand(_ => MusteriyeBildir());
            KopyalaCommand = new RelayCommand(_ => Kopyala());
            DisServisGonderCommand = new RelayCommand(_ => DisServisGonder());
            ParcaEkleCommand = new RelayCommand(_ => ParcaEkle());
            ParcaSilCommand = new RelayCommand<Models.ServisParcaItemDto>(ParcaSil);

            // Listeleri yükle
            BayiListesi = new System.Collections.ObjectModel.ObservableCollection<string>();
            TekniksijenListesi = new System.Collections.ObjectModel.ObservableCollection<string>();
            ToptanciListesi = new System.Collections.ObjectModel.ObservableCollection<Models.ToptanciListeDto>();

            _ = YukleBayiListesiAsync();
            _ = YukluTekniksijenListesiAsync();
            _ = YukleToptanciListesiAsync();
            _ = YukleSubelerAsync();

            if (kayitId > 0)
            {
                CarregarKayit(kayitId);
            }
            else
            {
                _ = SiradakiNoYukleAsync();
            }
        }

        public async Task SiradakiNoYukleAsync()
        {
            if (_kayitId > 0) return;

            void SetNextId(int id)
            {
                if (id <= 0) return;
                if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
                {
                    Application.Current.Dispatcher.Invoke(() => SiradakiKayitId = id);
                }
                else
                {
                    SiradakiKayitId = id;
                }
            }

            try
            {
                // 1. API endpoint'ini dene
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.Timeout = TimeSpan.FromSeconds(3);
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var resp = await client.GetAsync($"{ApiConfig.Api}/kayitlicihazlar/siradaki-no");
                        if (resp.IsSuccessStatusCode)
                        {
                            var json = await resp.Content.ReadAsStringAsync();
                            var obj = JsonConvert.DeserializeObject<dynamic>(json);
                            if (obj?.NextId != null)
                            {
                                int id = (int)obj.NextId;
                                if (id > 0)
                                {
                                    SetNextId(id);
                                    return;
                                }
                            }
                        }
                    }
                }
                catch { }

                // API üzerinden sıradaki ID alındı; doğrudan SQL bağlantısı güvenlik nedeniyle kaldırıldı.
            }
            catch (Exception ex)
            {
                Console.WriteLine("Sıradaki no yükleme hatası: " + ex.Message);
            }
        }

        public async void CarregarKayit(int id)
        {
            _kayitId = id;
            OnPropertyChanged(nameof(KayitSilVisibility));
            OnPropertyChanged(nameof(KayitBaslik));
            OnPropertyChanged(nameof(KayitNoBadgeVisibility));
            OnPropertyChanged(nameof(AktifServisNo));
            _disServisSatirKaynagi = false;
            _disServisAdayKayitId = 0;
            YuklemeDevamEdiyor = true;
            await VerileriYukleAsync(id);
            YuklemeDevamEdiyor = false;
            DegisiklikVar = false;
        }

        public void DisServisSatirindanYukle(DataRowView row)
        {
            if (row == null)
                return;

            YuklemeDevamEdiyor = true;

            AdSoyad = GetRowString(row, "IsimSoyisim", "MusteriAdSoyad", "MusteriAdi");
            BayiAdi = GetRowString(row, "BayiAdi", "YetkiliBayi", "DisServisYeri");
            CepTelefonu = GetRowString(row, "CepTelefonu", "Telefon", "TelefonNo", "Gsm");
            EPosta = GetRowString(row, "EPosta", "Email", "Mail");
            CihazTuru = GetRowString(row, "CihazTuru", "UrunTuru", "Tur");
            Marka = GetRowString(row, "Marka");
            Model = GetRowString(row, "Model");
            ImeiNo = GetRowString(row, "IMEI", "ImeiNo", "SeriNo");
            EkBilgiler = GetRowString(row, "EkBilgiler", "Notlar", "Aciklama");
            SikayetAriza = GetRowString(row, "Ariza", "ArizaDetayi", "Sikayet");
            ServisDurumu = GetRowString(row, "ServisDurumu", "Durum");
            IlgiliTeknisyen = GetRowString(row, "ServisTeknisyen", "Teknisyen", "SorumluTeknisyen");

            _disServisSatirKaynagi = true;
            IsFromDisServis = true;
            _disServisAdayKayitId = GetRowInt(row, "ServisKayitID", "ServisKayitId", "CihazKayitID", "CihazKayitId", "KaynakKayitID", "KaynakKayitId", "KayitID", "KayitId", "ID");

            int bagliKayitId = GetRowInt(row, "ServisKayitID", "ServisKayitId", "CihazKayitID", "CihazKayitId", "KaynakKayitID", "KaynakKayitId");
            _kayitId = bagliKayitId > 0 ? bagliKayitId : 0;
            OnPropertyChanged(nameof(KayitSilVisibility));

            DegisiklikVar = false;
            YuklemeDevamEdiyor = false;
        }

        // JObject overload: PageDisServis.xaml.cs'den gelen API verisi için
        public void DisServisSatirindanYukle(Newtonsoft.Json.Linq.JObject row)
        {
            if (row == null)
                return;

            string GetStr(params string[] keys)
            {
                foreach (var k in keys)
                {
                    var t = row.GetValue(k, System.StringComparison.OrdinalIgnoreCase);
                    if (t != null && t.Type != Newtonsoft.Json.Linq.JTokenType.Null)
                        return t.ToString();
                }
                return "";
            }
            int GetInt(params string[] keys)
            {
                foreach (var k in keys)
                {
                    var t = row.GetValue(k, System.StringComparison.OrdinalIgnoreCase);
                    if (t != null && t.Type != Newtonsoft.Json.Linq.JTokenType.Null)
                        if (int.TryParse(t.ToString(), out int v)) return v;
                }
                return 0;
            }

            YuklemeDevamEdiyor = true;

            AdSoyad = GetStr("IsimSoyisim", "MusteriAdSoyad", "MusteriAdi");
            BayiAdi = GetStr("BayiAdi", "YetkiliBayi", "DisServisYeri");
            CepTelefonu = GetStr("CepTelefonu", "Telefon", "TelefonNo", "Gsm");
            EPosta = GetStr("EPosta", "Email", "Mail");
            CihazTuru = GetStr("CihazTuru", "UrunTuru", "Tur");
            Marka = GetStr("Marka");
            Model = GetStr("Model");
            ImeiNo = GetStr("IMEI", "ImeiNo", "SeriNo");
            EkBilgiler = GetStr("EkBilgiler", "Notlar", "Aciklama");
            SikayetAriza = GetStr("Ariza", "ArizaDetayi", "Sikayet");
            YapilanIslem = GetStr("YapilanIslem", "Islem", "TeknisyenTespiti");
            ServisDurumu = GetStr("ServisDurumu", "Durum");
            IlgiliTeknisyen = GetStr("ServisTeknisyen", "Teknisyen", "SorumluTeknisyen");

            _disServisSatirKaynagi = true;
            IsFromDisServis = true;
            _disServisAdayKayitId = GetInt("ServisKayitID", "ServisKayitId", "CihazKayitID", "CihazKayitId", "KaynakKayitID", "KaynakKayitId", "KayitID", "KayitId", "ID");

            int bagliKayitId = GetInt("ServisKayitID", "ServisKayitId", "CihazKayitID", "CihazKayitId", "KaynakKayitID", "KaynakKayitId");
            _kayitId = bagliKayitId > 0 ? bagliKayitId : 0;
            OnPropertyChanged(nameof(KayitSilVisibility));

            DegisiklikVar = false;
            YuklemeDevamEdiyor = false;
        }

        private async Task VerileriYukleAsync(int id)
        {
            YuklemeDevamEdiyor = true;
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/KayitliCihazlar/{id}");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var data = JsonConvert.DeserializeObject<KayitliCihazDto>(json);
                        if (data != null)
                        {
                            AdSoyad = data.IsimSoyisim ?? "";
                            BayiAdi = data.BayiAdi ?? "";
                            CepTelefonu = data.CepTelefonu ?? "";
                            Adres = data.Adres ?? "";
                            EPosta = data.EPosta ?? "";
                            CihazTuru = data.CihazTuru ?? "";
                            Marka = data.Marka ?? "";
                            Model = data.Model ?? "";
                            ImeiNo = data.IMEI ?? "";
                            EkBilgiler = data.EkBilgiler ?? "";
                            SikayetAriza = data.Ariza ?? "";
                            YapilanIslem = data.YapilanIslem ?? "";
                            FiyatBilgisi = data.FiyatBilgisi ?? "";
                            OdemeTuru = string.IsNullOrWhiteSpace(data.OdemeTuru) ? "Nakit" : data.OdemeTuru;
                            _ilkPesinOdenenTutar = 0;
                            if (data.SonOdemeTarihi.HasValue && data.SonOdemeTarihi.Value.Year > 2000)
                            {
                                SonOdemeTarihi = data.SonOdemeTarihi.Value;
                            }
                            if (IsVeresiye)
                            {
                                string srvNoCheck = $"SRV-{id:D6}";
                                var debtInfo = await VeresiyeService.GetDebtInfoByRefTagAsync(srvNoCheck);
                                if (!SonOdemeTarihi.HasValue || SonOdemeTarihi.Value.Year <= 2000)
                                {
                                    if (debtInfo.DueDate.HasValue)
                                    {
                                        SonOdemeTarihi = debtInfo.DueDate.Value;
                                    }
                                    else
                                    {
                                        var dbDueDate = await VeresiyeService.GetCihazSonOdemeTarihiAsync(id);
                                        if (dbDueDate.HasValue) SonOdemeTarihi = dbDueDate.Value;
                                    }
                                }

                                if (debtInfo.PaidAmount > 0)
                                {
                                    _ilkPesinOdenenTutar = debtInfo.PaidAmount;
                                    if (IsKismiOdeme)
                                    {
                                        PesinOdenenTutarText = debtInfo.PaidAmount.ToString("0.##");
                                    }
                                }
                            }
                            IlgiliTeknisyen = data.ServisTeknisyen ?? "";
                            ServisDurumu = data.ServisDurumu ?? "";

                            Yeni = data.Yeni;
                            Eski = data.Eski;
                            TamirGormus = data.TamirGormus;
                            Garantili = data.Garantili;
                            Garantisiz = data.Garantisiz;
                            ServisGarantili = data.ServisGarantili;
                            YedeklemeYapilsin = data.YedeklemeYapilsin;

                            if (data.BranchId.HasValue && data.BranchId.Value > 0)
                            {
                                SeciliSubeId = data.BranchId.Value;
                            }
                            else if (Class1.AktifSubeId > 0)
                            {
                                SeciliSubeId = Class1.AktifSubeId;
                            }

                            if (data.KayitTarihi != default(DateTime) && data.KayitTarihi.Year > 2000)
                            {
                                KayitTarihi = data.KayitTarihi.Date;
                                KayitSaati = data.KayitTarihi.ToString("HH:mm");
                            }

                            // Toptancı ve parça maliyet bilgilerini yükle
                            if (ToptanciListesi == null || ToptanciListesi.Count == 0)
                            {
                                await YukleToptanciListesiAsync();
                            }

                            ParcaListesi.Clear();
                            if (data.Parcalar != null && data.Parcalar.Count > 0)
                            {
                                foreach (var p in data.Parcalar)
                                {
                                    ParcaListesi.Add(new Models.ServisParcaItemDto
                                    {
                                        ID = p.ID,
                                        ToptanciID = p.ToptanciID,
                                        ToptanciAdi = p.ToptanciAdi ?? ToptanciListesi.FirstOrDefault(t => t.ID == p.ToptanciID)?.FirmaAdi ?? "Toptancı",
                                        ParcaAdi = p.ParcaAdi,
                                        Adet = p.Adet,
                                        BirimFiyati = p.BirimFiyati
                                    });
                                }
                            }
                            else if (data.ParcaBirimFiyati.GetValueOrDefault(0) > 0 || (data.ToptanciID.HasValue && data.ToptanciID.Value > 0) || !string.IsNullOrWhiteSpace(data.ParcaAdi))
                            {
                                int topId = (data.ToptanciID.HasValue && data.ToptanciID.Value > 0)
                                    ? data.ToptanciID.Value
                                    : (ToptanciListesi.FirstOrDefault()?.ID ?? 0);
                                string topAdi = ToptanciListesi.FirstOrDefault(t => t.ID == topId)?.FirmaAdi ?? "Toptancı";
                                string pAdi = !string.IsNullOrWhiteSpace(data.ParcaAdi) ? data.ParcaAdi : "Yedek Parça";
                                int pAdet = data.ParcaAdet.GetValueOrDefault(1) > 0 ? data.ParcaAdet.GetValueOrDefault(1) : 1;
                                decimal pFiyat = data.ParcaBirimFiyati.GetValueOrDefault(0);

                                if (pFiyat > 0 || (data.ToptanciID.HasValue && data.ToptanciID.Value > 0))
                                {
                                    ParcaListesi.Add(new Models.ServisParcaItemDto
                                    {
                                        ToptanciID = topId,
                                        ToptanciAdi = topAdi,
                                        ParcaAdi = pAdi,
                                        Adet = pAdet,
                                        BirimFiyati = pFiyat
                                    });
                                }
                            }

                            SeciliToptanci = null;
                            ParcaAdi = "";
                            ParcaAdet = 1;
                            ParcaBirimFiyati = 0;
                            ParcaBirimFiyatiMetin = "";

                            OnPropertyChanged(nameof(SeciliToptanci));
                            OnPropertyChanged(nameof(ParcaAdi));
                            OnPropertyChanged(nameof(ParcaAdet));
                            OnPropertyChanged(nameof(ParcaBirimFiyati));
                            OnPropertyChanged(nameof(ParcaBirimFiyatiMetin));
                            OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                            OnPropertyChanged(nameof(NetKarOzet));
                            OnPropertyChanged(nameof(NetKarGorunurluk));
                        }
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veri yükleme hatası: " + err);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veri yükleme hatası: " + ex.Message);
            }
            finally
            {
                YuklemeDevamEdiyor = false;
                DegisiklikVar = false;
            }
        }

        private async Task YukleBayiListesiAsync()
        {
            try
            {
                BayiListesi.Clear();
                _bayiHaritasi.Clear();

                bool yuklendi = false;

                // 1) API üzerinden Cariler listesini çek (Canlı sunucuda çalışan endpoint)
                if (!yuklendi)
                {
                    try
                    {
                        using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var response = await client.GetAsync($"{ApiConfig.Api}/Cariler");
                            if (response.IsSuccessStatusCode)
                            {
                                var json = await response.Content.ReadAsStringAsync();
                                var liste = JsonConvert.DeserializeObject<List<CariListeDto>>(json);
                                if (liste != null && liste.Count > 0)
                                {
                                    foreach (var c in liste)
                                    {
                                        var item = new BayiDetayDto
                                        {
                                            CariID = c.CariID,
                                            BayiAdi = c.BayiAdi?.Trim() ?? "",
                                            YetkiliAdSoyad = c.YetkiliAdSoyad?.Trim() ?? "",
                                            AdSoyadUnvan = c.AdSoyadUnvan?.Trim() ?? "",
                                            Telefon = c.Telefon?.Trim() ?? ""
                                        };
                                        EkleBayiHaritasina(item);
                                    }
                                    yuklendi = _bayiHaritasi.Count > 0;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("API Cariler yükleme: " + ex.Message);
                    }
                }

                // 3) API bayiler-detay endpoint'i (mevcutsa)
                if (!yuklendi)
                {
                    try
                    {
                        using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var response = await client.GetAsync($"{ApiConfig.Api}/Cariler/bayiler-detay");
                            if (response.IsSuccessStatusCode)
                            {
                                var json = await response.Content.ReadAsStringAsync();
                                var liste = JsonConvert.DeserializeObject<List<BayiDetayDto>>(json);
                                if (liste != null && liste.Count > 0)
                                {
                                    foreach (var item in liste)
                                    {
                                        EkleBayiHaritasina(item);
                                    }
                                    yuklendi = _bayiHaritasi.Count > 0;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("API bayiler-detay yükleme: " + ex.Message);
                    }
                }

                // 4) Son Çare: API bayiler (sadece isim listesi)
                if (BayiListesi.Count == 0)
                {
                    try
                    {
                        using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var response = await client.GetAsync($"{ApiConfig.Api}/Cariler/bayiler");
                            if (response.IsSuccessStatusCode)
                            {
                                var json = await response.Content.ReadAsStringAsync();
                                var liste = JsonConvert.DeserializeObject<List<string>>(json);
                                if (liste != null)
                                {
                                    foreach (var item in liste)
                                    {
                                        if (!string.IsNullOrWhiteSpace(item))
                                        {
                                            string s = item.Trim();
                                            Application.Current?.Dispatcher?.Invoke(() =>
                                            {
                                                if (!BayiListesi.Contains(s))
                                                    BayiListesi.Add(s);
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("API bayiler fallback: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Bayi listesi genel yükleme hatası: " + ex.Message);
            }
        }

        private void EkleBayiHaritasina(BayiDetayDto item)
        {
            if (item == null) return;

            string gorunenIsim = !string.IsNullOrWhiteSpace(item.BayiAdi) 
                ? item.BayiAdi.Trim() 
                : (!string.IsNullOrWhiteSpace(item.AdSoyadUnvan) ? item.AdSoyadUnvan.Trim() : item.YetkiliAdSoyad?.Trim());

            if (string.IsNullOrWhiteSpace(gorunenIsim)) return;

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                if (!BayiListesi.Contains(gorunenIsim))
                    BayiListesi.Add(gorunenIsim);
            });

            _bayiHaritasi[gorunenIsim] = item;
            if (!string.IsNullOrWhiteSpace(item.AdSoyadUnvan))
                _bayiHaritasi[item.AdSoyadUnvan.Trim()] = item;
            if (!string.IsNullOrWhiteSpace(item.BayiAdi))
                _bayiHaritasi[item.BayiAdi.Trim()] = item;
            if (!string.IsNullOrWhiteSpace(item.YetkiliAdSoyad))
                _bayiHaritasi[item.YetkiliAdSoyad.Trim()] = item;
        }

        private async void OtomatikBayiBilgileriniDoldur(string secilenBayi)
        {
            if (string.IsNullOrWhiteSpace(secilenBayi))
                return;

            string key = secilenBayi.Trim();
            BayiDetayDto detay = null;

            // 1) Hafızadaki haritada ara
            if (_bayiHaritasi != null && _bayiHaritasi.Count > 0)
            {
                if (!_bayiHaritasi.TryGetValue(key, out detay))
                {
                    detay = _bayiHaritasi.Values.FirstOrDefault(x =>
                        string.Equals(x.BayiAdi, key, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(x.AdSoyadUnvan, key, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(x.YetkiliAdSoyad, key, StringComparison.OrdinalIgnoreCase));
                }
            }

            // 2) Bulunamadıysa anlık doğrudan veritabanı veya API'den getir
            if (detay == null)
            {
                detay = await GetBayiDetayAsync(key);
                if (detay != null)
                {
                    EkleBayiHaritasina(detay);
                }
            }

            // 3) Bilgileri form alanlarına doldur
            if (detay != null)
            {
                string isim = !string.IsNullOrWhiteSpace(detay.YetkiliAdSoyad)
                    ? detay.YetkiliAdSoyad.Trim()
                    : (!string.IsNullOrWhiteSpace(detay.AdSoyadUnvan) ? detay.AdSoyadUnvan.Trim() : detay.BayiAdi?.Trim());

                if (!string.IsNullOrWhiteSpace(isim))
                {
                    AdSoyad = isim;
                }

                if (!string.IsNullOrWhiteSpace(detay.Telefon))
                {
                    TelefonFormatla(detay.Telefon);
                }

                // Email veya Adres eksikse ve CariID varsa, tam detayını API'den tamamla
                if ((string.IsNullOrWhiteSpace(detay.Email) || string.IsNullOrWhiteSpace(detay.Adres)) && detay.CariID > 0)
                {
                    await TamamlaBayiDetayAsync(detay);
                }

                if (!string.IsNullOrWhiteSpace(detay.Email))
                {
                    EPosta = detay.Email.Trim();
                }

                if (!string.IsNullOrWhiteSpace(detay.Adres))
                {
                    Adres = detay.Adres.Trim();
                }
            }
        }

        private async Task<BayiDetayDto> GetBayiDetayAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            // API üzerinden ara
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Cariler?arama={Uri.EscapeDataString(name)}");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var liste = JsonConvert.DeserializeObject<List<CariListeDto>>(json);
                        var match = liste?.FirstOrDefault(x =>
                            string.Equals(x.BayiAdi, name, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(x.AdSoyadUnvan, name, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(x.YetkiliAdSoyad, name, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                        {
                            return new BayiDetayDto
                            {
                                CariID = match.CariID,
                                BayiAdi = match.BayiAdi?.Trim() ?? "",
                                YetkiliAdSoyad = match.YetkiliAdSoyad?.Trim() ?? "",
                                AdSoyadUnvan = match.AdSoyadUnvan?.Trim() ?? "",
                                Telefon = match.Telefon?.Trim() ?? ""
                            };
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        private async Task TamamlaBayiDetayAsync(BayiDetayDto detay)
        {
            if (detay == null || detay.CariID <= 0) return;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Cariler/{detay.CariID}");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var cariDetay = JsonConvert.DeserializeObject<CariDetayDto>(json);
                        if (cariDetay != null)
                        {
                            if (string.IsNullOrWhiteSpace(detay.Email) && !string.IsNullOrWhiteSpace(cariDetay.Email))
                                detay.Email = cariDetay.Email;
                            if (string.IsNullOrWhiteSpace(detay.Adres) && !string.IsNullOrWhiteSpace(cariDetay.Adres))
                                detay.Adres = cariDetay.Adres;
                            if (string.IsNullOrWhiteSpace(detay.YetkiliAdSoyad) && !string.IsNullOrWhiteSpace(cariDetay.YetkiliAdSoyad))
                                detay.YetkiliAdSoyad = cariDetay.YetkiliAdSoyad;
                            if (string.IsNullOrWhiteSpace(detay.Telefon) && !string.IsNullOrWhiteSpace(cariDetay.Telefon))
                                detay.Telefon = cariDetay.Telefon;
                        }
                    }
                }
            }
            catch { }
        }

        private async Task YukluTekniksijenListesiAsync()
        {
            try
            {
                TekniksijenListesi.Clear();
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Users/teknisyenler");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var liste = JsonConvert.DeserializeObject<List<string>>(json);
                        if (liste != null)
                        {
                            foreach (var item in liste)
                            {
                                if (!string.IsNullOrWhiteSpace(item))
                                    TekniksijenListesi.Add(item);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Teknisyen listesi yükleme hatası: " + ex.Message);
            }
        }

        private async Task YukleToptanciListesiAsync()
        {
            try
            {
                ToptanciListesi.Clear();
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync($"{ApiConfig.Api}/Toptanci/liste");
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var liste = JsonConvert.DeserializeObject<List<Models.ToptanciListeDto>>(json);
                        if (liste != null)
                        {
                            foreach (var item in liste)
                                ToptanciListesi.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Toptancı listesi yükleme hatası: " + ex.Message);
            }
        }

        private async void KayitSil()
        {
            if (_kayitId <= 0) return;

            var result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Seçili servis kaydını (Kayıt No: {_kayitId}) silmek istediğinize emin misiniz?",
                "Kayıt Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        var response = await client.DeleteAsync($"{ApiConfig.Api}/kayitlicihazlar/{_kayitId}");

                        if (response.IsSuccessStatusCode)
                        {
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt başarıyla silindi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                            GeriDon(); // Silindikten sonra detay penceresini kapat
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

        private static int ParseCreatedKayitId(string resJson)
        {
            if (string.IsNullOrWhiteSpace(resJson)) return 0;
            string trimmed = resJson.Trim();
            if (int.TryParse(trimmed, out int plainId) && plainId > 0)
                return plainId;

            try
            {
                var token = Newtonsoft.Json.Linq.JToken.Parse(trimmed);
                if (token is Newtonsoft.Json.Linq.JObject obj)
                {
                    foreach (var key in new[] { "ID", "Id", "id", "kayitId", "KayitId" })
                    {
                        var val = obj.GetValue(key, StringComparison.OrdinalIgnoreCase);
                        if (val != null && int.TryParse(val.ToString(), out int parsed) && parsed > 0)
                            return parsed;
                    }
                    var dataTok = obj.GetValue("data", StringComparison.OrdinalIgnoreCase) as Newtonsoft.Json.Linq.JObject;
                    if (dataTok != null)
                    {
                        foreach (var key in new[] { "ID", "Id", "id" })
                        {
                            var val = dataTok.GetValue(key, StringComparison.OrdinalIgnoreCase);
                            if (val != null && int.TryParse(val.ToString(), out int parsed) && parsed > 0)
                                return parsed;
                        }
                    }
                }
            }
            catch { }
            return 0;
        }

        private async void Kaydet()
        {
            if (IsSaving) return;
            IsSaving = true;
            try
            {
                // 0. Zorunlu alan kontrolü
                string cleanAdSoyad = (AdSoyad == "Ad Soyad*" || string.IsNullOrWhiteSpace(AdSoyad)) ? "" : AdSoyad.Trim();
                string cleanTelefon = (CepTelefonu == "Cep Telefonu*" || string.IsNullOrWhiteSpace(CepTelefonu)) ? "" : CepTelefonu.Trim();
                string cleanMarka = (Marka == "Marka*" || string.IsNullOrWhiteSpace(Marka)) ? "" : Marka.Trim();
                string cleanModel = (Model == "Model*" || string.IsNullOrWhiteSpace(Model)) ? "" : Model.Trim();
                string cleanAriza = (SikayetAriza == "Şikayet/Arıza*" || string.IsNullOrWhiteSpace(SikayetAriza)) ? "" : SikayetAriza.Trim();

                var eksikler = new List<string>();
                if (string.IsNullOrWhiteSpace(cleanAdSoyad)) eksikler.Add("Ad Soyad");
                if (string.IsNullOrWhiteSpace(cleanTelefon)) eksikler.Add("Cep Telefonu");
                if (string.IsNullOrWhiteSpace(cleanMarka)) eksikler.Add("Marka");
                if (string.IsNullOrWhiteSpace(cleanModel)) eksikler.Add("Model");
                if (string.IsNullOrWhiteSpace(cleanAriza)) eksikler.Add("Şikayet / Arıza");

                if (eksikler.Count > 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        "Lütfen zorunlu (*) alanları doldurun:\n- " + string.Join("\n- ", eksikler),
                        "Eksik Bilgi",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // 1. Yazılan birim fiyat metnini parse et
                if (ParcaBirimFiyati <= 0 && PriceParser.TryParse(ParcaBirimFiyatiMetin, out decimal parsedPbf))
                {
                    ParcaBirimFiyati = parsedPbf;
                }

                // 2. Kullanıcı maliyeti girip "+ Parça Ekle" butonuna basmadıysa veya sonradan maliyet girdiyse otomatik ekle/güncelle
                if (ParcaBirimFiyati > 0)
                {
                    if (ParcaListesi.Count == 1 && ParcaListesi[0].BirimFiyati <= 0)
                    {
                        // Önceden 0 maliyetli tek parça varsa birim fiyatını güncelle
                        ParcaListesi[0].BirimFiyati = ParcaBirimFiyati;
                        if (SeciliToptanci != null)
                        {
                            ParcaListesi[0].ToptanciID = SeciliToptanci.ID;
                            ParcaListesi[0].ToptanciAdi = SeciliToptanci.FirmaAdi;
                        }
                        if (!string.IsNullOrWhiteSpace(ParcaAdi))
                        {
                            ParcaListesi[0].ParcaAdi = ParcaAdi.Trim();
                        }
                    }
                    else
                    {
                        var top = SeciliToptanci ?? ToptanciListesi?.FirstOrDefault();
                        int topId = top?.ID ?? 0;
                        string topAdi = top?.FirmaAdi ?? "Toptancı";
                        string pAdi = !string.IsNullOrWhiteSpace(ParcaAdi) ? ParcaAdi.Trim() : "Yedek Parça";
                        int pAdet = ParcaAdet > 0 ? ParcaAdet : 1;

                        ParcaListesi.Add(new Models.ServisParcaItemDto
                        {
                            ToptanciID = topId,
                            ToptanciAdi = topAdi,
                            ParcaAdi = pAdi,
                            Adet = pAdet,
                            BirimFiyati = ParcaBirimFiyati
                        });
                    }

                    ParcaAdi = "";
                    ParcaAdet = 1;
                    ParcaBirimFiyati = 0;
                    ParcaBirimFiyatiMetin = "";
                    OnPropertyChanged(nameof(SeciliToptanci));
                    OnPropertyChanged(nameof(ParcaAdi));
                    OnPropertyChanged(nameof(ParcaAdet));
                    OnPropertyChanged(nameof(ParcaBirimFiyati));
                    OnPropertyChanged(nameof(ParcaBirimFiyatiMetin));
                    OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                    OnPropertyChanged(nameof(NetKarOzet));
                    OnPropertyChanged(nameof(NetKarGorunurluk));
                }

                // 3. Fiyat ve Maliyet Kontrolü & Teslim Edildi Uyarısı
                decimal toplamMaliyetDolar = ParcaListesi.Sum(x => x.Adet * x.BirimFiyati);
                decimal servisFiyati = 0;
                if (!string.IsNullOrWhiteSpace(FiyatBilgisi))
                {
                    PriceParser.TryParse(FiyatBilgisi, out servisFiyati);
                }

                if (string.Equals(OdemeTuru, "Kısmi Ödeme", StringComparison.OrdinalIgnoreCase) && servisFiyati > 0)
                {
                    PriceParser.TryParse(PesinOdenenTutarText, out decimal pesinKontrol);
                    if (pesinKontrol >= servisFiyati)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Kısmi ödemede şimdi ödenen tutar toplam servis ücretinden küçük olmalıdır.",
                            "Geçersiz Tutar",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }
                }

                bool isTeslimEdildi = !string.IsNullOrWhiteSpace(ServisDurumu) &&
                                      ServisDurumu.IndexOf("Teslim", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isTeslimEdildi)
                {
                    if (servisFiyati <= 0 && toplamMaliyetDolar <= 0)
                    {
                        var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "⚠️ Cihaz durumu 'Teslim Edildi' olarak seçilmiş ancak hem FİYAT hem de PARÇA MALİYETİ girilmemiş!\n\nKasa ve kâr hesaplamalarının doğru olması için fiyat ve maliyet girilmesi önerilir.\n\nYine de bu şekilde kaydetmek istiyor musunuz?",
                            "Eksik Fiyat ve Maliyet Uyarısı",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);
                        if (confirm != MessageBoxResult.Yes) return;
                    }
                    else if (servisFiyati <= 0)
                    {
                        var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "⚠️ Cihaz durumu 'Teslim Edildi' olarak seçilmiş ancak FİYAT (servis ücreti) girilmemiş veya 0 TL!\n\nYine de bu şekilde kaydetmek istiyor musunuz?",
                            "Eksik Fiyat Uyarısı",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);
                        if (confirm != MessageBoxResult.Yes) return;
                    }
                    else if (toplamMaliyetDolar <= 0)
                    {
                        var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "⚠️ Cihaz durumu 'Teslim Edildi' olarak seçilmiş ancak PARÇA MALİYETİ ($) girilmemiş!\n\nParça maliyeti girilmediğinde bu servis için maliyet 0 TL hesaplanacak ve net kâr yanlış görünecektir.\n\nMaliyeti yazmayı unuttuysanız 'Hayır' diyerek maliyet tutarını girebilirsiniz.\n\nYine de maliyetsiz olarak kaydetmek istiyor musunuz?",
                            "Eksik Maliyet Uyarısı",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);
                        if (confirm != MessageBoxResult.Yes) return;
                    }
                }

                if ((!SeciliSubeId.HasValue || SeciliSubeId.Value <= 0) && (Subeler == null || Subeler.Count == 0))
                {
                    await YukleSubelerAsync();
                }

                DateTime sonKayitTarihi = KayitTarihi.Date;
                if (TimeSpan.TryParse(KayitSaati, out TimeSpan ts))
                {
                    sonKayitTarihi = sonKayitTarihi.Add(ts);
                }
                else
                {
                    sonKayitTarihi = sonKayitTarihi.Add(DateTime.Now.TimeOfDay);
                }

                var dto = new CreateKayitliCihazDto
                {
                    KayitTarihi = sonKayitTarihi,
                    BayiAdi = (BayiAdi == "Bayi Adı" || string.IsNullOrWhiteSpace(BayiAdi)) ? null : BayiAdi,
                    IsimSoyisim = cleanAdSoyad,
                    CepTelefonu = cleanTelefon,
                    Adres = (Adres == "Adres" || string.IsNullOrWhiteSpace(Adres)) ? null : Adres,
                    EPosta = (EPosta == "E-Posta" || string.IsNullOrWhiteSpace(EPosta)) ? null : EPosta,
                    ServisTeknisyen = (IlgiliTeknisyen == "İlgili Teknisyen" || string.IsNullOrWhiteSpace(IlgiliTeknisyen)) ? null : IlgiliTeknisyen,
                    ServisDurumu = string.IsNullOrWhiteSpace(ServisDurumu) ? "Kabul Edildi" : ServisDurumu,
                    TeslimTarihi = isTeslimEdildi ? DateTime.Now : (DateTime?)null,
                    CihazTuru = (CihazTuru == "Cihaz Türü*" || string.IsNullOrWhiteSpace(CihazTuru)) ? "Cep Telefonu" : CihazTuru.Trim(),
                    Marka = cleanMarka,
                    Model = cleanModel,
                    IMEI = (ImeiNo == "IMEI No" || string.IsNullOrWhiteSpace(ImeiNo)) ? null : ImeiNo,
                    EkBilgiler = (EkBilgiler == "Ek Bilgiler" || string.IsNullOrWhiteSpace(EkBilgiler)) ? null : EkBilgiler,
                    Ariza = cleanAriza,
                    YapilanIslem = YapilanIslem,
                    FiyatBilgisi = (FiyatBilgisi == "Fiyat Bilgisi" || string.IsNullOrWhiteSpace(FiyatBilgisi)) ? null : FiyatBilgisi,
                    OdemeTuru = string.IsNullOrWhiteSpace(OdemeTuru) ? "Nakit" : OdemeTuru,
                    SonOdemeTarihi = IsVeresiye ? SonOdemeTarihi : null,
                    Yeni = Yeni,
                    Eski = Eski,
                    TamirGormus = TamirGormus,
                    Garantili = Garantili,
                    Garantisiz = Garantisiz,
                    ServisGarantili = ServisGarantili,
                    YedeklemeYapilsin = YedeklemeYapilsin,
                    // Toptancı & Parça (ParcaListesi'nden beslenir)
                    ToptanciID = ParcaListesi.Count > 0 ? ParcaListesi[0].ToptanciID : (SeciliToptanci != null ? SeciliToptanci.ID : 0),
                    ParcaAdi = ParcaListesi.Count > 0 ? string.Join(", ", ParcaListesi.Select(x => x.ParcaAdi)) : (ParcaAdi ?? ""),
                    ParcaAdet = ParcaListesi.Count > 0 ? ParcaListesi.Sum(x => x.Adet) : (ParcaAdet > 0 ? ParcaAdet : 1),
                    ParcaBirimFiyati = ParcaListesi.Count > 0 ? ParcaListesi.Sum(x => x.Adet * x.BirimFiyati) : ParcaBirimFiyati,
                    Parcalar = ParcaListesi.ToList(),
                    BranchId = (SeciliSubeId.HasValue && SeciliSubeId.Value > 0)
                        ? SeciliSubeId.Value
                        : (Class1.AktifSubeId > 0 ? Class1.AktifSubeId : (Subeler?.FirstOrDefault(x => x.IsMerkez)?.BranchId ?? Subeler?.FirstOrDefault()?.BranchId))
                };

                bool isUpdate = _kayitId > 0;
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");

                    if (isUpdate)
                    {
                        var response = await client.PutAsync($"{ApiConfig.Api}/KayitliCihazlar/{_kayitId}", content);
                        if (!response.IsSuccessStatusCode)
                        {
                            var err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Güncelleme başarısız: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }
                    else
                    {
                        var response = await client.PostAsync($"{ApiConfig.Api}/KayitliCihazlar", content);
                        if (!response.IsSuccessStatusCode)
                        {
                            var err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Kayıt oluşturulamadı: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        var resJson = await response.Content.ReadAsStringAsync();
                        int newId = ParseCreatedKayitId(resJson);
                        if (newId > 0)
                        {
                            _kayitId = newId;
                            OnPropertyChanged(nameof(KayitBaslik));
                            OnPropertyChanged(nameof(KayitNoBadgeVisibility));
                            OnPropertyChanged(nameof(AktifServisNo));
                            OnPropertyChanged(nameof(KayitSilVisibility));
                        }
                    }
                }

                // ── GÜNLÜK KASA ENTEGRASYONU ──
                if (_kayitId > 0)
                {
                    try
                    {
                        await KasaDataService.EnsureServiceKasaSyncAsync(_kayitId, dto);
                    }
                    catch { }
                }

                // ── VERESİYE DEFTERİ ENTEGRASYONU ──
                string kismiBilgi = null;
                if (_kayitId > 0)
                {
                    string srvNo = $"SRV-{_kayitId:D6}";
                    if (string.Equals(dto.OdemeTuru, "Veresiye", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(dto.OdemeTuru, "Kısmi Ödeme", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            decimal servisUcreti = 0;
                            if (!string.IsNullOrWhiteSpace(dto.FiyatBilgisi))
                            {
                                PriceParser.TryParse(dto.FiyatBilgisi, out servisUcreti);
                            }

                            if (servisUcreti > 0 && !string.IsNullOrWhiteSpace(dto.IsimSoyisim))
                            {
                                int custId = await VeresiyeService.GetOrCreateCustomerByNamePhoneAsync(dto.IsimSoyisim, dto.CepTelefonu);
                                if (custId > 0)
                                {
                                    string aciklama = $"Servis Borcu: {srvNo} ({dto.Marka} {dto.Model} - {dto.Ariza})";
                                    await VeresiyeService.AddOrUpdateVeresiyeBorcByRefAsync(custId, servisUcreti, aciklama, srvNo, dueDate: SonOdemeTarihi);
                                    await VeresiyeService.UpdateCihazSonOdemeTarihiAsync(_kayitId, SonOdemeTarihi);

                                    if (string.Equals(dto.OdemeTuru, "Kısmi Ödeme", StringComparison.OrdinalIgnoreCase))
                                    {
                                        PriceParser.TryParse(PesinOdenenTutarText, out decimal pesinTutar);
                                        if (pesinTutar > _ilkPesinOdenenTutar && pesinTutar < servisUcreti)
                                        {
                                            decimal eklenecekTahsilat = pesinTutar - _ilkPesinOdenenTutar;
                                            await VeresiyeService.TahsilatByRefAsync(srvNo, eklenecekTahsilat, PesinOdemeYontemi, SonOdemeTarihi);
                                            _ilkPesinOdenenTutar = pesinTutar;
                                            decimal kalanBorc = servisUcreti - pesinTutar;
                                            string vadeBilgi = SonOdemeTarihi.HasValue ? $"\n• Kalan Ödeme Tarihi: {SonOdemeTarihi.Value:dd.MM.yyyy}" : "";
                                            kismiBilgi = $"✅ Kısmi ödeme kaydedildi.\n\n• Toplam Tutar: {servisUcreti:N2} ₺\n• Peşin Alınan ({PesinOdemeYontemi}): {eklenecekTahsilat:N2} ₺\n• Toplam Ödenen: {pesinTutar:N2} ₺\n• Kalan Borç: {kalanBorc:N2} ₺{vadeBilgi}";
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception vEx)
                        {
                            Console.WriteLine("Veresiye defteri servis borç kaydetme hatası: " + vEx.Message);
                        }
                    }
                    else
                    {
                        try
                        {
                            await VeresiyeService.RemoveVeresiyeBorcByRefAsync(srvNo);
                            await VeresiyeService.UpdateCihazSonOdemeTarihiAsync(_kayitId, null);
                        }
                        catch { }
                    }
                }

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    isUpdate ? "✅ Kayıt başarıyla güncellendi!" : "✅ Yeni kayıt başarıyla eklendi!",
                    "Başarılı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                if (!string.IsNullOrEmpty(kismiBilgi))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        kismiBilgi,
                        "Kısmi Ödeme Kaydedildi",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }

                // ── MÜŞTERİ BİLDİRİMİ (WHATSAPP / SMS) ──
                if (_kayitId > 0 && !string.IsNullOrWhiteSpace(dto.CepTelefonu))
                {
                    if (dto.ServisDurumu == "Fiyat Onayı Bekliyor" || dto.ServisDurumu == "Fiyat Teklifi Verildi")
                    {
                        MusteriyeBildir();
                    }
                    else if (dto.ServisDurumu == "Tamamlandı" || dto.ServisDurumu == "Teslim Edildi")
                    {
                        var bildirimSonuc = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            $"Cihaz servis durumu '{dto.ServisDurumu}' olarak kaydedildi.\n\nMüşteriye WhatsApp veya SMS ile durum bildirimi göndermek ister misiniz?",
                            "Müşteri Bilgilendirmesi",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (bildirimSonuc == MessageBoxResult.Yes)
                        {
                            MusteriyeBildir();
                        }
                    }
                }

                DegisiklikVar = false;
                _disServisSatirKaynagi = false;
                _disServisAdayKayitId = 0;

                foreach (Window window in Application.Current.Windows)
                {
                    if (window is Window3 window3)
                    {
                        window3.GoBackFrom<PageKayitOlustur>();
                        if (window3.OverlayHost?.CurrentPage is Page5 p5)
                        {
                            p5.ViewModel?.VerileriYukle();
                        }
                        window3.RefreshKasaIfActive();
                        break;
                    }
                    else if (window is Window5 window5)
                    {
                        window5.VerileriYukle();
                        window5.HideOverlay();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"❌ HATA:\n\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsSaving = false;
            }
        }

        private void ParcaEkle()
        {
            if (SeciliToptanci == null)
            {
                if (ToptanciListesi != null && ToptanciListesi.Count > 0)
                {
                    SeciliToptanci = ToptanciListesi.FirstOrDefault();
                }
            }

            if (string.IsNullOrWhiteSpace(ParcaAdi))
            {
                ParcaAdi = "Yedek Parça";
            }

            if (ParcaAdet <= 0)
            {
                ParcaAdet = 1;
            }

            if (ParcaBirimFiyati <= 0 && PriceParser.TryParse(ParcaBirimFiyatiMetin, out decimal pbf))
            {
                ParcaBirimFiyati = pbf;
            }

            if (ParcaBirimFiyati <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen parçanın dolar birim fiyatını ($) girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ParcaListesi.Add(new Models.ServisParcaItemDto
            {
                ToptanciID = SeciliToptanci?.ID ?? 0,
                ToptanciAdi = SeciliToptanci?.FirmaAdi ?? "Toptancı",
                ParcaAdi = ParcaAdi.Trim(),
                Adet = ParcaAdet,
                BirimFiyati = ParcaBirimFiyati
            });

            ParcaAdi = "";
            ParcaAdet = 1;
            ParcaBirimFiyatiMetin = "";
            ParcaBirimFiyati = 0;

            OnPropertyChanged(nameof(SeciliToptanci));
            OnPropertyChanged(nameof(ParcaAdi));
            OnPropertyChanged(nameof(ParcaAdet));
            OnPropertyChanged(nameof(ParcaBirimFiyati));
            OnPropertyChanged(nameof(ParcaBirimFiyatiMetin));
            OnPropertyChanged(nameof(ToplamParcaMaliyeti));
            OnPropertyChanged(nameof(NetKarOzet));
            OnPropertyChanged(nameof(NetKarGorunurluk));
            if (!YuklemeDevamEdiyor) DegisiklikVar = true;
        }

        private void ParcaSil(Models.ServisParcaItemDto item)
        {
            if (item != null && ParcaListesi.Contains(item))
            {
                ParcaListesi.Remove(item);
                OnPropertyChanged(nameof(ToplamParcaMaliyeti));
                OnPropertyChanged(nameof(NetKarOzet));
                OnPropertyChanged(nameof(NetKarGorunurluk));
                if (!YuklemeDevamEdiyor) DegisiklikVar = true;
            }
        }

        private void GeriDon()
        {
            if (DegisiklikVar)
            {
                var sonuc = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Kaydedilmemiş değişiklikler var. Geri dönmek istiyor musunuz?",
                    "Uyarı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (sonuc == MessageBoxResult.No)
                    return;
            }

            DegisiklikVar = false;

            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 window3)
                {
                    window3.GoBackFrom<PageKayitOlustur>();
                    if (window3.OverlayHost?.CurrentPage is Page5 p5)
                    {
                        p5.ViewModel?.VerileriYukle();
                    }
                    break;
                }
                else if (window is Window5 window5)
                {
                    window5.HideOverlay();
                    break;
                }
            }
        }

        private void ImeiSorgula()
        {
            if (ImeiNo.Length < 15 || ImeiNo == "IMEI No")
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geçerli bir IMEI girin!");
                return;
            }
            System.Windows.Clipboard.SetText(ImeiNo);
            Process.Start(new ProcessStartInfo { FileName = "https://www.turkiye.gov.tr/imei-sorgulama", UseShellExecute = true });
        }

        private void ServisDurumuChanged(string durum)
        {
            ServisDurumu = durum;
        }

        private void TelefonFormatla(string telefon)
        {
            if (telefon == "Cep Telefonu*") return;

            string raw = new string(telefon.Where(char.IsDigit).ToArray());

            if (raw.Length > 11) raw = raw.Substring(0, 11);
            if (!raw.StartsWith("0") && raw.Length > 0) raw = "0" + raw;

            string formatted = raw;
            if (raw.Length > 4) formatted = $"({raw.Substring(0, 4)}) {raw.Substring(4)}";
            if (raw.Length > 7) formatted = $"({raw.Substring(0, 4)}) {raw.Substring(4, 3)} {raw.Substring(7)}";
            if (raw.Length > 9) formatted = $"({raw.Substring(0, 4)}) {raw.Substring(4, 3)} {raw.Substring(7, 2)} {raw.Substring(9)}";

            CepTelefonu = formatted;
        }

        private void MusteriSec()
        {
            try
            {
                var dlg = new MusteriSecimWindow(AdSoyad);
                var activeWindow = Application.Current?.Windows?.OfType<Window>()?.FirstOrDefault(w => w.IsActive)
                                   ?? Application.Current?.MainWindow;
                if (activeWindow != null && dlg != activeWindow)
                {
                    dlg.Owner = activeWindow;
                }

                bool? res = dlg.ShowDialog();
                if (res == true && dlg.SecilenMusteri != null)
                {
                    var m = dlg.SecilenMusteri;

                    if (!string.IsNullOrWhiteSpace(m.AdSoyad))
                    {
                        AdSoyad = m.AdSoyad.Trim();
                    }

                    if (!string.IsNullOrWhiteSpace(m.Telefon))
                    {
                        TelefonFormatla(m.Telefon);
                    }

                    if (!string.IsNullOrWhiteSpace(m.BayiAdi))
                    {
                        string bAdi = m.BayiAdi.Trim();
                        if (BayiListesi != null && !BayiListesi.Contains(bAdi))
                        {
                            BayiListesi.Add(bAdi);
                        }
                        BayiAdi = bAdi;
                    }

                    if (!string.IsNullOrWhiteSpace(m.Email))
                    {
                        EPosta = m.Email.Trim();
                    }

                    if (!string.IsNullOrWhiteSpace(m.Adres))
                    {
                        Adres = m.Adres.Trim();
                    }

                    DegisiklikVar = true;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri arama penceresi açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void FisiYazdir()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AdSoyad) || string.IsNullOrWhiteSpace(Marka) || string.IsNullOrWhiteSpace(Model))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri adı, marka ve model bilgileri zorunludur!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_kayitId <= 0 && _siradakiKayitId <= 0)
                {
                    await SiradakiNoYukleAsync();
                }

                DateTime fisiKayitTarihi = KayitTarihi.Date;
                if (TimeSpan.TryParse(KayitSaati, out TimeSpan ts))
                {
                    fisiKayitTarihi = fisiKayitTarihi.Add(ts);
                }
                else
                {
                    fisiKayitTarihi = fisiKayitTarihi.Add(DateTime.Now.TimeOfDay);
                }

                int etkiliKayitId = _kayitId > 0 ? _kayitId : _siradakiKayitId;

                var fisiData = new alpsoftservistakip.Models.ServisKayitFisiData
                {
                    KayitID = etkiliKayitId,
                    KayitTarihi = fisiKayitTarihi,
                    IsimSoyisim = AdSoyad,
                    CepTelefonu = CepTelefonu,
                    BayiAdi = BayiAdi,
                    Marka = Marka,
                    Model = Model,
                    Ariza = SikayetAriza,
                    YapilanIslem = YapilanIslem,
                    ImeiNo = ImeiNo,
                    ServisDurumu = ServisDurumu,
                    IlgiliTeknisyen = IlgiliTeknisyen,
                    EkBilgiler = EkBilgiler,
                    FiyatBilgisi = FiyatBilgisi
                };

                var fisi = new alpsoftservistakip.Controls.ServisKayitFisi()
                {
                    DataContext = fisiData
                };

                Services.WpfPrintService.ShowPrintPreview(fisi, "SERVIS_KAYIT_FISI", "SERVIS KAYIT FİŞİ ÖNİZLEMESİ");
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Fiş yazdırma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void EtiketiYazdir()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AdSoyad) || string.IsNullOrWhiteSpace(Marka) || string.IsNullOrWhiteSpace(Model))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri adı, marka ve model bilgileri zorunludur!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_kayitId <= 0 && _siradakiKayitId <= 0)
                {
                    await SiradakiNoYukleAsync();
                }

                DateTime fisiKayitTarihi = KayitTarihi.Date;
                if (TimeSpan.TryParse(KayitSaati, out TimeSpan ts))
                {
                    fisiKayitTarihi = fisiKayitTarihi.Add(ts);
                }
                else
                {
                    fisiKayitTarihi = fisiKayitTarihi.Add(DateTime.Now.TimeOfDay);
                }

                int etkiliKayitId = _kayitId > 0 ? _kayitId : _siradakiKayitId;
                string srvNo = etkiliKayitId > 0 ? $"SRV-{etkiliKayitId:D6}" : "SRV-000001";

                var model = new Models.CihazEtiketiModel
                {
                    ServisNo = srvNo,
                    MusteriAdi = AdSoyad,
                    Telefon = CepTelefonu,
                    Marka = Marka,
                    Model = Model,
                    Ariza = SikayetAriza,
                    CihazSifresi = EkBilgiler,
                    KayitTarihi = fisiKayitTarihi,
                    FirmaAdi = Services.NotificationService.GetGecerliFirmaAdi()
                };

                var win = new WindowCihazEtiketYazdir(model)
                {
                    Owner = Application.Current.MainWindow
                };
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Etiket yazdırma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MusteriyeBildir()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CepTelefonu))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteriye bildirim gönderebilmek için bir cep telefonu numarası girilmelidir.", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int etkiliKayitId = _kayitId > 0 ? _kayitId : _siradakiKayitId;

                var ctx = new Services.NotificationContext
                {
                    KayitId = etkiliKayitId,
                    MusteriAdi = AdSoyad ?? "",
                    Telefon = CepTelefonu ?? "",
                    Cihaz = $"{Marka} {Model}".Trim(),
                    ServisNo = etkiliKayitId > 0 ? $"SRV-{etkiliKayitId:D6}" : "",
                    Ariza = SikayetAriza ?? "",
                    YapilanIslem = YapilanIslem ?? "",
                    Tutar = (FiyatBilgisi == "Fiyat Bilgisi" ? "" : FiyatBilgisi) ?? "",
                    Durum = ServisDurumu ?? ""
                };

                Services.NotificationTemplateType initialTemplate = Services.NotificationTemplateType.Tamamlandi;
                if (ServisDurumu == "Kabul Edildi") initialTemplate = Services.NotificationTemplateType.Kabul;
                else if (ServisDurumu == "İşlemde" || ServisDurumu == "Fiyat Onayı Bekliyor" || ServisDurumu == "Fiyat Teklifi Verildi") initialTemplate = Services.NotificationTemplateType.FiyatOnay;
                else if (ServisDurumu == "Teslim Edildi") initialTemplate = Services.NotificationTemplateType.TeslimEdildi;

                var wnd = new MusteriBildirimWindow(ctx, initialTemplate);
                wnd.OnFiyatOnaySent = (yeniTutar) =>
                {
                    ServisDurumu = "Fiyat Onayı Bekliyor";
                    if (!string.IsNullOrWhiteSpace(yeniTutar))
                    {
                        FiyatBilgisi = yeniTutar;
                    }
                };
                wnd.Owner = Application.Current.MainWindow;
                wnd.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bildirim penceresi açılırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Kopyala()
        {
            try
            {
                string metin = $"AD: {AdSoyad}\n" +
                               $"TELEFON: {CepTelefonu}\n" +
                               $"BAYİ: {BayiAdi}\n" +
                               $"CİHAZ: {Marka} {Model}\n" +
                               $"ARIZA: {SikayetAriza}\n" +
                               $"IMEI: {ImeiNo}";

                System.Windows.Clipboard.SetText(metin);
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bilgiler panonuza kopyalandı!", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kopyalama hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisServisGonder()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AdSoyad) || string.IsNullOrWhiteSpace(Marka) || 
                    string.IsNullOrWhiteSpace(Model) || string.IsNullOrWhiteSpace(SikayetAriza))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen zorunlu alanları doldurunuz:\n- Ad Soyadı\n- Marka\n- Model\n- Arıza Detayı", 
                        "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_kayitId <= 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce cihaz kaydını 'KAYDET' butonu ile kaydediniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                GoruntuDısServisGonderDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Dış servis gönderme hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GoruntuDısServisGonderDialog()
        {
            var popup = new DisServisPopup();
            if (Application.Current != null && Application.Current.MainWindow != null)
            {
                popup.Owner = Application.Current.MainWindow;
            }
            if (popup.ShowDialog() == true)
            {
                TaşıDısServisKayıtlarına(popup.DisServisYeri, popup.IlgiliKisi);
            }
        }

        private async void TaşıDısServisKayıtlarına(string disServisYeri, string ilgiliKisi)
        {
            try
            {
                if (_kayitId <= 0)
                    return;

                var dto = new DisServisTasimaDto
                {
                    KayitId = _kayitId,
                    DisServisYeri = disServisYeri,
                    IlgiliKisi = ilgiliKisi
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync($"{ApiConfig.Api}/DisServis/tasima", content);
                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt başarıyla Dış Servis Kayıtlarına aktarıldı.", "Başarılı", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Dış servis aktarma hatası: {err}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Dış servis aktarma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetRowString(DataRowView row, params string[] kolonlar)
        {
            foreach (var kolon in kolonlar)
            {
                if (row.DataView.Table.Columns.Contains(kolon) && row[kolon] != DBNull.Value)
                {
                    return row[kolon]?.ToString() ?? "";
                }
            }

            return "";
        }

        private int GetRowInt(DataRowView row, params string[] kolonlar)
        {
            foreach (var kolon in kolonlar)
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
    }
}


using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using alpsoftservistakip.Models;
using alpsoftservistakip.ViewModels;
using alpsoftservistakip.Helpers;

namespace alpsoftservistakip.ViewModels
{
    public class TelefonEnvanterViewModel : BaseViewModel
    {
        private ObservableCollection<TelefonEnvanterDto> _envanterListesi;
        private ObservableCollection<TelefonEnvanterDto> _stokListesi;
        private TelefonEnvanterDto _secilenEnvanter;
        private TelefonAlimDto _yeniAlim;
        private TelefonSatisDto _yeniSatis;
        private string _aramaMetni;
        private int _secilenTab;

        public TelefonEnvanterViewModel()
        {
            EnvanterListesi = new ObservableCollection<TelefonEnvanterDto>();
            StokListesi = new ObservableCollection<TelefonEnvanterDto>();
            YeniAlim = new TelefonAlimDto();
            YeniSatis = new TelefonSatisDto();
            SecilenTab = 0; // 0 = Alım, 1 = Satış, 2 = Envanter

            // Mock veri yükle
            YukleEnvanterVerileri();
        }

        public ObservableCollection<TelefonEnvanterDto> EnvanterListesi
        {
            get { return _envanterListesi; }
            set { SetProperty(ref _envanterListesi, value); }
        }

        public ObservableCollection<TelefonEnvanterDto> StokListesi
        {
            get { return _stokListesi; }
            set { SetProperty(ref _stokListesi, value); }
        }

        public TelefonEnvanterDto SecilenEnvanter
        {
            get { return _secilenEnvanter; }
            set { SetProperty(ref _secilenEnvanter, value); }
        }

        public TelefonAlimDto YeniAlim
        {
            get { return _yeniAlim; }
            set { SetProperty(ref _yeniAlim, value); }
        }

        public TelefonSatisDto YeniSatis
        {
            get { return _yeniSatis; }
            set { SetProperty(ref _yeniSatis, value); }
        }

        public string AramaMetni
        {
            get { return _aramaMetni; }
            set
            {
                if (SetProperty(ref _aramaMetni, value))
                {
                    AramayiGerceklestir();
                }
            }
        }

        public int SecilenTab
        {
            get { return _secilenTab; }
            set { SetProperty(ref _secilenTab, value); }
        }

        // Komutlar
        private RelayCommand _telefonEkleCommand;
        public ICommand TelefonEkleCommand
        {
            get
            {
                if (_telefonEkleCommand == null)
                {
                    _telefonEkleCommand = new RelayCommand(p => TelefonEkle(), p => CanTelefonEkle());
                }
                return _telefonEkleCommand;
            }
        }

        private RelayCommand _telefonSatCommand;
        public ICommand TelefonSatCommand
        {
            get
            {
                if (_telefonSatCommand == null)
                {
                    _telefonSatCommand = new RelayCommand(p => TelefonSat(), p => CanTelefonSat());
                }
                return _telefonSatCommand;
            }
        }

        private RelayCommand _temizleFormlarCommand;
        public ICommand TemizleFormlarCommand
        {
            get
            {
                if (_temizleFormlarCommand == null)
                {
                    _temizleFormlarCommand = new RelayCommand(p =>
                    {
                        YeniAlim = new TelefonAlimDto();
                        YeniSatis = new TelefonSatisDto();
                    });
                }
                return _temizleFormlarCommand;
            }
        }

        // İş Mantığı Metodları
        private void TelefonEkle()
        {
            if (YeniAlim == null || string.IsNullOrWhiteSpace(YeniAlim.Marka))
                return;

            var yeniKayit = new TelefonEnvanterDto
            {
                EnvanterKayitId = EnvanterListesi.Count + 1,
                Marka = YeniAlim.Marka,
                Model = YeniAlim.Model,
                IMEI = YeniAlim.IMEI,
                Hafiza = YeniAlim.Hafiza,
                Ram = YeniAlim.Ram,
                GarantiDurumu = YeniAlim.GarantiDurumu,
                Renk = YeniAlim.Renk,
                AlisHiyati = YeniAlim.AlisHiyati,
                SatisHiyati = YeniAlim.SatisHiyati,
                Adedi = YeniAlim.Adedi,
                CihazFotografi = YeniAlim.CihazFotografi,
                AlisMusteriAdSoyad = YeniAlim.MusteriAdSoyad,
                AlisMusteriTcNo = YeniAlim.MusteriTcNo,
                AlisMusteriTelefonNo = YeniAlim.MusteriTelefonNo,
                AlisBaslamaTarihi = YeniAlim.AlimTarihi,
                AlisDurumu = 0, // Stokta
                OlusturmaTarihi = DateTime.Now,
                OlusturanKullanici = "Sistem"
            };

            EnvanterListesi.Add(yeniKayit);
            StokListesi.Add(yeniKayit);

            // Form temizle
            YeniAlim = new TelefonAlimDto();
        }

        private bool CanTelefonEkle()
        {
            return YeniAlim != null && !string.IsNullOrWhiteSpace(YeniAlim.Marka);
        }

        private void TelefonSat()
        {
            if (SecilenEnvanter == null || YeniSatis == null)
                return;

            SecilenEnvanter.SatisMusteriAdSoyad = YeniSatis.MusteriAdSoyad;
            SecilenEnvanter.SatisMusteriTcNo = YeniSatis.MusteriTcNo;
            SecilenEnvanter.SatisMusteriTelefonNo = YeniSatis.MusteriTelefonNo;
            SecilenEnvanter.SatisTarihi = YeniSatis.SatisTarihi;
            SecilenEnvanter.SatisYapilan = YeniSatis.SatisHiyati;
            SecilenEnvanter.AlisDurumu = 1; // Satıldı

            SecilenEnvanter.GuncellenmeTarihi = DateTime.Now;
            SecilenEnvanter.GuncellemeYapanKullanici = "Sistem";

            // Stoktan çıkar
            var stoktakiEksi = StokListesi.FirstOrDefault(x => x.EnvanterKayitId == SecilenEnvanter.EnvanterKayitId);
            if (stoktakiEksi != null)
            {
                StokListesi.Remove(stoktakiEksi);
            }

            // Form temizle
            YeniSatis = new TelefonSatisDto();
            SecilenEnvanter = null;
        }

        private bool CanTelefonSat()
        {
            return SecilenEnvanter != null && YeniSatis != null && 
                   !string.IsNullOrWhiteSpace(YeniSatis.MusteriAdSoyad);
        }

        private void AramayiGerceklestir()
        {
            if (string.IsNullOrWhiteSpace(AramaMetni))
            {
                // Tüm verileri göster
                return;
            }

            var filtrelenmis = EnvanterListesi.Where(x =>
                TurkishStringHelper.Contains(x.Marka, AramaMetni) ||
                TurkishStringHelper.Contains(x.Model, AramaMetni) ||
                TurkishStringHelper.Contains(x.IMEI, AramaMetni)
            ).ToList();
        }

        private void YukleEnvanterVerileri()
        {
            // Demo verisi yükle
            var demoVeriler = new ObservableCollection<TelefonEnvanterDto>
            {
                new TelefonEnvanterDto
                {
                    EnvanterKayitId = 1,
                    Marka = "iPhone",
                    Model = "14 Pro",
                    IMEI = "123456789012345",
                    Hafiza = "256GB",
                    Ram = "6GB",
                    GarantiDurumu = "Var - 2 Yıl",
                    Renk = "Siyah",
                    AlisHiyati = 30000,
                    SatisHiyati = 35000,
                    Adedi = 2,
                    AlisMusteriAdSoyad = "Ali Yılmaz",
                    AlisMusteriTelefonNo = "5551234567",
                    AlisBaslamaTarihi = DateTime.Now.AddDays(-5),
                    AlisDurumu = 0,
                    OlusturmaTarihi = DateTime.Now.AddDays(-5)
                },
                new TelefonEnvanterDto
                {
                    EnvanterKayitId = 2,
                    Marka = "Samsung",
                    Model = "Galaxy S24",
                    IMEI = "987654321098765",
                    Hafiza = "512GB",
                    Ram = "12GB",
                    GarantiDurumu = "Var - 1 Yıl",
                    Renk = "Gümüş",
                    AlisHiyati = 25000,
                    SatisHiyati = 28000,
                    Adedi = 1,
                    AlisMusteriAdSoyad = "Mehmet Demir",
                    AlisMusteriTelefonNo = "5559876543",
                    AlisBaslamaTarihi = DateTime.Now.AddDays(-10),
                    AlisDurumu = 0,
                    OlusturmaTarihi = DateTime.Now.AddDays(-10)
                }
            };

            EnvanterListesi = demoVeriler;
            StokListesi = new ObservableCollection<TelefonEnvanterDto>(demoVeriler);
        }
    }
}

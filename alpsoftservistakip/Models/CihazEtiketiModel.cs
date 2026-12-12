using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace alpsoftservistakip.Models
{
    public class CihazEtiketiModel : INotifyPropertyChanged
    {
        private string _servisNo = "";
        private string _musteriAdi = "";
        private string _telefon = "";
        private string _marka = "";
        private string _model = "";
        private string _ariza = "";
        private string _cihazSifresi = "";
        private DateTime _kayitTarihi = DateTime.Now;
        private string _firmaAdi = "";
        private string _takipUrl = "";

        private double _genislikMm = 50;
        private double _yukseklikMm = 30;

        private bool _barkodGoster = true;
        private bool _qrGoster = true;
        private bool _sifreGoster = true;
        private bool _arizaGoster = true;

        private ImageSource _barkodResmi;
        private ImageSource _qrKodResmi;
        private string _bayiAdi = "";

        public string ServisNo
        {
            get => _servisNo;
            set { _servisNo = value; OnPropertyChanged(); }
        }

        public string BayiAdi
        {
            get => _bayiAdi;
            set { _bayiAdi = value; OnPropertyChanged(); OnPropertyChanged(nameof(MusteriVeBayiGoster)); }
        }

        public string MusteriAdi
        {
            get => _musteriAdi;
            set { _musteriAdi = value; OnPropertyChanged(); OnPropertyChanged(nameof(MusteriVeBayiGoster)); }
        }

        public string MusteriVeBayiGoster
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(BayiAdi))
                {
                    if (!string.IsNullOrWhiteSpace(MusteriAdi) && !MusteriAdi.Equals(BayiAdi, StringComparison.OrdinalIgnoreCase))
                        return $"{BayiAdi} - {MusteriAdi}";
                    return BayiAdi;
                }
                return MusteriAdi;
            }
        }

        public string Telefon
        {
            get => _telefon;
            set { _telefon = value; OnPropertyChanged(); }
        }

        public string Marka
        {
            get => _marka;
            set { _marka = value; OnPropertyChanged(); }
        }

        public string Model
        {
            get => _model;
            set { _model = value; OnPropertyChanged(); }
        }

        public string CihazOzeti => $"{Marka} {Model}".Trim();

        public string Ariza
        {
            get => _ariza;
            set { _ariza = value; OnPropertyChanged(); }
        }

        public string CihazSifresi
        {
            get => _cihazSifresi;
            set { _cihazSifresi = value; OnPropertyChanged(); }
        }

        public DateTime KayitTarihi
        {
            get => _kayitTarihi;
            set { _kayitTarihi = value; OnPropertyChanged(); }
        }

        public string KayitTarihiStr => KayitTarihi.ToString("dd.MM.yyyy HH:mm");

        public string FirmaAdi
        {
            get => !string.IsNullOrWhiteSpace(_firmaAdi) ? _firmaAdi : Services.NotificationService.GetGecerliFirmaAdi();
            set { _firmaAdi = value; OnPropertyChanged(); }
        }

        public string TakipUrl
        {
            get => _takipUrl;
            set { _takipUrl = value; OnPropertyChanged(); }
        }

        public double GenislikMm
        {
            get => _genislikMm;
            set { _genislikMm = value; OnPropertyChanged(); OnPropertyChanged(nameof(GenislikPx)); }
        }

        public double YukseklikMm
        {
            get => _yukseklikMm;
            set { _yukseklikMm = value; OnPropertyChanged(); OnPropertyChanged(nameof(YukseklikPx)); }
        }

        // 96 DPI: 1 mm ≈ 3.779527559 pixel
        public double GenislikPx => GenislikMm * 3.779527559;
        public double YukseklikPx => YukseklikMm * 3.779527559;

        public bool BarkodGoster
        {
            get => _barkodGoster;
            set { _barkodGoster = value; OnPropertyChanged(); }
        }

        public bool QrGoster
        {
            get => _qrGoster;
            set { _qrGoster = value; OnPropertyChanged(); }
        }

        public bool SifreGoster
        {
            get => _sifreGoster;
            set { _sifreGoster = value; OnPropertyChanged(); }
        }

        public bool ArizaGoster
        {
            get => _arizaGoster;
            set { _arizaGoster = value; OnPropertyChanged(); }
        }

        public ImageSource BarkodResmi
        {
            get => _barkodResmi;
            set { _barkodResmi = value; OnPropertyChanged(); }
        }

        public ImageSource QrKodResmi
        {
            get => _qrKodResmi;
            set { _qrKodResmi = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

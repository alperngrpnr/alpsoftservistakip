namespace alpsoftservistakip.Models
{
    using System;
    using System.ComponentModel;
    using System.Runtime.CompilerServices;

    public class CariHareketDto : INotifyPropertyChanged
    {
        private bool _secili;
        private string _islemTipi;
        private decimal _tutar;
        private string _aciklama;
        private DateTime _islemTarihi;
        private string _islemYapan;

        public bool Secili
        {
            get => _secili;
            set
            {
                if (_secili != value)
                {
                    _secili = value;
                    OnPropertyChanged();
                }
            }
        }

        public int HareketID { get; set; }

        public DateTime IslemTarihi
        {
            get => _islemTarihi;
            set
            {
                if (_islemTarihi != value)
                {
                    _islemTarihi = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IslemTipi
        {
            get => _islemTipi;
            set
            {
                if (_islemTipi != value)
                {
                    _islemTipi = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsOdendi));
                    OnPropertyChanged(nameof(IsBorc));
                    OnPropertyChanged(nameof(IsTahsilat));
                }
            }
        }

        public decimal Tutar
        {
            get => _tutar;
            set
            {
                if (_tutar != value)
                {
                    _tutar = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Aciklama
        {
            get => _aciklama;
            set
            {
                if (_aciklama != value)
                {
                    _aciklama = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IslemYapan
        {
            get => _islemYapan;
            set
            {
                if (_islemYapan != value)
                {
                    _islemYapan = value;
                    OnPropertyChanged();
                }
            }
        }

        private DateTime? _vadeTarihi;
        public DateTime? VadeTarihi
        {
            get => _vadeTarihi;
            set
            {
                if (_vadeTarihi != value)
                {
                    _vadeTarihi = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(VadeTarihiDisplay));
                }
            }
        }

        public string VadeTarihiDisplay => VadeTarihi.HasValue ? VadeTarihi.Value.ToString("dd.MM.yyyy") : "-";

        public bool IsOdendi =>
            (IslemTipi ?? "").IndexOf("Ödendi", StringComparison.OrdinalIgnoreCase) >= 0 ||
            (IslemTipi ?? "").IndexOf("Odendi", StringComparison.OrdinalIgnoreCase) >= 0;

        public bool IsBorc =>
            (IslemTipi ?? "").IndexOf("Borç", StringComparison.OrdinalIgnoreCase) >= 0 && !IsOdendi;

        public bool IsTahsilat =>
            (IslemTipi ?? "").IndexOf("Tahsilat", StringComparison.OrdinalIgnoreCase) >= 0 && !IsOdendi;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

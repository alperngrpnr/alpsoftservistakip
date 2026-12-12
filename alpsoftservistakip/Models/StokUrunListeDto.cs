using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace alpsoftservistakip.Models
{
    public class StokUrunListeDto : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public int UrunID { get; set; }

        public string Barkod { get; set; }

        public string UrunKodu { get; set; }

        public string UrunAdi { get; set; }

        public string Marka { get; set; }

        public string Model { get; set; }

        public string UrunTuru { get; set; }

        public string Kategori { get; set; }

        private int _mevcutStok;
        public int MevcutStok
        {
            get => _mevcutStok;
            set
            {
                if (_mevcutStok != value)
                {
                    _mevcutStok = value;
                    OnPropertyChanged(nameof(MevcutStok));
                    OnPropertyChanged(nameof(IsKritik));
                }
            }
        }

        public decimal AlisFiyati { get; set; }

        public decimal SatisFiyati { get; set; }

        public int KritikStokSeviyesi { get; set; }

        public int? ToptanciID { get; set; }

        public string ToptanciAdi { get; set; }

        public int ToplamAlinanAdet { get; set; }

        public DateTime? SonAlimTarihi { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public decimal Kur { get; set; } = 38.50m;

        [Newtonsoft.Json.JsonIgnore]
        public bool IsKritik => MevcutStok <= 0 || (KritikStokSeviyesi > 0 && MevcutStok <= KritikStokSeviyesi);

        [Newtonsoft.Json.JsonIgnore]
        public bool ToptanciVarMi => !string.IsNullOrWhiteSpace(ToptanciAdi);

        [Newtonsoft.Json.JsonIgnore]
        public string ToptanciGoster => !string.IsNullOrWhiteSpace(ToptanciAdi) ? ToptanciAdi : "Belirtilmedi";

        [Newtonsoft.Json.JsonIgnore]
        public string BarkodVeyaKod => !string.IsNullOrWhiteSpace(Barkod) ? Barkod : (!string.IsNullOrWhiteSpace(UrunKodu) ? UrunKodu : "-");

        [Newtonsoft.Json.JsonIgnore]
        public string MarkaModelOzet
        {
            get
            {
                bool hasMarka = !string.IsNullOrWhiteSpace(Marka);
                bool hasModel = !string.IsNullOrWhiteSpace(Model);
                if (hasMarka && hasModel) return $"{Marka} • {Model}";
                if (hasMarka) return Marka;
                if (hasModel) return Model;
                return !string.IsNullOrWhiteSpace(UrunKodu) ? $"Kod: {UrunKodu}" : "";
            }
        }

        [Newtonsoft.Json.JsonIgnore]
        public bool HasAltBilgi => !string.IsNullOrWhiteSpace(MarkaModelOzet);

        [Newtonsoft.Json.JsonIgnore]
        public string KategoriGoster => !string.IsNullOrWhiteSpace(Kategori) ? Kategori : "Genel";

        [Newtonsoft.Json.JsonIgnore]
        public string SatisFiyatiTlGoster => Kur > 0 ? $"≈ {(SatisFiyati * Kur):N2} ₺" : "";

        [Newtonsoft.Json.JsonIgnore]
        public string AlimOzetGoster => ToplamAlinanAdet > 0 ? $"Toplam {ToplamAlinanAdet} ad. alındı" : "";
    }

    public class StokTedarikciDto
    {
        public int TedarikciID { get; set; }
        public string TedarikciAdi { get; set; }
        public string Telefon { get; set; }
        public string Aciklama { get; set; }
        public int ToplamAlimAdet { get; set; }
        public decimal ToplamAlimTutari { get; set; }
        public decimal KalanBorc { get; set; }

        public override string ToString()
        {
            return TedarikciAdi ?? "";
        }
    }

    public class StokMalAlimDto
    {
        public int UrunID { get; set; }
        public int Adet { get; set; }
        public decimal BirimAlisFiyati { get; set; }
        public decimal? YeniSatisFiyati { get; set; }
        public int? ToptanciID { get; set; }
        public string ToptanciAdi { get; set; }
        public string OdemeDurumu { get; set; }
        public bool ToptanciHesabinaIsle { get; set; }
        public decimal OdenenTutar { get; set; }
        public int? BranchID { get; set; }
        public string FaturaNo { get; set; }
        public string Aciklama { get; set; }
    }

    public class StokMalAlimKayitDto
    {
        public int AlimID { get; set; }
        public int UrunID { get; set; }
        public string UrunAdi { get; set; }
        public string Barkod { get; set; }
        public int? TedarikciID { get; set; }
        public string TedarikciAdi { get; set; }
        public int Adet { get; set; }
        public decimal BirimAlisFiyati { get; set; }
        public decimal ToplamTutar { get; set; }
        public string OdemeDurumu { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanBorc { get; set; }
        public string FaturaNo { get; set; }
        public string Aciklama { get; set; }
        public string IslemYapan { get; set; }
        public DateTime AlimTarihi { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public bool BorcVarMi => KalanBorc > 0.01m;

        [Newtonsoft.Json.JsonIgnore]
        public string OdemeOzetGoster => BorcVarMi
            ? $"{OdemeDurumu} (Kalan: ${KalanBorc:N2})"
            : "Peşin / Ödendi";

        [Newtonsoft.Json.JsonIgnore]
        public string DetayGoster
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(FaturaNo) && !string.IsNullOrWhiteSpace(Aciklama))
                    return $"Belge: {FaturaNo} • {Aciklama}";
                if (!string.IsNullOrWhiteSpace(FaturaNo))
                    return $"Belge: {FaturaNo}";
                return !string.IsNullOrWhiteSpace(Aciklama) ? Aciklama : "-";
            }
        }
    }

    public class HizliStokDegistirDto
    {
        public int UrunID { get; set; }
        public int Degisim { get; set; }
        public int? BranchID { get; set; }
        public string Aciklama { get; set; }
    }

    public class StokHareketItemDto
    {
        public int HareketID { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string HareketTipi { get; set; }
        public int Adet { get; set; }
        public int? OncekiStok { get; set; }
        public int? SonrakiStok { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public int? ToptanciID { get; set; }
        public string KarsiTaraf { get; set; }
        public string Aciklama { get; set; }
        public string IslemYapan { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public bool IsGiris => Adet > 0;

        [Newtonsoft.Json.JsonIgnore]
        public string AdetFormatli => Adet > 0 ? $"+{Adet} Adet" : $"{Adet} Adet";

        [Newtonsoft.Json.JsonIgnore]
        public string KarsiTarafGoster => !string.IsNullOrWhiteSpace(KarsiTaraf) ? KarsiTaraf : "-";

        [Newtonsoft.Json.JsonIgnore]
        public string StokDegisimGoster => (OncekiStok.HasValue && SonrakiStok.HasValue) ? $"{OncekiStok} → {SonrakiStok}" : "-";
    }

    public class StokUrunGecmisOzetDto
    {
        public int UrunID { get; set; }
        public string UrunAdi { get; set; }
        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public int MevcutStok { get; set; }
        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }
        public string ToptanciAdi { get; set; }
        public int ToplamAlinanAdet { get; set; }
        public decimal ToplamAlimTutariUsd { get; set; }
        public int ToplamSatilanAdet { get; set; }
        public decimal ToplamSatisTutariUsd { get; set; }
        public List<StokHareketItemDto> Hareketler { get; set; } = new List<StokHareketItemDto>();
    }
}

using System;
using System.Collections.Generic;

namespace alpsoftservistakip.Models
{
    public class AylikMuhasebeOzetDto
    {
        public int Yil { get; set; }
        public int Ay { get; set; }
        public decimal ToplamGelir { get; set; }
        public decimal ToptanciGideri { get; set; }
        public decimal ToptanciOdenen { get; set; }
        public decimal ToptanciBorc { get; set; }
        public decimal DigerGiderler { get; set; }
        public decimal NetKar { get; set; }
        public decimal GenelKalanToptanciBorcu { get; set; }
        public decimal UsdKur { get; set; }
        public decimal BuAyToptanciAlimlari { get; set; }

        // Cari ve Veresiye Alacaklar (Ayrı Ayrı)
        public decimal ToplamCariAlacak { get; set; }
        public decimal ToplamVeresiyeAlacak { get; set; }
        public decimal BuAyCariAlacak { get; set; }
        public decimal BuAyVeresiyeAlacak { get; set; }
        public decimal NetAlacakBorcDengesi => (ToplamCariAlacak + ToplamVeresiyeAlacak) - GenelKalanToptanciBorcu;

        public List<AylikToptanciAlimItemDto> ToptanciAlimlari { get; set; } = new List<AylikToptanciAlimItemDto>();
        public List<AylikGiderItemDto> DigerGiderlerListesi { get; set; } = new List<AylikGiderItemDto>();
        public List<AylikGunlukDökümDto> GunlukDöküm { get; set; } = new List<AylikGunlukDökümDto>();
        public List<AylikCariAlacakItemDto> CariAlacaklar { get; set; } = new List<AylikCariAlacakItemDto>();
        public List<AylikVeresiyeAlacakItemDto> VeresiyeAlacaklar { get; set; } = new List<AylikVeresiyeAlacakItemDto>();
    }

    public class AylikToptanciAlimItemDto
    {
        public int ID { get; set; }
        public int ToptanciID { get; set; }
        public string ToptanciAdi { get; set; } = "";
        public string ParcaAdi { get; set; } = "";
        public int Adet { get; set; }
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal BorcluTutar { get; set; }
        public decimal ToplamTutarTl { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string Aciklama { get; set; } = "";
        public string Durum => BorcluTutar <= 0 ? "Ödendi" : (OdenenTutar > 0 ? "Kısmi Ödendi" : "Borçlu");
    }

    public class AylikGiderItemDto
    {
        public int ID { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string Kategori { get; set; } = "";
        public string Aciklama { get; set; } = "";
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
    }

    public class AylikGunlukDökümDto
    {
        public int Gun { get; set; }
        public DateTime Tarih { get; set; }
        public decimal Gelir { get; set; }
        public decimal Ciro { get => Gelir; set => Gelir = value; }
        public decimal Gider { get; set; }
        public decimal ParcaMaliyeti { get => Gider; set => Gider = value; }
        public decimal Net => Gelir - Gider;
        public decimal NetKasa => Net;
    }

    public class AylikCariAlacakItemDto
    {
        public int CariID { get; set; }
        public string AdSoyadUnvan { get; set; } = "";
        public string BayiAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public decimal GuncelBakiye { get; set; }
        public decimal BuAyBorc { get; set; }
        public decimal BuAyTahsilat { get; set; }
        public DateTime? SonIslemTarihi { get; set; }
    }

    public class AylikVeresiyeAlacakItemDto
    {
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public string MusteriAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanBorc { get; set; }
        public DateTime IslemTarihi { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public string Durum { get; set; } = "";
        public string Aciklama { get; set; } = "";
    }

    public class ToptanciOdemeKaydetDto
    {
        public int ToptanciID { get; set; }
        public decimal OdemeTutari { get; set; }
        public string Aciklama { get; set; } = "";
        public DateTime? Tarih { get; set; }
        public int? BranchID { get; set; }
    }

    public class AylikGiderKaydetDto
    {
        public string Kategori { get; set; } = "Kira";
        public string Aciklama { get; set; } = "";
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public DateTime? Tarih { get; set; }
    }
}

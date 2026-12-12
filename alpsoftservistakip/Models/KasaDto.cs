using System;

namespace alpsoftservistakip.Models
{
    public class KasaHareketDto
    {
        public int ID { get; set; }
        public int SirketID { get; set; }
        public int? KullaniciID { get; set; }
        public DateTime Tarih { get; set; }
        public string IslemTipi { get; set; } // "Gelir" veya "Gider"
        public string Kategori { get; set; }
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } // "Nakit", "Kredi Kartı", "Havale/EFT"
        public string Aciklama { get; set; }
        public string ReferansTipi { get; set; }
        public int? ReferansID { get; set; }
        public DateTime OlusturulmaTarihi { get; set; }
        public decimal Maliyet { get; set; } // Maliyet bilgisi
        public decimal Kar { get; set; } // Kar bilgisi (Tutar - Maliyet)
        public string Isim { get; set; } // İsim bilgisi (müşteri/ürün adı)
    }

    public class KasaHareketEkleDto
    {
        public string IslemTipi { get; set; } // "Gelir" veya "Gider"
        public string Kategori { get; set; }
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; }
        public DateTime? Tarih { get; set; }
    }

    public class KasaOzetDto
    {
        public decimal ToplamGelir { get; set; }
        public decimal ToplamGider { get; set; }
        public decimal NetKasa { get; set; }
        public decimal ToplamCiro { get; set; }
        public decimal NakitNet { get; set; }
        public decimal KartNet { get; set; }
        public decimal HavaleNet { get; set; }
        public int ToplamIslemSayisi { get; set; }
        public int GelirSayisi { get; set; }
        public int GiderSayisi { get; set; }
        public decimal ToplamKar { get; set; } // Günlük Net Kar = BrutKar - ToplamGider
        public decimal BrutKar { get; set; } // Gelirler - Parca Maliyetleri
        public decimal ToplamMaliyet { get; set; } // Parca Maliyetleri Toplami
    }

    public class KasaHareketRowModel
    {
        public int ID { get; set; }
        public DateTime Tarih { get; set; }
        public string TarihFormatli => Tarih.ToString("dd.MM.yyyy");
        public string SaatFormatli => Tarih.ToString("HH:mm");
        public string IslemTipi { get; set; } // "Gelir" veya "Gider"
        public string Kategori { get; set; }
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; }
        public string Aciklama { get; set; }
        public string ReferansTipi { get; set; }
        public int? ReferansID { get; set; }
        public decimal Maliyet { get; set; }
        public decimal Kar { get; set; }
        public string Isim { get; set; }

        public bool IsGelir => string.Equals(IslemTipi, "Gelir", StringComparison.OrdinalIgnoreCase);

        public string TutarFormatli => (IsGelir ? "+ " : "- ") + Tutar.ToString("N2") + " ₺";
        public string MaliyetFormatli => Maliyet.ToString("N2") + " ₺";
        public string KarFormatli => (Kar >= 0 ? "+ " : "") + Kar.ToString("N2") + " ₺";

        public string TipBadgeArkaPlan => IsGelir ? "#103B2B" : "#3B181E";
        public string TipBadgeYaziRenk => IsGelir ? "#10B981" : "#F87171";
        public string TipBadgeCerceve => IsGelir ? "#059669" : "#DC2626";

        public string TutarRenk => IsGelir ? "#10B981" : "#EF4444";
        public string KarRenk => Kar >= 0 ? "#10B981" : "#EF4444";
    }
}

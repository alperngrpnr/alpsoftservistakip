namespace alpsoftservistakip_Phone_.Models
{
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
        public decimal ToplamKar { get; set; }
        public decimal BrutKar { get; set; }
        public decimal ToplamMaliyet { get; set; }
    }

    public class KasaHareketDto
    {
        public int ID { get; set; }
        public DateTime Tarih { get; set; }
        public string IslemTipi { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string ReferansTipi { get; set; } = string.Empty;
        public int? ReferansID { get; set; }
        public decimal Maliyet { get; set; }
        public decimal Kar { get; set; }
        public string Isim { get; set; } = string.Empty;

        public bool IsGelir => string.Equals(IslemTipi, "Gelir", StringComparison.OrdinalIgnoreCase);
        public string TutarStr => (IsGelir ? "+ " : "- ") + $"{Tutar:N2} ₺";
        public string TutarRenk => IsGelir ? "#10B981" : "#EF4444";
        public string SaatStr => Tarih.ToString("HH:mm");
        public string BaslikStr => string.IsNullOrWhiteSpace(Isim) ? Kategori : $"{Kategori} · {Isim}";
    }

    public class KasaHareketEkleDto
    {
        public string IslemTipi { get; set; } = "Gelir";
        public string Kategori { get; set; } = "Diğer";
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; } = string.Empty;
        public DateTime? Tarih { get; set; }
    }

    public class VeresiyeOzetDto
    {
        public decimal ToplamAcikBorc { get; set; }
        public int ToplamBorcluSayisi { get; set; }
        public decimal BuAyTahsilat { get; set; }
        public int ToplamIslemSayisi { get; set; }
    }

    public class DebtLedgerItemDto
    {
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public string RefTag { get; set; } = string.Empty;
        public int CariID { get; set; }
        public string Kaynak { get; set; } = string.Empty;

        public bool IsPaid => string.Equals(Status, "Ödendi", StringComparison.OrdinalIgnoreCase) || RemainingBalance <= 0;
        public bool IsOverdue => !IsPaid && DueDate.HasValue && DueDate.Value.Date < DateTime.Today;
        public string KalanStr => $"{RemainingBalance:N2} ₺";
        public string VadeStr => DueDate.HasValue ? $"Vade: {DueDate.Value:dd.MM.yyyy}" : "Vade yok";
        public string DurumRenk => IsPaid ? "#10B981" : (IsOverdue ? "#EF4444" : "#F59E0B");
        public string DurumText => IsPaid ? "Ödendi" : (IsOverdue ? "Gecikti" : (string.IsNullOrWhiteSpace(Status) ? "Borçlu" : Status));
    }

    public class VeresiyeTahsilatDto
    {
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; } = string.Empty;
    }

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
        public decimal ToplamCariAlacak { get; set; }
        public decimal ToplamVeresiyeAlacak { get; set; }
        public List<AylikToptanciAlimItemDto> ToptanciAlimlari { get; set; } = new();
        public List<AylikGiderItemDto> DigerGiderlerListesi { get; set; } = new();
        public List<AylikGunlukDokumDto> GunlukDöküm { get; set; } = new();
        public List<AylikCariAlacakItemDto> CariAlacaklar { get; set; } = new();
        public List<AylikVeresiyeAlacakItemDto> VeresiyeAlacaklar { get; set; } = new();
    }

    public class AylikToptanciAlimItemDto
    {
        public int ID { get; set; }
        public int ToptanciID { get; set; }
        public string ToptanciAdi { get; set; } = "";
        public string ParcaAdi { get; set; } = "";
        public int Adet { get; set; }
        public decimal ToplamTutarTl { get; set; }
        public decimal BorcluTutar { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string Durum => BorcluTutar <= 0 ? "Ödendi" : "Borçlu";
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

    public class AylikCariAlacakItemDto
    {
        public int CariID { get; set; }
        public string AdSoyadUnvan { get; set; } = "";
        public string BayiAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public decimal GuncelBakiye { get; set; }
        public string Baslik => string.IsNullOrWhiteSpace(BayiAdi) ? AdSoyadUnvan : $"{BayiAdi} ({AdSoyadUnvan})";
    }

    public class AylikVeresiyeAlacakItemDto
    {
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = "";
        public string Phone { get; set; } = "";
        public decimal TotalDebt { get; set; }
    }

    public class AylikGunlukDokumDto
    {
        public int Gun { get; set; }
        public DateTime Tarih { get; set; }
        public decimal Gelir { get; set; }
        public decimal Gider { get; set; }
        public decimal Net => Gelir - Gider;

        public string TarihStr => Tarih.ToString("dd.MM.yyyy");
        public string GelirStr => $"+{Gelir:N0} ₺";
        public string GiderStr => $"-{Gider:N0} ₺";
        public string NetStr => $"{Net:N0} ₺";
        public string NetRenk => Net >= 0 ? "#10B981" : "#EF4444";
    }
}

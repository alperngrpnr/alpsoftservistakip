namespace alpsoftservistakip_Phone_.Models
{
    public class KayitliCihazDto
    {
        public int ID { get; set; }

        public string IsimSoyisim { get; set; } = string.Empty;
        public string BayiAdi { get; set; } = string.Empty;
        public string CepTelefonu { get; set; } = string.Empty;

        public DateTime KayitTarihi { get; set; }

        public string Adres { get; set; } = string.Empty;
        public string EPosta { get; set; } = string.Empty;
        public string CihazTuru { get; set; } = string.Empty;

        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string IMEI { get; set; } = string.Empty;

        public string ServisDurumu { get; set; } = string.Empty;
        public string ServisTeknisyen { get; set; } = string.Empty;

        public string Ariza { get; set; } = string.Empty;
        public string YapilanIslem { get; set; } = string.Empty;
        public string EkBilgiler { get; set; } = string.Empty;

        public string FiyatBilgisi { get; set; } = string.Empty;
        public string OdemeTuru { get; set; } = string.Empty;
        public DateTime? TeslimTarihi { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }
        public int? BranchID { get; set; }
        public decimal? OdenenTutar { get; set; }
        public string? PesinOdemeYontemi { get; set; }
        public List<ServisParcaItemDto> Parcalar { get; set; } = new();

        public bool Yeni { get; set; }
        public bool Eski { get; set; }
        public bool TamirGormus { get; set; }
        public bool Garantili { get; set; }
        public bool Garantisiz { get; set; }
        public bool ServisGarantili { get; set; }
        public bool YedeklemeYapilsin { get; set; }

        public int KullaniciID { get; set; }
        public int? CompanyId { get; set; }

        // UI yardımcı prop'lar
        public string DurumRenk => ServisDurumu switch
        {
            "Bekliyor" => "#F59E0B",
            "İşlemde" => "#3B82F6",
            "Tamamlandı" => "#10B981",
            "Teslim Edildi" => "#6B7280",
            _ => "#64748B"
        };

        public string KayitTarihiStr => KayitTarihi.ToString("dd.MM.yyyy");

        public string OzetBilgi => $"{Marka} {Model} · {ServisDurumu}";
    }

    public class CreateKayitliCihazDto
    {
        public string IsimSoyisim { get; set; } = string.Empty;
        public string BayiAdi { get; set; } = string.Empty;
        public string CepTelefonu { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public string EPosta { get; set; } = string.Empty;
        public string ServisTeknisyen { get; set; } = string.Empty;
        public string ServisDurumu { get; set; } = "Bekliyor";
        public string CihazTuru { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string IMEI { get; set; } = string.Empty;
        public string EkBilgiler { get; set; } = string.Empty;
        public string Ariza { get; set; } = string.Empty;
        public string YapilanIslem { get; set; } = string.Empty;
        public string FiyatBilgisi { get; set; } = string.Empty;
        public string OdemeTuru { get; set; } = "Nakit";
        public DateTime? KayitTarihi { get; set; }
        public DateTime? TeslimTarihi { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }
        public int? BranchID { get; set; }
        public int? BranchId { get; set; }
        public decimal? OdenenTutar { get; set; }
        public string? PesinOdemeYontemi { get; set; }
        public bool Yeni { get; set; }
        public bool Eski { get; set; }
        public bool TamirGormus { get; set; }
        public bool Garantili { get; set; }
        public bool Garantisiz { get; set; }
        public bool ServisGarantili { get; set; }
        public bool YedeklemeYapilsin { get; set; }

        // Toptancı & Parça Alımı
        public int ToptanciID { get; set; }
        public string ParcaAdi { get; set; } = string.Empty;
        public int ParcaAdet { get; set; } = 1;
        public decimal ParcaBirimFiyati { get; set; }
        public List<ServisParcaItemDto> Parcalar { get; set; } = new();
    }

    public class ServisParcaItemDto
    {
        public int ID { get; set; }
        public int ToptanciID { get; set; }
        public string ToptanciAdi { get; set; } = string.Empty;
        public string ParcaAdi { get; set; } = string.Empty;
        public int Adet { get; set; } = 1;
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar => Adet * BirimFiyati;
        public string FiyatOzet => $"{Adet}x ${BirimFiyati:N2} = ${ToplamTutar:N2}";
    }

    public class DurumGuncelleDto
    {
        public string ServisDurumu { get; set; } = string.Empty;
        public string EkBilgiler { get; set; } = string.Empty;
    }
}

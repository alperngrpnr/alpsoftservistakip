namespace alpsoftservistakip_Phone_.Models
{
    public class CariListeDto
    {
        public int CariID { get; set; }
        public string AdSoyadUnvan { get; set; } = string.Empty;
        public string BayiAdi { get; set; } = string.Empty;
        public string YetkiliAdSoyad { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public decimal GuncelBakiye { get; set; }
        public string BakiyeDurumu { get; set; } = string.Empty;
        public DateTime? OdemeTarihi { get; set; }

        public string Baslik => string.IsNullOrWhiteSpace(BayiAdi) ? AdSoyadUnvan : $"{BayiAdi} ({AdSoyadUnvan})";
        public string BakiyeStr => $"{GuncelBakiye:N2} ₺";
        public string BakiyeRenk => GuncelBakiye > 0 ? "#F59E0B" : (GuncelBakiye < 0 ? "#EF4444" : "#10B981");
        public string OdemeTarihiStr => OdemeTarihi.HasValue ? $"Ödeme: {OdemeTarihi.Value:dd.MM.yyyy}" : "";
    }

    public class CariHareketDto
    {
        public int HareketID { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string IslemTipi { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string Aciklama { get; set; } = string.Empty;
        public string OdemeTuru { get; set; } = string.Empty;
        public DateTime? VadeTarihi { get; set; }

        public bool IsSifirlama => IslemTipi.IndexOf("Sıfırlama", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   IslemTipi.IndexOf("Sifirlama", StringComparison.OrdinalIgnoreCase) >= 0;
        public bool IsOdendi => !IsSifirlama &&
                                (IslemTipi.IndexOf("Ödendi", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 IslemTipi.IndexOf("Odendi", StringComparison.OrdinalIgnoreCase) >= 0);
        public bool IsTahsilat => !IsSifirlama && !IsOdendi &&
                                  (IslemTipi.StartsWith("Tahsilat", StringComparison.OrdinalIgnoreCase) ||
                                   IslemTipi.StartsWith("Ödeme", StringComparison.OrdinalIgnoreCase) ||
                                   IslemTipi.StartsWith("Odeme", StringComparison.OrdinalIgnoreCase));
        public string TarihStr => IslemTarihi.ToString("dd.MM.yyyy HH:mm");
        public string TutarStr => $"{Tutar:N2} ₺";
        public string TipRenk => (IsTahsilat || IsOdendi) ? "#10B981" : (IsSifirlama ? "#64748B" : "#F59E0B");
    }

    public class CariEkleDto
    {
        public string AdSoyadUnvan { get; set; } = string.Empty;
        public string BayiAdi { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string YetkiliAdSoyad { get; set; } = string.Empty;
        public string Iban { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string VergiNo { get; set; } = string.Empty;
        public string VergiDairesi { get; set; } = string.Empty;
        public DateTime? OdemeTarihi { get; set; }
    }

    public class CariHareketEkleDto
    {
        public int CariID { get; set; }
        public string IslemTipi { get; set; } = "Tahsilat";
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; } = string.Empty;
        public DateTime? VadeTarihi { get; set; }
    }

    public class ToptanciListeDto
    {
        public int ID { get; set; }
        public string FirmaAdi { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string IBAN { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public decimal GuncelBorc { get; set; }

        public string BorcStr => $"${GuncelBorc:N2}";
        public string BorcRenk => GuncelBorc > 0 ? "#EF4444" : "#10B981";
    }

    public class ToptanciKaydetDto
    {
        public string FirmaAdi { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string IBAN { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
    }

    public class ToptanciOdemeDto
    {
        public int ToptanciID { get; set; }
        public decimal Tutar { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; } = string.Empty;
    }

    public class ToptanciDetayDto
    {
        public string FirmaAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public string IBAN { get; set; } = "";
        public int ToplamAdet { get; set; }
        public decimal ToplamHarcanan { get; set; }
        public decimal ToplamBorc { get; set; }
        public string Aciklama { get; set; } = "";
        public List<ToptanciParcaAlimDto> ParcaAlimlari { get; set; } = new();
    }

    public class ToptanciParcaAlimDto
    {
        public int ID { get; set; }
        public string ParcaAdi { get; set; } = "";
        public int Adet { get; set; }
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal BorcluTutar { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string Aciklama { get; set; } = "";

        public string TarihStr => IslemTarihi.ToString("dd.MM.yyyy");
        public string TutarStr => $"${ToplamTutar:N2}";
        public string DurumStr => BorcluTutar <= 0 ? "Ödendi" : $"Borç: ${BorcluTutar:N2}";
        public string DurumRenk => BorcluTutar <= 0 ? "#10B981" : "#EF4444";
    }
}

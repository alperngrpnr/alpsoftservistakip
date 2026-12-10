namespace alpsoftservistakip_Phone_.Models
{
    public class StokUrunListeDto
    {
        public int UrunID { get; set; }
        public string Barkod { get; set; } = string.Empty;
        public string UrunKodu { get; set; } = string.Empty;
        public string UrunAdi { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public int MevcutStok { get; set; }
        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }
        public int KritikStokSeviyesi { get; set; }

        public bool IsKritik => MevcutStok <= 0 || (KritikStokSeviyesi > 0 && MevcutStok <= KritikStokSeviyesi);
        public string StokStr => $"{MevcutStok} Adet";
        public string StokRenk => MevcutStok <= 0 ? "#EF4444" : (IsKritik ? "#F59E0B" : "#10B981");
        public string FiyatStr => $"{SatisFiyati:N2} ₺";
        public string AltBilgi => string.IsNullOrWhiteSpace(Marka) ? Kategori : $"{Marka} {Model} · {Kategori}".Trim();
    }

    public class StokUrunKaydetDto
    {
        public int UrunID { get; set; }
        public string UrunAdi { get; set; } = string.Empty;
        public string Barkod { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Kategori { get; set; } = "Genel";
        public int MevcutStok { get; set; }
        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }
        public int KritikStokSeviyesi { get; set; } = 3;
    }

    public class SatisKalemDto
    {
        public int UrunId { get; set; }
        public string UrunAdi { get; set; } = string.Empty;
        public decimal Miktar { get; set; } = 1;
        public decimal BirimSatisFiyati { get; set; }
        public decimal Toplam => Miktar * BirimSatisFiyati;
    }

    public class SatisTamamlaDto
    {
        public int? MusteriId { get; set; }
        public string OdemeTuru { get; set; } = "Nakit";
        public string Aciklama { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public List<SatisKalemDto> Kalemler { get; set; } = new();
    }

    public class SatisListeDto
    {
        public int Id { get; set; }
        public int SatisId { get; set; }
        public int UrunId { get; set; }
        public DateTime Tarih { get; set; }
        public string Saat { get; set; } = string.Empty;
        public string CariAdi { get; set; } = string.Empty;
        public string UrunAdi { get; set; } = string.Empty;
        public decimal Miktar { get; set; }
        public decimal BirimSatisFiyati { get; set; }
        public decimal Toplam { get; set; }
        public string OdemeSekli { get; set; } = string.Empty;
        public bool IadeEdildi { get; set; }

        public string TarihStr => $"{Tarih:dd.MM.yyyy} {Saat}".Trim();
        public string ToplamStr => $"{Toplam:N2} ₺";
        public string AltStr => $"{Miktar:0.##} adet · {OdemeSekli}";
    }

    public class TelefonEnvanterDto
    {
        public int EnvanterKayitId { get; set; }
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string IMEI { get; set; } = string.Empty;
        public string Hafiza { get; set; } = string.Empty;
        public string Renk { get; set; } = string.Empty;
        public string KozmetikDurum { get; set; } = string.Empty;
        public decimal AlisHiyati { get; set; }
        public decimal SatisHiyati { get; set; }
        public int AlisDurumu { get; set; } // 0 = Stokta, 1 = Satıldı
        public string AlisMusteriAdSoyad { get; set; } = string.Empty;
        public DateTime AlisBaslamaTarihi { get; set; }

        public string Baslik => $"{Marka} {Model}".Trim();
        public string Ozellikler => $"{Hafiza} {Renk} · IMEI: {IMEI}".Trim();
        public string FiyatStr => SatisHiyati > 0 ? $"Satış: {SatisHiyati:N0} ₺" : $"Alış: {AlisHiyati:N0} ₺";
        public string DurumStr => AlisDurumu == 0 ? "Stokta" : "Satıldı";
        public string DurumRenk => AlisDurumu == 0 ? "#10B981" : "#6B7280";
    }
}

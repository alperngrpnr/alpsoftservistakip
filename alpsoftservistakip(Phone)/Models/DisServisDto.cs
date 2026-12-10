namespace alpsoftservistakip_Phone_.Models
{
    public class DisServisKayitDto
    {
        public int KayitID { get; set; }
        public DateTime KayitTarihi { get; set; }
        public string IsimSoyisim { get; set; } = string.Empty;
        public string CepTelefonu { get; set; } = string.Empty;
        public string BayiAdi { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Ariza { get; set; } = string.Empty;
        public string ImeiNo { get; set; } = string.Empty;
        public string IMEI { get; set; } = string.Empty;
        public string ServisDurumu { get; set; } = string.Empty;
        public string IlgiliTeknisyen { get; set; } = string.Empty;
        public string ServisTeknisyen { get; set; } = string.Empty;
        public string EkBilgiler { get; set; } = string.Empty;
        public string YetkiliBayi { get; set; } = string.Empty;

        public string CihazOzet => $"{Marka} {Model}".Trim();
        public string KayitTarihiStr => KayitTarihi.ToString("dd.MM.yyyy");
        public string BayiVeyaMusteri => string.IsNullOrWhiteSpace(YetkiliBayi) ? BayiAdi : YetkiliBayi;
        public string DurumRenk => ServisDurumu switch
        {
            "Bekliyor" => "#F59E0B",
            "İşlemde" => "#3B82F6",
            "Tamamlandı" => "#10B981",
            "Teslim Edildi" => "#6B7280",
            _ => "#64748B"
        };
    }
}

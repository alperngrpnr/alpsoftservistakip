namespace alpsoftservistakip_Phone_.Models
{
    public class RandevuItemDto
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string MusteriAdi { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Cihaz { get; set; } = string.Empty;
        public string IslemTuru { get; set; } = string.Empty;
        public string Notlar { get; set; } = string.Empty;
        public string RandevuTarihi { get; set; } = string.Empty;
        public string RandevuSaati { get; set; } = string.Empty;
        public string Durum { get; set; } = "Bekliyor";

        public string CihazOzet => string.IsNullOrWhiteSpace(Cihaz) ? $"{Marka} {Model}".Trim() : Cihaz;
        public string TarihSaat => $"{RandevuTarihi} {RandevuSaati}".Trim();
        public string DurumRenk => Durum switch
        {
            "Onaylandı" => "#10B981",
            "Bekliyor" => "#F59E0B",
            "Servise Dönüştürüldü" => "#3B82F6",
            _ => "#94A3B8"
        };
    }
}

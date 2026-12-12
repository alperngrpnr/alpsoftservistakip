namespace alpsoftservistakip.Models
{
    public class StokListeDto
    {
        public int UrunID { get; set; }
        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public string UrunAdi { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string UrunTuru { get; set; }
        public string Kategori { get; set; }
        public decimal MevcutStok { get; set; }
        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }
    }

}

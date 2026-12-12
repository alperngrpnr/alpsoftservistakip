namespace alpsoftservistakip.Models
{
    public class StokUrunKaydetDto
    {
        public int UrunID { get; set; }

        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public string UrunAdi { get; set; }

        public string Marka { get; set; }
        public string Model { get; set; }

        public string UrunTuru { get; set; }
        public string Kategori { get; set; }

        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }

        public int MevcutStok { get; set; }
        public int KritikStokSeviyesi { get; set; }

        public string Aciklama { get; set; }
        public int? ToptanciID { get; set; }
        public string ToptanciAdi { get; set; }
        public bool ToptanciHesabinaIsle { get; set; }
        public decimal OdenenTutar { get; set; }
    }
}

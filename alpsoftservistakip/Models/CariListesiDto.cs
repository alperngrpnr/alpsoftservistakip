namespace alpsoftservistakip.Models
{
    public class CariListeDto
    {
        public int CariID { get; set; }

        public string AdSoyadUnvan { get; set; }

        public string BayiAdi { get; set; }

        public string YetkiliAdSoyad { get; set; }

        public string Telefon { get; set; }

        public string VergiDairesi { get; set; }

        public decimal GuncelBakiye { get; set; }

        public string BakiyeDurumu { get; set; }

        public decimal ToplamIsTutari { get; set; }

        public int ToplamIsSayisi { get; set; }

        public decimal ToplamOdemeTutari { get; set; }

        public System.DateTime? OdemeTarihi { get; set; }

        public string OdemeTarihiStr => OdemeTarihi.HasValue ? OdemeTarihi.Value.ToString("dd.MM.yyyy") : "-";
    }

}

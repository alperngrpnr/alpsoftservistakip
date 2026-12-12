namespace alpsoftservistakip.Models
{
    public class CariDetayDto
    {
        public int CariID { get; set; }
        public int SirketID { get; set; }
        public string AdSoyadUnvan { get; set; }
        public string BayiAdi { get; set; }
        public string YetkiliAdSoyad { get; set; }
        public string Telefon { get; set; }
        public string Email { get; set; }
        public string Adres { get; set; }
        public string VergiDairesi { get; set; }
        public string VergiNo { get; set; }
        public string Iban { get; set; }
        public decimal GuncelBakiye { get; set; }
        public decimal ToplamIsTutari { get; set; }
        public int ToplamIsSayisi { get; set; }
        public decimal ToplamOdemeTutari { get; set; }
        public System.DateTime? OdemeTarihi { get; set; }
    }
}

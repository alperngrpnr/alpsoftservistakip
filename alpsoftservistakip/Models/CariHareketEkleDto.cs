namespace alpsoftservistakip.Models
{
    public class CariHareketEkleDto
    {
        public int CariID { get; set; }

        public string IslemTipi { get; set; }

        public decimal Tutar { get; set; }

        public string Aciklama { get; set; }

        public string OdemeTuru { get; set; } = "Nakit";

        public System.DateTime? VadeTarihi { get; set; }
    }
}

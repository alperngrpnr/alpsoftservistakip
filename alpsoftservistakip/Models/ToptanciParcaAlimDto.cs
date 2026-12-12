namespace alpsoftservistakip.Models
{
    using System;

    public class ToptanciParcaAlimDto
    {
        public int ID { get; set; }
        public string ParcaAdi { get; set; }
        public int Adet { get; set; }
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal BorcluTutar { get; set; }
        public DateTime IslemTarihi { get; set; }
        public int? KayitID { get; set; } // Servis kaydı ID'si
    }

}

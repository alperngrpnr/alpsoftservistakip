using System;

namespace alpsoftservistakip.Models
{
    public class ToptanciListeDto
    {
        public int ID { get; set; }
        public string FirmaAdi { get; set; }
        public string Telefon { get; set; }
        public string IBAN { get; set; }
        public string Aciklama { get; set; }
        public int? BranchID { get; set; }
        public decimal GuncelBorc { get; set; }
        public int DonemAlimSayisi { get; set; }
        public decimal DonemAlisTutar { get; set; }

        public override string ToString()
        {
            return FirmaAdi ?? "";
        }
    }

    public class ToptanciAlimGecmisiDto
    {
        public int ID { get; set; }
        public int ToptanciID { get; set; }
        public string ToptanciFirmaAdi { get; set; }
        public string ParcaAdi { get; set; }
        public int Adet { get; set; }
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal BorcluTutar { get; set; }
        public DateTime IslemTarihi { get; set; }
    }
}

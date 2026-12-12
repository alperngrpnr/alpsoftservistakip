namespace alpsoftservistakip.Models
{
    public class ToptanciKaydetDto
    {
        public int ID { get; set; }
        public string FirmaAdi { get; set; }
        public string Telefon { get; set; }
        public string IBAN { get; set; }
        public string Aciklama { get; set; }
        public int? BranchID { get; set; }
    }

}

namespace alpsoftservistakip.Models
{
    using System.Collections.Generic;

    public class ToptanciDetayDto
    {
        public string FirmaAdi { get; set; }
        public string Telefon { get; set; }
        public string IBAN { get; set; }

        public int ToplamAdet { get; set; }

        public decimal ToplamHarcanan { get; set; }

        public decimal ToplamBorc { get; set; }

        public string Aciklama { get; set; }



        public List<ToptanciParcaAlimDto> ParcaAlimlari { get; set; }

    }

}

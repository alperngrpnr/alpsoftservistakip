namespace alpsoftservistakip.Models
{
    using System.Collections.Generic;

    public class SatisTamamlaDto
    {
        public int? MusteriId { get; set; }
        public string OdemeTuru { get; set; }
        public string Aciklama { get; set; }
        public decimal? KasaTutarTl { get; set; }
        public decimal? Kur { get; set; }
        public int? BranchId { get; set; }

        public List<SatisKalemDto> Kalemler { get; set; }
    }
}

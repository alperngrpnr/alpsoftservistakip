namespace alpsoftservistakip.Models
{
    using System;

    public class SonSatisDto
    {
        public int SatisID { get; set; }

        public string CariAdi { get; set; }

        public decimal ToplamTutar { get; set; }

        public DateTime SatisTarihi { get; set; }

        public decimal Kur { get; set; } = 0;

        public string ToplamTutarTlGoster => Kur > 0 ? $"≈ {(ToplamTutar * Kur):N2} ₺" : "";
    }

}

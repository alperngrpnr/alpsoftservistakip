using System;

namespace alpsoftservistakip.Models
{
    public class TelefonStakuDto
    {
        public int StakuId { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string IMEI { get; set; }
        public string Renk { get; set; }
        public int ToplamAdet { get; set; }
        public int StokadaAdet { get; set; }
        public int SatilmisAdet { get; set; }
        public decimal OrtalamaAlisHiyati { get; set; }
        public decimal OrtalmaSatisHiyati { get; set; }
        public DateTime SonGuncellemeTarihi { get; set; }
    }
}

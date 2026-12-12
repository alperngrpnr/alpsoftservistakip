using System;

namespace alpsoftservistakip.Models
{
    public class MusteriAramaDto
    {
        public int CariID { get; set; }
        public string AdSoyad { get; set; }
        public string BayiAdi { get; set; }
        public string Telefon { get; set; }
        public string Email { get; set; }
        public string Adres { get; set; }
        public decimal GuncelBakiye { get; set; }
        public string Kaynak { get; set; }

        public string BakiyeMetin
        {
            get
            {
                if (GuncelBakiye > 0) return $"{GuncelBakiye:N2} ₺ Borçlu";
                if (GuncelBakiye < 0) return $"{Math.Abs(GuncelBakiye):N2} ₺ Alacaklı";
                return "0,00 ₺";
            }
        }

        public string BakiyeRenk
        {
            get
            {
                if (GuncelBakiye > 0) return "#EF4444"; // Kırmızı
                if (GuncelBakiye < 0) return "#10B981"; // Yeşil
                return "#94A3B8"; // Nötr Gri
            }
        }
    }
}

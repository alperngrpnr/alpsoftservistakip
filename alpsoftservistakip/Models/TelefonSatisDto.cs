using System;

namespace alpsoftservistakip.Models
{
    public class TelefonSatisDto
    {
        public int SatisId { get; set; }

        // Envanter Referansı
        public int EnvanterKayitId { get; set; }

        // Cihaz Bilgileri
        public string Marka { get; set; }
        public string Model { get; set; }
        public string IMEI { get; set; }
        public string Hafiza { get; set; }
        public string Ram { get; set; }
        public string Renk { get; set; }
        public decimal AlisHiyati { get; set; }
        public decimal SatisHiyati { get; set; }
        public int SatilanAdet { get; set; } = 1;

        // Müşteri Bilgileri (Satılan Kişi)
        public string MusteriAdSoyad { get; set; }
        public string MusteriTcNo { get; set; }
        public string MusteriTelefonNo { get; set; }

        // Sistem Bilgileri
        public DateTime SatisTarihi { get; set; } = DateTime.Now;
        public string Notlar { get; set; }

        // Kasa Entegrasyonu
        public bool KasayaGelirIsle { get; set; } = true;
        public string OdemeTuru { get; set; } = "Nakit"; // Nakit, Havale, Kart
    }
}

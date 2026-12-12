using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using alpsoftservistakip.Helpers;
using Newtonsoft.Json;

namespace alpsoftservistakip.Models
{
    public class TelefonFotoDto
    {
        public int FotoId { get; set; }
        public string Etiket { get; set; } = "Cihaz";
        public string FotoBase64 { get; set; }
        public int Sira { get; set; }

        [JsonIgnore]
        private BitmapImage _cachedPreview;

        [JsonIgnore]
        public ImageSource PreviewImage
        {
            get
            {
                if (_cachedPreview == null && !string.IsNullOrWhiteSpace(FotoBase64))
                    _cachedPreview = ImageHelper.Base64ToBitmapImage(FotoBase64);
                return _cachedPreview;
            }
        }
    }

    public class TelefonAlimDto
    {
        public int AlimId { get; set; }

        // Cihaz Bilgileri
        public string Marka { get; set; }
        public string Model { get; set; }
        public string IMEI { get; set; }
        public string Hafiza { get; set; }
        public string Ram { get; set; }
        public string GarantiDurumu { get; set; }
        public string Renk { get; set; }
        public string PilSagligi { get; set; }
        public string KozmetikDurum { get; set; }
        public decimal AlisHiyati { get; set; }
        public decimal SatisHiyati { get; set; }
        public int Adedi { get; set; } = 1;

        // Fotoğraf
        public string FotoBase64 { get; set; }
        public byte[] CihazFotografi { get; set; }
        public List<TelefonFotoDto> Fotograflar { get; set; }

        // Müşteri Bilgileri (Alınan Kişi)
        public string MusteriAdSoyad { get; set; }
        public string MusteriTcNo { get; set; }
        public string MusteriTelefonNo { get; set; }

        // Sistem Bilgileri
        public DateTime AlimTarihi { get; set; } = DateTime.Now;
        public string Notlar { get; set; }

        // Kasa Entegrasyonu
        public bool KasayaGiderIsle { get; set; } = false;
        public string OdemeTuru { get; set; } = "Nakit";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using alpsoftservistakip.Helpers;

namespace alpsoftservistakip.Models
{
    public class TelefonEnvanterDto
    {
        public int EnvanterKayitId { get; set; }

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

        // Fotoğraf Bilgileri
        public string FotoBase64 { get; set; }
        public int FotoSayisi { get; set; }
        public List<TelefonFotoDto> Fotograflar { get; set; }
        public string FotoYolu { get; set; }
        public byte[] CihazFotografi { get; set; }
        public string StatusFotografi { get; set; }

        // Alış Bilgileri
        public int AlisFirmaId { get; set; }
        public string AlisMusteriAdSoyad { get; set; }
        public string AlisMusteriTcNo { get; set; }
        public string AlisMusteriTelefonNo { get; set; }
        public DateTime AlisBaslamaTarihi { get; set; } = DateTime.Now;
        public int AlisDurumu { get; set; } // 0 = Stokta, 1 = Satıldı

        // Satış Bilgileri
        public int? SatisFirmaId { get; set; }
        public string SatisMusteriAdSoyad { get; set; }
        public string SatisMusteriTcNo { get; set; }
        public string SatisMusteriTelefonNo { get; set; }
        public DateTime? SatisTarihi { get; set; }
        public decimal? SatisYapilan { get; set; }

        // Ek Bilgiler & Notlar
        public string Notlar { get; set; }

        // Kayıt Bilgileri
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public string OlusturanKullanici { get; set; }
        public DateTime? GuncellenmeTarihi { get; set; }
        public string GuncellemeYapanKullanici { get; set; }

        // UI Görünüm Özellikleri (Sahibinden Tarzı & Binding)
        public string CihazAdi => $"{Marka} {Model}".Trim();

        private BitmapImage _cachedImage;
        private bool _imageAttempted = false;

        public ImageSource FotoImageSource
        {
            get
            {
                if (!_imageAttempted)
                {
                    _imageAttempted = true;
                    if (!string.IsNullOrWhiteSpace(FotoBase64))
                    {
                        _cachedImage = ImageHelper.Base64ToBitmapImage(FotoBase64);
                    }
                }
                return _cachedImage;
            }
        }

        public bool HasFoto => !string.IsNullOrWhiteSpace(FotoBase64);

        public string DonanimBilgisi
        {
            get
            {
                var list = new[] { Hafiza, Ram, Renk }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
                return list.Length > 0 ? string.Join(" / ", list) : "-";
            }
        }

        public string SahibindenEtiketler
        {
            get
            {
                var list = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrWhiteSpace(Hafiza)) list.Add(Hafiza);
                if (!string.IsNullOrWhiteSpace(Renk)) list.Add(Renk);
                if (!string.IsNullOrWhiteSpace(PilSagligi)) list.Add("Pil: " + PilSagligi);
                if (!string.IsNullOrWhiteSpace(KozmetikDurum)) list.Add(KozmetikDurum);
                if (!string.IsNullOrWhiteSpace(GarantiDurumu) && GarantiDurumu != "Yok") list.Add(GarantiDurumu);
                return string.Join(" • ", list);
            }
        }

        public bool IsStokta => AlisDurumu == 0;
        public string DurumMetni => AlisDurumu == 0 ? "Stokta" : "Satıldı";

        public decimal KarTutari
        {
            get
            {
                if (AlisDurumu == 1)
                {
                    decimal satis = SatisYapilan ?? SatisHiyati;
                    return (satis * (Adedi > 0 ? Adedi : 1)) - (AlisHiyati * (Adedi > 0 ? Adedi : 1));
                }
                else
                {
                    return (SatisHiyati * (Adedi > 0 ? Adedi : 1)) - (AlisHiyati * (Adedi > 0 ? Adedi : 1));
                }
            }
        }

        public string KarTutariFormatli
        {
            get
            {
                if (AlisDurumu == 1)
                {
                    return KarTutari >= 0 ? $"+{KarTutari:N2} ₺" : $"{KarTutari:N2} ₺";
                }
                return "-";
            }
        }

        public string AlisFiyatiFormatli => $"{AlisHiyati:N2} ₺";
        public string SatisFiyatiFormatli => $"{SatisHiyati:N2} ₺";
        public string GerceklesenSatisFormatli => SatisYapilan.HasValue ? $"{SatisYapilan.Value:N2} ₺" : "-";
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace alpsoftservistakip.Models
{
    public class TanexSablon
    {
        public string Kod { get; set; }
        public string Ad { get; set; }
        public string KagitTuru { get; set; } // "A4" veya "RULO"
        public double SayfaGenislikMm { get; set; } = 210;
        public double SayfaYukseklikMm { get; set; } = 297;
        public double EtiketGenislikMm { get; set; }
        public double EtiketYukseklikMm { get; set; }
        public int SutunSayisi { get; set; } = 1;
        public int SatirSayisi { get; set; } = 1;
        public double SolBoslukMm { get; set; }
        public double UstBoslukMm { get; set; }
        public double YatayAraMm { get; set; }
        public double DikeyAraMm { get; set; }

        public int ToplamEtiket => KagitTuru == "RULO" ? 1 : SutunSayisi * SatirSayisi;

        public override string ToString() => Ad;

        public static List<TanexSablon> GetHazirSablonlar()
        {
            return new List<TanexSablon>
            {
                // En popüler Tanex A4 etiketleri
                new TanexSablon
                {
                    Kod = "TW-2040",
                    Ad = "Tanex TW-2040 (40 Etiket - 52.5 x 29.7 mm - Kenarsız 4x10)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 52.5,
                    EtiketYukseklikMm = 29.7,
                    SutunSayisi = 4,
                    SatirSayisi = 10,
                    SolBoslukMm = 0.0,
                    UstBoslukMm = 0.0,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2044",
                    Ad = "Tanex TW-2044 (44 Etiket - 48.5 x 25.4 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 48.5,
                    EtiketYukseklikMm = 25.4,
                    SutunSayisi = 4,
                    SatirSayisi = 11,
                    SolBoslukMm = 7.0,
                    UstBoslukMm = 8.8,
                    YatayAraMm = 2.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2024",
                    Ad = "Tanex TW-2024 (24 Etiket - 64.0 x 33.8 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 64.0,
                    EtiketYukseklikMm = 33.8,
                    SutunSayisi = 3,
                    SatirSayisi = 8,
                    SolBoslukMm = 7.0,
                    UstBoslukMm = 13.3,
                    YatayAraMm = 2.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2065",
                    Ad = "Tanex TW-2065 (65 Etiket - 38.1 x 21.2 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 38.1,
                    EtiketYukseklikMm = 21.2,
                    SutunSayisi = 5,
                    SatirSayisi = 13,
                    SolBoslukMm = 9.75,
                    UstBoslukMm = 10.7,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2021",
                    Ad = "Tanex TW-2021 (21 Etiket - 63.5 x 38.1 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 63.5,
                    EtiketYukseklikMm = 38.1,
                    SutunSayisi = 3,
                    SatirSayisi = 7,
                    SolBoslukMm = 9.75,
                    UstBoslukMm = 15.1,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2016",
                    Ad = "Tanex TW-2016 (16 Etiket - 105.0 x 37.0 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 105.0,
                    EtiketYukseklikMm = 37.0,
                    SutunSayisi = 2,
                    SatirSayisi = 8,
                    SolBoslukMm = 0.0,
                    UstBoslukMm = 0.5,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2014",
                    Ad = "Tanex TW-2014 (14 Etiket - 99.1 x 38.1 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 99.1,
                    EtiketYukseklikMm = 38.1,
                    SutunSayisi = 2,
                    SatirSayisi = 7,
                    SolBoslukMm = 5.9,
                    UstBoslukMm = 15.1,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2012",
                    Ad = "Tanex TW-2012 (12 Etiket - 63.5 x 72.0 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 63.5,
                    EtiketYukseklikMm = 72.0,
                    SutunSayisi = 3,
                    SatirSayisi = 4,
                    SolBoslukMm = 9.75,
                    UstBoslukMm = 4.5,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },
                new TanexSablon
                {
                    Kod = "TW-2084",
                    Ad = "Tanex TW-2084 (84 Etiket - 46.0 x 11.1 mm)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 46.0,
                    EtiketYukseklikMm = 11.1,
                    SutunSayisi = 4,
                    SatirSayisi = 21,
                    SolBoslukMm = 13.0,
                    UstBoslukMm = 31.9,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },

                // Rulo Termal Barkod Yazıcı Etiketleri
                new TanexSablon
                {
                    Kod = "RULO-50x30",
                    Ad = "Termal Rulo (50 x 30 mm)",
                    KagitTuru = "RULO",
                    SayfaGenislikMm = 50,
                    SayfaYukseklikMm = 30,
                    EtiketGenislikMm = 50,
                    EtiketYukseklikMm = 30,
                    SutunSayisi = 1,
                    SatirSayisi = 1,
                    SolBoslukMm = 0,
                    UstBoslukMm = 0
                },
                new TanexSablon
                {
                    Kod = "RULO-40x20",
                    Ad = "Termal Rulo (40 x 20 mm - Küçük)",
                    KagitTuru = "RULO",
                    SayfaGenislikMm = 40,
                    SayfaYukseklikMm = 20,
                    EtiketGenislikMm = 40,
                    EtiketYukseklikMm = 20,
                    SutunSayisi = 1,
                    SatirSayisi = 1,
                    SolBoslukMm = 0,
                    UstBoslukMm = 0
                },
                new TanexSablon
                {
                    Kod = "RULO-60x40",
                    Ad = "Termal Rulo (60 x 40 mm - Geniş)",
                    KagitTuru = "RULO",
                    SayfaGenislikMm = 60,
                    SayfaYukseklikMm = 40,
                    EtiketGenislikMm = 60,
                    EtiketYukseklikMm = 40,
                    SutunSayisi = 1,
                    SatirSayisi = 1,
                    SolBoslukMm = 0,
                    UstBoslukMm = 0
                },
                new TanexSablon
                {
                    Kod = "RULO-80x50",
                    Ad = "Termal Rulo (80 x 50 mm - Koli/Raf)",
                    KagitTuru = "RULO",
                    SayfaGenislikMm = 80,
                    SayfaYukseklikMm = 50,
                    EtiketGenislikMm = 80,
                    EtiketYukseklikMm = 50,
                    SutunSayisi = 1,
                    SatirSayisi = 1,
                    SolBoslukMm = 0,
                    UstBoslukMm = 0
                },

                // 40'lı Kenarsız A4 Etiketi (4x10)
                new TanexSablon
                {
                    Kod = "A4-40-52x29",
                    Ad = "Tanex / A4 40'lı (52.5 x 29.7 mm - Kenarsız 4x10)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 52.5,
                    EtiketYukseklikMm = 29.7,
                    SutunSayisi = 4,
                    SatirSayisi = 10,
                    SolBoslukMm = 0.0,
                    UstBoslukMm = 0.0,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                },

                // Özel Şablon
                new TanexSablon
                {
                    Kod = "OZEL",
                    Ad = "⚙️ Özel Şablon (Manuel Milimetre Ayarı)",
                    KagitTuru = "A4",
                    EtiketGenislikMm = 52.5,
                    EtiketYukseklikMm = 29.7,
                    SutunSayisi = 4,
                    SatirSayisi = 10,
                    SolBoslukMm = 0.0,
                    UstBoslukMm = 0.0,
                    YatayAraMm = 0.0,
                    DikeyAraMm = 0.0
                }
            };
        }
    }

    public class BarkodBasimUrun : INotifyPropertyChanged
    {
        public int UrunID { get; set; }
        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public string UrunAdi { get; set; }
        public decimal SatisFiyati { get; set; }
        public decimal MevcutStok { get; set; }

        private int _basimAdet = 1;
        public int BasimAdet
        {
            get => _basimAdet;
            set
            {
                if (_basimAdet != value && value >= 0)
                {
                    _basimAdet = value;
                    OnPropertyChanged(nameof(BasimAdet));
                }
            }
        }

        private bool _secili = true;
        public bool Secili
        {
            get => _secili;
            set
            {
                if (_secili != value)
                {
                    _secili = value;
                    OnPropertyChanged(nameof(Secili));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }
}

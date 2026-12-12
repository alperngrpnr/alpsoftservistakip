using System;
using System.Collections.Generic;

namespace alpsoftservistakip.Helpers
{
    public class YetkiBilgisi
    {
        public string Kod { get; set; }
        public string Baslik { get; set; }
        public string Aciklama { get; set; }
        public string Kategori { get; set; }
        public string Icon { get; set; }
        public bool Secili { get; set; }
    }

    public static class YetkiSabitleri
    {
        // Servis Yönetimi
        public const string Kayitlar = "Kayitlar";
        public const string KayitOlustur = "KayitOlustur";
        public const string DisServis = "DisServis";
        public const string Randevular = "Randevular";
        public const string TopluMesaj = "TopluMesaj";

        // Stok & Toptancı
        public const string StokTakibi = "StokTakibi";
        public const string HizliSatis = "HizliSatis";
        public const string TelefonEnvanter = "TelefonEnvanter";
        public const string SatisGecmisi = "SatisGecmisi";
        public const string ToptanciYonetimi = "ToptanciYonetimi";

        // Kasa & Finans
        public const string KasaTakibi = "KasaTakibi";
        public const string AylikMuhasebe = "AylikMuhasebe";
        public const string CariTakip = "CariTakip";
        public const string VeresiyeDefteri = "VeresiyeDefteri";
        public const string Doviz = "Doviz";

        // Sistem
        public const string SubeYonetimi = "SubeYonetimi";
        public const string Ayarlar = "Ayarlar";

        public static List<YetkiBilgisi> TumYetkileriGetir()
        {
            return new List<YetkiBilgisi>
            {
                // Servis Yönetimi
                new YetkiBilgisi { Kod = Kayitlar, Baslik = "Servis Kayıtları", Aciklama = "Cihaz kabul listesi ve durum takibi", Kategori = "Servis Yönetimi", Icon = "\uE14C" },
                new YetkiBilgisi { Kod = KayitOlustur, Baslik = "Yeni Kayıt Oluştur", Aciklama = "Yeni servis fişi ve müşteri kaydı açma", Kategori = "Servis Yönetimi", Icon = "\uE710" },
                new YetkiBilgisi { Kod = DisServis, Baslik = "Dış Servisler", Aciklama = "Başka servise gönderilen cihazların takibi", Kategori = "Servis Yönetimi", Icon = "\uE72D" },
                new YetkiBilgisi { Kod = Randevular, Baslik = "Randevular", Aciklama = "Servis randevu takvimi ve ajanda", Kategori = "Servis Yönetimi", Icon = "\uE787" },
                new YetkiBilgisi { Kod = TopluMesaj, Baslik = "Toplu Mesaj (WhatsApp)", Aciklama = "Müşterilere toplu bildirim ve duyuru gönderme", Kategori = "Servis Yönetimi", Icon = "\uE134" },

                // Stok & Toptancı
                new YetkiBilgisi { Kod = StokTakibi, Baslik = "Stok Takibi & Ürünler", Aciklama = "Yedek parça, ürün listesi ve stok girişi", Kategori = "Stok & Toptancı", Icon = "\uE8B1" },
                new YetkiBilgisi { Kod = HizliSatis, Baslik = "Hızlı Satış", Aciklama = "Perakende ve barkodlu ürün satışı", Kategori = "Stok & Toptancı", Icon = "\uE7BF" },
                new YetkiBilgisi { Kod = TelefonEnvanter, Baslik = "Telefon Envanteri", Aciklama = "2. El ve Sıfır telefon alım-satım takibi", Kategori = "Stok & Toptancı", Icon = "\uE8EA" },
                new YetkiBilgisi { Kod = SatisGecmisi, Baslik = "Satış Geçmişi", Aciklama = "Yapılan satışların listesi ve faturaları", Kategori = "Stok & Toptancı", Icon = "\uE81C" },
                new YetkiBilgisi { Kod = ToptanciYonetimi, Baslik = "Toptancı Yönetimi", Aciklama = "Toptancı carileri, parça alımları ve borçlar", Kategori = "Stok & Toptancı", Icon = "\uE81E" },

                // Kasa & Finans
                new YetkiBilgisi { Kod = KasaTakibi, Baslik = "Günlük Kasa Takibi", Aciklama = "Nakit, POS, banka gelir-gider ve kasa devri", Kategori = "Kasa & Finans", Icon = "\uE8C7" },
                new YetkiBilgisi { Kod = AylikMuhasebe, Baslik = "Aylık Muhasebe", Aciklama = "Gelir-gider tabloları ve kâr/zarar analizleri", Kategori = "Kasa & Finans", Icon = "\uE9D9" },
                new YetkiBilgisi { Kod = CariTakip, Baslik = "Cari Hesap Takibi", Aciklama = "Müşteri hesapları, borç-alacak ve ekstreler", Kategori = "Kasa & Finans", Icon = "\uE716" },
                new YetkiBilgisi { Kod = VeresiyeDefteri, Baslik = "Veresiye Defteri", Aciklama = "Açık veresiye borçları ve tahsilat takibi", Kategori = "Kasa & Finans", Icon = "\uE138" },
                new YetkiBilgisi { Kod = Doviz, Baslik = "Döviz Hesaplayıcı", Aciklama = "Canlı döviz kurları ve çevirici", Kategori = "Kasa & Finans", Icon = "\uE1D0" },

                // Sistem
                new YetkiBilgisi { Kod = SubeYonetimi, Baslik = "Şube Yönetimi", Aciklama = "Şube listesi ve şubeler arası transfer", Kategori = "Sistem & Ayarlar", Icon = "\uE7F4" },
                new YetkiBilgisi { Kod = Ayarlar, Baslik = "Kişisel / Firma Ayarları", Aciklama = "Genel program ve firma ayarları", Kategori = "Sistem & Ayarlar", Icon = "\uE713" },
            };
        }

        public static string VarsayilanTumYetkiler()
        {
            var list = TumYetkileriGetir();
            var codes = new List<string>();
            foreach (var item in list) codes.Add(item.Kod);
            return string.Join(",", codes);
        }
    }
}


using System;
using System.Windows;

namespace alpsoftservistakip.Models
{
    public class ServisKayitFisiData
    {
        public int KayitID { get; set; }
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public string IsimSoyisim { get; set; }
        public string CepTelefonu { get; set; }
        public string BayiAdi { get; set; }
        public string SirketAdi { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string Ariza { get; set; }
        public string YapilanIslem { get; set; }
        public string ImeiNo { get; set; }
        public string ServisDurumu { get; set; }
        public string IlgiliTeknisyen { get; set; }
        public string EkBilgiler { get; set; }
        public string FiyatBilgisi { get; set; }

        public string SirketKisaAdi
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SirketAdi)) return SirketAdi.Trim().ToUpper();
                string gecerli = Services.NotificationService.GetGecerliFirmaAdi();
                if (!string.IsNullOrWhiteSpace(gecerli)) return gecerli.Trim().ToUpper();
                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.AdSoyad)) return Class1.AktifKullanici.AdSoyad.Trim().ToUpper();
                return "TEKNİK SERVİS";
            }
        }

        public string SirketTamAdi
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SirketAdi)) return SirketAdi.Trim().ToUpper();
                string gecerli = Services.NotificationService.GetGecerliFirmaAdi();
                if (!string.IsNullOrWhiteSpace(gecerli)) return gecerli.Trim().ToUpper();
                return "TEKNİK SERVİS VE BİLİŞİM HİZMETLERİ";
            }
        }

        public string IletisimBilgisi => Class1.AktifKullanici?.IletisimBilgisi ?? "Müşteri İletişim & Destek Servisi";

        public string AltBilgiNotu => $"{SirketKisaAdi} • Resmi Müşteri Nüshasıdır";

        public string FormattedKayitNo => KayitID > 0 ? $"SRV-{KayitID:D6}" : "SRV-YENİ";
        public string FormattedTarih => KayitTarihi.ToString("dd.MM.yyyy HH:mm");
        public string CihazBilgisi => $"{Marka} {Model}".Trim();

        public string IsimSoyisimGoster => string.IsNullOrWhiteSpace(IsimSoyisim) ? "-" : IsimSoyisim.Trim();
        public string CepTelefonuGoster => string.IsNullOrWhiteSpace(CepTelefonu) ? "-" : CepTelefonu.Trim();
        public string BayiAdiGoster => string.IsNullOrWhiteSpace(BayiAdi) ? "Merkez / Bireysel" : BayiAdi.Trim();
        public string CihazBilgisiGoster
        {
            get
            {
                string c = $"{Marka} {Model}".Trim();
                return string.IsNullOrWhiteSpace(c) ? "-" : c;
            }
        }
        public string ImeiNoGoster => string.IsNullOrWhiteSpace(ImeiNo) ? "Belirtilmedi" : ImeiNo.Trim();
        public string ServisDurumuGoster
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ServisDurumu)) return "İşlem Bekliyor";
                if (ServisDurumu.Equals("Bitti", StringComparison.OrdinalIgnoreCase)) return "Teslim Edildi";
                return ServisDurumu;
            }
        }
        public string IlgiliTeknisyenGoster => string.IsNullOrWhiteSpace(IlgiliTeknisyen) ? "Atanmadı" : IlgiliTeknisyen.Trim();
        public string ArizaGoster => string.IsNullOrWhiteSpace(Ariza) ? "Belirtilmedi" : Ariza.Trim();
        public string YapilanIslemGoster => string.IsNullOrWhiteSpace(YapilanIslem) ? "" : YapilanIslem.Trim();
        public Visibility YapilanIslemVisibility => string.IsNullOrWhiteSpace(YapilanIslem) ? Visibility.Collapsed : Visibility.Visible;
        public string EkBilgilerGoster => string.IsNullOrWhiteSpace(EkBilgiler) ? "Yok" : EkBilgiler.Trim();
        public string FiyatBilgisiGoster => string.IsNullOrWhiteSpace(FiyatBilgisi) ? "Fiyat Alınacak" : FiyatBilgisi.Trim();

        public System.Windows.Media.DrawingImage BarkodResmi
        {
            get
            {
                // Optik okuyucu ve ekranda net okunabilir Code 128 barkodu
                string barkodMetni = KayitID > 0 ? $"SRV-{KayitID:D6}" : "SRV-000001";
                return alpsoftservistakip.Helpers.BarcodeGenerator.GenerateBarcodeImage(barkodMetni, 220, 50, false);
            }
        }

        public string TakipUrl => alpsoftservistakip.Helpers.ApiConfig.GetTakipUrl(KayitID > 0 ? KayitID : 1);

        public System.Windows.Media.ImageSource QrKodResmi
        {
            get
            {
                return alpsoftservistakip.Helpers.QrCodeHelper.GetQrCodeImage(TakipUrl, 200);
            }
        }
    }
}

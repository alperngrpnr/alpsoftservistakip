namespace alpsoftservistakip
{
    public static class Class1
    {
        public static string JwtToken { get; set; }
        public static KullaniciModel AktifKullanici { get; set; } = new KullaniciModel();
        // Bazı kodlarınızda 'Bilgi' olarak çağırdığınız için bunu da ekledik
        public static KullaniciModel Bilgi { get; set; } = AktifKullanici;

        // Aktif Seçili Şube (0: Tüm Şubeler / Merkez)
        public static int AktifSubeId { get; set; } = 0;
        public static string AktifSubeAdi { get; set; } = "Tüm Şubeler";
    }

    public class KullaniciModel
    {
        public int ID { get; set; }
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; } = 1;
        public int SirketID { get; set; }
        public string AdSoyad { get; set; }
        public string KullaniciAdi { get; set; }
        public string SirketAdi { get; set; }
        public string Email { get; set; }
        public string Telefon { get; set; }
        public bool IsAdmin { get; set; }
        public bool HasStokTakibi { get; set; }

        public string SirketTelefon { get; set; }
        public string SirketAdres { get; set; }
        public string VergiDairesi { get; set; }
        public string VergiNo { get; set; }
        public string LogoUrl { get; set; }
        public string Iban { get; set; }
        public string GoogleYorumUrl { get; set; }
        public string Permissions { get; set; }

        public bool HasPermission(string permissionKey)
        {
            if (IsAdmin) return true; // Yönetici her bölüme tam yetkilidir
            if (string.IsNullOrWhiteSpace(Permissions)) return true; // Henüz kısıtlama girilmemişse varsayılan erişim açık

            string[] parts = Permissions.Split(new[] { ',', ';', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                if (p.Trim().Equals(permissionKey.Trim(), System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public string SirketKisaAdi
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SirketAdi)) return SirketAdi.Trim().ToUpper();
                string gecerli = Services.NotificationService.GetGecerliFirmaAdi();
                if (!string.IsNullOrWhiteSpace(gecerli)) return gecerli.Trim().ToUpper();
                if (!string.IsNullOrWhiteSpace(AdSoyad)) return AdSoyad.Trim().ToUpper();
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

        public string IletisimBilgisi
        {
            get
            {
                string tel = !string.IsNullOrWhiteSpace(SirketTelefon) ? SirketTelefon : Services.NotificationService.GetGecerliFirmaTelefon();
                string mail = !string.IsNullOrWhiteSpace(Email) ? Email : Services.NotificationService.GetGecerliEmail();

                if (!string.IsNullOrWhiteSpace(tel) && !string.IsNullOrWhiteSpace(mail))
                    return $"İletişim & Destek: {tel} • {mail}";
                if (!string.IsNullOrWhiteSpace(tel))
                    return $"İletişim & Destek: {tel}";
                if (!string.IsNullOrWhiteSpace(mail))
                    return $"İletişim & Destek: {mail}";
                return "Müşteri İletişim & Destek Servisi";
            }
        }

        public string AltBilgiNotu => $"{SirketKisaAdi} • Resmi Müşteri Nüshasıdır";
    }
}

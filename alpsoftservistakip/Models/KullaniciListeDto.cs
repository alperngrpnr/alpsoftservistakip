namespace alpsoftservistakip.Models
{
    public class KullaniciListeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Permissions { get; set; }
        public bool AllowMobileAccess { get; set; }

        public string MobilDurumText => AllowMobileAccess ? "📱 Açık (+1 Hak)" : "Kapalı";
        public string MobilBtnText => AllowMobileAccess ? "📱 KAPAT" : "📱 MOBİL AÇ";
        public string MobilBtnBg => AllowMobileAccess ? "#059669" : "#1E293B";
        public string MobilBtnFg => AllowMobileAccess ? "#FFFFFF" : "#FBBF24";

        public bool IsAdmin => !string.IsNullOrWhiteSpace(Role) && Role.Equals("Admin", System.StringComparison.OrdinalIgnoreCase);

        public string YetkiOzeti
        {
            get
            {
                if (IsAdmin) return "👑 Yönetici (Tam Yetkili)";
                if (string.IsNullOrWhiteSpace(Permissions)) return "🌐 Tam Yetkili (Varsayılan)";
                var parts = Permissions.Split(new[] { ',', ';', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
                return $"🔒 {parts.Length} Bölüm Yetkili";
            }
        }
    }
}

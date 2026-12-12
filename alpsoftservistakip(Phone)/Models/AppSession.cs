namespace alpsoftservistakip_Phone_.Models
{
    /// <summary>
    /// Oturum bilgilerini uygulama genelinde tutan statik sınıf.
    /// Token SecureStorage'da saklanır, bu sınıf çalışma zamanı erişimi için kullanılır.
    /// </summary>
    public static class AppSession
    {
        public const string TOKEN_KEY = "alpsoft_jwt_token";
        public const string EMAIL_KEY = "alpsoft_saved_email";
        public const string BIOMETRIC_ENABLED_KEY = "alpsoft_biometric_enabled";
        public const string BRANCH_ID_KEY = "alpsoft_branch_id";

        public static string Token { get; set; } = string.Empty;
        public static string FullName { get; set; } = string.Empty;
        public static string Role { get; set; } = string.Empty;
        public static int UserId { get; set; }
        public static int CompanyId { get; set; }
        public static string CompanyName { get; set; } = string.Empty;
        public static string Email { get; set; } = string.Empty;
        public static bool HasStokTakibi { get; set; }
        public static string CompanyPhone { get; set; } = string.Empty;
        public static string CompanyAddress { get; set; } = string.Empty;
        public static string Permissions { get; set; } = string.Empty;
        public static int ActiveBranchId { get; set; }
        public static string ActiveBranchName { get; set; } = "Tüm Şubeler";

        public static bool IsLoggedIn => !string.IsNullOrWhiteSpace(Token);
        public static bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);

        public static bool HasPermission(string permissionCode)
        {
            if (IsAdmin) return true;
            if (string.IsNullOrWhiteSpace(Permissions) || string.IsNullOrWhiteSpace(permissionCode)) return false;
            return Permissions.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Any(p => string.Equals(p.Trim(), permissionCode.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// LoginResponse'dan session doldurup token'ı SecureStorage'a kaydeder.
        /// </summary>
        public static async Task SaveSessionAsync(LoginResponse response)
        {
            Token = response.Token;
            FullName = response.FullName;
            Role = response.Role;
            UserId = response.UserId;
            CompanyId = response.CompanyId;
            CompanyName = response.CompanyName;
            Email = response.Email;
            HasStokTakibi = response.HasStokTakibi;
            CompanyPhone = response.CompanyPhone;
            CompanyAddress = response.CompanyAddress;
            Permissions = response.Permissions ?? string.Empty;

            try { await SecureStorage.Default.SetAsync(TOKEN_KEY, response.Token); }
            catch { Preferences.Default.Set(TOKEN_KEY, response.Token ?? ""); }
            Preferences.Default.Set("alpsoft_fullname", FullName ?? "");
            Preferences.Default.Set("alpsoft_role", Role ?? "");
            Preferences.Default.Set("alpsoft_userid", UserId);
            Preferences.Default.Set("alpsoft_companyid", CompanyId);
            Preferences.Default.Set("alpsoft_companyname", CompanyName ?? "");
            Preferences.Default.Set("alpsoft_email", Email ?? "");
            Preferences.Default.Set("alpsoft_hasstok", HasStokTakibi);
            Preferences.Default.Set("alpsoft_phone", CompanyPhone ?? "");
            Preferences.Default.Set("alpsoft_address", CompanyAddress ?? "");
            Preferences.Default.Set("alpsoft_permissions", Permissions ?? "");
        }

        /// <summary>
        /// Uygulama açılışında SecureStorage'dan token ve Preferences'dan kullanıcı bilgilerini yükler.
        /// </summary>
        public static async Task<bool> TryLoadSavedTokenAsync()
        {
            try
            {
                string? saved = null;
                try { saved = await SecureStorage.Default.GetAsync(TOKEN_KEY); } catch { }
                if (string.IsNullOrEmpty(saved))
                    saved = Preferences.Default.Get(TOKEN_KEY, "");
                if (!string.IsNullOrEmpty(saved))
                {
                    Token = saved;
                    FullName = Preferences.Default.Get("alpsoft_fullname", "");
                    Role = Preferences.Default.Get("alpsoft_role", "");
                    UserId = Preferences.Default.Get("alpsoft_userid", 0);
                    CompanyId = Preferences.Default.Get("alpsoft_companyid", 0);
                    CompanyName = Preferences.Default.Get("alpsoft_companyname", "");
                    Email = Preferences.Default.Get("alpsoft_email", "");
                    HasStokTakibi = Preferences.Default.Get("alpsoft_hasstok", false);
                    CompanyPhone = Preferences.Default.Get("alpsoft_phone", "");
                    CompanyAddress = Preferences.Default.Get("alpsoft_address", "");
                    Permissions = Preferences.Default.Get("alpsoft_permissions", "");
                    TryHydrateFromJwt(saved);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static void TryHydrateFromJwt(string jwt)
        {
            try
            {
                var parts = jwt.Split('.');
                if (parts.Length < 2) return;
                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                switch (payload.Length % 4)
                {
                    case 2: payload += "=="; break;
                    case 3: payload += "="; break;
                }
                var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
                var obj = Newtonsoft.Json.Linq.JObject.Parse(json);
                if (string.IsNullOrWhiteSpace(FullName))
                    FullName = obj["FullName"]?.ToString() ?? obj["unique_name"]?.ToString() ?? obj["name"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(Email))
                    Email = obj["Email"]?.ToString() ?? obj["email"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(Role))
                    Role = obj["role"]?.ToString() ?? obj["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(CompanyName))
                    CompanyName = obj["CompanyName"]?.ToString() ?? "";
                if (CompanyId == 0 && int.TryParse(obj["CompanyId"]?.ToString(), out var cid))
                    CompanyId = cid;
            }
            catch { }
        }

        /// <summary>
        /// Oturumu kapatır, tüm verileri temizler.
        /// </summary>
        public static async Task LogoutAsync()
        {
            Token = string.Empty;
            FullName = string.Empty;
            Role = string.Empty;
            UserId = 0;
            CompanyId = 0;
            CompanyName = string.Empty;
            Email = string.Empty;
            HasStokTakibi = false;
            CompanyPhone = string.Empty;
            CompanyAddress = string.Empty;
            Permissions = string.Empty;
            ActiveBranchId = 0;
            ActiveBranchName = "Tüm Şubeler";

            try { await SecureStorage.Default.SetAsync(TOKEN_KEY, string.Empty); } catch { }
            Preferences.Default.Remove(TOKEN_KEY);
            Preferences.Default.Remove("alpsoft_fullname");
            Preferences.Default.Remove("alpsoft_role");
            Preferences.Default.Remove("alpsoft_userid");
            Preferences.Default.Remove("alpsoft_companyid");
            Preferences.Default.Remove("alpsoft_companyname");
            Preferences.Default.Remove("alpsoft_email");
            Preferences.Default.Remove("alpsoft_permissions");
        }

        /// <summary>
        /// Biyometrik giriş aktif mi?
        /// </summary>
        public static async Task<bool> IsBiometricEnabledAsync()
        {
            try
            {
                var val = await SecureStorage.Default.GetAsync(BIOMETRIC_ENABLED_KEY);
                if (!string.IsNullOrEmpty(val))
                    return val == "true";
            }
            catch { }
            return Preferences.Default.Get(BIOMETRIC_ENABLED_KEY, "false") == "true";
        }

        /// <summary>
        /// Biyometrik giriş tercihini kaydeder.
        /// </summary>
        public static async Task SetBiometricEnabledAsync(bool enabled)
        {
            var str = enabled ? "true" : "false";
            try { await SecureStorage.Default.SetAsync(BIOMETRIC_ENABLED_KEY, str); }
            catch { Preferences.Default.Set(BIOMETRIC_ENABLED_KEY, str); }
        }
    }
}

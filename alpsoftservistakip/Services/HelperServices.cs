using System;
using System.Diagnostics;
using System.IO;

namespace alpsoftservistakip.Services
{
    /// <summary>
    /// Basit logging servisi - NLog/Serilog öncesi geçici çözüm
    /// Production'a geçmeden önce NLog'a migrate edilmeli
    /// </summary>
    public static class LoggerService
    {
        private static readonly string _logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ALPSOFT",
            "Logs"
        );

        static LoggerService()
        {
            try
            {
                if (!Directory.Exists(_logPath))
                    Directory.CreateDirectory(_logPath);
            }
            catch { /* Ignore */ }
        }

        /// <summary>
        /// Hata mesajını logla
        /// </summary>
        public static void LogError(string message, Exception ex = null)
        {
            Log("ERROR", message, ex);
            Debug.WriteLine($"[ERROR] {message} {ex?.Message}");
        }

        /// <summary>
        /// Bilgi mesajını logla
        /// </summary>
        public static void LogInfo(string message)
        {
            Log("INFO", message, null);
            Debug.WriteLine($"[INFO] {message}");
        }

        /// <summary>
        /// Uyarı mesajını logla
        /// </summary>
        public static void LogWarning(string message)
        {
            Log("WARN", message, null);
            Debug.WriteLine($"[WARN] {message}");
        }

        /// <summary>
        /// Debug mesajını logla (only in Debug mode)
        /// </summary>
        public static void LogDebug(string message)
        {
#if DEBUG
            Log("DEBUG", message, null);
            Debug.WriteLine($"[DEBUG] {message}");
#endif
        }

        private static void Log(string level, string message, Exception ex)
        {
            try
            {
                string fileName = Path.Combine(_logPath, $"{DateTime.Now:yyyy-MM-dd}.log");
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";

                if (ex != null)
                    logEntry += $"\n    Exception: {ex.GetType().Name}\n    Message: {ex.Message}\n    StackTrace: {ex.StackTrace}";

                File.AppendAllText(fileName, logEntry + Environment.NewLine);
            }
            catch { /* Dosyaya yazma başarısız ise sessizce geç */ }
        }

        /// <summary>
        /// Son günlerin log dosyalarını temizle
        /// </summary>
        public static void CleanOldLogs(int daysToKeep = 30)
        {
            try
            {
                if (!Directory.Exists(_logPath))
                    return;

                var cutoffDate = DateTime.Now.AddDays(-daysToKeep);
                var files = Directory.GetFiles(_logPath, "*.log");

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.LastWriteTime < cutoffDate)
                        fileInfo.Delete();
                }
            }
            catch { /* Ignore */ }
        }
    }

    /// <summary>
    /// Input validasyon helper'ı
    /// </summary>
    public static class ValidationHelper
    {
        /// <summary>
        /// Null veya boş string kontrolü
        /// </summary>
        public static bool IsNullOrEmpty(string value)
            => string.IsNullOrWhiteSpace(value);

        /// <summary>
        /// Email formatı kontrolü
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (IsNullOrEmpty(email))
                return false;

            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Pozitif tam sayı kontrolü
        /// </summary>
        public static bool IsPositiveInteger(string value, out int result)
        {
            result = 0;
            if (IsNullOrEmpty(value))
                return false;

            if (!int.TryParse(value, out result) || result <= 0)
                return false;

            return true;
        }

        /// <summary>
        /// Pozitif ondalık sayı kontrolü
        /// </summary>
        public static bool IsPositiveDecimal(string value, out decimal result)
        {
            result = 0m;
            if (IsNullOrEmpty(value))
                return false;

            return alpsoftservistakip.Helpers.PriceParser.TryParse(value, out result) && result > 0;
        }

        /// <summary>
        /// Telefon numarası kontrolü (Türkiye formatı)
        /// </summary>
        public static bool IsValidTurkishPhone(string phone)
        {
            if (IsNullOrEmpty(phone))
                return false;

            // 0 ile başlamalı, 10 haneli olmalı veya +90 ile başlayabilir
            var cleaned = phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
            return System.Text.RegularExpressions.Regex.IsMatch(
                cleaned,
                @"^(\+90|0)?[1-9]\d{9}$"
            );
        }

        /// <summary>
        /// IBAN formatı kontrolü
        /// </summary>
        public static bool IsValidIBAN(string iban)
        {
            if (IsNullOrEmpty(iban))
                return false;

            iban = iban.Replace(" ", "").ToUpper();

            // Türkiye IBAN: TR + 24 hane
            if (!iban.StartsWith("TR") || iban.Length != 26)
                return false;

            return int.TryParse(iban.Substring(2), out _);
        }

        /// <summary>
        /// Tarih formatı kontrolü
        /// </summary>
        public static bool IsValidDate(string date, out DateTime result)
        {
            result = DateTime.MinValue;

            if (IsNullOrEmpty(date))
                return false;

            // Türkçe format: dd.MM.yyyy
            return DateTime.TryParseExact(
                date,
                new[] { "dd.MM.yyyy", "dd/MM/yyyy", "yyyy-MM-dd" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out result
            );
        }
    }

    /// <summary>
    /// Şifre hashleme servisi - SHA256 + Salt
    /// TODO: PBKDF2 veya bcrypt'e geçilmeli
    /// </summary>
    public static class PasswordHelper
    {
        /// <summary>
        /// Geçici çözüm - salt olmadan SHA256
        /// WARNING: Production'da kullanmayın!
        /// </summary>
        [Obsolete("Salt olmayan SHA256 güvenli değildir. PBKDF2 kullanın.")]
        public static string HashPasswordLegacy(string password)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hashedBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        /// <summary>
        /// İyileştirilmiş: Salt ile PBKDF2
        /// </summary>
        public static (string hash, string salt) HashPasswordSecure(string password)
        {
            using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
            {
                byte[] salt = new byte[32];
                rng.GetBytes(salt);

                using (var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(
                    password,
                    salt,
                    10000,
                    System.Security.Cryptography.HashAlgorithmName.SHA256))
                {
                    byte[] hash = pbkdf2.GetBytes(32);
                    return (
                        Convert.ToBase64String(hash),
                        Convert.ToBase64String(salt)
                    );
                }
            }
        }

        /// <summary>
        /// Şifreyi salt ile karşılaştır
        /// </summary>
        public static bool VerifyPassword(string password, string hash, string salt)
        {
            byte[] saltBytes = Convert.FromBase64String(salt);

            using (var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(
                password,
                saltBytes,
                10000,
                System.Security.Cryptography.HashAlgorithmName.SHA256))
            {
                byte[] hashBytes = pbkdf2.GetBytes(32);
                string computedHash = Convert.ToBase64String(hashBytes);

                return computedHash == hash;
            }
        }
    }
}

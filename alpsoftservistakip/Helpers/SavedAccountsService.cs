using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace alpsoftservistakip.Helpers
{
    public class SavedUserAccount
    {
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string EncryptedPasswordBase64 { get; set; } = string.Empty;
        public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        public string DisplayName => !string.IsNullOrWhiteSpace(FullName) ? FullName : Email;

        [JsonIgnore]
        public string Subtitle => !string.IsNullOrWhiteSpace(CompanyName) && !string.Equals(CompanyName, FullName, StringComparison.OrdinalIgnoreCase)
            ? $"{CompanyName} · {Email}"
            : Email;

        [JsonIgnore]
        public string RoleBadge => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Yönetici" : "Personel";

        [JsonIgnore]
        public string Initials
        {
            get
            {
                string src = !string.IsNullOrWhiteSpace(FullName) ? FullName : Email;
                if (string.IsNullOrWhiteSpace(src)) return "?";
                var parts = src.Trim().Split(new[] { ' ', '.', '_', '-', '@' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    return (parts[0][0].ToString() + parts[1][0].ToString()).ToUpperInvariant();
                return src.Trim().Substring(0, Math.Min(2, src.Trim().Length)).ToUpperInvariant();
            }
        }
    }

    /// <summary>
    /// Masaüstü uygulaması için Steam tarzı hızlı hesap değiştirme deposu.
    /// Şifreler Windows DPAPI (ProtectedData / CurrentUser) ile şifrelenerek saklanır.
    /// </summary>
    public static class SavedAccountsService
    {
        private static readonly string PrimaryStorePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AlpSoft",
            "saved_accounts.json");

        private static readonly string BackupStorePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlpSoft",
            "saved_accounts.json");

        private const string RegistrySubKey = @"Software\AlpSoft\ServisTakip";
        private const string RegistryValueName = "SavedAccountsJson";

        public static List<SavedUserAccount> LoadAccounts()
        {
            var merged = new Dictionary<string, SavedUserAccount>(StringComparer.OrdinalIgnoreCase);

            var localList = ReadFromFile(PrimaryStorePath);
            var roamingList = ReadFromFile(BackupStorePath);
            var regList = ReadFromRegistry();

            MergeInto(merged, localList);
            MergeInto(merged, roamingList);
            MergeInto(merged, regList);

            var ordered = merged.Values
                .Where(a => !string.IsNullOrWhiteSpace(a.Email) && !string.IsNullOrWhiteSpace(a.EncryptedPasswordBase64))
                .OrderByDescending(a => a.LastUsedUtc)
                .ToList();

            // Güncelleme veya mağaza geçişi sonrası bir depo boşaldıysa tüm depoları otomatik eşitle
            if (ordered.Count > 0 &&
                (localList.Count != ordered.Count || roamingList.Count != ordered.Count || regList.Count != ordered.Count))
            {
                SaveList(ordered);
            }

            return ordered;
        }

        private static void MergeInto(Dictionary<string, SavedUserAccount> target, List<SavedUserAccount> source)
        {
            foreach (var item in source)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Email) || string.IsNullOrWhiteSpace(item.EncryptedPasswordBase64))
                    continue;

                string key = item.Email.Trim();
                if (!target.TryGetValue(key, out var existing) || item.LastUsedUtc > existing.LastUsedUtc)
                {
                    target[key] = item;
                }
            }
        }

        private static List<SavedUserAccount> ReadFromFile(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return new List<SavedUserAccount>();
                string json = File.ReadAllText(path, Encoding.UTF8);
                return DeserializeAccounts(json);
            }
            catch
            {
                return new List<SavedUserAccount>();
            }
        }

        private static List<SavedUserAccount> ReadFromRegistry()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RegistrySubKey, writable: false))
                {
                    var raw = key?.GetValue(RegistryValueName) as string;
                    if (string.IsNullOrWhiteSpace(raw))
                        return new List<SavedUserAccount>();
                    return DeserializeAccounts(raw);
                }
            }
            catch
            {
                return new List<SavedUserAccount>();
            }
        }

        private static List<SavedUserAccount> DeserializeAccounts(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<SavedUserAccount>();
            var list = JsonConvert.DeserializeObject<List<SavedUserAccount>>(json) ?? new List<SavedUserAccount>();
            return list
                .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Email) && !string.IsNullOrWhiteSpace(a.EncryptedPasswordBase64))
                .ToList();
        }

        public static void SaveOrUpdateAccount(string email, string fullName, string companyName, string role, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

            try
            {
                string normalizedEmail = email.Trim();
                byte[] plainBytes = Encoding.UTF8.GetBytes(password);
                byte[] protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
                string encryptedB64 = Convert.ToBase64String(protectedBytes);

                var list = LoadAccounts();
                var existing = list.FirstOrDefault(a => string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.Email = normalizedEmail;
                    if (!string.IsNullOrWhiteSpace(fullName)) existing.FullName = fullName.Trim();
                    if (!string.IsNullOrWhiteSpace(companyName)) existing.CompanyName = companyName.Trim();
                    if (!string.IsNullOrWhiteSpace(role)) existing.Role = role.Trim();
                    existing.EncryptedPasswordBase64 = encryptedB64;
                    existing.LastUsedUtc = DateTime.UtcNow;
                }
                else
                {
                    list.Add(new SavedUserAccount
                    {
                        Email = normalizedEmail,
                        FullName = fullName?.Trim() ?? string.Empty,
                        CompanyName = companyName?.Trim() ?? string.Empty,
                        Role = role?.Trim() ?? string.Empty,
                        EncryptedPasswordBase64 = encryptedB64,
                        LastUsedUtc = DateTime.UtcNow
                    });
                }

                SaveList(list);
            }
            catch { }
        }

        public static string DecryptPassword(SavedUserAccount account)
        {
            if (account == null || string.IsNullOrWhiteSpace(account.EncryptedPasswordBase64))
                return string.Empty;

            try
            {
                byte[] protectedBytes = Convert.FromBase64String(account.EncryptedPasswordBase64);
                byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plainBytes);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static void RemoveAccount(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return;
            try
            {
                var list = LoadAccounts()
                    .Where(a => !string.Equals(a.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                SaveList(list);
            }
            catch { }
        }

        private static void SaveList(List<SavedUserAccount> list)
        {
            var ordered = list.OrderByDescending(a => a.LastUsedUtc).ToList();
            string json = JsonConvert.SerializeObject(ordered, Formatting.Indented);

            WriteFileSafe(PrimaryStorePath, json);
            WriteFileSafe(BackupStorePath, json);

            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RegistrySubKey))
                {
                    key?.SetValue(RegistryValueName, json, RegistryValueKind.String);
                }
            }
            catch { }
        }

        private static void WriteFileSafe(string path, string json)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch { }
        }
    }
}

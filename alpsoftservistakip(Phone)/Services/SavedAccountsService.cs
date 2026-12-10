using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace alpsoftservistakip_Phone_.Services;

public sealed class SavedMobileAccount
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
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
            var src = !string.IsNullOrWhiteSpace(FullName) ? FullName : Email;
            if (string.IsNullOrWhiteSpace(src)) return "?";
            var parts = src.Trim().Split(new[] { ' ', '.', '_', '-', '@' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
            var trimmed = src.Trim();
            return trimmed[..Math.Min(2, trimmed.Length)].ToUpperInvariant();
        }
    }
}

/// <summary>
/// Mobil uygulama için Steam tarzı kayıtlı kullanıcı hesapları deposu.
/// Hesap meta bilgileri Preferences içinde, şifreler Android Keystore destekli SecureStorage içinde saklanır.
/// </summary>
public static class SavedAccountsService
{
    private const string META_KEY = "alpsoft_saved_accounts_v1";
    private static string BackupFilePath => Path.Combine(FileSystem.AppDataDirectory, "alpsoft_saved_accounts_v1.json");

    private static string PwKey(string email)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
        return "alpsoft_acct_pw_" + Convert.ToHexString(hash)[..20];
    }

    public static List<SavedMobileAccount> LoadAccounts()
    {
        var merged = new Dictionary<string, SavedMobileAccount>(StringComparer.OrdinalIgnoreCase);

        var prefList = DeserializeList(Preferences.Default.Get(META_KEY, string.Empty));
        var fileList = ReadBackupFile();

        foreach (var item in prefList.Concat(fileList))
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Email)) continue;
            var key = item.Email.Trim();
            if (!merged.TryGetValue(key, out var existing) || item.LastUsedUtc > existing.LastUsedUtc)
                merged[key] = item;
        }

        var ordered = merged.Values
            .OrderByDescending(a => a.LastUsedUtc)
            .ToList();

        if (ordered.Count > 0 && (prefList.Count != ordered.Count || fileList.Count != ordered.Count))
        {
            SaveMeta(ordered);
        }

        return ordered;
    }

    private static List<SavedMobileAccount> ReadBackupFile()
    {
        try
        {
            if (!File.Exists(BackupFilePath)) return new();
            return DeserializeList(File.ReadAllText(BackupFilePath, Encoding.UTF8));
        }
        catch
        {
            return new();
        }
    }

    private static List<SavedMobileAccount> DeserializeList(string json)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(json)) return new();
            return (JsonConvert.DeserializeObject<List<SavedMobileAccount>>(json) ?? new())
                .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Email))
                .ToList();
        }
        catch
        {
            return new();
        }
    }

    private static void SaveMeta(List<SavedMobileAccount> list)
    {
        var ordered = list.OrderByDescending(a => a.LastUsedUtc).ToList();
        var json = JsonConvert.SerializeObject(ordered);
        try { Preferences.Default.Set(META_KEY, json); } catch { }
        try { File.WriteAllText(BackupFilePath, json, Encoding.UTF8); } catch { }
    }

    public static async Task SaveOrUpdateAccountAsync(string email, string fullName, string companyName, string role, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        try
        {
            var normalized = email.Trim();
            try { await SecureStorage.Default.SetAsync(PwKey(normalized), password); }
            catch { Preferences.Default.Set(PwKey(normalized), password); }

            var list = LoadAccounts();
            var existing = list.FirstOrDefault(a => string.Equals(a.Email, normalized, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.Email = normalized;
                if (!string.IsNullOrWhiteSpace(fullName)) existing.FullName = fullName.Trim();
                if (!string.IsNullOrWhiteSpace(companyName)) existing.CompanyName = companyName.Trim();
                if (!string.IsNullOrWhiteSpace(role)) existing.Role = role.Trim();
                existing.LastUsedUtc = DateTime.UtcNow;
            }
            else
            {
                list.Add(new SavedMobileAccount
                {
                    Email = normalized,
                    FullName = fullName?.Trim() ?? string.Empty,
                    CompanyName = companyName?.Trim() ?? string.Empty,
                    Role = role?.Trim() ?? string.Empty,
                    LastUsedUtc = DateTime.UtcNow
                });
            }

            SaveMeta(list);
        }
        catch { }
    }

    public static async Task<string> GetPasswordAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return string.Empty;
        try
        {
            var val = await SecureStorage.Default.GetAsync(PwKey(email));
            if (!string.IsNullOrEmpty(val))
                return val;
        }
        catch { }
        return Preferences.Default.Get(PwKey(email), string.Empty);
    }

    public static Task RemoveAccountAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return Task.CompletedTask;
        try
        {
            try { SecureStorage.Default.Remove(PwKey(email)); } catch { }
            try { Preferences.Default.Remove(PwKey(email)); } catch { }
            var list = LoadAccounts()
                .Where(a => !string.Equals(a.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
            SaveMeta(list);
        }
        catch { }
        return Task.CompletedTask;
    }
}

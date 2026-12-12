using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip.Services
{
    public static class VeresiyeService
    {
        public static int CurrentSirketId => Class1.AktifKullanici?.SirketID > 0 ? Class1.AktifKullanici.SirketID : 3;

        public static async Task<List<CustomerDebtDto>> GetCustomersAsync(int? sirketId = null, string arama = null)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    string url = $"{ApiConfig.Api}/Veresiye/customers" + (string.IsNullOrWhiteSpace(arama) ? "" : "?arama=" + Uri.EscapeDataString(arama.Trim()));
                    var resp = await client.GetAsync(url);
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<List<CustomerDebtDto>>(json) ?? new List<CustomerDebtDto>();
                    }
                }
            }
            catch { }
            return new List<CustomerDebtDto>();
        }

        public static async Task<int> AddCustomerAsync(string fullName, string phone, int? sirketId = null)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return 0;
            using (var client = ApiClientFactory.Create())
            {
                var content = new StringContent(JsonConvert.SerializeObject(new { FullName = fullName.Trim(), Phone = phone?.Trim() }), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/customers", content);
                if (resp.IsSuccessStatusCode)
                {
                    dynamic obj = JsonConvert.DeserializeObject(await resp.Content.ReadAsStringAsync());
                    return obj?.customerId != null ? (int)obj.customerId : 0;
                }
            }
            return 0;
        }

        public static async Task<int> GetOrCreateCustomerByNamePhoneAsync(string fullName, string phone, int? sirketId = null)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return 0;
            using (var client = ApiClientFactory.Create())
            {
                var content = new StringContent(JsonConvert.SerializeObject(new { FullName = fullName.Trim(), Phone = phone?.Trim() }), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/customers/get-or-create", content);
                if (resp.IsSuccessStatusCode)
                {
                    dynamic obj = JsonConvert.DeserializeObject(await resp.Content.ReadAsStringAsync());
                    return obj?.customerId != null ? (int)obj.customerId : 0;
                }
            }
            return 0;
        }

        public static async Task<List<DebtLedgerItemDto>> GetDebtLedgerAsync(bool sadeceBorclular = true, string arama = null, int? sirketId = null)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    string url = $"{ApiConfig.Api}/Veresiye/debts?sadeceBorclular={(sadeceBorclular ? "true" : "false")}" +
                                 (string.IsNullOrWhiteSpace(arama) ? "" : "&arama=" + Uri.EscapeDataString(arama.Trim()));
                    var resp = await client.GetAsync(url);
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<List<DebtLedgerItemDto>>(json) ?? new List<DebtLedgerItemDto>();
                    }
                }
            }
            catch { }
            return new List<DebtLedgerItemDto>();
        }

        public static async Task<bool> AddVeresiyeBorcAsync(int customerId, decimal tutar, string aciklama, string refTag = null, int? sirketId = null, DateTime? dueDate = null)
        {
            if (tutar <= 0 || customerId <= 0) return false;
            using (var client = ApiClientFactory.Create())
            {
                var payload = new { CustomerId = customerId, Tutar = tutar, Aciklama = aciklama, RefTag = refTag, DueDate = dueDate };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/debts", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<bool> AddOrUpdateVeresiyeBorcByRefAsync(int customerId, decimal tutar, string aciklama, string refTag, int? sirketId = null, DateTime? dueDate = null)
        {
            if (tutar <= 0 || customerId <= 0 || string.IsNullOrWhiteSpace(refTag)) return false;
            using (var client = ApiClientFactory.Create())
            {
                var payload = new { CustomerId = customerId, Tutar = tutar, Aciklama = aciklama, RefTag = refTag, DueDate = dueDate };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/debts/by-ref", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<bool> RemoveVeresiyeBorcByRefAsync(string refTag, int? sirketId = null)
        {
            if (string.IsNullOrWhiteSpace(refTag)) return false;
            using (var client = ApiClientFactory.Create())
            {
                var resp = await client.DeleteAsync($"{ApiConfig.Api}/Veresiye/debts/by-ref?refTag={Uri.EscapeDataString(refTag)}");
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<bool> TahsilatByRefAsync(string refTag, decimal tahsilatTutari, string odemeTuru = "Nakit", DateTime? kalanVadeTarihi = null, int? sirketId = null)
        {
            if (string.IsNullOrWhiteSpace(refTag) || tahsilatTutari <= 0) return false;
            using (var client = ApiClientFactory.Create())
            {
                var payload = new { RefTag = refTag, TahsilatTutari = tahsilatTutari, OdemeTuru = odemeTuru, KalanVadeTarihi = kalanVadeTarihi };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/tahsilat-by-ref", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<bool> TahsilatYapAsync(int debtId, decimal tahsilatTutari, string odemeTuru = "Nakit", int? sirketId = null, DateTime? kalanVadeTarihi = null)
        {
            if (debtId <= 0 || tahsilatTutari <= 0) return false;
            using (var client = ApiClientFactory.Create())
            {
                var payload = new { DebtId = debtId, TahsilatTutari = tahsilatTutari, OdemeTuru = odemeTuru, KalanVadeTarihi = kalanVadeTarihi };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/Veresiye/tahsilat", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<VeresiyeOzetDto> GetOzetAsync(int? sirketId = null)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/Veresiye/ozet");
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<VeresiyeOzetDto>(json) ?? new VeresiyeOzetDto();
                    }
                }
            }
            catch { }
            return new VeresiyeOzetDto();
        }

        public static async Task<DateTime?> GetDueDateByRefTagAsync(string refTag, int? sirketId = null)
        {
            var info = await GetDebtInfoByRefTagAsync(refTag, sirketId);
            return info.DueDate;
        }

        public static async Task<(DateTime? DueDate, decimal PaidAmount)> GetDebtInfoByRefTagAsync(string refTag, int? sirketId = null)
        {
            if (string.IsNullOrWhiteSpace(refTag)) return (null, 0);
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/Veresiye/due-date?refTag={Uri.EscapeDataString(refTag)}");
                    if (resp.IsSuccessStatusCode)
                    {
                        dynamic obj = JsonConvert.DeserializeObject(await resp.Content.ReadAsStringAsync());
                        DateTime? dt = obj?.dueDate != null ? (DateTime?)obj.dueDate : null;
                        decimal paid = obj?.paidAmount != null ? (decimal)obj.paidAmount : 0m;
                        return (dt, paid);
                    }
                }
            }
            catch { }
            return (null, 0);
        }

        public static async Task UpdateCihazSonOdemeTarihiAsync(int kayitId, DateTime? sonOdemeTarihi)
        {
            if (kayitId <= 0) return;
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var content = new StringContent(JsonConvert.SerializeObject(new { SonOdemeTarihi = sonOdemeTarihi }), Encoding.UTF8, "application/json");
                    await client.PutAsync($"{ApiConfig.Api}/Veresiye/cihaz-son-odeme/{kayitId}", content);
                }
            }
            catch { }
        }

        public static async Task<DateTime?> GetCihazSonOdemeTarihiAsync(int kayitId)
        {
            if (kayitId <= 0) return null;
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/Veresiye/cihaz-son-odeme/{kayitId}");
                    if (resp.IsSuccessStatusCode)
                    {
                        dynamic obj = JsonConvert.DeserializeObject(await resp.Content.ReadAsStringAsync());
                        if (obj?.sonOdemeTarihi != null) return (DateTime?)obj.sonOdemeTarihi;
                    }
                }
            }
            catch { }
            return null;
        }

        public static async Task<List<KismiOdemeTakipItemDto>> GetKismiOdemelerAsync()
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/Veresiye/kismi-odemeler");
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<List<KismiOdemeTakipItemDto>>(json) ?? new List<KismiOdemeTakipItemDto>();
                    }
                }
            }
            catch { }
            return new List<KismiOdemeTakipItemDto>();
        }
    }

    public class KismiOdemeTakipItemDto
    {
        public string Kaynak { get; set; }
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public int CariID { get; set; }
        public string MusteriAdi { get; set; }
        public string Telefon { get; set; }
        public decimal ToplamTutar { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanBorc { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string Aciklama { get; set; }
        public string RefTag { get; set; }

        public string VadeDurumText
        {
            get
            {
                if (!VadeTarihi.HasValue) return "VADE YOK";
                int gun = (VadeTarihi.Value.Date - DateTime.Today).Days;
                if (gun < 0) return $"{Math.Abs(gun)} GÜN GECİKTİ";
                if (gun == 0) return "BUGÜN SON GÜN";
                if (gun <= 3) return $"{gun} GÜN KALDI";
                return $"{gun} GÜN VAR";
            }
        }

        public string VadeDurumRenk
        {
            get
            {
                if (!VadeTarihi.HasValue) return "#64748B";
                int gun = (VadeTarihi.Value.Date - DateTime.Today).Days;
                if (gun < 0) return "#EF4444";
                if (gun == 0) return "#F59E0B";
                if (gun <= 3) return "#FBBF24";
                return "#10B981";
            }
        }

        public bool IsGecikmis => VadeTarihi.HasValue && VadeTarihi.Value.Date < DateTime.Today;
        public bool IsYaklasan => VadeTarihi.HasValue && VadeTarihi.Value.Date >= DateTime.Today && (VadeTarihi.Value.Date - DateTime.Today).Days <= 3;
    }
}

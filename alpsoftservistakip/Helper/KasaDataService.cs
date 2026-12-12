using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using Newtonsoft.Json;

namespace alpsoftservistakip.Helpers
{
    public static class KasaDataService
    {
        public static string ExtractFromNot(string notText, string prefix)
        {
            if (string.IsNullOrEmpty(notText)) return "";
            var parts = notText.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                var trimmed = p.Trim();
                if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring(prefix.Length).Trim();
                }
            }
            return "";
        }

        public static decimal ParseDecimalFlexible(string str)
        {
            if (string.IsNullOrWhiteSpace(str)) return 0;
            string s = str.Trim();

            if (s.Contains(".") && s.Contains(","))
            {
                if (s.LastIndexOf('.') > s.LastIndexOf(','))
                {
                    s = s.Replace(",", "");
                }
                else
                {
                    s = s.Replace(".", "").Replace(",", ".");
                }
            }
            else if (s.Contains(","))
            {
                s = s.Replace(",", ".");
            }

            if (decimal.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal val))
            {
                return val;
            }
            return 0;
        }

        public static async Task<KasaOzetDto> GetOzetAsync(DateTime baslangic, DateTime bitis)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                    string ozetUrl = $"{ApiConfig.Api}/Kasa/ozet?baslangic={baslangic:yyyy-MM-dd}&bitis={bitis:yyyy-MM-dd}";
                    var resp = await client.GetAsync(ozetUrl);
                    if (resp.IsSuccessStatusCode)
                    {
                        string json = await resp.Content.ReadAsStringAsync();
                        var ozet = JsonConvert.DeserializeObject<KasaOzetDto>(json);
                        if (ozet != null) return ozet;
                    }
                }
            }
            catch { }
            return new KasaOzetDto();
        }

        public static async Task<List<KasaHareketDto>> GetHareketlerAsync(DateTime baslangic, DateTime bitis, string islemTipiFiltre, string arama)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                    string listUrl = $"{ApiConfig.Api}/Kasa/hareketler?baslangic={baslangic:yyyy-MM-dd}&bitis={bitis:yyyy-MM-dd}&islemTipi={Uri.EscapeDataString(islemTipiFiltre ?? "")}&arama={Uri.EscapeDataString(arama ?? "")}";
                    var resp = await client.GetAsync(listUrl);
                    if (resp.IsSuccessStatusCode)
                    {
                        string json = await resp.Content.ReadAsStringAsync();
                        var list = JsonConvert.DeserializeObject<List<KasaHareketDto>>(json);
                        if (list != null) return list;
                    }
                }
            }
            catch { }
            return new List<KasaHareketDto>();
        }

        public static async Task<bool> HareketEkleAsync(KasaHareketEkleDto dto)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var resp = await client.PostAsync(ApiConfig.Api + "/Kasa/hareket", content);
                    return resp.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        public static async Task<bool> HareketSilAsync(int hareketId)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    var resp = await client.DeleteAsync($"{ApiConfig.Api}/Kasa/hareket/{hareketId}");
                    return resp.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        public static async Task<int> SenkronizeEtAsync()
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(20);
                    var resp = await client.PostAsync($"{ApiConfig.Api}/Kasa/senkronize-et", null);
                    if (resp.IsSuccessStatusCode)
                    {
                        string json = await resp.Content.ReadAsStringAsync();
                        dynamic res = JsonConvert.DeserializeObject(json);
                        int count = (int?)res?.ToplamAktarilan ?? (int?)res?.toplamAktarilan ?? 0;
                        return count;
                    }
                }
            }
            catch { }
            return 0;
        }

        public static async Task EnsureServiceKasaSyncAsync(int kayitId, alpsoftservistakip.Models.CreateKayitliCihazDto dto)
        {
            if (kayitId <= 0 || dto == null) return;
            await SenkronizeEtAsync();
        }
    }
}

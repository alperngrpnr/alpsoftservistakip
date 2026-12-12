using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip.Helpers
{
    public class TelefonEnvanterOzet
    {
        public int StoktakiAdet { get; set; }
        public decimal StokMaliyeti { get; set; }
        public int SatilanAdet { get; set; }
        public decimal ToplamCiro { get; set; }
        public decimal ToplamKar { get; set; }
    }

    public static class TelefonEnvanterDataService
    {
        private static HttpClient CreateClient()
        {
            var client = global::alpsoftservistakip.Services.ApiClientFactory.Create();
            if (!string.IsNullOrEmpty(Class1.JwtToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
            }
            if (Class1.AktifSubeId > 0)
            {
                client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
            }
            return client;
        }

        public static async Task<List<TelefonEnvanterDto>> GetEnvanterListesiAsync(string search = "", int? durum = null)
        {
            var list = new List<TelefonEnvanterDto>();
            try
            {
                using (var client = CreateClient())
                {
                    var queryParts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(search))
                        queryParts.Add("q=" + Uri.EscapeDataString(search.Trim()));
                    if (durum.HasValue)
                        queryParts.Add("durum=" + durum.Value);

                    string url = $"{ApiConfig.Api}/TelefonEnvanter/envanter" + (queryParts.Count > 0 ? "?" + string.Join("&", queryParts) : "");
                    var resp = await client.GetAsync(url);
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        list = JsonConvert.DeserializeObject<List<TelefonEnvanterDto>>(json) ?? new List<TelefonEnvanterDto>();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetEnvanterListesiAsync Error: " + ex.Message);
            }
            return list;
        }

        public static async Task<TelefonEnvanterOzet> GetOzetAsync()
        {
            var ozet = new TelefonEnvanterOzet();
            try
            {
                using (var client = CreateClient())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/TelefonEnvanter/istatistik");
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        dynamic obj = JsonConvert.DeserializeObject(json);
                        if (obj != null)
                        {
                            ozet.StoktakiAdet = obj.stoktakiAdet != null ? (int)obj.stoktakiAdet : 0;
                            ozet.StokMaliyeti = obj.stokMaliyeti != null ? (decimal)obj.stokMaliyeti : 0m;
                            ozet.SatilanAdet = obj.satilanAdet != null ? (int)obj.satilanAdet : 0;
                            ozet.ToplamCiro = obj.toplamCiro != null ? (decimal)obj.toplamCiro : 0m;
                            ozet.ToplamKar = obj.toplamKar != null ? (decimal)obj.toplamKar : 0m;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetOzetAsync Error: " + ex.Message);
            }
            return ozet;
        }

        public static async Task<int> AlimKaydetAsync(TelefonAlimDto dto)
        {
            using (var client = CreateClient())
            {
                var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/TelefonEnvanter/alim", content);
                var body = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                    throw new Exception("Telefon alımı kaydedilemedi: " + body);

                dynamic obj = JsonConvert.DeserializeObject(body);
                return obj?.envanterKayitId != null ? (int)obj.envanterKayitId : (obj?.EnvanterKayitId != null ? (int)obj.EnvanterKayitId : 1);
            }
        }

        public static async Task<bool> SatisYapAsync(TelefonSatisDto dto)
        {
            using (var client = CreateClient())
            {
                var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync($"{ApiConfig.Api}/TelefonEnvanter/satis", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<bool> GuncelleAsync(TelefonEnvanterDto dto)
        {
            using (var client = CreateClient())
            {
                var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
                var resp = await client.PutAsync($"{ApiConfig.Api}/TelefonEnvanter/{dto.EnvanterKayitId}", content);
                return resp.IsSuccessStatusCode;
            }
        }

        public static async Task<List<TelefonFotoDto>> GetFotolarAsync(int envanterKayitId)
        {
            var list = new List<TelefonFotoDto>();
            try
            {
                using (var client = CreateClient())
                {
                    var resp = await client.GetAsync($"{ApiConfig.Api}/TelefonEnvanter/{envanterKayitId}/fotolar");
                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        list = JsonConvert.DeserializeObject<List<TelefonFotoDto>>(json) ?? new List<TelefonFotoDto>();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetFotolarAsync Error: " + ex.Message);
            }
            return list;
        }

        public static async Task<bool> SilAsync(int envanterKayitId)
        {
            using (var client = CreateClient())
            {
                var resp = await client.DeleteAsync($"{ApiConfig.Api}/TelefonEnvanter/{envanterKayitId}");
                return resp.IsSuccessStatusCode;
            }
        }
    }
}

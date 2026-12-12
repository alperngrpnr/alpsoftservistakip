using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace alpsoftservistakip.Services
{
    public class MuhasebeService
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

        public static async Task<AylikMuhasebeOzetDto> GetAylikMuhasebeAsync(int yil, int ay, int? branchId = null)
        {
            AylikMuhasebeOzetDto ozet = null;
            try
            {
                using (var client = CreateClient())
                {
                    int bId = branchId ?? (Class1.AktifSubeId > 0 ? Class1.AktifSubeId : 0);
                    string url = $"{ApiConfig.Api}/Muhasebe/aylik?yil={yil}&ay={ay}";
                    if (bId > 0)
                    {
                        url += $"&branchId={bId}";
                    }
                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        ozet = JsonConvert.DeserializeObject<AylikMuhasebeOzetDto>(json);
                    }
                }
            }
            catch { }

            if (ozet == null)
            {
                ozet = new AylikMuhasebeOzetDto { Yil = yil, Ay = ay };
            }

            return ozet;
        }

        public static async Task<(bool success, string message)> ToptanciOdemeYapAsync(ToptanciOdemeKaydetDto dto)
        {
            using (var client = CreateClient())
            {
                if (!dto.BranchID.HasValue && Class1.AktifSubeId > 0)
                {
                    dto.BranchID = Class1.AktifSubeId;
                }
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Muhasebe/toptanci-odeme", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Toptancı ödemesi başarıyla kaydedildi.");
                }
                return (false, string.IsNullOrWhiteSpace(resContent) ? "Ödeme kaydedilemedi." : resContent);
            }
        }

        public static async Task<(bool success, string message)> GiderEkleAsync(AylikGiderKaydetDto dto)
        {
            using (var client = CreateClient())
            {
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Muhasebe/gider-ekle", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Gider başarıyla kaydedildi.");
                }
                return (false, string.IsNullOrWhiteSpace(resContent) ? "Gider kaydedilemedi." : resContent);
            }
        }
    }
}

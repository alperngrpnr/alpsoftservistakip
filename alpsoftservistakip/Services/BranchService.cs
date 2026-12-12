using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace alpsoftservistakip.Services
{
    public class BranchService
    {
        private static HttpClient CreateClient()
        {
            var client = global::alpsoftservistakip.Services.ApiClientFactory.Create();
            if (!string.IsNullOrEmpty(Class1.JwtToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
            }
            return client;
        }

        public static async Task<List<BranchDto>> GetBranchesAsync()
        {
            using (var client = CreateClient())
            {
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<BranchDto>>(json) ?? new List<BranchDto>();
                }
                return new List<BranchDto>();
            }
        }

        public static async Task<(bool success, string message)> CreateBranchAsync(string branchName)
        {
            using (var client = CreateClient())
            {
                var dto = new CreateBranchDto { BranchName = branchName };
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Branch", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Şube başarıyla oluşturuldu.");
                }
                else
                {
                    return (false, string.IsNullOrWhiteSpace(resContent) ? "Şube oluşturulamadı." : resContent);
                }
            }
        }

        public static async Task<(bool success, string message)> TransferStockAsync(StockTransferRequestDto dto)
        {
            using (var client = CreateClient())
            {
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Branch/transfer", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Stok transferi başarıyla tamamlandı.");
                }
                else
                {
                    // Hata mesajını ayrıştır (JSON object ya da string)
                    try
                    {
                        var errObj = JsonConvert.DeserializeAnonymousType(resContent, new { message = "" });
                        if (errObj != null && !string.IsNullOrEmpty(errObj.message))
                            return (false, errObj.message);
                    }
                    catch { }

                    return (false, string.IsNullOrWhiteSpace(resContent) ? "Transfer sırasında bir hata oluştu." : resContent);
                }
            }
        }

        public static async Task<List<StockTransferLogDto>> GetTransferLogsAsync(int limit = 50)
        {
            using (var client = CreateClient())
            {
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch/transfers?limit={limit}");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<StockTransferLogDto>>(json) ?? new List<StockTransferLogDto>();
                }
                return new List<StockTransferLogDto>();
            }
        }

        public static async Task<(bool success, string message)> ReceiveTransferAsync(int transferId)
        {
            using (var client = CreateClient())
            {
                var dto = new ReceiveTransferRequestDto { TransferId = transferId };
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Branch/receive-transfer", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        var resObj = JsonConvert.DeserializeAnonymousType(resContent, new { message = "" });
                        return (true, resObj?.message ?? "Ürün başarıyla teslim alındı.");
                    }
                    catch
                    {
                        return (true, "Ürün başarıyla teslim alındı.");
                    }
                }
                else
                {
                    try
                    {
                        var errObj = JsonConvert.DeserializeAnonymousType(resContent, new { message = "" });
                        if (errObj != null && !string.IsNullOrEmpty(errObj.message))
                            return (false, errObj.message);
                    }
                    catch { }

                    return (false, string.IsNullOrWhiteSpace(resContent) ? "Teslim alma işlemi tamamlanamadı." : resContent);
                }
            }
        }

        public static async Task<List<StockTransferLogDto>> GetIncomingTransfersAsync(int branchId = 0)
        {
            using (var client = CreateClient())
            {
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch/incoming-transfers?branchId={branchId}");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<StockTransferLogDto>>(json) ?? new List<StockTransferLogDto>();
                }
                return new List<StockTransferLogDto>();
            }
        }

        public static async Task<List<BranchSummaryDto>> GetBranchSummariesAsync()
        {
            using (var client = CreateClient())
            {
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch/summary");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<BranchSummaryDto>>(json) ?? new List<BranchSummaryDto>();
                }
                return new List<BranchSummaryDto>();
            }
        }

        public static async Task<(bool success, string message)> UpdateBranchAsync(int branchId, string branchName)
        {
            using (var client = CreateClient())
            {
                var dto = new UpdateBranchDto { BranchName = branchName };
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PutAsync($"{ApiConfig.Api}/Branch/{branchId}", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Şube adı başarıyla güncellendi.");
                }
                return (false, string.IsNullOrWhiteSpace(resContent) ? "Şube güncellenemedi." : resContent);
            }
        }

        public static async Task<(bool success, string message)> DeleteBranchAsync(int branchId)
        {
            using (var client = CreateClient())
            {
                var response = await client.DeleteAsync($"{ApiConfig.Api}/Branch/{branchId}");
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Şube başarıyla silindi.");
                }
                return (false, string.IsNullOrWhiteSpace(resContent) ? "Şube silinemedi." : resContent);
            }
        }

        public static async Task<UnassignedRecordsCountDto> GetUnassignedCountsAsync()
        {
            using (var client = CreateClient())
            {
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch/unassigned-counts");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<UnassignedRecordsCountDto>(json) ?? new UnassignedRecordsCountDto();
                }
                return new UnassignedRecordsCountDto();
            }
        }

        public static async Task<(bool success, string message)> AssignUnassignedRecordsAsync(AssignUnassignedRequestDto dto)
        {
            using (var client = CreateClient())
            {
                var json = JsonConvert.SerializeObject(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{ApiConfig.Api}/Branch/assign-unassigned", content);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Şubesiz kayıtlar başarıyla seçilen şubeye aktarıldı.");
                }

                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return (false, "Sunucuda aktarım servisi bulunamadı (404). Lütfen AlpSoftConApi sunucusunu yeniden başlatıp tekrar deneyin.");
                }

                return (false, !string.IsNullOrWhiteSpace(resContent) ? resContent : $"Aktarım yapılamadı (Hata Kodu: {(int)response.StatusCode}).");
            }
        }

        public static async Task<(bool success, string message)> SetMerkezBranchAsync(int branchId)
        {
            using (var client = CreateClient())
            {
                var response = await client.PostAsync($"{ApiConfig.Api}/Branch/{branchId}/set-merkez", null);
                string resContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Merkez şube başarıyla güncellendi.");
                }

                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return (false, "Sunucuda merkez şube servisi bulunamadı (404). Lütfen AlpSoftConApi sunucusunu yeniden başlatıp tekrar deneyin.");
                }

                return (false, !string.IsNullOrWhiteSpace(resContent) ? resContent : $"İşlem yapılamadı (Hata: {(int)response.StatusCode}).");
            }
        }
    }
}

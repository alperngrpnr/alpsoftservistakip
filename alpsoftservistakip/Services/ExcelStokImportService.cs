using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip.Services
{
    public class ImportStockItem
    {
        public int RowNumber { get; set; }
        public string UrunAdi { get; set; }
        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public decimal SatisFiyati { get; set; }
        public decimal AlisFiyati { get; set; }
        public int MevcutStok { get; set; }
        public string Kategori { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string Aciklama { get; set; }

        public int? ExistingUrunId { get; set; }
        public string Status { get; set; } // "YENİ", "GÜNCELLENECEK", "HATALI"
        public string StatusMessage { get; set; }
        public bool IsValid => Status != "HATALI";
    }

    public class BatchImportResult
    {
        public int TotalProcessed { get; set; }
        public int InsertedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public static class ExcelStokImportService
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

        /// <summary>
        /// Mevcut ürünleri API üzerinden çekip eşleme yapar.
        /// Her satır için "YENİ", "GÜNCELLENECEK" veya "HATALI" durumunu belirler.
        /// </summary>
        public static async Task<List<ImportStockItem>> AnalyzeImportItemsAsync(List<ImportStockItem> items, int? sirketId = null)
        {
            var existingByBarcode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var existingByName = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);

            using (var client = CreateClient())
            {
                var resp = await client.GetAsync($"{ApiConfig.Api}/Stok/Urunler");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var existing = JsonConvert.DeserializeObject<List<StokUrunListeDto>>(json) ?? new List<StokUrunListeDto>();
                    foreach (var u in existing)
                    {
                        string barcode = (u.Barkod ?? "").Trim();
                        string name = (u.UrunAdi ?? "").Trim();
                        if (!string.IsNullOrEmpty(barcode) && !existingByBarcode.ContainsKey(barcode))
                            existingByBarcode[barcode] = u.UrunID;
                        if (!string.IsNullOrEmpty(name) && !existingByName.ContainsKey(name))
                            existingByName[name] = u.UrunID;
                    }
                }
            }

            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.UrunAdi))
                {
                    item.Status = "HATALI";
                    item.StatusMessage = "Ürün adı boş olamaz.";
                    continue;
                }

                if (item.SatisFiyati <= 0)
                {
                    item.Status = "HATALI";
                    item.StatusMessage = "Satış fiyatı 0'dan büyük olmalıdır.";
                    continue;
                }

                int foundId = 0;
                if (!string.IsNullOrWhiteSpace(item.Barkod) && existingByBarcode.TryGetValue(item.Barkod.Trim(), out int bId))
                {
                    foundId = bId;
                }
                else if (existingByName.TryGetValue(item.UrunAdi.Trim(), out int nId))
                {
                    foundId = nId;
                }

                if (foundId > 0)
                {
                    item.ExistingUrunId = foundId;
                    item.Status = "GÜNCELLENECEK";
                    item.StatusMessage = "Mevcut ürün bulundu (Fiyat/Stok güncellenecek).";
                }
                else
                {
                    item.ExistingUrunId = null;
                    item.Status = "YENİ";
                    item.StatusMessage = "Sisteme yeni eklenecek.";
                }
            }

            return items;
        }

        /// <summary>
        /// Toplu ürün aktarımını API üzerinden gerçekleştirir.
        /// </summary>
        public static async Task<BatchImportResult> ExecuteBatchImportAsync(
            List<ImportStockItem> items,
            bool updateExisting,
            IProgress<int> progress = null,
            int? sirketId = null)
        {
            var result = new BatchImportResult();
            var validDtos = new List<object>();

            foreach (var item in items)
            {
                if (!item.IsValid)
                {
                    result.FailedCount++;
                    result.Errors.Add($"Satır {item.RowNumber} [{item.UrunAdi}]: {item.StatusMessage}");
                    continue;
                }

                validDtos.Add(new
                {
                    UrunID = item.ExistingUrunId ?? 0,
                    Barkod = item.Barkod ?? "",
                    UrunKodu = item.UrunKodu ?? "",
                    UrunAdi = item.UrunAdi?.Trim() ?? "",
                    Marka = item.Marka ?? "",
                    Model = item.Model ?? "",
                    Kategori = string.IsNullOrWhiteSpace(item.Kategori) ? "Genel" : item.Kategori.Trim(),
                    AlisFiyati = item.AlisFiyati,
                    SatisFiyati = item.SatisFiyati,
                    MevcutStok = item.MevcutStok,
                    Aciklama = item.Aciklama ?? ""
                });
            }

            if (validDtos.Count == 0)
            {
                progress?.Report(100);
                return result;
            }

            progress?.Report(25);
            using (var client = CreateClient())
            {
                string url = $"{ApiConfig.Api}/Stok/TopluUrunKaydet?updateExisting={(updateExisting ? "true" : "false")}";
                var content = new StringContent(JsonConvert.SerializeObject(validDtos), Encoding.UTF8, "application/json");
                var resp = await client.PostAsync(url, content);
                string body = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                {
                    result.Errors.Add("Toplu aktarım API hatası: " + body);
                    throw new Exception(body);
                }

                dynamic resObj = JsonConvert.DeserializeObject(body);
                result.InsertedCount = resObj?.insertedCount != null ? (int)resObj.insertedCount : 0;
                result.UpdatedCount = resObj?.updatedCount != null ? (int)resObj.updatedCount : 0;
                result.SkippedCount = resObj?.skippedCount != null ? (int)resObj.skippedCount : 0;
                result.TotalProcessed = result.InsertedCount + result.UpdatedCount + result.SkippedCount;
            }
            progress?.Report(100);

            return result;
        }
    }
}

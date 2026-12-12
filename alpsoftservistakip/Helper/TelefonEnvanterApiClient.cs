using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using alpsoftservistakip.Models;
using Newtonsoft.Json;

namespace alpsoftservistakip.Helper
{
    public class TelefonEnvanterApiClient
    {
        private readonly string _apiBaseUrl;
        private readonly HttpClient _httpClient;

        public TelefonEnvanterApiClient(string apiBaseUrl = "https://localhost:7120")
        {
            _apiBaseUrl = apiBaseUrl;

            // SSL sertifikası kontrolünü devre dışı bırak (geliştirme için)
            var handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;

            _httpClient = new HttpClient(handler);
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Tüm telefon envanteri kayıtlarını getirir
        /// </summary>
        public async Task<List<TelefonEnvanterDto>> GetEnvanterAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/telefonenvanteri/envanter");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<TelefonEnvanterDto>>(jsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetEnvanter Error: {ex.Message}");
                return new List<TelefonEnvanterDto>();
            }
        }

        /// <summary>
        /// Stokta olan telefonları getirir
        /// </summary>
        public async Task<List<TelefonEnvanterDto>> GetStokAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/telefonenvanteri/stok");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<TelefonEnvanterDto>>(jsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetStok Error: {ex.Message}");
                return new List<TelefonEnvanterDto>();
            }
        }

        /// <summary>
        /// Telefon envanterinde arama yapar
        /// </summary>
        public async Task<List<TelefonEnvanterDto>> SearchAsync(string query)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/telefonenvanteri/search?q={query}");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<TelefonEnvanterDto>>(jsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Search Error: {ex.Message}");
                return new List<TelefonEnvanterDto>();
            }
        }

        /// <summary>
        /// ID ile telefon kaydını getirir
        /// </summary>
        public async Task<TelefonEnvanterDto> GetByIdAsync(int id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/telefonenvanteri/{id}");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<TelefonEnvanterDto>(jsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetById Error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Yeni telefon alımı kaydı oluşturur
        /// </summary>
        public async Task<TelefonEnvanterDto> PostAlimAsync(TelefonAlimDto alimDto)
        {
            try
            {
                var jsonContent = JsonConvert.SerializeObject(alimDto);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{_apiBaseUrl}/api/telefonenvanteri/alim", content);
                response.EnsureSuccessStatusCode();
                var responseContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<TelefonEnvanterDto>(responseContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PostAlim Error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Telefon satışı işlemini gerçekleştirir
        /// </summary>
        public async Task<TelefonEnvanterDto> PostSatisAsync(TelefonSatisDto satisDto)
        {
            try
            {
                var jsonContent = JsonConvert.SerializeObject(satisDto);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{_apiBaseUrl}/api/telefonenvanteri/satis", content);
                response.EnsureSuccessStatusCode();
                var responseContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<TelefonEnvanterDto>(responseContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PostSatis Error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Telefon kaydını günceller
        /// </summary>
        public async Task<TelefonEnvanterDto> PutAsync(int id, TelefonEnvanterDto dto)
        {
            try
            {
                var jsonContent = JsonConvert.SerializeObject(dto);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
                var response = await _httpClient.PutAsync($"{_apiBaseUrl}/api/telefonenvanteri/{id}", content);
                response.EnsureSuccessStatusCode();
                var responseContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<TelefonEnvanterDto>(responseContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Put Error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Telefon kaydını siler
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"{_apiBaseUrl}/api/telefonenvanteri/{id}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Delete Error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// İstatistik bilgilerini getirir
        /// </summary>
        public async Task<dynamic> GetIstatistikAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/telefonenvanteri/istatistik");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<dynamic>(jsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetIstatistik Error: {ex.Message}");
                return null;
            }
        }
    }
}

using alpsoftservistakip.Helpers;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AlpSoftServisTakip.Services
{
    public static class ApiService
    {
        private static readonly HttpClient _httpClient = global::alpsoftservistakip.Services.ApiClientFactory.Create();

        public static async Task<HttpResponseMessage> LoginAsync(string username, string password)
        {
            var loginData = new { Username = username, Password = password };
            string json = JsonConvert.SerializeObject(loginData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // ApiConfig.Api'yi kullanarak endpoint'i birleştiriyoruz
            string endpoint = $"{ApiConfig.Api}/Auth/login";

            return await _httpClient.PostAsync(endpoint, content);
        }
    }
}

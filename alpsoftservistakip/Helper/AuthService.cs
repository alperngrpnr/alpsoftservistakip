using alpsoftservistakip.Helpers;
using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace alpsoftservistakip.Services
{
    public class AuthService
    {
        private readonly HttpClient client;

        public AuthService()
        {
            client = new HttpClient
            {
                BaseAddress = new Uri(ApiConfig.Api)
            };
        }

        public async Task<string> ListeGetir()
        {
            var res = await client.GetAsync("api/Auth/liste");
            res.EnsureSuccessStatusCode();

            return await res.Content.ReadAsStringAsync();
        }
    }
}

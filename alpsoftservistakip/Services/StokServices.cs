using System.Net.Http;
using System.Threading.Tasks;

namespace alpsoftservistakip.Services
{
    public class StokService
    {
        private readonly HttpClient _client;

        public StokService(HttpClient client)
        {
            _client = client;
        }

        public async Task<string> UrunleriGetir(string filtre = "")
        {
            string url = "api/stok/urunler";

            if (!string.IsNullOrWhiteSpace(filtre))
                url += "?filtre=" + filtre;

            var res = await _client.GetAsync(url);
            return await res.Content.ReadAsStringAsync();
        }

        public async Task<string> BugunSatislar()
        {
            var res = await _client.GetAsync("api/stok/bugun-satislar");
            return await res.Content.ReadAsStringAsync();
        }
    }
}

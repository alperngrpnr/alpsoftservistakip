using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace alpsoftservistakip.Services
{
    public static class ApiClientFactory
    {
        private static readonly HttpClientHandler SharedHandler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };

        public static HttpClient Create()
        {
            var client = new HttpClient(SharedHandler, disposeHandler: false)
            {
                Timeout = TimeSpan.FromSeconds(20)
            };

            if (!string.IsNullOrEmpty(Class1.JwtToken))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
            }

            if (Class1.AktifSubeId > 0)
            {
                client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());
            }

            return client;
        }
    }
}

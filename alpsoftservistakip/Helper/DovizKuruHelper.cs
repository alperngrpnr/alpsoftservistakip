using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace alpsoftservistakip.Helpers
{
    public class DovizKurlari
    {
        public decimal UsdAlis { get; set; }
        public decimal UsdSatis { get; set; }
        public decimal UsdEfektif { get; set; }

        public decimal EurAlis { get; set; }
        public decimal EurSatis { get; set; }

        public DateTime Tarih { get; set; }
        public DateTime GuncellemeZamani { get; set; }
    }

    public static class DovizKuruHelper
    {
        private static DovizKurlari _guncelKurlar = null;
        private static DateTime _sonCekilmeZamani = DateTime.MinValue;
        private static readonly ConcurrentDictionary<string, decimal> _gecmisKurOnbellegi = new ConcurrentDictionary<string, decimal>();

        // Varsayılan yedek kur (TCMB'ye hiç ulaşılamazsa)
        public const decimal VarsayilanUsdKur = 48.43m;
        public const decimal VarsayilanEurKur = 56.28m;

        public static decimal GuncelUsdKur
        {
            get
            {
                if (_guncelKurlar != null && _guncelKurlar.UsdSatis > 0)
                    return _guncelKurlar.UsdSatis;
                return VarsayilanUsdKur;
            }
        }

        private static readonly HttpClient _httpClient = CreateFastHttpClient();

        private static HttpClient CreateFastHttpClient()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            var handler = new HttpClientHandler
            {
                UseProxy = false,
                Proxy = null
            };
            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(5)
            };
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            return client;
        }

        public static async Task<DovizKurlari> GetGuncelKurlarAsync(bool zorlaYenile = false)
        {
            if (!zorlaYenile && _guncelKurlar != null && (DateTime.Now - _sonCekilmeZamani).TotalMinutes < 15)
            {
                return _guncelKurlar;
            }

            try
            {
                // En hızlı yanıt veren servisi almak için paralel yarış (Racing)
                var truncgilTask = FetchFromTruncgilAsync();
                var tcmbTask = FetchFromTcmbAsync();

                var firstCompleted = await Task.WhenAny(truncgilTask, tcmbTask);
                var result = await firstCompleted;

                if (result != null && result.UsdSatis > 1)
                {
                    _guncelKurlar = result;
                    _sonCekilmeZamani = DateTime.Now;
                    return result;
                }

                var otherTask = firstCompleted == truncgilTask ? tcmbTask : truncgilTask;
                result = await otherTask;

                if (result != null && result.UsdSatis > 1)
                {
                    _guncelKurlar = result;
                    _sonCekilmeZamani = DateTime.Now;
                    return result;
                }

                // Son çare açık API
                result = await FetchFromOpenErAsync();
                if (result != null && result.UsdSatis > 1)
                {
                    _guncelKurlar = result;
                    _sonCekilmeZamani = DateTime.Now;
                    return result;
                }
            }
            catch { }

            if (_guncelKurlar != null && _guncelKurlar.UsdSatis > 1)
                return _guncelKurlar;

            _guncelKurlar = new DovizKurlari
            {
                UsdAlis = VarsayilanUsdKur,
                UsdSatis = VarsayilanUsdKur,
                UsdEfektif = VarsayilanUsdKur,
                EurAlis = VarsayilanEurKur,
                EurSatis = VarsayilanEurKur,
                Tarih = DateTime.Today,
                GuncellemeZamani = DateTime.Now
            };
            return _guncelKurlar;
        }

        private static async Task<DovizKurlari> FetchFromTruncgilAsync()
        {
            try
            {
                using (var cts = new CancellationTokenSource(2500))
                {
                    var response = await _httpClient.GetAsync("https://finans.truncgil.com/v4/today.json", cts.Token);
                    if (!response.IsSuccessStatusCode) return null;

                    string jsonStr = await response.Content.ReadAsStringAsync();
                    if (string.IsNullOrWhiteSpace(jsonStr)) return null;

                    var usdMatch = Regex.Match(jsonStr, @"""USD"":\{""Buying"":([0-9.]+),""Type"":""Currency"",""Selling"":([0-9.]+)");
                    var eurMatch = Regex.Match(jsonStr, @"""EUR"":\{""Buying"":([0-9.]+),""Type"":""Currency"",""Selling"":([0-9.]+)");

                    if (usdMatch.Success && eurMatch.Success)
                    {
                        decimal usdAlis = ParseDecimal(usdMatch.Groups[1].Value, VarsayilanUsdKur);
                        decimal usdSatis = ParseDecimal(usdMatch.Groups[2].Value, VarsayilanUsdKur);
                        decimal eurAlis = ParseDecimal(eurMatch.Groups[1].Value, VarsayilanEurKur);
                        decimal eurSatis = ParseDecimal(eurMatch.Groups[2].Value, VarsayilanEurKur);

                        if (usdSatis > 1 && eurSatis > 1)
                        {
                            return new DovizKurlari
                            {
                                UsdAlis = usdAlis,
                                UsdSatis = usdSatis,
                                UsdEfektif = usdSatis,
                                EurAlis = eurAlis,
                                EurSatis = eurSatis,
                                Tarih = DateTime.Today,
                                GuncellemeZamani = DateTime.Now
                            };
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static async Task<DovizKurlari> FetchFromTcmbAsync()
        {
            try
            {
                using (var cts = new CancellationTokenSource(3500))
                {
                    var response = await _httpClient.GetAsync("https://www.tcmb.gov.tr/kurlar/today.xml", cts.Token);
                    if (!response.IsSuccessStatusCode) return null;

                    string xml = await response.Content.ReadAsStringAsync();
                    if (string.IsNullOrWhiteSpace(xml)) return null;

                    var doc = new XmlDocument();
                    doc.LoadXml(xml);

                    var kurlar = new DovizKurlari
                    {
                        Tarih = DateTime.Today,
                        GuncellemeZamani = DateTime.Now
                    };

                    var usdNode = doc.SelectSingleNode("//Currency[@CurrencyCode='USD']");
                    if (usdNode != null)
                    {
                        kurlar.UsdAlis = ParseDecimal(usdNode.SelectSingleNode("ForexBuying")?.InnerText, VarsayilanUsdKur);
                        kurlar.UsdSatis = ParseDecimal(usdNode.SelectSingleNode("ForexSelling")?.InnerText, VarsayilanUsdKur);
                        kurlar.UsdEfektif = ParseDecimal(usdNode.SelectSingleNode("BanknoteSelling")?.InnerText, kurlar.UsdSatis);
                    }
                    else
                    {
                        kurlar.UsdAlis = VarsayilanUsdKur;
                        kurlar.UsdSatis = VarsayilanUsdKur;
                        kurlar.UsdEfektif = VarsayilanUsdKur;
                    }

                    var eurNode = doc.SelectSingleNode("//Currency[@CurrencyCode='EUR']");
                    if (eurNode != null)
                    {
                        kurlar.EurAlis = ParseDecimal(eurNode.SelectSingleNode("ForexBuying")?.InnerText, VarsayilanEurKur);
                        kurlar.EurSatis = ParseDecimal(eurNode.SelectSingleNode("ForexSelling")?.InnerText, VarsayilanEurKur);
                    }
                    else
                    {
                        kurlar.EurAlis = VarsayilanEurKur;
                        kurlar.EurSatis = VarsayilanEurKur;
                    }

                    return kurlar;
                }
            }
            catch { }
            return null;
        }

        private static async Task<DovizKurlari> FetchFromOpenErAsync()
        {
            try
            {
                using (var cts = new CancellationTokenSource(2500))
                {
                    var response = await _httpClient.GetAsync("https://open.er-api.com/v6/latest/USD", cts.Token);
                    if (!response.IsSuccessStatusCode) return null;

                    string jsonStr = await response.Content.ReadAsStringAsync();
                    if (string.IsNullOrWhiteSpace(jsonStr)) return null;

                    var tryMatch = Regex.Match(jsonStr, @"""TRY"":([0-9.]+)");
                    var eurMatch = Regex.Match(jsonStr, @"""EUR"":([0-9.]+)");

                    if (tryMatch.Success)
                    {
                        decimal tryRate = ParseDecimal(tryMatch.Groups[1].Value, 0);
                        decimal eurRate = eurMatch.Success ? ParseDecimal(eurMatch.Groups[1].Value, 0) : 0;
                        if (tryRate > 1)
                        {
                            decimal eurTry = eurRate > 0 ? (tryRate / eurRate) : (tryRate * 1.12m);
                            return new DovizKurlari
                            {
                                UsdAlis = tryRate,
                                UsdSatis = tryRate,
                                UsdEfektif = tryRate,
                                EurAlis = Math.Round(eurTry, 4),
                                EurSatis = Math.Round(eurTry, 4),
                                Tarih = DateTime.Today,
                                GuncellemeZamani = DateTime.Now
                            };
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static async Task<decimal> GetUsdRateAsync(DateTime? islemTarihi = null)
        {
            if (!islemTarihi.HasValue || islemTarihi.Value.Date == DateTime.Today)
            {
                var kurlar = await GetGuncelKurlarAsync();
                return kurlar.UsdSatis > 0 ? kurlar.UsdSatis : VarsayilanUsdKur;
            }

            DateTime dt = islemTarihi.Value.Date;

            // Hafta sonu günleri için TCMB XML yayınlamaz; Cuma gününün kurunu kullanır
            if (dt.DayOfWeek == DayOfWeek.Sunday)
                dt = dt.AddDays(-2);
            else if (dt.DayOfWeek == DayOfWeek.Saturday)
                dt = dt.AddDays(-1);

            string cacheKey = dt.ToString("yyyyMMdd");
            if (_gecmisKurOnbellegi.TryGetValue(cacheKey, out decimal cachedRate))
            {
                return cachedRate;
            }

            // Son 3 gün içindeyse (özellikle hafta sonu / Cuma - Pazartesi arası) güncel kuru kullan
            if (dt >= DateTime.Today.AddDays(-3))
            {
                var kurlar = await GetGuncelKurlarAsync();
                decimal guncel = kurlar?.UsdSatis > 1 ? kurlar.UsdSatis : VarsayilanUsdKur;
                _gecmisKurOnbellegi[cacheKey] = guncel;
                _gecmisKurOnbellegi[islemTarihi.Value.Date.ToString("yyyyMMdd")] = guncel;
                return guncel;
            }

            decimal rate = 0;
            // Hafta içi günleri geriye doğru dene (en fazla 2 gün)
            for (int i = 0; i <= 2; i++)
            {
                DateTime checkDate = dt.AddDays(-i);
                if (checkDate.DayOfWeek == DayOfWeek.Saturday || checkDate.DayOfWeek == DayOfWeek.Sunday)
                    continue;

                string url = string.Format("https://www.tcmb.gov.tr/kurlar/{0:yyyyMM}/{0:ddMMyyyy}.xml", checkDate);
                try
                {
                    using (var cts = new CancellationTokenSource(1200))
                    {
                        var response = await _httpClient.GetAsync(url, cts.Token);
                        if (response.IsSuccessStatusCode)
                        {
                            string xml = await response.Content.ReadAsStringAsync();
                            var doc = new XmlDocument();
                            doc.LoadXml(xml);

                            var usdNode = doc.SelectSingleNode("//Currency[@CurrencyCode='USD']");
                            if (usdNode != null)
                            {
                                var sNode = usdNode.SelectSingleNode("ForexSelling");
                                if (sNode != null && !string.IsNullOrWhiteSpace(sNode.InnerText))
                                {
                                    rate = ParseDecimal(sNode.InnerText, 0);
                                    if (rate > 1) break;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            if (rate <= 1)
            {
                rate = _guncelKurlar != null && _guncelKurlar.UsdSatis > 1 ? _guncelKurlar.UsdSatis : VarsayilanUsdKur;
            }

            _gecmisKurOnbellegi[cacheKey] = rate;
            string origKey = islemTarihi.Value.Date.ToString("yyyyMMdd");
            _gecmisKurOnbellegi[origKey] = rate;

            return rate;
        }

        private static decimal ParseDecimal(string val, decimal defaultVal)
        {
            if (string.IsNullOrWhiteSpace(val)) return defaultVal;
            val = val.Trim().Replace(",", ".");
            if (decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal res))
            {
                return res;
            }
            return defaultVal;
        }
    }
}

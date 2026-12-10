using System.Globalization;
using System.Xml.Linq;

namespace alpsoftservistakip_Phone_.Services;

public class DovizKurlari
{
    public decimal UsdAlis { get; set; } = 38.20m;
    public decimal UsdSatis { get; set; } = 38.50m;
    public decimal UsdEfektif { get; set; } = 38.60m;
    public decimal EurAlis { get; set; } = 41.30m;
    public decimal EurSatis { get; set; } = 41.60m;
    public DateTime Tarih { get; set; } = DateTime.Today;
    public DateTime GuncellemeZamani { get; set; } = DateTime.Now;
    public bool CanliVeri { get; set; }
}

public static class DovizKuruService
{
    private static DovizKurlari? _cache;

    public static async Task<DovizKurlari> GetGuncelKurlarAsync(bool zorlaYenile = false)
    {
        if (!zorlaYenile && _cache != null && (DateTime.Now - _cache.GuncellemeZamani).TotalMinutes < 15)
            return _cache;

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            var xmlStr = await http.GetStringAsync("https://www.tcmb.gov.tr/kurlar/today.xml");
            var doc = XDocument.Parse(xmlStr);

            decimal ParseCur(string code, string tag, decimal fallback)
            {
                var el = doc.Descendants("Currency").FirstOrDefault(x => (string?)x.Attribute("CurrencyCode") == code);
                var val = (string?)el?.Element(tag);
                return decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) && d > 0 ? d : fallback;
            }

            _cache = new DovizKurlari
            {
                UsdAlis = ParseCur("USD", "ForexBuying", 38.20m),
                UsdSatis = ParseCur("USD", "ForexSelling", 38.50m),
                UsdEfektif = ParseCur("USD", "BanknoteSelling", 38.60m),
                EurAlis = ParseCur("EUR", "ForexBuying", 41.30m),
                EurSatis = ParseCur("EUR", "ForexSelling", 41.60m),
                Tarih = DateTime.Today,
                GuncellemeZamani = DateTime.Now,
                CanliVeri = true
            };
            return _cache;
        }
        catch
        {
            return _cache ?? new DovizKurlari { CanliVeri = false };
        }
    }
}

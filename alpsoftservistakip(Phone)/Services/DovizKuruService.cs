using System.Globalization;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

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
    public string Kaynak { get; set; } = "TCMB";
}

public static class DovizKuruService
{
    private static DovizKurlari? _cache;

    public static async Task<DovizKurlari> GetGuncelKurlarAsync(bool zorlaYenile = false)
    {
        if (!zorlaYenile && _cache != null && _cache.CanliVeri && (DateTime.Now - _cache.GuncellemeZamani).TotalMinutes < 15)
            return _cache;

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AlpSoftERP/2.13");
        http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/xml, text/xml, application/json, */*");

        // 1) Birincil Kaynak: TCMB Resmi Günlük Kur Tablosu
        try
        {
            var tcmbUrl = $"https://www.tcmb.gov.tr/kurlar/today.xml?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            var xmlStr = await http.GetStringAsync(tcmbUrl);
            var doc = XDocument.Parse(xmlStr);

            decimal ParseCur(string code, string tag)
            {
                var el = doc.Descendants("Currency").FirstOrDefault(x => (string?)x.Attribute("CurrencyCode") == code);
                var val = ((string?)el?.Element(tag))?.Trim().Replace(',', '.');
                return decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) && d > 0 ? d : 0m;
            }

            var usdAlis = ParseCur("USD", "ForexBuying");
            var usdSatis = ParseCur("USD", "ForexSelling");
            var usdEfektif = ParseCur("USD", "BanknoteSelling");
            var eurAlis = ParseCur("EUR", "ForexBuying");
            var eurSatis = ParseCur("EUR", "ForexSelling");

            if (usdSatis > 0 && eurSatis > 0)
            {
                _cache = new DovizKurlari
                {
                    UsdAlis = usdAlis > 0 ? usdAlis : Math.Round(usdSatis * 0.996m, 4),
                    UsdSatis = usdSatis,
                    UsdEfektif = usdEfektif > 0 ? usdEfektif : usdSatis,
                    EurAlis = eurAlis > 0 ? eurAlis : Math.Round(eurSatis * 0.996m, 4),
                    EurSatis = eurSatis,
                    Tarih = DateTime.Today,
                    GuncellemeZamani = DateTime.Now,
                    CanliVeri = true,
                    Kaynak = "TCMB Canlı Kur"
                };
                return _cache;
            }
        }
        catch { }

        // 2) Yedek Canlı Kaynak: Open Exchange Rates API (TCMB erişilemezse veya tatil/ağ engeli varsa)
        try
        {
            var json = await http.GetStringAsync("https://open.er-api.com/v6/latest/USD");
            var root = JObject.Parse(json);
            var rates = root["rates"];
            if (rates != null)
            {
                decimal usdTry = rates["TRY"]?.Value<decimal>() ?? 0m;
                decimal usdEur = rates["EUR"]?.Value<decimal>() ?? 0m;
                if (usdTry > 0 && usdEur > 0)
                {
                    decimal eurTry = Math.Round(usdTry / usdEur, 4);
                    _cache = new DovizKurlari
                    {
                        UsdAlis = Math.Round(usdTry * 0.9965m, 4),
                        UsdSatis = Math.Round(usdTry * 1.0015m, 4),
                        UsdEfektif = Math.Round(usdTry * 1.003m, 4),
                        EurAlis = Math.Round(eurTry * 0.9965m, 4),
                        EurSatis = Math.Round(eurTry * 1.0015m, 4),
                        Tarih = DateTime.Today,
                        GuncellemeZamani = DateTime.Now,
                        CanliVeri = true,
                        Kaynak = "Piyasa Canlı Kur"
                    };
                    return _cache;
                }
            }
        }
        catch { }

        // 3) İkinci Yedek Canlı Kaynak: ECB / Frankfurter API
        try
        {
            var json = await http.GetStringAsync("https://api.frankfurter.dev/v1/latest?base=USD&symbols=TRY,EUR");
            var root = JObject.Parse(json);
            var rates = root["rates"];
            if (rates != null)
            {
                decimal usdTry = rates["TRY"]?.Value<decimal>() ?? 0m;
                decimal usdEur = rates["EUR"]?.Value<decimal>() ?? 0m;
                if (usdTry > 0 && usdEur > 0)
                {
                    decimal eurTry = Math.Round(usdTry / usdEur, 4);
                    _cache = new DovizKurlari
                    {
                        UsdAlis = Math.Round(usdTry * 0.9965m, 4),
                        UsdSatis = Math.Round(usdTry * 1.0015m, 4),
                        UsdEfektif = Math.Round(usdTry * 1.003m, 4),
                        EurAlis = Math.Round(eurTry * 0.9965m, 4),
                        EurSatis = Math.Round(eurTry * 1.0015m, 4),
                        Tarih = DateTime.Today,
                        GuncellemeZamani = DateTime.Now,
                        CanliVeri = true,
                        Kaynak = "ECB Canlı Kur"
                    };
                    return _cache;
                }
            }
        }
        catch { }

        return _cache ?? new DovizKurlari { CanliVeri = false, Kaynak = "Çevrimdışı" };
    }
}

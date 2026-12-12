namespace alpsoftservistakip.Helpers
{
    public static class ApiConfig
    {
        public static string BaseUrl = "https://alpsoftservistakip.com";
        public static string WebTakipUrl = "https://alpsoftservistakip.com";

        public static string Api => $"{BaseUrl}/api";
        public static string WebAppUrl => $"{WebTakipUrl}/app";

        public static string GetTakipUrl(int kayitId) => $"{WebTakipUrl}/takip/SRV-{kayitId:D6}";
        public static string GetTakipUrl(string srvNo) => $"{WebTakipUrl}/takip/{srvNo}";

        public static string GetFiyatOnayUrl(int kayitId) => $"{WebTakipUrl}/takip/onay/SRV-{kayitId:D6}";
        public static string GetFiyatOnayUrl(string srvNo) => $"{WebTakipUrl}/takip/onay/{srvNo}";
    }


}

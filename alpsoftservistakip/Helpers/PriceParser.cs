using System;
using System.Globalization;
using System.Linq;

namespace alpsoftservistakip.Helpers
{
    /// <summary>
    /// Nokta veya virgül fark etmeksizin tüm fiyat, tutar ve maliyet girişlerini
    /// hatasız ve esnek biçimde parse eden merkezi yardımcı sınıf.
    /// </summary>
    public static class PriceParser
    {
        /// <summary>
        /// Kullanıcının girdiği metinden geçerli bir decimal fiyat değeri üretir.
        /// Kullanıcı ister '150.50' ister '150,50' isterse '1.250,50' veya '1,250.50' yazsın,
        /// doğru ve güvenli şekilde parse edilir.
        /// </summary>
        public static bool TryParse(string input, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Para birimi simgeleri ve gereksiz boşlukları temizle
            string s = input.Replace("₺", "")
                            .Replace("$", "")
                            .Replace("€", "")
                            .Replace("TL", "")
                            .Replace("tl", "")
                            .Replace("USD", "")
                            .Replace("usd", "")
                            .Trim();

            if (string.IsNullOrWhiteSpace(s))
                return false;

            bool isNegative = false;
            if (s.StartsWith("-"))
            {
                isNegative = true;
                s = s.Substring(1).Trim();
            }

            int lastDot = s.LastIndexOf('.');
            int lastComma = s.LastIndexOf(',');

            string clean;

            // Hem nokta hem virgül varsa (örn: "1.250,50" veya "1,250.50")
            if (lastDot >= 0 && lastComma >= 0)
            {
                if (lastDot > lastComma)
                {
                    // "1,250.50" -> virgül binlik, nokta ondalık
                    clean = s.Replace(",", "");
                }
                else
                {
                    // "1.250,50" -> nokta binlik, virgül ondalık
                    clean = s.Replace(".", "").Replace(',', '.');
                }
            }
            else if (lastDot >= 0)
            {
                // Sadece nokta var.
                // Kullanıcı "150.50", "150.5", "10.00" gibi tek nokta yazdıysa bu ONDALIKTIR.
                int dotCount = s.Count(c => c == '.');
                if (dotCount == 1)
                {
                    clean = s;
                }
                else
                {
                    // Birden fazla nokta varsa binlik ayıracıdır: "1.000.000"
                    clean = s.Replace(".", "");
                }
            }
            else if (lastComma >= 0)
            {
                // Sadece virgül var.
                // Kullanıcı "150,50", "150,5", "10,00" gibi tek virgül yazdıysa bu ONDALIKTIR.
                int commaCount = s.Count(c => c == ',');
                if (commaCount == 1)
                {
                    clean = s.Replace(',', '.');
                }
                else
                {
                    // Birden fazla virgül varsa binlik ayıracıdır: "1,000,000"
                    clean = s.Replace(",", "");
                }
            }
            else
            {
                clean = s;
            }

            bool success = decimal.TryParse(
                clean,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out value);

            if (success && isNegative)
            {
                value = -value;
            }

            return success;
        }

        /// <summary>
        /// Parse edilebilirse değeri döner, edilemezse 0 döner.
        /// </summary>
        public static decimal ParseOrZero(string input)
        {
            return TryParse(input, out decimal val) ? val : 0m;
        }
    }
}

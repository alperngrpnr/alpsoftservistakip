using System;
using System.Globalization;

namespace alpsoftservistakip.Helpers
{
    /// <summary>
    /// Türkçe karakter ve büyük/küçük harf duyarsız (case-insensitive &amp; accent-insensitive)
    /// arama ve karşılaştırma yardımcısı.
    /// 'i' / 'İ', 'ı' / 'I', 'ş' / 's', vb. tüm varyasyonları sorunsuz eşleştirir.
    /// </summary>
    public static class TurkishStringHelper
    {
        private static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");

        /// <summary>
        /// source metni içerisinde target aranan ifadesini büyük/küçük harf ve Türkçe karakter duyarsız arar.
        /// Kesinlikle büyük/küçük harf veya i/İ/ı/I farkı gözetmez.
        /// </summary>
        public static bool Contains(string source, string target)
        {
            if (string.IsNullOrWhiteSpace(target))
                return true; // Boş arama her kayıtla eşleşir

            if (string.IsNullOrEmpty(source))
                return false;

            // 1. Standart Ordinal arama (çok hızlı)
            if (source.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            // 2. Türkçe kültürüne göre IgnoreCase ve IgnoreNonSpace
            if (TrCulture.CompareInfo.IndexOf(source, target, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                return true;

            // 3. Normalizasyon ile arama (I/İ/ı/i -> i, ğ->g, ü->u, ş->s, ö->o, ç->c)
            string normSource = NormalizeForSearch(source);
            string normTarget = NormalizeForSearch(target);

            if (normSource.Contains(normTarget))
                return true;

            // 4. Çoklu kelime desteği (örneğin "14 iphone" veya "iphone ekran")
            string[] targetWords = normTarget.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (targetWords.Length > 1)
            {
                bool allWordsMatch = true;
                foreach (var word in targetWords)
                {
                    if (!normSource.Contains(word))
                    {
                        allWordsMatch = false;
                        break;
                    }
                }
                if (allWordsMatch) return true;
            }

            return false;
        }

        /// <summary>
        /// Extension method: str.ContainsTurkish(search)
        /// </summary>
        public static bool ContainsTurkish(this string source, string target)
        {
            return Contains(source, target);
        }

        /// <summary>
        /// İki metnin büyük/küçük harf duyarsız eşit olup olmadığını kontrol eder.
        /// </summary>
        public static bool IsMatch(string a, string b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;

            string trimA = a.Trim();
            string trimB = b.Trim();

            if (string.Equals(trimA, trimB, StringComparison.OrdinalIgnoreCase))
                return true;

            if (TrCulture.CompareInfo.Compare(trimA, trimB, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0)
                return true;

            return NormalizeForSearch(trimA) == NormalizeForSearch(trimB);
        }

        /// <summary>
        /// Arama için metni küçük harfe ve düzleştirilmiş karaktere çevirir.
        /// İ/I/ı/i harflerini tek tip 'i' haline getirir.
        /// </summary>
        public static string NormalizeForSearch(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            return text.Trim()
                .Replace('İ', 'i')
                .Replace('I', 'i')
                .Replace('ı', 'i')
                .ToLower(TrCulture)
                .Replace('ı', 'i')
                .Replace('ğ', 'g')
                .Replace('ü', 'u')
                .Replace('ş', 's')
                .Replace('ö', 'o')
                .Replace('ç', 'c');
        }
    }
}

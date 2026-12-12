using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace alpsoftservistakip.Helpers
{
    public static class BarcodeGenerator
    {
        #region Code 128 Sabitleri & Tablosu (0 - 106)

        // Code 128 pattern tablosu (107 desen, 0-106)
        // Her desen 6 çubuk/boşluk genişliğindedir (STOP deseni 7 genişliktedir)
        private static readonly string[] Code128Patterns = new string[]
        {
            "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213", // 0-9
            "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132", // 10-19
            "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211", // 20-29
            "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313", // 30-39
            "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331", // 40-49
            "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111", // 50-59
            "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214", // 60-69
            "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111", // 70-79
            "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141", // 80-89
            "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141", // 90-99
            "114131", "311141", "411131", "211412", "211214", "211232", "2331112" // 100-106
        };

        private const int CODE128_START_A = 103;
        private const int CODE128_START_B = 104;
        private const int CODE128_START_C = 105;
        private const int CODE128_CODE_B = 100;
        private const int CODE128_STOP = 106;

        #endregion

        #region EAN-13 Sabitleri (GS1 Standardı - 95 Modül)

        private static readonly string[] EanLPatterns = new string[]
        {
            "0001101", "0011001", "0010011", "0111101", "0100011",
            "0110001", "0101111", "0111011", "0110111", "0001011"
        };

        private static readonly string[] EanGPatterns = new string[]
        {
            "0100111", "0110011", "0011011", "0100001", "0011101",
            "0111001", "0000101", "0010001", "0001001", "0010111"
        };

        private static readonly string[] EanRPatterns = new string[]
        {
            "1110010", "1100110", "1101100", "1000010", "1011100",
            "1001110", "1010000", "1000100", "1001000", "1110100"
        };

        private static readonly string[] EanParity = new string[]
        {
            "LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG",
            "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL"
        };

        #endregion

        /// <summary>
        /// Barkod metnini otomatik analiz eder (12-13 haneli sayılar için EAN-13, diğerleri için Code 128 Auto).
        /// Optik okuyucuların anında okuyabilmesi için net sessiz alan (Quiet Zone) ve saf beyaz zemin üretir.
        /// </summary>
        public static DrawingImage GenerateBarcodeImage(string text, double widthPx, double heightPx, bool showText = true, double fontSize = 10)
        {
            if (string.IsNullOrWhiteSpace(text))
                text = "000000";

            text = text.Trim();

            // 12 veya 13 haneli yalnızca rakam ise EAN-13 formatında üret (Türkiye perakende & optik okuyucu standardı)
            if (IsNumeric(text) && (text.Length == 12 || text.Length == 13))
            {
                return GenerateEan13Image(text, widthPx, heightPx, showText, fontSize);
            }

            // Diğer tüm durumlar için optimize edilmiş Code 128 Auto (Çift rakam sıkıştırmalı) üret
            return GenerateCode128Image(text, widthPx, heightPx, showText, fontSize);
        }

        #region EAN-13 Üretici

        private static DrawingImage GenerateEan13Image(string text, double widthPx, double heightPx, bool showText, double fontSize)
        {
            // 12 hane ise check digit'i otomatik hesapla
            string fullEan = text;
            if (fullEan.Length == 12)
            {
                int sum = 0;
                for (int i = 0; i < 12; i++)
                {
                    int digit = fullEan[i] - '0';
                    sum += (i % 2 == 0) ? digit : digit * 3;
                }
                int checkDigit = (10 - (sum % 10)) % 10;
                fullEan += checkDigit.ToString();
            }

            int firstDigit = fullEan[0] - '0';
            string parity = EanParity[firstDigit];

            // 95 modüllük EAN-13 ikili dizisi (1=siyah çubuk, 0=beyaz boşluk)
            StringBuilder bits = new StringBuilder();
            bits.Append("101"); // Başlangıç muhafız çizgisi (Start Guard: 3 modül)

            // Sol 6 rakam (42 modül)
            for (int i = 1; i <= 6; i++)
            {
                int d = fullEan[i] - '0';
                bits.Append(parity[i - 1] == 'L' ? EanLPatterns[d] : EanGPatterns[d]);
            }

            bits.Append("01010"); // Orta muhafız çizgisi (Center Guard: 5 modül)

            // Sağ 6 rakam (42 modül)
            for (int i = 7; i <= 12; i++)
            {
                int d = fullEan[i] - '0';
                bits.Append(EanRPatterns[d]);
            }

            bits.Append("101"); // Bitiş muhafız çizgisi (Stop Guard: 3 modül)
            string bitString = bits.ToString(); // Tam 95 modül

            DrawingGroup group = new DrawingGroup();
            group.SetValue(RenderOptions.EdgeModeProperty, EdgeMode.Aliased);

            using (DrawingContext dc = group.Open())
            {
                // Saf beyaz opak arka plan (Sessiz alanın ve sınırların korunması için hayati önem taşır)
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, widthPx, heightPx));

                // 95 modül barkod + en az 14 modül sessiz alan
                int totalModules = 95 + 16;
                double moduleWidth = Math.Max(1.0, widthPx / totalModules);
                double barcodeWidth = 95 * moduleWidth;
                double startX = Math.Max(7 * moduleWidth, (widthPx - barcodeWidth) / 2.0);

                double textHeight = showText ? (fontSize + 4) : 0;
                double regularBarHeight = showText ? Math.Max(16, heightPx - textHeight) : heightPx;
                double guardBarHeight = showText ? Math.Min(heightPx, regularBarHeight + (textHeight * 0.55)) : heightPx;

                Brush barBrush = Brushes.Black;

                // Çubukları çiz
                for (int i = 0; i < 95; i++)
                {
                    if (bitString[i] == '1')
                    {
                        // Başlangıç (0..2), Orta (45..49) ve Bitiş (92..94) muhafız çizgileri hafif daha uzundur (klasik EAN standardı)
                        bool isGuard = (i <= 2) || (i >= 45 && i <= 49) || (i >= 92);
                        double bH = isGuard ? guardBarHeight : regularBarHeight;
                        dc.DrawRectangle(barBrush, null, new Rect(startX + (i * moduleWidth), 0, moduleWidth, bH));
                    }
                }

                // Altındaki metin (Klasik EAN-13 Düzeni: Sol dışta ilk hane, ortada 6 hane, sağda 6 hane)
                if (showText)
                {
                    double dpi = 1.0;
                    try
                    {
                        dpi = VisualTreeHelper.GetDpi(Application.Current?.MainWindow ?? new Window()).PixelsPerDip;
                    }
                    catch { }

                    Typeface tf = new Typeface(new FontFamily("Consolas, Courier New, Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

                    // 1. İlk hane (Sol sessiz alanda)
                    FormattedText ftFirst = new FormattedText(fullEan.Substring(0, 1), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, fontSize, barBrush, dpi);
                    dc.DrawText(ftFirst, new Point(Math.Max(2, startX - ftFirst.Width - 3), regularBarHeight));

                    // 2. Sol 6 hane
                    FormattedText ftLeft = new FormattedText(fullEan.Substring(1, 6), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, fontSize, barBrush, dpi);
                    double leftMidX = startX + (3 + 21) * moduleWidth;
                    dc.DrawText(ftLeft, new Point(leftMidX - (ftLeft.Width / 2.0), regularBarHeight));

                    // 3. Sağ 6 hane
                    FormattedText ftRight = new FormattedText(fullEan.Substring(7, 6), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, fontSize, barBrush, dpi);
                    double rightMidX = startX + (50 + 21) * moduleWidth;
                    dc.DrawText(ftRight, new Point(rightMidX - (ftRight.Width / 2.0), regularBarHeight));
                }
            }

            return new DrawingImage(group);
        }

        #endregion

        #region Code 128 Auto Üretici

        private static DrawingImage GenerateCode128Image(string text, double widthPx, double heightPx, bool showText, double fontSize)
        {
            List<int> symbols = new List<int>();
            int checkSum = 0;
            int weight = 1;

            bool isAllDigits = IsNumeric(text);

            if (isAllDigits && text.Length >= 4)
            {
                // Sayısal veri için Set C: Rakamları çifter çifter paketleyerek genişliği yarıya indirir, çubukları kalınlaştırır
                symbols.Add(CODE128_START_C);
                checkSum = CODE128_START_C;

                int i = 0;
                while (i < text.Length)
                {
                    if (i + 1 < text.Length)
                    {
                        int pair = int.Parse(text.Substring(i, 2));
                        symbols.Add(pair);
                        checkSum += pair * weight++;
                        i += 2;
                    }
                    else
                    {
                        // Tek kalan son rakam için Set B'ye geç
                        symbols.Add(CODE128_CODE_B);
                        checkSum += CODE128_CODE_B * weight++;

                        int val = text[i] - 32;
                        symbols.Add(val);
                        checkSum += val * weight++;
                        i++;
                    }
                }
            }
            else
            {
                // Alfanümerik veya kısa metinler için Set B
                symbols.Add(CODE128_START_B);
                checkSum = CODE128_START_B;

                foreach (char c in text)
                {
                    int val = c - 32;
                    if (val < 0 || val > 95)
                        val = 0;

                    symbols.Add(val);
                    checkSum += val * weight++;
                }
            }

            int checkVal = checkSum % 103;
            symbols.Add(checkVal);
            symbols.Add(CODE128_STOP);

            // Toplam modül sayısı hesapla
            int totalModules = (symbols.Count - 1) * 11 + 13;

            DrawingGroup group = new DrawingGroup();
            group.SetValue(RenderOptions.EdgeModeProperty, EdgeMode.Aliased);

            using (DrawingContext dc = group.Open())
            {
                // Saf beyaz opak zemin (Sessiz alan kaybını önler)
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, widthPx, heightPx));

                // Minimum 20 modül sessiz alan bırak
                double moduleWidth = Math.Max(1.0, widthPx / (totalModules + 20));
                double barcodeWidth = totalModules * moduleWidth;
                double currentX = Math.Max(10 * moduleWidth, (widthPx - barcodeWidth) / 2.0);

                double textHeight = showText ? (fontSize + 6) : 0;
                double barcodeHeight = Math.Max(15, heightPx - textHeight);

                Brush barBrush = Brushes.Black;

                foreach (int sym in symbols)
                {
                    string pattern = Code128Patterns[sym];
                    bool isBar = true;

                    for (int i = 0; i < pattern.Length; i++)
                    {
                        int widthUnits = pattern[i] - '0';
                        double w = widthUnits * moduleWidth;

                        if (isBar)
                        {
                            dc.DrawRectangle(barBrush, null, new Rect(currentX, 0, w, barcodeHeight));
                        }

                        currentX += w;
                        isBar = !isBar;
                    }
                }

                // Altındaki metin (Ortalanmış ve çizgilerden temiz bir boşlukla ayrılmış)
                if (showText)
                {
                    double dpi = 1.0;
                    try
                    {
                        dpi = VisualTreeHelper.GetDpi(Application.Current?.MainWindow ?? new Window()).PixelsPerDip;
                    }
                    catch { }

                    FormattedText ft = new FormattedText(
                        text,
                        CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight,
                        new Typeface(new FontFamily("Consolas, Courier New, Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                        fontSize,
                        barBrush,
                        dpi
                    );

                    double textX = Math.Max(0, (widthPx - ft.Width) / 2.0);
                    double textY = barcodeHeight + 2;

                    dc.DrawText(ft, new Point(textX, textY));
                }
            }

            return new DrawingImage(group);
        }

        #endregion

        #region Yardımcı Metotlar

        private static bool IsNumeric(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                if (c < '0' || c > '9') return false;
            }
            return true;
        }

        /// <summary>
        /// Türkiye (869) başlangıçlı benzersiz ve geçerli 13 haneli EAN barkod numarası üretir.
        /// </summary>
        public static string GenerateUniqueEan13()
        {
            Random rnd = new Random();
            StringBuilder sb = new StringBuilder("869");
            for (int i = 0; i < 9; i++)
            {
                sb.Append(rnd.Next(0, 10));
            }

            string first12 = sb.ToString();

            int sum = 0;
            for (int i = 0; i < 12; i++)
            {
                int digit = first12[i] - '0';
                sum += (i % 2 == 0) ? digit : digit * 3;
            }

            int checkDigit = (10 - (sum % 10)) % 10;
            return first12 + checkDigit.ToString();
        }

        /// <summary>
        /// Milimetreyi 96 DPI WPF pikseline dönüştürür. (1 inç = 25.4 mm, 96 piksel/inç)
        /// </summary>
        public static double MmToPixels(double mm)
        {
            return mm * (96.0 / 25.4);
        }

        /// <summary>
        /// 96 DPI WPF pikselini milimetreye dönüştürür.
        /// </summary>
        public static double PixelsToMm(double pixels)
        {
            return pixels * (25.4 / 96.0);
        }

        #endregion
    }
}

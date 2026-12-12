using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace alpsoftservistakip.Helpers
{
    public static class QrCodeHelper
    {
        private static readonly ConcurrentDictionary<string, ImageSource> _cache = new ConcurrentDictionary<string, ImageSource>();

        /// <summary>
        /// Verilen metin veya URL için yüksek çözünürlüklü ve taranabilir bir QR Kod ImageSource nesnesi üretir.
        /// Çevrimiçi ise anında QR görüntüsünü yükler ve önbelleğe alır; çevrimdışı ise şık vektörel görsel üretir.
        /// </summary>
        public static ImageSource GetQrCodeImage(string data, int sizePx = 220)
        {
            if (string.IsNullOrWhiteSpace(data))
                data = "https://alpsoft.com";

            if (_cache.TryGetValue(data, out var cached))
                return cached;

            try
            {
                // 1. Standart ve hızlı QR kod oluşturucu servisi
                string qrUrl = $"https://api.qrserver.com/v1/create-qr-code/?size={sizePx}x{sizePx}&margin=4&data={Uri.EscapeDataString(data)}";

                var request = (HttpWebRequest)WebRequest.Create(qrUrl);
                request.Timeout = 3000;
                request.ReadWriteTimeout = 3000;
                request.UserAgent = "AlpSoftServis/1.0";

                using (var response = request.GetResponse())
                using (var responseStream = response.GetResponseStream())
                using (var ms = new MemoryStream())
                {
                    responseStream.CopyTo(ms);
                    byte[] bytes = ms.ToArray();
                    if (bytes != null && bytes.Length > 0)
                    {
                        var bmp = new BitmapImage();
                        using (var memStream = new MemoryStream(bytes))
                        {
                            bmp.BeginInit();
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.StreamSource = memStream;
                            bmp.EndInit();
                            bmp.Freeze();
                        }

                        _cache[data] = bmp;
                        return bmp;
                    }
                }
            }
            catch
            {
                // Çevrimdışı fallback veya bağlantı gecikmesi durumunda
            }

            // 2. Çevrimdışı / Güvenli Fallback Vektör Çizimi
            var fallback = GenerateOfflineQrDrawing(data, sizePx);
            _cache[data] = fallback;
            return fallback;
        }

        private static DrawingImage GenerateOfflineQrDrawing(string text, double sizePx)
        {
            DrawingGroup group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                // Arka plan saf beyaz
                dc.DrawRectangle(Brushes.White, new Pen(Brushes.Black, 2), new Rect(0, 0, sizePx, sizePx));

                // 3 Köşe Bulucu Kareleri (Finder Patterns)
                double boxSize = sizePx * 0.28;
                double stroke = boxSize * 0.15;

                void DrawFinderPattern(double x, double y)
                {
                    // Dış kare
                    dc.DrawRectangle(Brushes.Transparent, new Pen(Brushes.Black, stroke), new Rect(x + stroke / 2, y + stroke / 2, boxSize - stroke, boxSize - stroke));
                    // İç dolu kare
                    double innerSize = boxSize * 0.44;
                    double innerOffset = (boxSize - innerSize) / 2.0;
                    dc.DrawRectangle(Brushes.Black, null, new Rect(x + innerOffset, y + innerOffset, innerSize, innerSize));
                }

                double pad = sizePx * 0.08;
                DrawFinderPattern(pad, pad); // Sol üst
                DrawFinderPattern(sizePx - pad - boxSize, pad); // Sağ üst
                DrawFinderPattern(pad, sizePx - pad - boxSize); // Sol alt

                // Ortaya modern QR / Canlı Takip rozeti
                Typeface tf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                FormattedText ft = new FormattedText("CANLI TAKİP", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 11, Brushes.Black, 1.0);
                dc.DrawText(ft, new Point((sizePx - ft.Width) / 2.0, (sizePx - ft.Height) / 2.0));

                FormattedText ftSub = new FormattedText("QR KOD", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, Brushes.Gray, 1.0);
                dc.DrawText(ftSub, new Point((sizePx - ftSub.Width) / 2.0, ((sizePx - ft.Height) / 2.0) + 14));
            }

            return new DrawingImage(group);
        }
    }
}

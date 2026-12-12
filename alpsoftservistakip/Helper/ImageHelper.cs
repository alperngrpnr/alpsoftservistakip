using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace alpsoftservistakip.Helpers
{
    public static class ImageHelper
    {
        public static string FileToBase64Resized(string filePath, int maxDimension = 900, int quality = 82)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            try
            {
                byte[] fileBytes = File.ReadAllBytes(filePath);
                using (var srcStream = new MemoryStream(fileBytes))
                {
                    var decoder = BitmapDecoder.Create(srcStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count == 0) return null;
                    return BitmapSourceToBase64Resized(decoder.Frames[0], maxDimension, quality);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Image resize error: " + ex.Message);
                return null;
            }
        }

        public static string BitmapSourceToBase64Resized(BitmapSource source, int maxDimension = 900, int quality = 82)
        {
            if (source == null) return null;
            try
            {
                double width = source.PixelWidth;
                double height = source.PixelHeight;
                if (width <= 0 || height <= 0) return null;

                BitmapSource finalSource = source;
                if (width > maxDimension || height > maxDimension)
                {
                    double scale = Math.Min((double)maxDimension / width, (double)maxDimension / height);
                    finalSource = new TransformedBitmap(source, new ScaleTransform(scale, scale));
                }

                using (var outStream = new MemoryStream())
                {
                    var encoder = new JpegBitmapEncoder();
                    encoder.QualityLevel = quality;
                    encoder.Frames.Add(BitmapFrame.Create(finalSource));
                    encoder.Save(outStream);
                    return Convert.ToBase64String(outStream.ToArray());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("BitmapSource resize error: " + ex.Message);
                return null;
            }
        }

        public static BitmapImage Base64ToBitmapImage(string base64)
        {
            if (string.IsNullOrWhiteSpace(base64))
                return null;

            try
            {
                byte[] bytes = Convert.FromBase64String(base64);
                using (var ms = new MemoryStream(bytes))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = ms;
                    image.EndInit();
                    image.Freeze(); // UI thread-safe
                    return image;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}

using System;
using System.Data.SqlClient;

namespace alpsoftservistakip
{
    /// <summary>
    /// SQL bağlantısı kalmış eski sayfalara derleme uyumluluğu sağlamak için stub.
    /// Bu sınıfı kullanan dosyalar API'ye taşındığında burası kaldırılacak.
    /// </summary>
    public static class Veritabani
    {
        // Eski kodlar için - artık kullanılmıyor, API'ye geçildi
        public static string BaglantiDizesi => string.Empty;

        public static SqlConnection BaglantiAl()
        {
            // Bu metot artık kullanılmamalı. API'ye geçin.
            throw new InvalidOperationException("Doğrudan SQL bağlantısı artık desteklenmiyor. API kullanın.");
        }
    }
}

-- ========================================
-- ALPSOFT GÜNLÜK KASA VE HAREKETLER TABLOSU
-- ========================================

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'dbo.KasaHareketler') AND type in (N'U'))
BEGIN
    CREATE TABLE KasaHareketler (
        ID INT PRIMARY KEY IDENTITY(1,1),
        SirketID INT NOT NULL,
        KullaniciID INT NULL,
        Tarih DATETIME NOT NULL DEFAULT GETDATE(),
        IslemTipi NVARCHAR(20) NOT NULL, -- 'Gelir' veya 'Gider'
        Kategori NVARCHAR(100) NOT NULL, -- 'Servis', 'Satış', 'Cari Tahsilat', 'Cari Ödeme', 'Toptancı Ödemesi', 'Genel Gider', 'Diğer Gelir' vb.
        Tutar DECIMAL(18, 2) NOT NULL,
        OdemeTuru NVARCHAR(50) NOT NULL DEFAULT 'Nakit', -- 'Nakit', 'Kredi Kartı', 'Havale/EFT'
        Aciklama NVARCHAR(500) NULL,
        ReferansTipi NVARCHAR(50) NULL, -- 'Servis', 'ToptanciParcaAlim', 'CariHareket', 'Satis', 'Manuel'
        ReferansID INT NULL,
        OlusturulmaTarihi DATETIME NOT NULL DEFAULT GETDATE()
    );

    CREATE INDEX IX_KasaHareketler_Sirket_Tarih ON KasaHareketler(SirketID, Tarih);
    CREATE INDEX IX_KasaHareketler_Ref ON KasaHareketler(ReferansTipi, ReferansID);

    PRINT '✅ KasaHareketler tablosu basariyla olusturuldu.';
END
ELSE
BEGIN
    PRINT '✅ KasaHareketler tablosu zaten mevcut.';
END
GO

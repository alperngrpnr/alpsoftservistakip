using System;

namespace alpsoftservistakip.Models
{
    public class BranchDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsMerkez { get; set; }

        public override string ToString() => BranchName;
    }

    public class CreateBranchDto
    {
        public string BranchName { get; set; }
    }

    public class BranchStockDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public int ProductId { get; set; }
        public string UrunAdi { get; set; }
        public string Barkod { get; set; }
        public string UrunKodu { get; set; }
        public string Kategori { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public int StockQuantity { get; set; }
        public decimal SatisFiyati { get; set; }
        public decimal AlisFiyati { get; set; }

        public string ProductName => UrunAdi;
        public string Barcode => Barkod;
        public string CategoryName => Kategori;
        public decimal SalePrice => SatisFiyati;
        public decimal PurchasePrice => AlisFiyati;

        public string StockStatusBg => StockQuantity > 5 ? "#0F291E" : (StockQuantity > 0 ? "#2B2110" : "#2D1518");
        public string StockStatusFg => StockQuantity > 5 ? "#10B981" : (StockQuantity > 0 ? "#F59E0B" : "#EF4444");
        public string StockStatusText => StockQuantity > 0 ? $"{StockQuantity} Adet" : "Tükendi";
    }

    public class StockTransferRequestDto
    {
        public int SourceBranchId { get; set; }
        public int TargetBranchId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string Note { get; set; }
    }

    public class StockTransferLogDto
    {
        public int TransferId { get; set; }
        public int SourceBranchId { get; set; }
        public string SourceBranchName { get; set; }
        public int TargetBranchId { get; set; }
        public string TargetBranchName { get; set; }
        public int ProductId { get; set; }
        public string UrunAdi { get; set; }
        public string Barkod { get; set; }
        public int Quantity { get; set; }
        public DateTime TransferDate { get; set; }
        public int? UserId { get; set; }
        public string Note { get; set; }
        public string Status { get; set; } = "Teslim Alındı";
        public DateTime? ReceivedDate { get; set; }
        public int? ReceivedByUserId { get; set; }

        // UI Helpers
        public bool IsYolda => string.Equals(Status, "Yolda", StringComparison.OrdinalIgnoreCase);
        public string StatusDisplay => IsYolda ? "🚚 Yola Çıktı" : "✓ Teslim Alındı";
        public string StatusForeground => IsYolda ? "#F59E0B" : "#10B981";
        public string StatusBackground => IsYolda ? "#2E1F0F" : "#0F291E";
        public string StatusBorder => IsYolda ? "#F59E0B" : "#10B981";
        public bool CanReceive => IsYolda && (Class1.AktifSubeId == 0 || Class1.AktifSubeId == TargetBranchId);
    }

    public class ReceiveTransferRequestDto
    {
        public int TransferId { get; set; }
    }

    public class BranchSummaryDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsMerkez { get; set; }
        public int ActiveServiceCount { get; set; }
        public int TotalStockCount { get; set; }
        public decimal TotalStockValue { get; set; }
        public int TransferCount { get; set; }
    }

    public class UpdateBranchDto
    {
        public string BranchName { get; set; }
    }

    public class UnassignedRecordsCountDto
    {
        public int ServiceCount { get; set; }
        public int ToptanciCount { get; set; }
        public int StockProductCount { get; set; }
    }

    public class AssignUnassignedRequestDto
    {
        public int TargetBranchId { get; set; }
        public bool AssignServices { get; set; } = true;
        public bool AssignToptancilar { get; set; } = true;
        public bool AssignStocks { get; set; } = true;
    }
}

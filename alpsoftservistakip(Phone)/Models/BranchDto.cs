namespace alpsoftservistakip_Phone_.Models
{
    public class BranchDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsMerkez { get; set; }

        public string DisplayName => IsMerkez ? $"{BranchName} (Merkez)" : BranchName;
        public override string ToString() => DisplayName;
    }

    public class CreateBranchDto
    {
        public string BranchName { get; set; } = string.Empty;
    }

    public class BranchSummaryDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public bool IsMerkez { get; set; }
        public int ActiveServicesCount { get; set; }
        public int StockCount { get; set; }
        public decimal DailyCashBalance { get; set; }
    }
}

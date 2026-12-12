using System;

namespace alpsoftservistakip.Models
{
    public class CustomerDebtDto
    {
        public int CustomerID { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public decimal TotalDebt { get; set; }
        public override string ToString() => $"{FullName} (Kalan: {TotalDebt:N2} ₺)";
    }

    public class DebtLedgerItemDto
    {
        public int DebtID { get; set; }
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string Phone { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public string Status { get; set; } // "Borçlu" | "Ödendi"
        public DateTime? LastPaymentDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string RefTag { get; set; }

        public bool IsPaid => string.Equals(Status, "Ödendi", StringComparison.OrdinalIgnoreCase) || RemainingBalance <= 0;
        public bool IsOverdue => !IsPaid && DueDate.HasValue && DueDate.Value.Date < DateTime.Today;
        public string DueDateDisplay => DueDate.HasValue ? DueDate.Value.ToString("dd.MM.yyyy") : "-";
        public string DueDateColor => IsOverdue ? "#F87171" : "#94A3B8";
        public string StatusColor => IsPaid ? "#10B981" : (IsOverdue ? "#EF4444" : "#F59E0B"); // Yeşil, Gecikmişse Kırmızı, Borçluysa Turuncu/Sarı
        public string StatusBg => IsPaid ? "#064E3B" : (IsOverdue ? "#451A1A" : "#3B270C");
        public string DisplayStatus => IsPaid ? "Ödendi" : (IsOverdue ? "Gecikti" : (Status ?? "Borçlu"));
    }

    public class VeresiyeOzetDto
    {
        public decimal ToplamAcikBorc { get; set; }
        public int ToplamBorcluSayisi { get; set; }
        public decimal BuAyTahsilat { get; set; }
        public int ToplamIslemSayisi { get; set; }
    }
}

using System;
namespace JewelryStore
{
    public sealed class RepairEstimate
    {
        public int Id { get; set; }
        public string Number => $"ОЦ-{Id:000000}";
        public int MasterId { get; set; }
        public string MasterName { get; set; } = "";
        public int? ClientId { get; set; }
        public string ClientName { get; set; } = "";
        public string Phone { get; set; } = "";
        public int? PurchaseId { get; set; }
        public string PurchaseSource { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public string Material { get; set; } = "";
        public string Fineness { get; set; } = "";
        public string Weight { get; set; } = "";
        public string Condition { get; set; } = "";
        public string Problem { get; set; } = "";
        public string Work { get; set; } = "";
        public string Notes { get; set; } = "";
        public decimal Amount { get; set; }
        public DateTime ReadyAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = "Очікує оформлення";
        public override string ToString() => $"{Number} | {ClientName} | {ItemName} | {Amount:N2} грн";
    }
}

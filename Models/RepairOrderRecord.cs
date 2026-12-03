using System;
namespace JewelryStore
{
    public sealed class DemoCustomer
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime RegisteredAt { get; set; }
        public override string ToString() => $"{FullName} | {(string.IsNullOrWhiteSpace(Phone) ? "Телефон не вказано" : Phone)} | ID {Id}";
    }
    public sealed class DemoPurchase
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string ItemType { get; set; } = "";
        public string Material { get; set; } = "";
        public string Fineness { get; set; } = "";
        public string Source { get; set; } = "";
        public string JewelryName { get; set; } = "";
        public DateTime Date { get; set; }
        public decimal Price { get; set; }
        public override string ToString() => $"{Date:dd.MM.yyyy} | {(JewelryName.Length > 0 ? JewelryName : ItemType)}, {Material} | {(Source == "OrderItems" ? "Позиція замовлення" : "Продаж")} №{Id}";
    }
    public sealed class RepairOrderRecord
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; } = "";
        public string ClientPhone { get; set; } = "";
        public int? PurchaseId { get; set; }
        public string PurchaseSource { get; set; } = "";
        public string JewelryName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public string Material { get; set; } = "";
        public string Fineness { get; set; } = "";
        public string ProblemDescription { get; set; } = "";
        public string WorkType { get; set; } = "";
        public string Notes { get; set; } = "";
        public decimal Amount { get; set; }
        public DateTime ReceivedAt { get; set; }
        public DateTime EstimatedReadyAt { get; set; }
        public DateTime PaidAt { get; set; }
        public string PaymentStatus { get; set; } = "Оплачено";
        public string Status { get; set; } = "Прийнято";
        public string OrderNumber => $"РМ-{Id:000000}";
    }
}

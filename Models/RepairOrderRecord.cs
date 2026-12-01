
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

        public override string ToString()
        {
            string phone = string.IsNullOrWhiteSpace(Phone)
                ? "Телефон не вказано"
                : Phone;

            return $"{FullName} | {phone} | ID {Id}";
        }
    }

    public sealed class DemoPurchase
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }

        public string ItemType { get; set; } = "";
        public string Material { get; set; } = "";
        public string Fineness { get; set; } = "";

        public DateTime Date { get; set; }
        public decimal Price { get; set; }

        public override string ToString()
        {
            return $"{Date:dd.MM.yyyy} | " +
                   $"{ItemType}, {Material} | Продаж №{Id}";
        }
    }

    public sealed class RepairOrderRecord
    {
        public int Id { get; set; }

        public int ClientId { get; set; }
        public string ClientName { get; set; } = "";
        public string ClientPhone { get; set; } = "";

        public int? PurchaseId { get; set; }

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

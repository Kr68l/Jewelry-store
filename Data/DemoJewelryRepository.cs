
using System;
using System.Collections.Generic;
using System.Linq;

namespace JewelryStore
{
    public interface IJewelryRepository
    {
        List<DemoCustomer> GetCustomers();
        List<DemoPurchase> GetPurchases(int customerId);

        DemoCustomer AddCustomer(
            string fullName,
            string phone,
            string email);

        RepairOrderRecord SaveRepairOrder(RepairOrderRecord order);

        List<RepairOrderRecord> GetRepairOrders();
    }

    public static class JewelryData
    {
        // После merge здесь можно будет подключить SQLite-репозиторий.
        public static IJewelryRepository Repository { get; set; }
            = new DemoJewelryRepository();
    }

    public sealed class DemoJewelryRepository : IJewelryRepository
    {
        private readonly List<DemoCustomer> customers = new();
        private readonly List<DemoPurchase> purchases = new();
        private readonly List<RepairOrderRecord> repairOrders = new();

        private int nextCustomerId = 1011;
        private int nextRepairId = 1;

        public DemoJewelryRepository()
        {
            AddSampleData();
        }

        public List<DemoCustomer> GetCustomers()
        {
            return customers
                .OrderBy(c => c.FullName)
                .ToList();
        }

        public List<DemoPurchase> GetPurchases(int customerId)
        {
            return purchases
                .Where(p => p.CustomerId == customerId)
                .OrderByDescending(p => p.Date)
                .ToList();
        }

        public DemoCustomer AddCustomer(
            string fullName,
            string phone,
            string email)
        {
            fullName = string.Join(
                " ",
                fullName.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries));

            phone = phone.Trim();
            email = email.Trim();

            if (fullName.Split(' ').Length < 2)
            {
                throw new ArgumentException(
                    "Вкажіть ім'я та прізвище клієнта.");
            }

            string normalized = NormalizePhone(phone);

            if (normalized.Length < 9 || normalized.Length > 15)
            {
                throw new ArgumentException(
                    "Перевірте номер телефону.");
            }

            if (customers.Any(c =>
                !string.IsNullOrWhiteSpace(c.Phone) &&
                NormalizePhone(c.Phone) == normalized))
            {
                throw new InvalidOperationException(
                    "Клієнт із таким номером телефону вже існує.");
            }

            var customer = new DemoCustomer
            {
                Id = nextCustomerId++,
                FullName = fullName,
                Phone = phone,
                Email = email,
                RegisteredAt = DateTime.Today
            };

            customers.Add(customer);
            return customer;
        }

        public RepairOrderRecord SaveRepairOrder(RepairOrderRecord order)
        {
            var customer = customers.FirstOrDefault(
                c => c.Id == order.ClientId);

            if (customer == null)
                throw new InvalidOperationException(
                    "Клієнта не знайдено.");

            if (order.Id != 0)
                throw new InvalidOperationException(
                    "Цю заявку вже збережено.");

            if (string.IsNullOrWhiteSpace(order.ItemType) ||
                string.IsNullOrWhiteSpace(order.Material) ||
                string.IsNullOrWhiteSpace(order.WorkType) ||
                string.IsNullOrWhiteSpace(order.ProblemDescription))
            {
                throw new ArgumentException(
                    "Заповніть обов'язкові поля ремонту.");
            }

            if (order.Amount <= 0)
                throw new ArgumentException(
                    "Вартість ремонту повинна бути більшою за нуль.");

            if (order.EstimatedReadyAt.Date < order.ReceivedAt.Date)
                throw new ArgumentException(
                    "Дата готовності не може бути раніше дати прийняття.");

            if (order.PurchaseId.HasValue &&
                !purchases.Any(p =>
                    p.Id == order.PurchaseId.Value &&
                    p.CustomerId == order.ClientId))
            {
                throw new InvalidOperationException(
                    "Обрана покупка не належить клієнту.");
            }

            order.Id = nextRepairId++;
            order.ClientName = customer.FullName;
            order.ClientPhone = customer.Phone;

            order.Status = "Прийнято";
            order.PaymentStatus = "Оплачено";

            repairOrders.Add(order);

            return order;
        }

        public List<RepairOrderRecord> GetRepairOrders()
        {
            return repairOrders
                .OrderByDescending(r => r.Id)
                .ToList();
        }

        public static string NormalizePhone(string phone)
        {
            string digits = new string(
                phone.Where(char.IsDigit).ToArray());

            if (digits.Length == 10 && digits.StartsWith("0"))
                return "38" + digits;

            if (digits.Length == 11 && digits.StartsWith("80"))
                return "3" + digits;

            return digits;
        }

        private void AddSampleData()
        {
            customers.AddRange(new[]
            {
                new DemoCustomer
                {
                    Id = 1001,
                    FullName = "Олена Коваль",
                    Phone = "+380 67 123 45 67",
                    Email = "olena.koval@gmail.com",
                    RegisteredAt = new DateTime(2025, 3, 12)
                },
                new DemoCustomer
                {
                    Id = 1002,
                    FullName = "Андрій Мельник",
                    Phone = "+380 50 234 56 78",
                    Email = "andrii.melnyk@gmail.com",
                    RegisteredAt = new DateTime(2025, 6, 4)
                },
                new DemoCustomer
                {
                    Id = 1003,
                    FullName = "Марія Шевченко",
                    Phone = "+380 93 345 67 89",
                    Email = "maria.shevchenko@gmail.com",
                    RegisteredAt = new DateTime(2025, 1, 22)
                },
                new DemoCustomer
                {
                    Id = 1004,
                    FullName = "Іван Бондар",
                    Phone = "+380 66 456 78 90",
                    Email = "",
                    RegisteredAt = new DateTime(2026, 3, 8)
                },
                new DemoCustomer
                {
                    Id = 1005,
                    FullName = "Софія Ткаченко",
                    Phone = "+380 98 567 89 01",
                    Email = "sofia.tkachenko@gmail.com",
                    RegisteredAt = new DateTime(2025, 11, 7)
                },
                new DemoCustomer
                {
                    Id = 1006,
                    FullName = "Дмитро Кравець",
                    Phone = "+380 63 678 90 12",
                    Email = "dmytro.kravets@gmail.com",
                    RegisteredAt = new DateTime(2026, 5, 20)
                },
                new DemoCustomer
                {
                    Id = 1007,
                    FullName = "Анна Мороз",
                    Phone = "+380 97 789 01 23",
                    Email = "anna.moroz@gmail.com",
                    RegisteredAt = new DateTime(2026, 7, 11)
                },
                new DemoCustomer
                {
                    Id = 1008,
                    FullName = "Віктор Лисенко",
                    Phone = "+380 95 111 22 33",
                    Email = "viktor.lysenko@gmail.com",
                    RegisteredAt = new DateTime(2026, 4, 17)
                },
                new DemoCustomer
                {
                    Id = 1009,
                    FullName = "Катерина Руденко",
                    Phone = "+380 73 222 33 44",
                    Email = "kateryna.rudenko@gmail.com",
                    RegisteredAt = new DateTime(2026, 8, 3)
                },
                new DemoCustomer
                {
                    Id = 1010,
                    FullName = "Максим Гончар",
                    Phone = "+380 99 333 44 55",
                    Email = "maksym.honchar@gmail.com",
                    RegisteredAt = new DateTime(2026, 10, 9)
                }
            });

            purchases.AddRange(new[]
            {
                Purchase(1, 1001, "Каблучка", "Золото", "585",
                    12500m, 2025, 5, 18),
                Purchase(2, 1001, "Сережки", "Срібло", "925",
                    2800m, 2025, 8, 24),
                Purchase(3, 1001, "Браслет", "Золото", "585",
                    16900m, 2026, 2, 10),

                Purchase(4, 1002, "Ланцюжок", "Срібло", "925",
                    3400m, 2025, 7, 15),
                Purchase(5, 1002, "Підвіска", "Золото", "585",
                    8900m, 2026, 1, 20),

                Purchase(6, 1003, "Каблучка", "Золото", "585",
                    14800m, 2025, 4, 3),
                Purchase(7, 1003, "Браслет", "Срібло", "925",
                    3900m, 2025, 9, 12),

                Purchase(8, 1004, "Ланцюжок", "Золото", "585",
                    18500m, 2026, 4, 16),

                Purchase(9, 1005, "Каблучка", "Срібло", "925",
                    2300m, 2025, 12, 14),
                Purchase(10, 1005, "Сережки", "Золото", "585",
                    13200m, 2026, 3, 5),

                Purchase(11, 1006, "Браслет", "Платина", "950",
                    25000m, 2026, 6, 12),

                Purchase(12, 1007, "Підвіска", "Золото", "585",
                    9700m, 2026, 7, 25),

                Purchase(13, 1008, "Каблучка", "Золото", "750",
                    19300m, 2026, 5, 20),

                Purchase(14, 1009, "Сережки", "Срібло", "925",
                    3100m, 2026, 9, 4)
            });

            // Клиент 1010 пока не имеет покупок.
        }

        private static DemoPurchase Purchase(
            int id,
            int customerId,
            string type,
            string material,
            string fineness,
            decimal price,
            int year,
            int month,
            int day)
        {
            return new DemoPurchase
            {
                Id = id,
                CustomerId = customerId,
                ItemType = type,
                Material = material,
                Fineness = fineness,
                Price = price,
                Date = new DateTime(year, month, day)
            };
        }
    }
}

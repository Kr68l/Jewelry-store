using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Adapter for the shared SQLite database; no separate demo database.
    public sealed class AdminRepository
    {
        public static string NormalizePhone(string phone)
        {
            string digits = new string((phone ?? "").Where(c => c >= '0' && c <= '9').ToArray());
            if (digits.StartsWith("00380") && digits.Length == 14) digits = digits.Substring(2);
            if (digits.Length == 10 && digits.StartsWith("0")) digits = "38" + digits;
            return digits;
        }

        public AdminRepository() { EnsureSchema(); }

        public static void EnsureSchema()
        {
            Database.Initialize();
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            AddColumn(db, tx, "Clients", "Phone", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Clients", "Email", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Orders", "ClientId", "INTEGER REFERENCES Clients(Id)");
            AddColumn(db, tx, "Repairs", "PurchaseId", "INTEGER");
            AddColumn(db, tx, "Repairs", "PurchaseSource", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "ItemType", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "Material", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "Fineness", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "WorkType", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "Notes", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, "Repairs", "EstimatedReadyAt", "TEXT");
            AddColumn(db, tx, "Repairs", "PaidAt", "TEXT");
            AddColumn(db, tx, "Repairs", "PaymentStatus", "TEXT NOT NULL DEFAULT 'Не вказано'");
            AddColumn(db, tx, "Repairs", "AmountKop", "INTEGER");
            tx.Commit();
        }

        private static void AddColumn(SqliteConnection db, SqliteTransaction tx, string table, string column, string definition)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = $"PRAGMA table_info({table})";
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                    if (string.Equals(rd.GetString(1), column, StringComparison.OrdinalIgnoreCase)) return;
            cmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
            cmd.ExecuteNonQuery();
        }

        private static DateTime ReadDate(object value) => DateTime.TryParse(Convert.ToString(value), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : DateTime.MinValue;
        private static string Date(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        public List<DemoCustomer> GetCustomers()
        {
            using var db = Database.OpenConnection();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT Id, FullName, COALESCE(Phone,''), COALESCE(Email,''), CreatedAt FROM Clients ORDER BY FullName";
            using var rd = cmd.ExecuteReader();
            var list = new List<DemoCustomer>();
            while (rd.Read()) list.Add(new DemoCustomer { Id = rd.GetInt32(0), FullName = rd.GetString(1), Phone = rd.GetString(2), Email = rd.GetString(3), RegisteredAt = ReadDate(rd.GetValue(4)) });
            return list;
        }

        public DemoCustomer? GetClientByPhone(string phone)
        {
            string normalized = NormalizePhone(phone);
            if (normalized.Length < 9 || normalized.Length > 15) return null;
            var matches = GetCustomers().Where(c => NormalizePhone(c.Phone) == normalized).Take(2).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }

        public DemoCustomer AddCustomer(string fullName, string phone, string email)
        {
            string normalized = NormalizePhone(phone);
            if (normalized.Length < 9 || normalized.Length > 15) throw new ArgumentException("Перевірте номер телефону.");
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Вкажіть ПІБ.");
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT COALESCE(Phone,'') FROM Clients";
            using (var rd = cmd.ExecuteReader())
                while (rd.Read()) if (NormalizePhone(rd.GetString(0)) == normalized) throw new InvalidOperationException("Клієнт з таким телефоном вже існує.");
            var now = DateTime.Now;
            cmd.CommandText = @"INSERT INTO Clients (FullName, BranchId, CreatedAt, Phone, Email) VALUES (@name, 1, @date, @phone, @email); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@name", fullName.Trim());
            cmd.Parameters.AddWithValue("@date", Date(now));
            cmd.Parameters.AddWithValue("@phone", normalized);
            cmd.Parameters.AddWithValue("@email", email.Trim());
            int id = Convert.ToInt32(cmd.ExecuteScalar());
            tx.Commit();
            return new DemoCustomer { Id = id, FullName = fullName.Trim(), Phone = normalized, Email = email.Trim(), RegisteredAt = now };
        }

        public List<DemoPurchase> GetPurchases(int clientId)
        {
            using var db = Database.OpenConnection();
            using var cmd = db.CreateCommand();
            cmd.CommandText = @"
                SELECT s.Id, jt.Name, m.Name, '', s.SaleDate, s.Price, 'Sales', ''
                FROM Sales s JOIN JewelryTypes jt ON jt.Id=s.JewelryTypeId JOIN Materials m ON m.Id=s.MaterialId
                WHERE s.ClientId=@id
                UNION ALL
                SELECT oi.Id, jt.Name, m.Name, CASE WHEN j.Fineness>0 THEN CAST(j.Fineness AS TEXT) ELSE '' END,
                       o.CreatedAt, oi.Price * oi.Quantity, 'OrderItems', j.Name
                FROM OrderItems oi JOIN Orders o ON o.Id=oi.OrderId JOIN Jewelry j ON j.Id=oi.JewelryId
                JOIN JewelryTypes jt ON jt.Id=j.JewelryTypeId JOIN Materials m ON m.Id=j.MaterialId
                WHERE o.ClientId=@id ORDER BY 5 DESC";
            cmd.Parameters.AddWithValue("@id", clientId);
            using var rd = cmd.ExecuteReader();
            var list = new List<DemoPurchase>();
            while (rd.Read()) list.Add(new DemoPurchase { Id = rd.GetInt32(0), CustomerId = clientId, ItemType = rd.GetString(1), Material = rd.GetString(2), Fineness = rd.GetString(3), Date = ReadDate(rd.GetValue(4)), Price = Convert.ToDecimal(rd.GetValue(5)), Source = rd.GetString(6), JewelryName = rd.GetString(7) });
            return list;
        }

        public RepairOrderRecord SaveRepairOrder(RepairOrderRecord order)
        {
            var client = GetCustomers().SingleOrDefault(c => c.Id == order.ClientId) ?? throw new InvalidOperationException("Клієнта не знайдено.");
            if (order.PurchaseId.HasValue && !GetPurchases(client.Id).Any(p => p.Id == order.PurchaseId && p.Source == order.PurchaseSource)) throw new InvalidOperationException("Покупку клієнта не знайдено.");
            if (order.Amount <= 0 || decimal.Round(order.Amount, 2) != order.Amount) throw new ArgumentException("Некоректна сума.");
            using var db = Database.OpenConnection();
            using var cmd = db.CreateCommand();
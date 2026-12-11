using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Administrator-only operations on saved master estimates and repair handover.
    public sealed class AdminRepairRepository
    {
        public AdminRepairRepository()
        {
            using (var db = Database.OpenConnection())
                RequireAdmin(db);
        }

        private static void RequireAdmin(SqliteConnection db, SqliteTransaction? tx = null)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Id=@id AND Role='Admin'";
            cmd.Parameters.AddWithValue("@id", CurrentSession.UserId);
            if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                throw new InvalidOperationException("Доступ лише для адміністратора.");
        }
        private const string EstimateFields = "Id,MasterId,MasterName,ClientId,ClientName,Phone,PurchaseId,PurchaseSource,ItemName,ItemType,Material,Fineness,Weight,ItemCondition,Problem,Work,Notes,AmountKop,ReadyAt,CreatedAt,Status";

        private static RepairEstimate ReadEstimate(SqliteDataReader r) => new RepairEstimate
        {
            Id = r.GetInt32(0),
            MasterId = r.GetInt32(1),
            MasterName = r.GetString(2),
            ClientId = r.IsDBNull(3) ? null : r.GetInt32(3),
            ClientName = r.GetString(4),
            Phone = r.GetString(5),
            PurchaseId = r.IsDBNull(6) ? null : r.GetInt32(6),
            PurchaseSource = r.GetString(7),
            ItemName = r.GetString(8),
            ItemType = r.GetString(9),
            Material = r.GetString(10),
            Fineness = r.GetString(11),
            Weight = r.GetString(12),
            Condition = r.GetString(13),
            Problem = r.GetString(14),
            Work = r.GetString(15),
            Notes = r.GetString(16),
            Amount = r.GetInt64(17) / 100m,
            ReadyAt = DateTime.ParseExact(r.GetString(18), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            CreatedAt = DateTime.ParseExact(r.GetString(19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            Status = r.GetString(20)
        };

        public List<RepairEstimate> Pending()
        {
            using var db = Database.OpenConnection();
            RequireAdmin(db);
            using var cmd = db.CreateCommand();
            cmd.CommandText = $"SELECT {EstimateFields} FROM RepairEstimates WHERE RepairId IS NULL AND Status='Очікує оформлення' ORDER BY Id DESC";
            using var r = cmd.ExecuteReader();
            var list = new List<RepairEstimate>();
            while (r.Read())
            {
                list.Add(ReadEstimate(r));
            }
            return list;
        }

        public int AcceptPayment(int estimateId, int clientId, bool paymentConfirmed, bool itemReceived)
        {
            if (!paymentConfirmed)
                throw new ArgumentException("Підтвердьте отримання оплати.");
            if (!itemReceived)
                throw new ArgumentException("Підтвердьте фактичне отримання виробу від клієнта.");
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            RequireAdmin(db, tx);
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            void P(string key, object? value) => cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);
            cmd.CommandText = $"SELECT {EstimateFields} FROM RepairEstimates WHERE Id=@estimate AND RepairId IS NULL AND Status='Очікує оформлення'";
            P("@estimate", estimateId);
            RepairEstimate e;
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                {
                    throw new InvalidOperationException("Оцінка вже оформлена або не знайдена.");
                }
                e = ReadEstimate(r);
            }
            if (e.ClientId.HasValue && e.ClientId.Value != clientId)
                throw new InvalidOperationException("Оцінка належить іншому клієнту.");
            cmd.Parameters.Clear();
            cmd.CommandText = "SELECT FullName,COALESCE(Phone,'') FROM Clients WHERE Id=@client";
            P("@client", clientId);
            string clientPhone;
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                    throw new InvalidOperationException("Клієнта не знайдено.");
                if (!e.ClientId.HasValue && !string.Equals(r.GetString(0).Trim(), e.ClientName.Trim(), StringComparison.CurrentCultureIgnoreCase))
                    throw new InvalidOperationException("ПІБ клієнта має збігатися з оцінкою.");
                clientPhone = r.GetString(1);
                if (!e.ClientId.HasValue && !string.IsNullOrWhiteSpace(e.Phone) && !string.IsNullOrWhiteSpace(clientPhone) && AdminRepository.NormalizePhone(e.Phone) != AdminRepository.NormalizePhone(clientPhone))
                    throw new InvalidOperationException("Телефон клієнта не збігається з оцінкою. Перевірте дані.");
            }
            // Complete missing contact data only within the confirmed repair transaction.
            if (string.IsNullOrWhiteSpace(clientPhone) && !string.IsNullOrWhiteSpace(e.Phone))
                FillMissingPhone(db, tx, clientId, e.Phone);
            cmd.Parameters.Clear();
            cmd.CommandText = @"INSERT INTO Repairs (ClientId,JewelryName,Problem,ReceivedDate,Status,Cost,PurchaseId,PurchaseSource,ItemType,Material,Fineness,WorkType,Notes,EstimatedReadyAt,PaidAt,PaymentStatus,AmountKop,MasterStatus,PaidByUserId,AssignedMasterId)
                VALUES (@client,@item,@problem,@received,'Прийнято',@cost,@purchase,@source,@type,@material,@fine,@work,@notes,@ready,@paid,'Оплачено',@kop,'Не почато',@admin,@master); SELECT last_insert_rowid();";
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            P("@client", clientId);
            P("@item", e.ItemName);
            P("@problem", e.Problem);
            P("@received", now);
            P("@cost", (double)e.Amount);
            P("@purchase", e.PurchaseId);
            P("@source", e.PurchaseSource);
            P("@type", e.ItemType);
            P("@material", e.Material);
            P("@fine", e.Fineness);
            P("@work", e.Work);
            P("@notes", $"Оцінка {e.Number}; майстер: {e.MasterName}\nВага, г: {e.Weight}\nСтан: {e.Condition}\n{e.Notes}");
            P("@ready", e.ReadyAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            P("@paid", now);
            P("@kop", decimal.ToInt64(e.Amount * 100));
            P("@admin", CurrentSession.UserId);
            P("@master", e.MasterId);
            int id = Convert.ToInt32(cmd.ExecuteScalar());
            cmd.Parameters.Clear();
            cmd.CommandText = "UPDATE RepairEstimates SET RepairId=@repair,ClientId=@client,Status='Оформлено' WHERE Id=@estimate AND RepairId IS NULL AND Status='Очікує оформлення'";
            P("@repair", id);
            P("@estimate", estimateId);
            P("@client", clientId);
            if (cmd.ExecuteNonQuery() != 1)
            {
                throw new InvalidOperationException("Оцінку вже оформлено.");
            }
            tx.Commit();
            return id;
        }
        // An already registered repair can supply a missing phone only from its own linked estimate.
        public string? GetMissingClientPhoneForRepair(int repairId, int clientId)
        {
            using var db = Database.OpenConnection();
            RequireAdmin(db);
            return ReadMissingClientPhoneForRepair(db, null, repairId, clientId);
        }

        public void RestoreClientPhoneFromRepair(int repairId, int clientId, string confirmedPhone)
        {
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            RequireAdmin(db, tx);
            string? phone = ReadMissingClientPhoneForRepair(db, tx, repairId, clientId);
            if (phone is null || !string.Equals(phone, confirmedPhone, StringComparison.Ordinal))
                throw new InvalidOperationException("Контактні дані змінилися. Оновіть список заявок.");
            FillMissingPhone(db, tx, clientId, phone);
            tx.Commit();
        }

        private static string? ReadMissingClientPhoneForRepair(SqliteConnection db, SqliteTransaction? tx, int repairId, int clientId)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"SELECT e.Phone FROM Repairs r
                JOIN RepairEstimates e ON e.RepairId=r.Id AND e.ClientId=r.ClientId
                JOIN Clients c ON c.Id=r.ClientId
                WHERE r.Id=@repair AND c.Id=@client AND e.Status='Оформлено'
                  AND r.PaymentStatus='Оплачено'
                  AND TRIM(COALESCE(c.Phone,''), ' ' || char(9) || char(10) || char(13))='';";
            cmd.Parameters.AddWithValue("@repair", repairId);
            cmd.Parameters.AddWithValue("@client", clientId);
            string? phone = cmd.ExecuteScalar() as string;
            return string.IsNullOrWhiteSpace(phone) ? null : phone;
        }

        private static void FillMissingPhone(SqliteConnection db, SqliteTransaction tx, int clientId, string phone)
        {
            string normalized = AdminRepository.NormalizePhone(phone);
            if (normalized.Length < 9 || normalized.Length > 15 ||
                !phone.All(c => (c >= '0' && c <= '9') || char.IsWhiteSpace(c) || "+()-".Contains(c)))
                throw new ArgumentException("Перевірте номер телефону в оцінці майстра.");

            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT COALESCE(Phone,'') FROM Clients WHERE Id<>@id";
            cmd.Parameters.AddWithValue("@id", clientId);
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (AdminRepository.NormalizePhone(reader.GetString(0)) == normalized)
                        throw new InvalidOperationException("Інший клієнт уже має такий номер телефону. Перевірте контактні дані.");
                }
            }
            cmd.CommandText = "UPDATE Clients SET Phone=@phone WHERE Id=@id AND TRIM(COALESCE(Phone,''), ' ' || char(9) || char(10) || char(13))=''";
            cmd.Parameters.AddWithValue("@phone", normalized);
            if (cmd.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Телефон клієнта вже заповнено або клієнта не знайдено. Оновіть дані.");
        }

        public List<AdminRepairState> States()
        {
            using var db = Database.OpenConnection();
            RequireAdmin(db);
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT Id,MasterStatus,Status,PaymentStatus,COALESCE(MasterCompletedAt,''),COALESCE(IssuedAt,''),COALESCE((SELECT printf('ОЦ-%06d',e.Id) FROM RepairEstimates e WHERE e.RepairId=Repairs.Id),'') FROM Repairs";
            using var r = cmd.ExecuteReader();
            var list = new List<AdminRepairState>();
            while (r.Read())
            {
                list.Add(new AdminRepairState(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3))
                {
                    CompletedAt = r.GetString(4),
                    IssuedAt = r.GetString(5),
                    EstimateNumber = r.GetString(6)
                });
            }
            return list;
        }

        public void Advance(int id, string current)
        {
            var next = current switch
            {
                "Прийнято" => "Отримано від майстра",
                "Отримано від майстра" => "Клієнта повідомлено",
                "Клієнта повідомлено" => "Видано",
                _ => throw new InvalidOperationException("Наступна дія недоступна.")
            };
            var field = current switch
            {
                "Прийнято" => "ReceivedFromMaster",
                "Отримано від майстра" => "ClientNotified",
                _ => "Issued"
            };
            // Fixed field names above, never supplied by the UI.
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            RequireAdmin(db, tx);
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = $"UPDATE Repairs SET Status=@next,{field}By=@admin,{field}At=@now WHERE Id=@id AND Status=@old AND MasterStatus='Готово' AND PaymentStatus='Оплачено'";
            cmd.Parameters.AddWithValue("@next", next);
            cmd.Parameters.AddWithValue("@admin", CurrentSession.UserId);
            cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@old", current);
            if (cmd.ExecuteNonQuery() != 1)
            {
                throw new InvalidOperationException("Заявка змінилася або ремонт/оплату ще не завершено.");
            }
            tx.Commit();
        }

        public List<AdminRepairNotice> Notices()
        {
            using var db = Database.OpenConnection();
            RequireAdmin(db);
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT Id,RepairId,SenderName,SenderRole,Message,CreatedAt,ReadAt FROM RepairNotifications WHERE RecipientRole='Admin' ORDER BY ReadAt IS NOT NULL,Id DESC";
            using var r = cmd.ExecuteReader();
            var list = new List<AdminRepairNotice>();
            while (r.Read())
            {
                list.Add(new AdminRepairNotice(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), !r.IsDBNull(6)));
            }
            return list;
        }

        public void MarkRead(int id)
        {
            using var db = Database.OpenConnection();
            RequireAdmin(db);
            using var cmd = db.CreateCommand();
            cmd.CommandText = "UPDATE RepairNotifications SET ReadAt=CURRENT_TIMESTAMP WHERE Id=@id AND RecipientRole='Admin' AND ReadAt IS NULL";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
    public sealed record AdminRepairState(int Id, string MasterStatus, string Status, string PaymentStatus)
    {
        public string CompletedAt { get; init; } = "";
        public string IssuedAt { get; init; } = "";
        public string EstimateNumber { get; init; } = "";
    }
    public sealed record AdminRepairNotice(int Id, int RepairId, string SenderName, string SenderRole, string Message, string CreatedAt, bool Read);
}

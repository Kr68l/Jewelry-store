using JewelryStore.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace JewelryStore
{
    public sealed class RepairEstimateRepository
    {
        public RepairEstimateRepository()
        {
            AdminRepository.EnsureSchema();
            using var db = Database.OpenConnection();
            using var cmd = db.CreateCommand();
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS RepairEstimates (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, MasterId INTEGER NOT NULL REFERENCES Users(Id),
                MasterName TEXT NOT NULL, ClientId INTEGER REFERENCES Clients(Id), ClientName TEXT NOT NULL,
                Phone TEXT NOT NULL, PurchaseId INTEGER, PurchaseSource TEXT NOT NULL,
                ItemName TEXT NOT NULL, ItemType TEXT NOT NULL, Material TEXT NOT NULL, Fineness TEXT NOT NULL,
                Weight TEXT NOT NULL, ItemCondition TEXT NOT NULL, Problem TEXT NOT NULL, Work TEXT NOT NULL,
                Notes TEXT NOT NULL, AmountKop INTEGER NOT NULL CHECK(AmountKop > 0), ReadyAt TEXT NOT NULL,
                CreatedAt TEXT NOT NULL, Status TEXT NOT NULL DEFAULT 'Очікує оформлення',
                RepairId INTEGER UNIQUE REFERENCES Repairs(Id));";
            cmd.ExecuteNonQuery();
        }
        private static string RequireMaster(SqliteConnection db, SqliteTransaction? tx = null)
        {
            using var cmd = db.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = "SELECT DisplayName FROM Users WHERE Id=@id AND Role='Master'";
            cmd.Parameters.AddWithValue("@id", CurrentSession.UserId);
            return cmd.ExecuteScalar() as string ?? throw new InvalidOperationException("Доступ лише для майстра.");
        }
        public RepairEstimate Save(RepairEstimate e, bool agreed)
        {
            if (e.Id != 0) throw new InvalidOperationException("Оцінку вже збережено.");
            if (!agreed) throw new ArgumentException("Підтвердьте згоду клієнта.");
            if (new[] { e.ClientName, e.ItemName, e.ItemType, e.Material, e.Problem, e.Work }.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Заповніть обов'язкові поля.");
            if (e.Amount <= 0 || e.Amount > 99999999m || decimal.Round(e.Amount, 2) != e.Amount) throw new ArgumentException("Некоректна вартість.");
            if (e.ReadyAt.Date < DateTime.Today) throw new ArgumentException("Перевірте дату готовності.");
            if (e.Fineness.Length != 0 && (e.Fineness.Length != 3 || !e.Fineness.All(c => c >= '0' && c <= '9'))) throw new ArgumentException("Проба: три цифри або порожнє поле.");
            if (e.PurchaseId.HasValue && (!e.ClientId.HasValue || !new AdminRepository().GetPurchases(e.ClientId.Value).Any(p => p.Id == e.PurchaseId && p.Source == e.PurchaseSource))) throw new ArgumentException("Покупку не знайдено.");
            using var db = Database.OpenConnection(); using var tx = db.BeginTransaction();
            e.MasterName = RequireMaster(db, tx); e.MasterId = CurrentSession.UserId; e.CreatedAt = DateTime.Now;
            using var cmd = db.CreateCommand(); cmd.Transaction = tx;
            if (e.ClientId.HasValue)
            {
                cmd.CommandText = "SELECT FullName FROM Clients WHERE Id=@client";
                cmd.Parameters.AddWithValue("@client", e.ClientId.Value);
                e.ClientName = cmd.ExecuteScalar() as string ?? throw new ArgumentException("Клієнта не знайдено.");
                cmd.Parameters.Clear();
            }
            cmd.CommandText = @"INSERT INTO RepairEstimates(MasterId,MasterName,ClientId,ClientName,Phone,PurchaseId,PurchaseSource,ItemName,ItemType,Material,Fineness,Weight,ItemCondition,Problem,Work,Notes,AmountKop,ReadyAt,CreatedAt)
                VALUES(@master,@masterName,@client,@name,@phone,@purchase,@source,@item,@type,@material,@fine,@weight,@condition,@problem,@work,@notes,@amount,@ready,@created); SELECT last_insert_rowid();";
            void P(string key, object? value) => cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);
            P("@master", e.MasterId); P("@masterName", e.MasterName); P("@client", e.ClientId); P("@name", e.ClientName); P("@phone", e.Phone); P("@purchase", e.PurchaseId); P("@source", e.PurchaseSource); P("@item", e.ItemName); P("@type", e.ItemType); P("@material", e.Material); P("@fine", e.Fineness); P("@weight", e.Weight); P("@condition", e.Condition); P("@problem", e.Problem); P("@work", e.Work); P("@notes", e.Notes); P("@amount", decimal.ToInt64(e.Amount * 100)); P("@ready", e.ReadyAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)); P("@created", e.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            int id = Convert.ToInt32(cmd.ExecuteScalar()); tx.Commit(); e.Id = id; return e;
        }
        public List<RepairEstimate> GetMine()
        {
            using var db = Database.OpenConnection(); RequireMaster(db);
            using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT Id,MasterId,MasterName,ClientId,ClientName,Phone,PurchaseId,PurchaseSource,ItemName,ItemType,Material,Fineness,Weight,ItemCondition,Problem,Work,Notes,AmountKop,ReadyAt,CreatedAt,Status FROM RepairEstimates WHERE MasterId=@id ORDER BY Id DESC";
            cmd.Parameters.AddWithValue("@id", CurrentSession.UserId);
            using var r = cmd.ExecuteReader(); var result = new List<RepairEstimate>();
            while (r.Read()) result.Add(new RepairEstimate { Id = r.GetInt32(0), MasterId = r.GetInt32(1), MasterName = r.GetString(2), ClientId = r.IsDBNull(3) ? null : r.GetInt32(3), ClientName = r.GetString(4), Phone = r.GetString(5), PurchaseId = r.IsDBNull(6) ? null : r.GetInt32(6), PurchaseSource = r.GetString(7), ItemName = r.GetString(8), ItemType = r.GetString(9), Material = r.GetString(10), Fineness = r.GetString(11), Weight = r.GetString(12), Condition = r.GetString(13), Problem = r.GetString(14), Work = r.GetString(15), Notes = r.GetString(16), Amount = r.GetInt64(17) / 100m, ReadyAt = DateTime.ParseExact(r.GetString(18), "yyyy-MM-dd", CultureInfo.InvariantCulture), CreatedAt = DateTime.ParseExact(r.GetString(19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), Status = r.GetString(20) });
            return result;
        }
    }
}

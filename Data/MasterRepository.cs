using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Master workflow is separate from the administrator's Repairs.Status.
    public sealed class MasterRepository
    {
        public static readonly string[] Statuses = { "Не почато", "Прийнято в роботу", "В процесі", "Готово" };

        public MasterRepository()
        {
            AdminRepository.EnsureSchema();
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "PRAGMA table_info(Repairs)";
            bool exists = false;
            using (var rd = cmd.ExecuteReader())
                while (rd.Read()) if (rd.GetString(1) == "MasterStatus") exists = true;
            if (!exists)
            {
                cmd.CommandText = @"ALTER TABLE Repairs ADD COLUMN MasterStatus TEXT NOT NULL DEFAULT 'Не почато';
                    UPDATE Repairs SET MasterStatus = CASE
                    WHEN Status IN ('Готово','Видано') THEN 'Готово'
                    WHEN Status IN ('В роботі','В процесі') THEN 'В процесі'
                    WHEN Status = 'Прийнято в роботу' THEN 'Прийнято в роботу'
                    ELSE 'Не почато' END;";
                cmd.ExecuteNonQuery();
            }
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS RepairNotifications (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RepairId INTEGER NOT NULL REFERENCES Repairs(Id),
                SenderUserId INTEGER NOT NULL REFERENCES Users(Id),
                SenderName TEXT NOT NULL,
                SenderRole TEXT NOT NULL,
                RecipientRole TEXT NOT NULL,
                Message TEXT NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                Kind TEXT NOT NULL DEFAULT 'Message',
                ReadAt TEXT
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_RepairReadyNotice ON RepairNotifications(RepairId) WHERE Kind='Ready';";
            cmd.ExecuteNonQuery();
            tx.Commit();
        }

        public List<MasterRepair> GetRepairs()
        {
            using var db = Database.OpenConnection();
            using var cmd = db.CreateCommand();
            cmd.CommandText = @"SELECT Id, JewelryName, Problem, WorkType, Material, Fineness, MasterStatus, Status,
                COALESCE(EstimatedReadyAt,'') FROM Repairs WHERE Status NOT IN ('Видано','Скасовано') ORDER BY Id DESC";
            using var rd = cmd.ExecuteReader();
            var rows = new List<MasterRepair>();
            while (rd.Read()) rows.Add(new MasterRepair(rd.GetInt32(0), rd.GetString(1), rd.GetString(2), rd.GetString(3), rd.GetString(4), rd.GetString(5), rd.GetString(6), rd.GetString(7), rd.GetString(8)));
            return rows;
        }

        public void Advance(MasterRepair repair, string next)
        {
            int index = Array.IndexOf(Statuses, repair.Status);
            if (index < 0 || index >= Statuses.Length - 1 || Statuses[index + 1] != next)
                throw new InvalidOperationException("Оберіть наступний статус ремонту.");
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"UPDATE Repairs SET MasterStatus=@next WHERE Id=@id AND MasterStatus=@old AND Status NOT IN ('Видано','Скасовано')";
            cmd.Parameters.AddWithValue("@next", next);
            cmd.Parameters.AddWithValue("@id", repair.Id);
            cmd.Parameters.AddWithValue("@old", repair.Status);
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Заявка змінилася. Оновіть список.");
            if (next == "Готово")
                InsertNotice(db, tx, repair.Id, "Admin", $"{repair.Number}: {repair.Name} — ремонт завершено. Заберіть виріб у майстра та повідомте клієнта.", "Ready");
            tx.Commit();
        }

        public void SendMessage(int repairId, string role, string message)
        {
            if (role != "Admin" && role != "GeneralManager") throw new ArgumentException("Невідомий отримувач.");
            if (string.IsNullOrWhiteSpace(message) || message.Length > 1000) throw new ArgumentException("Введіть повідомлення (до 1000 символів).");
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            InsertNotice(db, tx, repairId, role, message.Trim(), "Message");
            tx.Commit();
        }

        private static void InsertNotice(SqliteConnection db, SqliteTransaction tx, int repairId, string role, string message, string kind)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO RepairNotifications (RepairId,SenderUserId,SenderName,SenderRole,RecipientRole,Message,Kind)
                SELECT @repair,Id,DisplayName,Role,@recipient,@message,@kind FROM Users
                WHERE Id=@sender AND Role='Master' AND EXISTS (SELECT 1 FROM Repairs WHERE Id=@repair)";
            cmd.Parameters.AddWithValue("@repair", repairId);
            cmd.Parameters.AddWithValue("@sender", CurrentSession.UserId);
            cmd.Parameters.AddWithValue("@recipient", role);
            cmd.Parameters.AddWithValue("@message", message);
            cmd.Parameters.AddWithValue("@kind", kind);
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Не вдалося визначити майстра або заявку.");
        }
    }

    public sealed record MasterRepair(int Id, string Name, string Problem, string WorkType, string Material, string Fineness, string Status, string AdminStatus, string ReadyDate)
    {
        public string Number => $"РМ-{Id:000000}";
        public override string ToString() => $"{Number} | {Name} | {Status}";
    }
}

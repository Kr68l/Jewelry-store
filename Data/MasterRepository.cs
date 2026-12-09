using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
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
            _ = new RepairEstimateRepository();
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "PRAGMA table_info(Repairs)";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var rd = cmd.ExecuteReader())
                while (rd.Read()) columns.Add(rd.GetString(1));
            if (!columns.Contains("MasterStatus"))
            {
                cmd.CommandText = @"ALTER TABLE Repairs ADD COLUMN MasterStatus TEXT NOT NULL DEFAULT 'Не почато';
                    UPDATE Repairs SET MasterStatus = CASE
                    WHEN Status IN ('Готово','Видано') THEN 'Готово'
                    WHEN Status IN ('В роботі','В процесі') THEN 'В процесі'
                    WHEN Status = 'Прийнято в роботу' THEN 'Прийнято в роботу'
                    ELSE 'Не почато' END;";
                cmd.ExecuteNonQuery();
            }
            foreach (var column in new[] { "AssignedMasterId", "MasterStartedAt", "MasterCompletedAt", "ReceivedFromMasterAt" })
            {
                if (columns.Contains(column)) continue;
                cmd.CommandText = $"ALTER TABLE Repairs ADD COLUMN {column} {(column.EndsWith("Id") ? "INTEGER" : "TEXT")}";
                cmd.ExecuteNonQuery();
            }
            cmd.CommandText = @"UPDATE Repairs SET AssignedMasterId=(SELECT MasterId FROM RepairEstimates e WHERE e.RepairId=Repairs.Id) WHERE AssignedMasterId IS NULL AND EXISTS (SELECT 1 FROM RepairEstimates e WHERE e.RepairId=Repairs.Id);
                CREATE TABLE IF NOT EXISTS MasterRepairHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT, RepairId INTEGER NOT NULL REFERENCES Repairs(Id),
                    UserId INTEGER NOT NULL REFERENCES Users(Id), UserName TEXT NOT NULL,
                    Action TEXT NOT NULL, Details TEXT NOT NULL, CreatedAt TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS IX_MasterRepairHistory_Repair ON MasterRepairHistory(RepairId,Id);
                CREATE TABLE IF NOT EXISTS RepairNotifications (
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

        private static string RequireMaster(SqliteConnection db, SqliteTransaction? tx = null)
        {
            using var cmd = db.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = "SELECT DisplayName FROM Users WHERE Id=@user AND Role='Master'";
            cmd.Parameters.AddWithValue("@user", CurrentSession.UserId);
            return cmd.ExecuteScalar() as string ?? throw new InvalidOperationException("Доступ лише для майстра.");
        }
        // Older repairs without an owner remain visible as an unassigned queue. Linked estimates determine ownership immediately.
        private const string Owner = "COALESCE(AssignedMasterId,(SELECT MasterId FROM RepairEstimates e WHERE e.RepairId=Repairs.Id))";
        private const string Scope = "(" + Owner + "=@user OR " + Owner + " IS NULL)";
        private static string Now() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        public List<MasterRepair> GetRepairs(bool includeArchive = false)
        {
            using var db = Database.OpenConnection(); RequireMaster(db);
            using var cmd = db.CreateCommand();
            cmd.CommandText = $@"SELECT Id,JewelryName,Problem,WorkType,Material,Fineness,MasterStatus,Status,
                COALESCE(EstimatedReadyAt,''),COALESCE(ReceivedDate,''),COALESCE(ItemType,''),COALESCE(PaymentStatus,''),
                COALESCE(MasterStartedAt,''),COALESCE(MasterCompletedAt,''),COALESCE(ReceivedFromMasterAt,''),{Owner},
                COALESCE((SELECT FullName FROM Clients c WHERE c.Id=Repairs.ClientId),''),COALESCE(Notes,''),
                (SELECT COUNT(*) FROM RepairNotifications n WHERE n.RepairId=Repairs.Id AND n.RecipientRole='Admin'),
                (SELECT COUNT(*) FROM RepairNotifications n WHERE n.RepairId=Repairs.Id AND n.RecipientRole='Admin' AND n.ReadAt IS NULL),
                COALESCE((SELECT printf('ОЦ-%06d',e.Id) FROM RepairEstimates e WHERE e.RepairId=Repairs.Id),'')
                FROM Repairs WHERE {Scope} AND Status <> 'Скасовано' AND PaymentStatus='Оплачено' " + (includeArchive ? "" : "AND Status <> 'Видано' ") + "ORDER BY Id DESC";
            cmd.Parameters.AddWithValue("@user", CurrentSession.UserId);
            using var rd = cmd.ExecuteReader(); var rows = new List<MasterRepair>();
            while (rd.Read()) rows.Add(new MasterRepair(rd.GetInt32(0), rd.GetString(1), rd.GetString(2), rd.GetString(3), rd.GetString(4), rd.GetString(5), rd.GetString(6), rd.GetString(7), rd.GetString(8))
            {
                ReceivedDate = rd.GetString(9),
                ItemType = rd.GetString(10),
                PaymentStatus = rd.GetString(11),
                StartedAt = rd.GetString(12),
                CompletedAt = rd.GetString(13),
                HandoverAt = rd.GetString(14),
                MasterId = rd.IsDBNull(15) ? null : rd.GetInt32(15),
                ClientName = rd.GetString(16),
                AssessmentNotes = rd.GetString(17),
                NoticeCount = rd.GetInt32(18),
                UnreadCount = rd.GetInt32(19),
                EstimateNumber = rd.GetString(20)
            });
            return rows;
        }
        public void Advance(MasterRepair repair, string next)
        {
            int index = Array.IndexOf(Statuses, repair.Status);
            if (index < 0 || index >= Statuses.Length - 1 || Statuses[index + 1] != next) throw new InvalidOperationException("Оберіть наступний статус ремонту.");
            using var db = Database.OpenConnection(); using var tx = db.BeginTransaction(); string name = RequireMaster(db, tx);
            using var cmd = db.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = $@"UPDATE Repairs SET MasterStatus=@next,AssignedMasterId=COALESCE(AssignedMasterId,@user),
                MasterStartedAt=CASE WHEN @next='В процесі' THEN COALESCE(MasterStartedAt,@now) ELSE MasterStartedAt END,
                MasterCompletedAt=CASE WHEN @next='Готово' THEN @now ELSE MasterCompletedAt END
                WHERE Id=@id AND MasterStatus=@old AND Status NOT IN ('Видано','Скасовано','Отримано від майстра','Клієнта повідомлено') AND PaymentStatus='Оплачено' AND {Scope}";
            cmd.Parameters.AddWithValue("@next", next); cmd.Parameters.AddWithValue("@id", repair.Id); cmd.Parameters.AddWithValue("@old", repair.Status); cmd.Parameters.AddWithValue("@user", CurrentSession.UserId); cmd.Parameters.AddWithValue("@now", Now());
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Заявка змінилася, належить іншому майстру або оплата не підтверджена.");
            AddHistory(db, tx, repair.Id, name, next == "Прийнято в роботу" ? "Отримання виробу від адміністратора" : "Зміна статусу", $"{repair.Status} → {next}");
            if (next == "Готово") InsertNotice(db, tx, repair.Id, "Admin", $"{repair.Number}: {repair.Name} — ремонт завершено. Заберіть виріб у майстра та повідомте клієнта.", "Ready");
            tx.Commit();
        }
        private static void CheckRepair(SqliteConnection db, SqliteTransaction? tx, int id, bool active)
        {
            using var cmd = db.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = $"SELECT COUNT(*) FROM Repairs WHERE Id=@id AND {Scope} AND Status<>'Скасовано' AND PaymentStatus='Оплачено'" + (active ? " AND Status NOT IN ('Видано','Отримано від майстра','Клієнта повідомлено')" : "");
            cmd.Parameters.AddWithValue("@id", id); cmd.Parameters.AddWithValue("@user", CurrentSession.UserId);
            if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new InvalidOperationException("Заявка недоступна для цієї дії.");
        }
        public void AddNote(int repairId, string note)
        {
            ValidateText(note); using var db = Database.OpenConnection(); using var tx = db.BeginTransaction(); string name = RequireMaster(db, tx); CheckRepair(db, tx, repairId, true); using var assigned = db.CreateCommand(); assigned.Transaction = tx; assigned.CommandText = $"SELECT COUNT(*) FROM Repairs WHERE Id=@id AND {Owner}=@user"; assigned.Parameters.AddWithValue("@id", repairId); assigned.Parameters.AddWithValue("@user", CurrentSession.UserId); if (Convert.ToInt32(assigned.ExecuteScalar()) != 1) throw new InvalidOperationException("Спочатку прийміть заявку в роботу."); AddHistory(db, tx, repairId, name, "Робоча примітка", note.Trim()); tx.Commit();
        }
        private static void ValidateText(string text) { if (string.IsNullOrWhiteSpace(text) || text.Length > 1000) throw new ArgumentException("Введіть текст (до 1000 символів)."); }
        public void SendMessage(int repairId, string role, string message)
        {
            if (role != "Admin") throw new ArgumentException("Доступний отримувач — адміністратор."); ValidateText(message);
            using var db = Database.OpenConnection(); using var tx = db.BeginTransaction(); RequireMaster(db, tx); CheckRepair(db, tx, repairId, false); InsertNotice(db, tx, repairId, role, message.Trim(), "Message"); tx.Commit();
        }
        public void Remind(int repairId)
        {
            using var db = Database.OpenConnection(); using var tx = db.BeginTransaction(); RequireMaster(db, tx); CheckRepair(db, tx, repairId, true);
            using var cmd = db.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = "SELECT COUNT(*) FROM Repairs WHERE Id=@id AND MasterStatus='Готово' AND COALESCE(ReceivedFromMasterAt,'')=''"; cmd.Parameters.AddWithValue("@id", repairId);
            if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new InvalidOperationException("Виріб ще не готовий або вже переданий.");
            cmd.CommandText = "SELECT COUNT(*) FROM RepairNotifications WHERE RepairId=@id AND Kind='Reminder' AND CreatedAt>=datetime('now','-15 minutes')";
            if (Convert.ToInt32(cmd.ExecuteScalar()) > 0) throw new InvalidOperationException("Нагадування вже надіслано. Повторіть через 15 хвилин.");
            InsertNotice(db, tx, repairId, "Admin", $"РМ-{repairId:000000}: готовий виріб очікує передачі адміністратору.", "Reminder"); tx.Commit();
        }
        private static void AddHistory(SqliteConnection db, SqliteTransaction tx, int id, string name, string action, string details)
        {
            using var cmd = db.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = "INSERT INTO MasterRepairHistory(RepairId,UserId,UserName,Action,Details,CreatedAt) VALUES(@id,@user,@name,@action,@details,@now)";
            cmd.Parameters.AddWithValue("@id", id); cmd.Parameters.AddWithValue("@user", CurrentSession.UserId); cmd.Parameters.AddWithValue("@name", name); cmd.Parameters.AddWithValue("@action", action); cmd.Parameters.AddWithValue("@details", details); cmd.Parameters.AddWithValue("@now", Now()); cmd.ExecuteNonQuery();
        }
        public List<MasterHistoryEntry> History(int repairId)
        {
            using var db = Database.OpenConnection(); RequireMaster(db); CheckRepair(db, null, repairId, false); using var cmd = db.CreateCommand();
            cmd.CommandText = @"SELECT CreatedAt,UserName,Action,Details FROM MasterRepairHistory WHERE RepairId=@id
              UNION ALL SELECT datetime(CreatedAt,'localtime'),SenderName,CASE WHEN Kind='Ready' THEN 'Сповіщення про готовність' WHEN Kind='Reminder' THEN 'Нагадування' ELSE 'Повідомлення' END,Message || CASE WHEN ReadAt IS NULL THEN ' [не прочитано]' ELSE ' [прочитано]' END FROM RepairNotifications WHERE RepairId=@id AND RecipientRole='Admin' ORDER BY 1 DESC";
            cmd.Parameters.AddWithValue("@id", repairId); using var rd = cmd.ExecuteReader(); var list = new List<MasterHistoryEntry>(); while (rd.Read()) list.Add(new MasterHistoryEntry(rd.IsDBNull(0) ? "" : rd.GetString(0), rd.GetString(1), rd.GetString(2), rd.GetString(3))); return list;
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

}

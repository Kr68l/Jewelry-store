using JewelryStore.Data;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;

namespace JewelryStore
{
    // Entry point for database preparation, before the login form is opened.
    // The existing shared catalog/customer schema and seed logic remain in Database.
    internal static class DatabaseInitializer
    {
        private static readonly System.Threading.Lock Sync = new();
        private static bool initialized;

        internal static void Initialize()
        {
            lock (Sync)
            {
                if (initialized)
                    return;

                Database.Initialize();
                UserRepository.EnsureSeedUsers();
                ShiftTracker.EnsureSchema();
                EnsureRepairSchema();
                RepairIntegrityMigration.Apply();

                // A failed migration must not mark startup as successful.
                initialized = true;
            }
        }

        // Prepare the repair schema in one transaction. Re-running is safe.
        private static void EnsureRepairSchema()
        {
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            var columns = ReadRepairColumns(db, tx);

            AddColumn(db, tx, columns, "PurchaseId", "INTEGER");
            AddColumn(db, tx, columns, "PurchaseSource", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "ItemType", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "Material", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "Fineness", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "WorkType", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "Notes", "TEXT NOT NULL DEFAULT ''");
            AddColumn(db, tx, columns, "EstimatedReadyAt", "TEXT");
            AddColumn(db, tx, columns, "PaidAt", "TEXT");
            AddColumn(db, tx, columns, "PaymentStatus", "TEXT NOT NULL DEFAULT 'Не вказано'");
            AddColumn(db, tx, columns, "AmountKop", "INTEGER");

            Run(db, tx, @"CREATE TABLE IF NOT EXISTS RepairEstimates (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, MasterId INTEGER NOT NULL REFERENCES Users(Id),
                MasterName TEXT NOT NULL, ClientId INTEGER REFERENCES Clients(Id), ClientName TEXT NOT NULL,
                Phone TEXT NOT NULL, PurchaseId INTEGER, PurchaseSource TEXT NOT NULL,
                ItemName TEXT NOT NULL, ItemType TEXT NOT NULL, Material TEXT NOT NULL, Fineness TEXT NOT NULL,
                Weight TEXT NOT NULL, ItemCondition TEXT NOT NULL, Problem TEXT NOT NULL, Work TEXT NOT NULL,
                Notes TEXT NOT NULL, AmountKop INTEGER NOT NULL CHECK(AmountKop > 0), ReadyAt TEXT NOT NULL,
                CreatedAt TEXT NOT NULL, Status TEXT NOT NULL DEFAULT 'Очікує оформлення',
                RepairId INTEGER UNIQUE REFERENCES Repairs(Id));");

            // Preserve the original migration of legacy master statuses.
            if (!columns.Contains("MasterStatus"))
            {
                Run(db, tx, @"ALTER TABLE Repairs ADD COLUMN MasterStatus TEXT NOT NULL DEFAULT 'Не почато';
                        UPDATE Repairs SET MasterStatus = CASE
                        WHEN Status IN ('Готово','Видано') THEN 'Готово'
                        WHEN Status IN ('В роботі','В процесі') THEN 'В процесі'
                        WHEN Status = 'Прийнято в роботу' THEN 'Прийнято в роботу'
                        ELSE 'Не почато' END;");
                columns.Add("MasterStatus");
            }

            foreach (var column in new[]
            {
                "AssignedMasterId",
                "MasterStartedAt",
                "MasterCompletedAt",
                "ReceivedFromMasterAt"
            })
                AddColumn(db, tx, columns, column, column.EndsWith("Id", StringComparison.Ordinal) ? "INTEGER" : "TEXT");

            Run(db, tx, @"UPDATE Repairs SET AssignedMasterId=(SELECT MasterId FROM RepairEstimates e WHERE e.RepairId=Repairs.Id) WHERE AssignedMasterId IS NULL AND EXISTS (SELECT 1 FROM RepairEstimates e WHERE e.RepairId=Repairs.Id);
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
                CREATE UNIQUE INDEX IF NOT EXISTS IX_RepairReadyNotice ON RepairNotifications(RepairId) WHERE Kind='Ready';");

            foreach (var column in new[]
            {
                "PaidByUserId",
                "ReceivedFromMasterBy",
                "ReceivedFromMasterAt",
                "ClientNotifiedBy",
                "ClientNotifiedAt",
                "IssuedBy",
                "IssuedAt"
            })
                AddColumn(db, tx, columns, column, column.EndsWith("At", StringComparison.Ordinal) ? "TEXT" : "INTEGER");

            tx.Commit();
        }

        private static HashSet<string> ReadRepairColumns(SqliteConnection db, SqliteTransaction tx)
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "PRAGMA table_info(Repairs)";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                columns.Add(reader.GetString(1));
            return columns;
        }

        // All names and definitions are internal constants, never user input.
        private static void AddColumn(SqliteConnection db, SqliteTransaction tx,
            HashSet<string> columns, string name, string definition)
        {
            if (columns.Contains(name))
                return;
            Run(db, tx, $"ALTER TABLE Repairs ADD COLUMN {name} {definition}");
            columns.Add(name);
        }

        private static void Run(SqliteConnection db, SqliteTransaction tx, string sql)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
    }
}

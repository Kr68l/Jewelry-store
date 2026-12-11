using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Stage 2: preserve legacy rows, enforce references and the estimate/repair contract.
    internal static class RepairIntegrityMigration
    {
        private static readonly string[] StaffColumns =
        {
            "AssignedMasterId",
            "PaidByUserId",
            "ReceivedFromMasterBy",
            "ClientNotifiedBy",
            "IssuedBy"
        };

        internal static void Apply()
        {
            using var db = Database.OpenConnection();
            // SQLite requires this setting to change outside the transaction for a table rebuild.
            Run(db, null, "PRAGMA foreign_keys=OFF;");
            try
            {
                using var tx = db.BeginTransaction();
                Run(db, tx, BackfillSql);
                RejectRows(db, tx, "SELECT e.Id FROM RepairEstimates e LEFT JOIN Repairs r ON r.Id=e.RepairId " +
                    "WHERE NOT (" + EstimateValid("e", "r") + ") LIMIT 1",
                    "Неузгоджені дані оцінки ОЦ-");

                foreach (string field in StaffColumns)
                    RejectRows(db, tx, $"SELECT r.Id FROM Repairs r LEFT JOIN Users u ON u.Id=r.{field} " +
                        $"WHERE r.{field} IS NOT NULL AND u.Id IS NULL LIMIT 1",
                        $"Невідомий працівник у полі {field}, заявка РМ-");

                var existing = ReadStaffForeignKeys(db, tx);
                var missing = StaffColumns.Where(c => !existing.Contains(c)).ToArray();
                if (missing.Length != 0)
                    RebuildRepairs(db, tx, missing);

                Run(db, tx, GuardsSql);
                AddRoleGuards(db, tx);
                Run(db, tx, "CREATE INDEX IF NOT EXISTS IX_Repairs_ClientId ON Repairs(ClientId); " +
                    "CREATE INDEX IF NOT EXISTS IX_Repairs_AssignedMasterId ON Repairs(AssignedMasterId); " +
                    "CREATE INDEX IF NOT EXISTS IX_RepairEstimates_ClientId ON RepairEstimates(ClientId); " +
                    "CREATE INDEX IF NOT EXISTS IX_RepairEstimates_MasterId ON RepairEstimates(MasterId); " +
                    "CREATE INDEX IF NOT EXISTS IX_RepairNotifications_RepairId ON RepairNotifications(RepairId);");

                // Also works while enforcement is temporarily disabled on this connection.
                using (var cmd = Command(db, tx, "PRAGMA foreign_key_check;"))
                using (var reader = cmd.ExecuteReader())
                    if (reader.Read())
                        throw new InvalidOperationException($"Порушення зовнішнього ключа: {reader.GetString(0)}, рядок {reader.GetValue(1)}.");
                tx.Commit();
            }
            finally
            {
                Run(db, null, "PRAGMA foreign_keys=ON;");
            }
        }

        private const string BackfillSql = """
            UPDATE RepairEstimates
            SET ClientId=(SELECT r.ClientId FROM Repairs r WHERE r.Id=RepairEstimates.RepairId)
            WHERE ClientId IS NULL AND Status='Оформлено' AND RepairId IS NOT NULL
              AND EXISTS(SELECT 1 FROM Repairs r JOIN Clients c ON c.Id=r.ClientId
                         WHERE r.Id=RepairEstimates.RepairId);
            """;

        // The two possible estimate states and the matching paid repair.
        private static string EstimateValid(string e, string r) => $"""
            (typeof({e}.AmountKop)='integer' AND {e}.AmountKop>0 AND (({e}.Status='Очікує оформлення' AND {e}.RepairId IS NULL)
             OR ({e}.Status='Оформлено' AND {e}.RepairId IS NOT NULL AND {r}.Id IS NOT NULL
                 AND {e}.ClientId IS NOT NULL AND {e}.ClientId IS {r}.ClientId
                 AND {e}.MasterId IS {r}.AssignedMasterId
                 AND {e}.AmountKop IS {r}.AmountKop AND {r}.PaymentStatus='Оплачено')))
            """;

        private static HashSet<string> ReadStaffForeignKeys(SqliteConnection db, SqliteTransaction tx)
        {
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var cmd = Command(db, tx, "PRAGMA foreign_key_list(Repairs);");
            using var r = cmd.ExecuteReader();
            while (r.Read())
                if (r.GetString(2).Equals("Users", StringComparison.OrdinalIgnoreCase)
                    && r.GetString(4).Equals("Id", StringComparison.OrdinalIgnoreCase))
                    fields.Add(r.GetString(3));
            return fields;
        }

        private static void RebuildRepairs(SqliteConnection db, SqliteTransaction tx, string[] missing)
        {
            // Preserve all existing columns, defaults, original FK, indexes and triggers.
            // Do not rename the old table: child FKs must continue to refer to Repairs.
            string oldDdl;
            using (var cmd = Command(db, tx, "SELECT sql FROM sqlite_master WHERE type='table' AND name='Repairs'"))
                oldDdl = cmd.ExecuteScalar() as string ?? throw new InvalidOperationException("Таблицю Repairs не знайдено.");
            int left = oldDdl.IndexOf('('), right = oldDdl.LastIndexOf(')');
            if (left < 0 || right <= left || oldDdl[(right + 1)..].Trim().TrimEnd(';').Trim().Length != 0)
                throw new InvalidOperationException("Невідома структура Repairs; потрібна перевірка перед міграцією.");
            var columns = new List<string>();
            using (var cmd = Command(db, tx, "PRAGMA table_xinfo(Repairs);"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    if (r.GetInt32(6) != 0)
                        throw new InvalidOperationException("Непідтримуваний обчислюваний стовпець Repairs.");
                    columns.Add(r.GetString(1));
                }
            string names = string.Join(",", columns.Select(Quote));
            var objects = new List<string>();
            using (var cmd = Command(db, tx, "SELECT sql FROM sqlite_master WHERE tbl_name='Repairs' AND type IN ('index','trigger') AND sql IS NOT NULL ORDER BY type"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    objects.Add(r.GetString(0));

            long sequence;
            using (var cmd = Command(db, tx, "SELECT COALESCE((SELECT seq FROM sqlite_sequence WHERE name='Repairs'),0)"))
                sequence = Convert.ToInt64(cmd.ExecuteScalar());
            long before = Count(db, tx, "Repairs");
            string constraints = string.Join(",", missing.Select(c => $"FOREIGN KEY ({Quote(c)}) REFERENCES Users(Id)"));
            Run(db, tx, $"CREATE TABLE Repairs_stage2 ({oldDdl[(left + 1)..right]}, {constraints});");
            Run(db, tx, $"INSERT INTO Repairs_stage2 ({names}) SELECT {names} FROM Repairs;");
            if (Count(db, tx, "Repairs_stage2") != before)
                throw new InvalidOperationException("Кількість ремонтних заявок змінилася під час міграції.");
            Run(db, tx, "DROP TABLE Repairs; ALTER TABLE Repairs_stage2 RENAME TO Repairs;");
            foreach (string ddl in objects)
                Run(db, tx, ddl);
            using (var cmd = Command(db, tx, "UPDATE sqlite_sequence SET seq=MAX(seq,@seq) WHERE name='Repairs';"))
            {
                cmd.Parameters.AddWithValue("@seq", sequence);
                if (cmd.ExecuteNonQuery() == 0)
                {
                    cmd.CommandText = "INSERT INTO sqlite_sequence(name,seq) VALUES('Repairs',@seq);";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void AddRoleGuards(SqliteConnection db, SqliteTransaction tx)
        {
            foreach (var column in StaffColumns)
            {
                string role = column == "AssignedMasterId" ? "Master" : "Admin";
                string invalid = $"NEW.{column} IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Users WHERE Id=NEW.{column} AND Role='{role}')";
                Run(db, tx, $"CREATE TRIGGER IF NOT EXISTS TR_Repairs_{column}_Insert BEFORE INSERT ON Repairs WHEN {invalid} BEGIN SELECT RAISE(ABORT,'Невірна роль працівника: {column}'); END;");
                Run(db, tx, $"CREATE TRIGGER IF NOT EXISTS TR_Repairs_{column}_Update BEFORE UPDATE OF {column} ON Repairs WHEN NEW.{column} IS NOT OLD.{column} AND ({invalid}) BEGIN SELECT RAISE(ABORT,'Невірна роль працівника: {column}'); END;");
            }
            // Validate new and updated estimates using the same invariant as the migration.
            foreach (string action in new[]
            {
                "INSERT",
                "UPDATE"
            })
            {
                string condition = EstimateValid("NEW", "r");
                Run(db, tx, $"CREATE TRIGGER IF NOT EXISTS TR_RepairEstimates_Consistency_{action} BEFORE {action} ON RepairEstimates WHEN NOT EXISTS (SELECT 1 FROM (SELECT 1) AS dummy LEFT JOIN Repairs r ON r.Id=NEW.RepairId WHERE {condition}) BEGIN SELECT RAISE(ABORT,'Оцінка не узгоджена з ремонтною заявкою'); END;");
            }
        }

        private const string GuardsSql = """
            CREATE TRIGGER IF NOT EXISTS TR_RepairEstimates_Master_Insert
            BEFORE INSERT ON RepairEstimates
            WHEN NOT EXISTS(SELECT 1 FROM Users WHERE Id=NEW.MasterId AND Role='Master')
            BEGIN SELECT RAISE(ABORT,'Оцінку має створювати майстер'); END;

            CREATE TRIGGER IF NOT EXISTS TR_RepairEstimates_Master_Update
            BEFORE UPDATE OF MasterId ON RepairEstimates
            WHEN NEW.MasterId IS NOT OLD.MasterId AND NOT EXISTS(SELECT 1 FROM Users WHERE Id=NEW.MasterId AND Role='Master')
            BEGIN SELECT RAISE(ABORT,'Оцінка має належати майстру'); END;

            CREATE TRIGGER IF NOT EXISTS TR_RepairEstimates_LockLinked
            BEFORE UPDATE OF RepairId,ClientId,MasterId,AmountKop,Status ON RepairEstimates
            WHEN OLD.RepairId IS NOT NULL AND (NEW.RepairId IS NOT OLD.RepairId OR NEW.ClientId IS NOT OLD.ClientId
                OR NEW.MasterId IS NOT OLD.MasterId OR NEW.AmountKop IS NOT OLD.AmountKop OR NEW.Status IS NOT OLD.Status)
            BEGIN SELECT RAISE(ABORT,'Не можна змінювати зв’язок оформленої оцінки'); END;

            CREATE TRIGGER IF NOT EXISTS TR_RepairEstimates_ProtectLinked_Delete
            BEFORE DELETE ON RepairEstimates WHEN OLD.RepairId IS NOT NULL
            BEGIN SELECT RAISE(ABORT,'Не можна видалити оформлену оцінку'); END;

            CREATE TRIGGER IF NOT EXISTS TR_Repairs_Paid_Insert
            BEFORE INSERT ON Repairs WHEN NEW.PaymentStatus='Оплачено' AND
                (typeof(NEW.AmountKop)<>'integer' OR NEW.AmountKop<=0 OR NEW.AssignedMasterId IS NULL
                 OR NEW.PaidByUserId IS NULL OR COALESCE(trim(NEW.PaidAt),'')=''
                 OR NEW.MasterStatus<>'Не почато' OR NEW.Status<>'Прийнято')
            BEGIN SELECT RAISE(ABORT,'Оплачена заявка має містити суму, працівників, дату оплати та початкові статуси'); END;

            CREATE TRIGGER IF NOT EXISTS TR_Repairs_Linked_Consistency
            BEFORE UPDATE OF ClientId,AssignedMasterId,AmountKop,PaymentStatus ON Repairs
            WHEN EXISTS(SELECT 1 FROM RepairEstimates e WHERE e.RepairId=OLD.Id AND
                (e.ClientId IS NOT NEW.ClientId OR e.MasterId IS NOT NEW.AssignedMasterId
                 OR e.AmountKop IS NOT NEW.AmountKop OR NEW.PaymentStatus<>'Оплачено'))
            BEGIN SELECT RAISE(ABORT,'Заявка не узгоджена з оформленою оцінкою'); END;

            CREATE TRIGGER IF NOT EXISTS TR_Repairs_Linked_MasterTransition
            BEFORE UPDATE OF MasterStatus ON Repairs
            WHEN NEW.MasterStatus IS NOT OLD.MasterStatus
                 AND EXISTS(SELECT 1 FROM RepairEstimates e WHERE e.RepairId=OLD.Id)
                 AND (OLD.Status<>'Прийнято' OR NOT (
                    (OLD.MasterStatus='Не почато' AND NEW.MasterStatus='Прийнято в роботу') OR
                    (OLD.MasterStatus='Прийнято в роботу' AND NEW.MasterStatus='В процесі') OR
                    (OLD.MasterStatus='В процесі' AND NEW.MasterStatus='Готово')))
            BEGIN SELECT RAISE(ABORT,'Недопустимий перехід статусу майстра'); END;

            CREATE TRIGGER IF NOT EXISTS TR_Repairs_Linked_AdminTransition
            BEFORE UPDATE OF Status ON Repairs
            WHEN NEW.Status IS NOT OLD.Status
                 AND EXISTS(SELECT 1 FROM RepairEstimates e WHERE e.RepairId=OLD.Id)
                 AND (NEW.MasterStatus<>'Готово' OR NOT (
                    (OLD.Status='Прийнято' AND NEW.Status='Отримано від майстра' AND NEW.ReceivedFromMasterBy IS NOT NULL AND COALESCE(trim(NEW.ReceivedFromMasterAt),'')<>'') OR
                    (OLD.Status='Отримано від майстра' AND NEW.Status='Клієнта повідомлено' AND NEW.ClientNotifiedBy IS NOT NULL AND COALESCE(trim(NEW.ClientNotifiedAt),'')<>'') OR
                    (OLD.Status='Клієнта повідомлено' AND NEW.Status='Видано' AND NEW.IssuedBy IS NOT NULL AND COALESCE(trim(NEW.IssuedAt),'')<>'')))
            BEGIN SELECT RAISE(ABORT,'Недопустимий перехід статусу видачі'); END;
            """;

        private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

        private static SqliteCommand Command(SqliteConnection db, SqliteTransaction? tx, string sql)
        {
            var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            return cmd;
        }

        private static void Run(SqliteConnection db, SqliteTransaction? tx, string sql)
        {
            using var cmd = Command(db, tx, sql);
            cmd.ExecuteNonQuery();
        }

        private static long Count(SqliteConnection db, SqliteTransaction tx, string table)
        {
            using var cmd = Command(db, tx, "SELECT COUNT(*) FROM " + Quote(table));
            return Convert.ToInt64(cmd.ExecuteScalar());
        }

        private static void RejectRows(SqliteConnection db, SqliteTransaction tx, string sql, string message)
        {
            using var cmd = Command(db, tx, sql);
            object? result = cmd.ExecuteScalar();
            if (result != null && result != DBNull.Value)
                throw new InvalidOperationException(message + Convert.ToInt64(result).ToString("D6"));
        }
    }
}

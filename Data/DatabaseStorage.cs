using System;
using System.IO;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // All operations use SQLite snapshots, not a byte copy of a potentially open WAL database.
    internal static class DatabaseStorage
    {
        internal static string DataDirectory { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JewelryStore");
        internal static string DatabasePath => Path.Combine(DataDirectory, "jewelrystore.db");
        internal static string BackupDirectory => Path.Combine(DataDirectory, "Backups");
        private static string MarkerPath => Path.Combine(DataDirectory, "initialized.flag");
        private static string LegacyPath => Path.Combine(AppContext.BaseDirectory, "jewelrystore.db");
        internal static bool NeedsInitialImportChoice => !File.Exists(DatabasePath) &&
            !File.Exists(MarkerPath) && !File.Exists(LegacyPath);

        internal static FileStream AcquireInstanceLock()
        {
            Directory.CreateDirectory(DataDirectory);
            try
            {
                return new FileStream(Path.Combine(DataDirectory, "application.lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException("Закрийте інший екземпляр JewelryStore та повторіть запуск.", ex);
            }
        }

        internal static void PrepareBeforeStartup(string? importPath = null)
        {
            Directory.CreateDirectory(BackupDirectory);

            if (!File.Exists(DatabasePath))
            {
                if (File.Exists(MarkerPath))
                    throw new InvalidOperationException("Робочий файл БД відсутній: " + DatabasePath +
                        "\nНе створюйте порожню БД замість нього. Зверніться до відповідального за резервні копії.");
                string legacy = importPath ?? LegacyPath;
                if (importPath != null || File.Exists(legacy))
                {
                    // The original file is deliberately left intact; never overwrite existing AppData.
                    Snapshot(legacy, DatabasePath);
                    Snapshot(DatabasePath, UniqueBackupPath("before-move"));
                }
            }
            if (File.Exists(DatabasePath))
                DailyBackup();
        }

        internal static void CompleteStartup()
        {
            DailyBackup(); // Also covers the first clean installation.
            File.WriteAllText(MarkerPath, "JewelryStore local database initialized\n");
        }

        private static void DailyBackup()
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string path = Path.Combine(BackupDirectory, $"auto-{date}.db");
            if (!File.Exists(path))
                Snapshot(DatabasePath, path);
        }

        private static string UniqueBackupPath(string prefix) => Path.Combine(BackupDirectory,
            $"{prefix}-{DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}.db");

        private static SqliteConnection Open(string path, SqliteOpenMode mode)
        {
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = mode,
                Pooling = false,
                DefaultTimeout = 10,
                ForeignKeys = true
            }.ToString());
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        // Write to a temporary file in the same directory, validate, then publish.
        private static void Snapshot(string source, string destination)
        {
            string temp = destination + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using (var from = Open(source, SqliteOpenMode.ReadOnly))
                using (var to = Open(temp, SqliteOpenMode.ReadWriteCreate))
                {
                    from.BackupDatabase(to);
                    using (var cmd = to.CreateCommand())
                    {
                        // The resulting snapshot must be a self-contained .db file.
                        cmd.CommandText = "PRAGMA journal_mode=DELETE;";
                        if (!string.Equals(Convert.ToString(cmd.ExecuteScalar()), "delete", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Не вдалося завершити резервну копію SQLite.");
                    }
                    Validate(to);
                }
                File.Move(temp, destination); // Do not overwrite any existing backup.
            }
            finally
            {
                foreach (string file in new[]
                {
                    temp,
                    temp + "-wal",
                    temp + "-shm",
                    temp + "-journal"
                })
                    if (File.Exists(file))
                        File.Delete(file);
            }
        }

        private static void Validate(SqliteConnection db)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            using (var reader = cmd.ExecuteReader())
            {
                if (!reader.Read() || reader.GetString(0) != "ok" || reader.Read())
                    throw new InvalidOperationException("Перевірку цілісності SQLite не пройдено.");
            }
            // Even pre-migration copies must be a JewelryStore database, not an arbitrary SQLite file.
            RequireColumns(db, "Clients", "Id", "FullName");
            RequireColumns(db, "Repairs", "Id", "ClientId", "Status");
            RequireColumns(db, "Jewelry", "Id");
        }

        private static void RequireColumns(SqliteConnection db, string table, params string[] expected)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info({table});"; // Only internal constant table names.
            var columns = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    columns.Add(reader.GetString(1));
            foreach (string column in expected)
                if (!columns.Contains(column))
                    throw new InvalidOperationException($"Несумісна резервна копія: відсутнє поле {table}.{column}.");
        }
    }
}

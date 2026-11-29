using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    public static class Database
    {
        private static readonly string DbPath =
            Path.Combine(AppContext.BaseDirectory, "jewelrystore.db");

        private static bool initialized;

        public static SqliteConnection OpenConnection()
        {
            var connection = new SqliteConnection($"Data Source={DbPath}");
            connection.Open();

            using var pragma = connection.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();

            return connection;
        }

        // Создаёт таблицы и заполняет их, если база пустая
        public static void Initialize()
        {
            if (initialized)
                return;

            using var connection = OpenConnection();

            Exec(connection, null, @"
                CREATE TABLE IF NOT EXISTS Cities (
                    Id   INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Branches (
                    Id     INTEGER PRIMARY KEY,
                    CityId INTEGER NOT NULL REFERENCES Cities(Id),
                    Number INTEGER NOT NULL,
                    UNIQUE (CityId, Number)
                );

                CREATE TABLE IF NOT EXISTS JewelryTypes (
                    Id   INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Materials (
                    Id   INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Clients (
                    Id       INTEGER PRIMARY KEY,
                    FullName TEXT NOT NULL,
                    BranchId INTEGER NOT NULL REFERENCES Branches(Id)
                );

                CREATE TABLE IF NOT EXISTS Sales (
                    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                    ClientId      INTEGER NOT NULL REFERENCES Clients(Id),
                    JewelryTypeId INTEGER NOT NULL REFERENCES JewelryTypes(Id),
                    MaterialId    INTEGER NOT NULL REFERENCES Materials(Id),
                    SaleDate      TEXT NOT NULL,
                    Price         REAL NOT NULL
                );");

            Seed(connection);

            initialized = true;
        }

        private static void Seed(SqliteConnection connection)
        {
            using (var check = connection.CreateCommand())
            {
                check.CommandText = "SELECT COUNT(*) FROM Cities";

                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return;   // данные уже есть
            }

            using var tx = connection.BeginTransaction();

            // Единственный город и единственное отделение
            Exec(connection, tx, "INSERT INTO Cities (Id, Name) VALUES (1, 'Харків')");
            Exec(connection, tx, "INSERT INTO Branches (Id, CityId, Number) VALUES (1, 1, 1)");

            // Типы украшений
            string[] types = { "Сережки", "Каблучки", "Браслети", "Підвіска" };

            for (int i = 0; i < types.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO JewelryTypes (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1), ("@name", types[i]));
            }

            // Материалы
            string[] materials = { "Золото", "Срібло", "Платина", "Сплав" };

            for (int i = 0; i < materials.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO Materials (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1), ("@name", materials[i]));
            }

            // Клиенты: (id, имя, id типа, id материала, количество продаж)
            var seed = new (int Id, string Name, int Type, int Material, int Sales)[]
            {
                (1001, "Олена Коваль",     2, 1, 3),
                (1002, "Андрій Мельник",   3, 2, 2),
                (1003, "Марія Шевченко",   1, 1, 5),
                (1004, "Іван Бондар",      4, 3, 1),
                (1005, "Софія Ткаченко",   2, 3, 4),
                (1006, "Дмитро Кравець",   3, 4, 6),
                (1007, "Анна Мороз",       1, 2, 2),
                (1008, "Віктор Лисенко",   4, 1, 3),
                (1009, "Катерина Руденко", 2, 2, 4),
                (1010, "Максим Гончар",    1, 4, 1)
            };

            var date = DateTime.Today;

            foreach (var c in seed)
            {
                Exec(connection, tx,
                    "INSERT INTO Clients (Id, FullName, BranchId) VALUES (@id, @name, 1)",
                    ("@id", c.Id), ("@name", c.Name));

                for (int n = 0; n < c.Sales; n++)
                {
                    Exec(connection, tx, @"
                        INSERT INTO Sales
                            (ClientId, JewelryTypeId, MaterialId, SaleDate, Price)
                        VALUES (@client, @type, @material, @date, @price)",
                        ("@client", c.Id),
                        ("@type", c.Type),
                        ("@material", c.Material),
                        ("@date", date.AddDays(-(n * 7 + c.Id % 13)).ToString("yyyy-MM-dd")),
                        ("@price", 2500 + c.Type * 1500 + c.Material * 800));
                }
            }

            tx.Commit();
        }

        // Выполнить SQL с параметрами
        private static void Exec(
            SqliteConnection connection,
            SqliteTransaction? tx,
            string sql,
            params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();

            command.Transaction = tx;
            command.CommandText = sql;

            foreach (var (name, value) in parameters)
                command.Parameters.AddWithValue(name, value);

            command.ExecuteNonQuery();
        }
    }
}
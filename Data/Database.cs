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

        // Создаёт таблицы и заполняет их, если они пустые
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
                );

                CREATE TABLE IF NOT EXISTS Jewelry (
                    Id            INTEGER PRIMARY KEY,
                    Name          TEXT NOT NULL,
                    Article       TEXT NOT NULL UNIQUE,
                    JewelryTypeId INTEGER NOT NULL REFERENCES JewelryTypes(Id),
                    MaterialId    INTEGER NOT NULL REFERENCES Materials(Id),
                    Weight        REAL NOT NULL,
                    Stone         TEXT NOT NULL DEFAULT '',
                    Description   TEXT NOT NULL DEFAULT '',
                    Price         INTEGER NOT NULL,
                    Stock         INTEGER NOT NULL DEFAULT 0,
                    ImageFile     TEXT NOT NULL DEFAULT ''
                );

                CREATE TABLE IF NOT EXISTS Orders (
                    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                    BranchId      INTEGER NOT NULL REFERENCES Branches(Id),
                    CreatedAt     TEXT NOT NULL,
                    PaymentMethod TEXT NOT NULL,
                    Total         INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS OrderItems (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    OrderId   INTEGER NOT NULL REFERENCES Orders(Id),
                    JewelryId INTEGER NOT NULL REFERENCES Jewelry(Id),
                    Quantity  INTEGER NOT NULL,
                    Price     INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS MissingRequests (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT NOT NULL,
                    JewelryType TEXT NOT NULL DEFAULT '',
                    Material    TEXT NOT NULL DEFAULT '',
                    Comment     TEXT NOT NULL DEFAULT '',
                    CreatedAt   TEXT NOT NULL,
                    IsProcessed INTEGER NOT NULL DEFAULT 0
                );");

            SeedBase(connection);
            SeedJewelry(connection);

            initialized = true;
        }

        // Города, отделение, типы, материалы, клиенты
        private static void SeedBase(SqliteConnection connection)
        {
            using (var check = connection.CreateCommand())
            {
                check.CommandText = "SELECT COUNT(*) FROM Cities";

                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return;
            }

            using var tx = connection.BeginTransaction();

            Exec(connection, tx, "INSERT INTO Cities (Id, Name) VALUES (1, 'Харків')");
            Exec(connection, tx, "INSERT INTO Branches (Id, CityId, Number) VALUES (1, 1, 1)");

            string[] types = { "Сережки", "Каблучки", "Браслети", "Підвіска" };

            for (int i = 0; i < types.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO JewelryTypes (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1), ("@name", types[i]));
            }

            string[] materials = { "Золото", "Срібло", "Платина", "Сплав" };

            for (int i = 0; i < materials.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO Materials (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1), ("@name", materials[i]));
            }

            // (id, имя, id типа, id материала, количество продаж)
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

        // Каталог украшений (демо-данные)
        private static void SeedJewelry(SqliteConnection connection)
        {
            using (var check = connection.CreateCommand())
            {
                check.CommandText = "SELECT COUNT(*) FROM Jewelry";

                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return;
            }

            // типы: 1 Сережки, 2 Каблучки, 3 Браслети, 4 Підвіска
            // материалы: 1 Золото, 2 Срібло, 3 Платина, 4 Сплав
            var items = new (string Name, string Article, int Type, int Material,
                             double Weight, string Stone, int Price, int Stock, string Description)[]
            {
                ("Каблучка «Аврора»", "J-001", 2, 1, 3.2, "Діамант 0,25 ct", 18500, 4,
                    "Витончена каблучка із золота з центральним діамантом у класичній закрепці. Ідеальний вибір для заручин."),

                ("Сережки «Перлина»", "J-002", 1, 1, 4.1, "Перли Akoya", 12400, 6,
                    "Сережки-пусети з натуральними перлами Akoya діаметром 7 мм. Поєднують класику та легкість на кожен день."),

                ("Браслет «Мілан»", "J-003", 3, 2, 12.5, "", 3200, 8,
                    "Срібний браслет плетіння «бісмарк» з надійним замком-карабіном та родієвим покриттям."),

                ("Підвіска «Серце»", "J-004", 4, 1, 2.4, "Фіаніт", 7600, 0,
                    "Підвіска у формі серця із золота, оздоблена фіанітом. Гарний подарунок до особливої дати."),

                ("Каблучка «Північна зірка»", "J-005", 2, 3, 5.0, "Сапфір 0,6 ct", 41000, 2,
                    "Каблучка з платини з насиченим синім сапфіром у центрі. Рідкісне поєднання благородного металу та каменю."),

                ("Сережки «Краплі роси»", "J-006", 1, 2, 3.0, "Кубічний цирконій", 2100, 10,
                    "Легкі срібні сережки-краплі з кубічним цирконієм, що переливається, як роса на світанку."),

                ("Браслет «Ліра»", "J-007", 3, 1, 9.8, "", 36800, 0,
                    "Масивний золотий браслет з фактурним плетінням. Підкреслює образ і в діловому, і у вечірньому стилі."),

                ("Підвіска «Місяць»", "J-008", 4, 2, 3.6, "Фіаніт", 1850, 7,
                    "Мінімалістична підвіска-півмісяць зі срібла з фіанітом. Легко поєднується з будь-яким образом."),

                ("Каблучка «Класика»", "J-009", 2, 4, 4.2, "", 950, 15,
                    "Гладка обручка з ювелірного сплаву із золотим покриттям. Бюджетний варіант на щодень."),

                ("Сережки «Королівські»", "J-010", 1, 3, 6.0, "Діаманти 0,4 ct", 58000, 1,
                    "Платинові сережки з двома діамантами огранки «круг». Ексклюзивна модель, в наявності одна пара."),

                ("Браслет «Ніч»", "J-011", 3, 4, 14.0, "Оніксові вставки", 1400, 9,
                    "Стильний браслет з оніксовими вставками та чорним родіюванням."),

                ("Підвіска «Крапля»", "J-012", 4, 3, 3.1, "Смарагд 0,3 ct", 47500, 3,
                    "Платинова підвіска з гранованим смарагдом у формі краплі.")
            };

            using var tx = connection.BeginTransaction();

            int id = 1;

            foreach (var j in items)
            {
                Exec(connection, tx, @"
                    INSERT INTO Jewelry
                        (Id, Name, Article, JewelryTypeId, MaterialId, Weight,
                         Stone, Description, Price, Stock, ImageFile)
                    VALUES
                        (@id, @name, @article, @type, @material, @weight,
                         @stone, @description, @price, @stock, @image)",
                    ("@id", id++),
                    ("@name", j.Name),
                    ("@article", j.Article),
                    ("@type", j.Type),
                    ("@material", j.Material),
                    ("@weight", j.Weight),
                    ("@stone", j.Stone),
                    ("@description", j.Description),
                    ("@price", j.Price),
                    ("@stock", j.Stock),
                    ("@image", j.Article + ".jpg"));   // файл фото = артикул.jpg
            }

            tx.Commit();
        }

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
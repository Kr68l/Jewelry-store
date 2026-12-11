using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    public static class Database
    {
        private static string DbPath => DatabaseStorage.DatabasePath;

        private static bool initialized;

        public static SqliteConnection OpenConnection()
        {
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = DbPath,
                ForeignKeys = true,
                DefaultTimeout = 10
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

        // Создаёт таблицы и заполняет их демо-данными, если они пустые
        public static void Initialize()
        {
            if (initialized)
                return;

            using var connection = OpenConnection();

            Exec(connection, null, @"
                CREATE TABLE IF NOT EXISTS Cities (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Branches (
                    Id INTEGER PRIMARY KEY,
                    CityId INTEGER NOT NULL REFERENCES Cities(Id),
                    Number INTEGER NOT NULL,
                    UNIQUE (CityId, Number)
                );

                CREATE TABLE IF NOT EXISTS JewelryTypes (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Materials (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Clients (
                    Id INTEGER PRIMARY KEY,
                    FullName TEXT NOT NULL,
                    BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                    CreatedAt TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Sales (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ClientId INTEGER NOT NULL REFERENCES Clients(Id),
                    JewelryTypeId INTEGER NOT NULL REFERENCES JewelryTypes(Id),
                    MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                    SaleDate TEXT NOT NULL,
                    Price REAL NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Jewelry (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Article TEXT NOT NULL UNIQUE,
                    JewelryTypeId INTEGER NOT NULL REFERENCES JewelryTypes(Id),
                    MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                    Fineness INTEGER NOT NULL DEFAULT 0,
                    Weight REAL NOT NULL,
                    Stone TEXT NOT NULL DEFAULT '',
                    Description TEXT NOT NULL DEFAULT '',
                    Price INTEGER NOT NULL,
                    Stock INTEGER NOT NULL DEFAULT 0,
                    ImageFile TEXT NOT NULL DEFAULT '',
                    RingSize REAL
                );

                CREATE TABLE IF NOT EXISTS JewelryRingSizes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    JewelryId INTEGER NOT NULL
                        REFERENCES Jewelry(Id) ON DELETE CASCADE,
                    RingSize REAL NOT NULL,
                    UNIQUE (JewelryId, RingSize)
                );

                CREATE TABLE IF NOT EXISTS Orders (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                    CreatedAt TEXT NOT NULL,
                    PaymentMethod TEXT NOT NULL,
                    Total INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS OrderItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    OrderId INTEGER NOT NULL REFERENCES Orders(Id),
                    JewelryId INTEGER NOT NULL REFERENCES Jewelry(Id),
                    Quantity INTEGER NOT NULL,
                    Price INTEGER NOT NULL
                );

                CREATE TRIGGER IF NOT EXISTS TR_OrderItems_PositiveQuantity_Insert
                BEFORE INSERT ON OrderItems
                FOR EACH ROW
                WHEN typeof(NEW.Quantity) <> 'integer' OR NEW.Quantity <= 0
                BEGIN
                    SELECT RAISE(ABORT, 'Order item quantity must be a positive integer.');
                END;

                CREATE TRIGGER IF NOT EXISTS TR_OrderItems_PositiveQuantity_Update
                BEFORE UPDATE OF Quantity ON OrderItems
                FOR EACH ROW
                WHEN typeof(NEW.Quantity) <> 'integer' OR NEW.Quantity <= 0
                BEGIN
                    SELECT RAISE(ABORT, 'Order item quantity must be a positive integer.');
                END;

                CREATE TABLE IF NOT EXISTS MissingRequests (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    JewelryType TEXT NOT NULL DEFAULT '',
                    Material TEXT NOT NULL DEFAULT '',
                    Comment TEXT NOT NULL DEFAULT '',
                    CreatedAt TEXT NOT NULL,
                    IsProcessed INTEGER NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS Deliveries (
                    Id INTEGER PRIMARY KEY,
                    DocNumber TEXT NOT NULL,
                    DeliveryDate TEXT NOT NULL,
                    Status TEXT NOT NULL DEFAULT 'Завершена',
                    ConfirmedAt TEXT,
                    CompletedAt TEXT
                );

                CREATE TABLE IF NOT EXISTS DeliveryItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    DeliveryId INTEGER NOT NULL REFERENCES Deliveries(Id),
                    JewelryId INTEGER NOT NULL REFERENCES Jewelry(Id),
                    Quantity INTEGER NOT NULL,
                    ReceivedQty INTEGER,
                    Placed INTEGER NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS Repairs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ClientId INTEGER NOT NULL REFERENCES Clients(Id),
                    JewelryName TEXT NOT NULL,
                    Problem TEXT NOT NULL,
                    ReceivedDate TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    Cost INTEGER NOT NULL DEFAULT 0
                );
            ");

            EnsureColumn(connection, "Jewelry", "Fineness",
                "INTEGER NOT NULL DEFAULT 0");

            EnsureColumn(connection, "Jewelry", "RingSize", "REAL");

            if (EnsureColumn(connection, "Clients", "CreatedAt",
                "TEXT NOT NULL DEFAULT '2000-01-01'"))
            {
                Exec(connection, null,
                    "UPDATE Clients SET CreatedAt = date('now', '-' || (Id % 90) || ' days')");
            }

            EnsureColumn(connection, "Clients", "Phone", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "Clients", "Email", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "Orders", "ClientId", "INTEGER REFERENCES Clients(Id)");

            bool deliveriesUpgraded = EnsureColumn(connection, "Deliveries", "Status",
                "TEXT NOT NULL DEFAULT 'Завершена'");

            EnsureColumn(connection, "Deliveries", "ConfirmedAt", "TEXT");
            EnsureColumn(connection, "Deliveries", "CompletedAt", "TEXT");
            EnsureColumn(connection, "DeliveryItems", "ReceivedQty", "INTEGER");
            EnsureColumn(connection, "DeliveryItems", "Placed",
                "INTEGER NOT NULL DEFAULT 0");

            Exec(connection, null, @"
                CREATE TRIGGER IF NOT EXISTS TR_DeliveryItems_Quantity_Insert
                BEFORE INSERT ON DeliveryItems
                WHEN typeof(NEW.Quantity) <> 'integer' OR NEW.Quantity <= 0
                    OR (NEW.ReceivedQty IS NOT NULL AND
                        (typeof(NEW.ReceivedQty) <> 'integer' OR NEW.ReceivedQty < 0))
                BEGIN SELECT RAISE(ABORT, 'Invalid delivery quantity'); END;
                CREATE TRIGGER IF NOT EXISTS TR_DeliveryItems_Quantity_Update
                BEFORE UPDATE OF Quantity, ReceivedQty ON DeliveryItems
                WHEN typeof(NEW.Quantity) <> 'integer' OR NEW.Quantity <= 0
                    OR (NEW.ReceivedQty IS NOT NULL AND
                        (typeof(NEW.ReceivedQty) <> 'integer' OR NEW.ReceivedQty < 0))
                BEGIN SELECT RAISE(ABORT, 'Invalid delivery quantity'); END;");

            FixFineness(connection);

            SeedBase(connection);
            SeedJewelry(connection);
            ImportLegacyRingSizes(connection);
            SeedRingSizes(connection);

            SeedHistory(connection);
            SeedExtras(connection);

            if (deliveriesUpgraded)
            {
                Exec(connection, null, "UPDATE DeliveryItems SET Placed = 1");

                using var tx = connection.BeginTransaction();
                InsertDemoDelivery(connection, tx);
                tx.Commit();
            }

            initialized = true;
        }

        private static bool EnsureColumn(
            SqliteConnection connection,
            string tableName,
            string columnName,
            string columnDefinition)
        {
            bool columnExists = false;

            using (var command = connection.CreateCommand())
            {
                command.CommandText = $"PRAGMA table_info({tableName});";

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    if (string.Equals(
                        reader.GetString(1),
                        columnName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        columnExists = true;
                        break;
                    }
                }
            }

            if (columnExists)
                return false;

            using var alter = connection.CreateCommand();

            alter.CommandText =
                $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDefinition};";

            alter.ExecuteNonQuery();

            return true;
        }

        private static void ImportLegacyRingSizes(SqliteConnection connection)
        {
            Exec(connection, null, @"
                INSERT OR IGNORE INTO JewelryRingSizes
                    (JewelryId, RingSize)
                SELECT
                    Id,
                    RingSize
                FROM Jewelry
                WHERE RingSize IS NOT NULL
                  AND RingSize > 0;
            ");
        }

        private static void SeedRingSizes(SqliteConnection connection)
        {
            using var tx = connection.BeginTransaction();

            AddRingSizesIfEmpty(connection, tx, "J-001", 15, 16, 16.5, 18);
            AddRingSizesIfEmpty(connection, tx, "J-005", 17.5, 18, 19, 21);
            AddRingSizesIfEmpty(connection, tx, "J-009", 15, 16, 16.5, 18);

            tx.Commit();
        }

        private static void AddRingSizesIfEmpty(
            SqliteConnection connection,
            SqliteTransaction tx,
            string article,
            params double[] sizes)
        {
            if (sizes.Length > 0)
            {
                Exec(connection, tx, @"
                    UPDATE Jewelry
                    SET RingSize = COALESCE(RingSize, @firstSize)
                    WHERE Article = @article;",
                    ("@article", article),
                    ("@firstSize", sizes[0]));
            }

            using (var check = connection.CreateCommand())
            {
                check.Transaction = tx;

                check.CommandText = @"
                    SELECT COUNT(*)
                    FROM JewelryRingSizes rs
                    INNER JOIN Jewelry j
                        ON j.Id = rs.JewelryId
                    WHERE j.Article = @article;
                ";

                check.Parameters.AddWithValue("@article", article);

                int existing = Convert.ToInt32(check.ExecuteScalar());

                if (existing > 0)
                    return;
            }

            foreach (double size in sizes)
            {
                Exec(connection, tx, @"
                    INSERT OR IGNORE INTO JewelryRingSizes
                        (JewelryId, RingSize)
                    SELECT Id, @size
                    FROM Jewelry
                    WHERE Article = @article;
                ",
                ("@article", article),
                ("@size", size));
            }
        }

        private static void FixFineness(SqliteConnection connection)
        {
            Exec(connection, null, @"
                UPDATE Jewelry SET Fineness = 585
                    WHERE Fineness = 0 AND Article IN ('J-001', 'J-002', 'J-004', 'J-007');

                UPDATE Jewelry SET Fineness = 925
                    WHERE Fineness = 0 AND Article IN ('J-003', 'J-006', 'J-008');

                UPDATE Jewelry SET Fineness = 950
                    WHERE Fineness = 0 AND Article IN ('J-005', 'J-010', 'J-012');");
        }

        private static void SeedBase(SqliteConnection connection)
        {
            if (Count(connection, null, "Cities") > 0)
                return;

            using var tx = connection.BeginTransaction();

            Exec(connection, tx,
                "INSERT INTO Cities (Id, Name) VALUES (1, 'Харків')");

            Exec(connection, tx,
                "INSERT INTO Branches (Id, CityId, Number) VALUES (1, 1, 1)");

            string[] types =
            {
                "Сережки", "Каблучки", "Браслети", "Підвіска"
            };

            for (int i = 0; i < types.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO JewelryTypes (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1),
                    ("@name", types[i]));
            }

            string[] materials =
            {
                "Золото", "Срібло", "Платина", "Сплав"
            };

            for (int i = 0; i < materials.Length; i++)
            {
                Exec(connection, tx,
                    "INSERT INTO Materials (Id, Name) VALUES (@id, @name)",
                    ("@id", i + 1),
                    ("@name", materials[i]));
            }

            var seed = new (int Id, string Name, int Type, int Material, int Sales, int Days)[]
            {
                (1001, "Олена Коваль",     2, 1, 3, 110),
                (1002, "Андрій Мельник",   3, 2, 2, 95),
                (1003, "Марія Шевченко",   1, 1, 5, 70),
                (1004, "Іван Бондар",      4, 3, 1, 40),
                (1005, "Софія Ткаченко",   2, 3, 4, 28),
                (1006, "Дмитро Кравець",   3, 4, 6, 17),
                (1007, "Анна Мороз",       1, 2, 2, 10),
                (1008, "Віктор Лисенко",   4, 1, 3, 5),
                (1009, "Катерина Руденко", 2, 2, 4, 2),
                (1010, "Максим Гончар",    1, 4, 1, 0)
            };

            var today = DateTime.Today;

            foreach (var c in seed)
            {
                Exec(connection, tx, @"
                    INSERT INTO Clients
                        (Id, FullName, BranchId, CreatedAt)
                    VALUES
                        (@id, @name, 1, @created)",
                    ("@id", c.Id),
                    ("@name", c.Name),
                    ("@created", today.AddDays(-c.Days).ToString("yyyy-MM-dd")));

                for (int n = 0; n < c.Sales; n++)
                {
                    Exec(connection, tx, @"
                        INSERT INTO Sales
                            (ClientId, JewelryTypeId, MaterialId, SaleDate, Price)
                        VALUES
                            (@client, @type, @material, @date, @price)",
                        ("@client", c.Id),
                        ("@type", c.Type),
                        ("@material", c.Material),
                        ("@date", today.AddDays(-(n * 7 + c.Id % 13)).ToString("yyyy-MM-dd")),
                        ("@price", 2500 + c.Type * 1500 + c.Material * 800));
                }
            }

            tx.Commit();
        }

        private static void SeedJewelry(SqliteConnection connection)
        {
            if (Count(connection, null, "Jewelry") > 0)
                return;

            var items = new (string Name, string Article, int Type, int Material,
                int Fineness, double Weight, string Stone, int Price,
                int Stock, string Description)[]
            {
                ("Каблучка «Аврора»", "J-001", 2, 1, 585, 3.2,
                    "Діамант 0,25 ct", 18500, 4,
                    "Витончена каблучка із золота з центральним діамантом у класичній закрепці. Ідеальний вибір для заручин."),

                ("Сережки «Перлина»", "J-002", 1, 1, 585, 4.1,
                    "Перли Akoya", 12400, 6,
                    "Сережки-пусети з натуральними перлами Akoya діаметром 7 мм. Поєднують класику та легкість на кожен день."),

                ("Браслет «Мілан»", "J-003", 3, 2, 925, 12.5,
                    "", 3200, 8,
                    "Срібний браслет плетіння «бісмарк» з надійним замком-карабіном та родієвим покриттям."),

                ("Підвіска «Серце»", "J-004", 4, 1, 585, 2.4,
                    "Фіаніт", 7600, 0,
                    "Підвіска у формі серця із золота, оздоблена фіанітом. Гарний подарунок до особливої дати."),

                ("Каблучка «Північна зірка»", "J-005", 2, 3, 950, 5.0,
                    "Сапфір 0,6 ct", 41000, 2,
                    "Каблучка з платини з насиченим синім сапфіром у центрі. Рідкісне поєднання благородного металу та каменю."),

                ("Сережки «Краплі роси»", "J-006", 1, 2, 925, 3.0,
                    "Кубічний цирконій", 2100, 10,
                    "Легкі срібні сережки-краплі з кубічним цирконієм, що переливається, як роса на світанку."),

                ("Браслет «Ліра»", "J-007", 3, 1, 585, 9.8,
                    "", 36800, 0,
                    "Масивний золотий браслет з фактурним плетінням. Підкреслює образ і в діловому, і у вечірньому стилі."),

                ("Підвіска «Місяць»", "J-008", 4, 2, 925, 3.6,
                    "Фіаніт", 1850, 7,
                    "Мінімалістична підвіска-півмісяць зі срібла з фіанітом. Легко поєднується з будь-яким образом."),

                ("Каблучка «Класика»", "J-009", 2, 4, 0, 4.2,
                    "", 950, 15,
                    "Гладка обручка з ювелірного сплаву із золотим покриттям. Бюджетний варіант на щодень."),

                ("Сережки «Королівські»", "J-010", 1, 3, 950, 6.0,
                    "Діаманти 0,4 ct", 58000, 1,
                    "Платинові сережки з двома діамантами огранки «круг». Ексклюзивна модель, в наявності одна пара."),

                ("Браслет «Ніч»", "J-011", 3, 4, 0, 14.0,
                    "Оніксові вставки", 1400, 9,
                    "Стильний браслет з оніксовими вставками та чорним родіюванням."),

                ("Підвіска «Крапля»", "J-012", 4, 3, 950, 3.1,
                    "Смарагд 0,3 ct", 47500, 3,
                    "Платинова підвіска з гранованим смарагдом у формі краплі.")
            };

            using var tx = connection.BeginTransaction();

            int id = 1;

            foreach (var j in items)
            {
                Exec(connection, tx, @"
                    INSERT INTO Jewelry
                        (Id, Name, Article, JewelryTypeId, MaterialId,
                         Fineness, Weight, Stone, Description, Price, Stock, ImageFile)
                    VALUES
                        (@id, @name, @article, @type, @material,
                         @fineness, @weight, @stone, @description, @price, @stock, @image)",
                    ("@id", id++),
                    ("@name", j.Name),
                    ("@article", j.Article),
                    ("@type", j.Type),
                    ("@material", j.Material),
                    ("@fineness", j.Fineness),
                    ("@weight", j.Weight),
                    ("@stone", j.Stone),
                    ("@description", j.Description),
                    ("@price", j.Price),
                    ("@stock", j.Stock),
                    ("@image", j.Article + ".jpg"));
            }

            tx.Commit();
        }

        private static void SeedHistory(SqliteConnection connection)
        {
            if (Count(connection, null, "Orders") > 0)
                return;

            var prices = new Dictionary<int, int>();

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Price FROM Jewelry";

                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                    prices[reader.GetInt32(0)] = reader.GetInt32(1);
            }

            if (prices.Count == 0)
                return;

            var rnd = new Random(7);
            var today = DateTime.Today;
            var ids = prices.Keys.ToList();

            using var tx = connection.BeginTransaction();

            for (int day = 99; day >= 0; day--)
            {
                int orders = day == 0 ? 4 : rnd.Next(0, 4);

                for (int n = 0; n < orders; n++)
                {
                    var created = today.AddDays(-day)
                        .AddHours(10)
                        .AddMinutes(rnd.Next(0, 570));

                    string method = rnd.Next(2) == 0 ? "Готівка" : "Картка";

                    var lines = ids
                        .OrderBy(_ => rnd.Next())
                        .Take(rnd.Next(1, 4))
                        .Select(id => (
                            Id: id,
                            Qty: prices[id] < 5000 ? rnd.Next(1, 3) : 1))
                        .ToList();

                    int total = lines.Sum(l => l.Qty * prices[l.Id]);

                    long orderId;

                    using (var cmd = connection.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = @"
                            INSERT INTO Orders
                                (BranchId, CreatedAt, PaymentMethod, Total)
                            VALUES
                                (1, @date, @method, @total);
                            SELECT last_insert_rowid();";

                        cmd.Parameters.AddWithValue(
                            "@date", created.ToString("yyyy-MM-dd HH:mm"));

                        cmd.Parameters.AddWithValue("@method", method);
                        cmd.Parameters.AddWithValue("@total", total);

                        orderId = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    foreach (var l in lines)
                    {
                        Exec(connection, tx, @"
                            INSERT INTO OrderItems
                                (OrderId, JewelryId, Quantity, Price)
                            VALUES
                                (@order, @jewelry, @qty, @price)",
                            ("@order", orderId),
                            ("@jewelry", l.Id),
                            ("@qty", l.Qty),
                            ("@price", prices[l.Id]));
                    }
                }
            }

            tx.Commit();
        }

        private static void SeedExtras(SqliteConnection connection)
        {
            var today = DateTime.Today;

            using var tx = connection.BeginTransaction();

            if (Count(connection, tx, "Deliveries") == 0)
            {
                var deliveries = new (int Days, string Doc,
                    (int Jewelry, int Qty)[] Lines)[]
                {
                    (85, "ПН-0101", new[] { (1, 5), (2, 6), (3, 10) }),
                    (60, "ПН-0108", new[] { (5, 3), (9, 20), (11, 10) }),
                    (33, "ПН-0115", new[] { (6, 12), (8, 8), (10, 2) }),
                    (18, "ПН-0121", new[] { (2, 4), (12, 3), (1, 2) }),
                    (9, "ПН-0127", new[] { (3, 6), (8, 5) }),
                    (3, "ПН-0131", new[] { (1, 2), (6, 4), (10, 1) })
                };

                int deliveryId = 1;

                foreach (var d in deliveries)
                {
                    string date = today.AddDays(-d.Days).ToString("yyyy-MM-dd");

                    Exec(connection, tx, @"
                        INSERT INTO Deliveries
                            (Id, DocNumber, DeliveryDate, Status, CompletedAt)
                        VALUES
                            (@id, @doc, @date, 'Завершена', @completed)",
                        ("@id", deliveryId),
                        ("@doc", d.Doc),
                        ("@date", date),
                        ("@completed", date + " 18:00"));

                    foreach (var line in d.Lines)
                    {
                        Exec(connection, tx, @"
                            INSERT INTO DeliveryItems
                                (DeliveryId, JewelryId, Quantity, ReceivedQty, Placed)
                            VALUES
                                (@d, @j, @q, @q, 1)",
                            ("@d", deliveryId),
                            ("@j", line.Jewelry),
                            ("@q", line.Qty));
                    }

                    deliveryId++;
                }

                InsertDemoDelivery(connection, tx);
            }

            // Repair orders are created by the estimate/payment workflow, not by demo seeding.

            if (Count(connection, tx, "MissingRequests") == 0)
            {
                Exec(connection, tx, @"
                    INSERT INTO MissingRequests
                        (Name, JewelryType, Material, Comment, CreatedAt)
                    VALUES
                        (@name, @type, @material, @comment, @date)",
                    ("@name", "Каблучка із сапфіром, розмір 17"),
                    ("@type", "Каблучки"),
                    ("@material", "Платина"),
                    ("@comment", "Запитувала покупчиня"),
                    ("@date", today.AddDays(-4).ToString("yyyy-MM-dd") + " 12:10"));

                Exec(connection, tx, @"
                    INSERT INTO MissingRequests
                        (Name, JewelryType, Material, Comment, CreatedAt)
                    VALUES
                        (@name, @type, @material, @comment, @date)",
                    ("@name", "Золотий ланцюжок 50 см"),
                    ("@type", "Підвіска"),
                    ("@material", "Золото"),
                    ("@comment", ""),
                    ("@date", today.AddDays(-1).ToString("yyyy-MM-dd") + " 16:40"));
            }

            tx.Commit();
        }

        private static void InsertDemoDelivery(SqliteConnection connection, SqliteTransaction? tx)
        {
            if (Count(connection, tx, "Deliveries WHERE DocNumber = 'ПН-0140'") > 0)
                return;

            long id = InsertAndGetId(connection, tx, @"
                INSERT INTO Deliveries (DocNumber, DeliveryDate, Status)
                VALUES (@doc, @date, @status)",
                ("@doc", "ПН-0140"),
                ("@date", DateTime.Today.ToString("yyyy-MM-dd")),
                ("@status", "Нова"));

            foreach (var (jewelryId, qty) in new[] { (4, 3), (7, 2), (12, 2) })
            {
                Exec(connection, tx, @"
                    INSERT INTO DeliveryItems (DeliveryId, JewelryId, Quantity)
                    VALUES (@d, @j, @q)",
                    ("@d", id),
                    ("@j", jewelryId),
                    ("@q", qty));
            }
        }

        private static int Count(
            SqliteConnection connection,
            SqliteTransaction? tx,
            string table)
        {
            using var command = connection.CreateCommand();

            command.Transaction = tx;
            command.CommandText = $"SELECT COUNT(*) FROM {table}";

            return Convert.ToInt32(command.ExecuteScalar());
        }

        private static long InsertAndGetId(
            SqliteConnection connection,
            SqliteTransaction? tx,
            string sql,
            params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();

            command.Transaction = tx;
            command.CommandText = sql + "; SELECT last_insert_rowid();";

            foreach (var (name, value) in parameters)
                command.Parameters.AddWithValue(name, value);

            return Convert.ToInt64(command.ExecuteScalar());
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
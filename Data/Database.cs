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

            // Seed sample business data only in a genuinely new database.
            // An imported or existing database must not receive invented customers or orders.
            bool newDatabase = Count(connection, null,
                "sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'") == 0;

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

            // Відокремлює демонстраційний статус поставки (що бачить адміністратор)
            // від факту фактичного застосування її до залишків/заявок (яке має статися лише раз).
            bool stockAppliedAdded = EnsureColumn(connection, "Deliveries", "StockApplied",
                "INTEGER NOT NULL DEFAULT 0");

            if (stockAppliedAdded)
            {
                // Усі поставки, які вже були завершені раніше (до появи цього поля),
                // фактично вже оприбутковані — позначаємо це заднім числом,
                // щоб повторний показ демо-поставки не задвоїв залишки.
                Exec(connection, null,
                    "UPDATE Deliveries SET StockApplied = 1 WHERE Status = 'Завершена'");
            }

            // Яка саме поставка закрила заявку на недостачу — потрібно, щоб при
            // повторному вході адміністратора демонстраційну поставку можна було
            // відкотити повністю (і заявку теж повернути назад).
            EnsureColumn(connection, "MissingRequests", "ClosedByDeliveryId", "INTEGER");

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

            if (newDatabase)
            {
                SeedBase(connection);
                SeedJewelry(connection);
            }

            ImportLegacyRingSizes(connection);
            SeedRingSizes(connection);

            if (newDatabase)
            {
                SeedHistory(connection);
                SeedExtras(connection);
            }

            if (deliveriesUpgraded)
            {
                Exec(connection, null, "UPDATE DeliveryItems SET Placed = 1");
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

            var seed = new (int Id, string Name, int Days, string Phone)[]
            {
                (1001, "Олена Коваль",     110, "380000000001"),
                (1002, "Андрій Мельник",    95, "380000000002"),
                (1003, "Марія Шевченко",    70, "380000000003"),
                (1004, "Іван Бондар",       40, "380000000004"),
                (1005, "Софія Ткаченко",    28, "380000000005"),
                (1006, "Дмитро Кравець",    17, "380000000006"),
                (1007, "Анна Мороз",        10, "380000000007"),
                (1008, "Віктор Лисенко",     5, "380000000008"),
                (1009, "Катерина Руденко",   2, ""),
                (1010, "Максим Гончар",      0, "")
            };

            // Fictional, non-dialable sample numbers, accepted by the application's
            // format validator. Never use a real person's contact information.
            var today = DateTime.Today;
            foreach (var client in seed)
            {
                Exec(connection, tx, @"
                    INSERT INTO Clients (Id, FullName, BranchId, CreatedAt, Phone, Email)
                    VALUES (@id, @name, 1, @created, @phone, '')",
                    ("@id", client.Id),
                    ("@name", client.Name),
                    ("@created", today.AddDays(-client.Days).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
                    ("@phone", client.Phone));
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

            var products = new Dictionary<int, int>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT Id, Price FROM Jewelry";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    products.Add(reader.GetInt32(0), reader.GetInt32(1));
                }
            }

            // A small curated purchase history. Each registered customer makes
            // one to three purchases on different days, one item per purchase.
            // Every product ID refers to an actual item from SeedJewelry.
            var customerSales = new (int ClientId, int DaysAgo, int ProductId)[]
            {
                (1001, 105, 1),
                (1001,  45, 8),
                (1001,   7, 2),
                (1002,  89, 2),
                (1002,  24, 4),
                (1003,  65, 3),
                (1003,  12, 6),
                (1004,  35, 4),
                (1004,   8, 11),
                (1005,  25, 5),
                (1006,  15, 6),
                (1006,   4, 9),
                (1007,   9, 7),
                (1008,   4, 8),
                (1009,   1, 9),
                (1010,   0, 10)
            };

            // Walk-in customers are not associated with registered customer cards.
            // These orders provide modest historical sales for period reports.
            var walkInSales = new (int DaysAgo, int ProductId)[]
            {
                (98, 3), (94, 6), (90, 8), (87, 9), (82, 2),
                (78, 4), (74, 11), (69, 3), (63, 6), (59, 1),
                (54, 8), (48, 9), (43, 3), (38, 6), (32, 12),
                (27, 8), (23, 11), (19, 9), (14, 2), (10, 3),
                (6, 6), (3, 8), (1, 9), (0, 3)
            };

            DateTime now = DateTime.Now;
            DateTime today = now.Date;
            using var tx = connection.BeginTransaction();

            foreach (var sale in customerSales)
            {
                DateTime created = today.AddDays(-sale.DaysAgo).AddHours(12);
                if (created > now)
                    created = now;

                string method = sale.ClientId % 3 == 0 ? "Готівка" : "Картка";
                InsertSeedOrder(connection, tx, sale.ClientId, created, method,
                    new[] { (Id: sale.ProductId, Quantity: 1, Price: products[sale.ProductId]) });
            }

            foreach (var sale in walkInSales)
            {
                DateTime created = today.AddDays(-sale.DaysAgo).AddHours(15);
                if (created > now)
                    created = now;

                string method = sale.DaysAgo % 2 == 0 ? "Картка" : "Готівка";
                InsertSeedOrder(connection, tx, null, created, method,
                    new[] { (Id: sale.ProductId, Quantity: 1, Price: products[sale.ProductId]) });
            }

            // The seeded stock is the current stock snapshot after these historical sales.
            tx.Commit();
        }

        private static void InsertSeedOrder(SqliteConnection connection, SqliteTransaction tx,
            int? clientId, DateTime created, string method,
            IEnumerable<(int Id, int Quantity, int Price)> lines)
        {
            var items = lines.ToList();
            int total = items.Sum(item => item.Quantity * item.Price);
            long orderId = InsertAndGetId(connection, tx, @"
                INSERT INTO Orders (BranchId, CreatedAt, PaymentMethod, Total, ClientId)
                VALUES (1, @date, @method, @total, @client)",
                ("@date", created.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)),
                ("@method", method),
                ("@total", total),
                ("@client", clientId.HasValue ? (object)clientId.Value : DBNull.Value));

            foreach (var item in items)
            {
                Exec(connection, tx, @"
                    INSERT INTO OrderItems (OrderId, JewelryId, Quantity, Price)
                    VALUES (@order, @jewelry, @qty, @price)",
                    ("@order", orderId),
                    ("@jewelry", item.Id),
                    ("@qty", item.Quantity),
                    ("@price", item.Price));
            }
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
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Все отчёты: SQL-запросы и формирование данных
    public static class ReportService
    {
        public static readonly string[] PeriodNames =
        {
            "Сьогодні",
            "Тиждень (7 днів)",
            "Місяць (30 днів)",
            "Квартал (90 днів)",
            "Весь час",
            "Обрати дати"
        };

        public static List<ReportDefinition> All { get; } = new()
        {
            new ReportDefinition("sales", "Продажі", "Продажі за період",
                "Що і скільки продано за період. Можна вибрати конкретний виріб, метал і пробу.",
                true, 2,
                new List<ReportFilter>
                {
                    new ReportFilter("Виріб", JewelryOptions),
                    new ReportFilter("Метал", MaterialOptions),
                    new ReportFilter("Проба", FinenessOptions)
                },
                BuildSales),

            new ReportDefinition("zreport", "Продажі", "Z-звіт за день",
                "Підсумок робочого дня для закриття зміни: чеки, готівка, картка, разом.",
                false, 0, new List<ReportFilter>(), BuildZReport),

            new ReportDefinition("customers", "Покупці", "Покупці",
                "Усі покупці або лише нові за обраний період.",
                true, 2,
                new List<ReportFilter>
                {
                    new ReportFilter("Показати", () =>
                        new List<string> { "Усі покупці", "Лише нові за період" })
                },
                BuildCustomers),

            new ReportDefinition("stock", "Склад і поставки", "Наявність товарів",
                "Скільки і яких виробів зараз у магазині.",
                false, 0,
                new List<ReportFilter>
                {
                    new ReportFilter("Тип прикраси", TypeOptions),
                    new ReportFilter("Наявність", () => new List<string>
                    {
                        "Усі", "В наявності", "Немає в наявності",
                        "Закінчується (≤ 2 шт.)"
                    })
                },
                BuildStock),

            new ReportDefinition("deliveries", "Склад і поставки", "Поставки",
                "Накладні від генерального менеджера.",
                true, 2,
                new List<ReportFilter>
                {
                    new ReportFilter("Накладна", DeliveryOptions)
                },
                BuildDeliveries),

            new ReportDefinition("missing", "Склад і поставки", "Заявки менеджеру",
                "Заявки про відсутні прикраси.",
                true, 4, new List<ReportFilter>(), BuildMissing),

            new ReportDefinition("repairs", "Ремонт", "Ремонт виробів",
                "Які вироби прийнято в ремонт і від яких покупців.",
                true, 4,
                new List<ReportFilter>
                {
                    new ReportFilter("Статус", () => new List<string>
                    {
                        "Усі статуси", "Прийнято", "В роботі", "Готово", "Видано"
                    })
                },
                BuildRepairs),

            new ReportDefinition("repairs_completed", "Ремонт", "Виконані ремонти",
                "Кількість ремонтів, завершених майстром за обраний період.",
                true, 2, new List<ReportFilter>(), BuildRepairsCompletedMaster),

            new ReportDefinition("repairs_overdue", "Ремонт", "Прострочені ремонти",
                "Ремонти, у яких минув плановий термін готовності, а статус ще не «Готово».",
                true, 2, new List<ReportFilter>(), BuildRepairsOverdueMaster),

            new ReportDefinition("repairs_new", "Ремонт", "Нові заявки на ремонт",
                "Кількість заявок на ремонт, що надійшли за обраний період.",
                true, 2, new List<ReportFilter>(), BuildRepairsNewMaster),

            new ReportDefinition("worktime", "Робочий час", "Робочий час і зарплата",
                "Ваші відпрацьовані зміни, години та орієнтовна зарплата.",
                true, 2, new List<ReportFilter>(), BuildWorkTime)
        };

        // =====================================================
        // ПЕРИОДЫ
        // =====================================================

        public static (DateTime From, DateTime To, string Text) ResolvePeriod(
            int index, DateTime customFrom, DateTime customTo)
        {
            var today = DateTime.Today;

            switch (index)
            {
                case 0:
                    return (today, today,
                        $"Сьогодні ({today:dd.MM.yyyy})");

                case 1:
                    return (today.AddDays(-6), today,
                        $"Тиждень ({today.AddDays(-6):dd.MM} – {today:dd.MM.yyyy})");

                case 2:
                    return (today.AddDays(-29), today,
                        $"Місяць ({today.AddDays(-29):dd.MM} – {today:dd.MM.yyyy})");

                case 3:
                    return (today.AddDays(-89), today,
                        $"Квартал ({today.AddDays(-89):dd.MM} – {today:dd.MM.yyyy})");

                case 4:
                    return (new DateTime(2000, 1, 1), today, "Весь час");

                default:
                    var a = customFrom.Date;
                    var b = customTo.Date;

                    if (a > b)
                        (a, b) = (b, a);

                    return (a, b, $"{a:dd.MM.yyyy} – {b:dd.MM.yyyy}");
            }
        }

        // =====================================================
        // СТАТИСТИКА ГЛАВНОЙ
        // =====================================================

        public static (int Catalog, int SoldMonth, int DeliveredWeek, int Clients)
            GetHomeStats()
        {
            var today = DateTime.Today;

            int catalog = Scalar("SELECT COUNT(*) FROM Jewelry");

            int sold = Scalar(@"
                SELECT COALESCE(SUM(oi.Quantity), 0)
                FROM OrderItems oi
                JOIN Orders o ON o.Id = oi.OrderId
                WHERE substr(o.CreatedAt, 1, 10) BETWEEN @from AND @to",
                ("@from", D(today.AddDays(-29))),
                ("@to", D(today)));

            int delivered = Delivered(today.AddDays(-6), today);
            int clients = Scalar("SELECT COUNT(*) FROM Clients");

            return (catalog, sold, delivered, clients);
        }

        // =====================================================
        // ОПЦИИ ФИЛЬТРОВ
        // =====================================================

        private static List<string> JewelryOptions()
        {
            var list = new List<string> { "Усі вироби" };

            foreach (var j in JewelryRepository.GetJewelry(null, null, null))
                list.Add($"{j.Article} — {j.Name}");

            return list;
        }

        private static List<string> MaterialOptions() =>
            new List<string> { "Усі матеріали" }
                .Concat(ClientRepository.GetMaterials()).ToList();

        private static List<string> FinenessOptions() =>
            new List<string> { "Усі проби", "585", "925", "950" };

        private static List<string> TypeOptions() =>
            new List<string> { "Усі типи" }
                .Concat(ClientRepository.GetJewelryTypes()).ToList();

        private static List<string> DeliveryOptions()
        {
            var list = new List<string> { "Усі накладні" };

            var rows = Select(@"
                SELECT DISTINCT DocNumber
                FROM Deliveries
                WHERE DocNumber IS NOT NULL
                  AND DocNumber <> ''
                ORDER BY DocNumber DESC");

            foreach (var row in rows)
            {
                string number = S(row[0]);

                if (!string.IsNullOrWhiteSpace(number))
                    list.Add(number);
            }

            return list;
        }

        private static string FilterValue(ReportQuery q, int index)
        {
            if (q.Values == null || index < 0 || index >= q.Values.Count)
                return "";

            return q.Values[index] ?? "";
        }

        private static int FilterIndex(ReportQuery q, int index)
        {
            if (q.Indexes == null || index < 0 || index >= q.Indexes.Count)
                return 0;

            return q.Indexes[index];
        }

        // =====================================================
        // ПРОДАЖИ
        // =====================================================

        private const string SalesFrom = @"
            FROM OrderItems oi
            JOIN Orders o ON o.Id = oi.OrderId
            JOIN Jewelry j ON j.Id = oi.JewelryId
            JOIN Materials m ON m.Id = j.MaterialId";

        private const string PeriodWhere =
            "substr(o.CreatedAt, 1, 10) BETWEEN @from AND @to";

        private const string SalesWhere = PeriodWhere + @"
            AND (@article IS NULL OR j.Article = @article)
            AND (@material IS NULL OR m.Name = @material)
            AND (@fineness IS NULL OR j.Fineness = @fineness)";

        private static ReportData BuildSales(ReportQuery q)
        {
            string? article = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0).Split(' ')[0]
                : null;

            string? material = FilterIndex(q, 1) > 0
                ? FilterValue(q, 1)
                : null;

            object? fineness = null;

            if (FilterIndex(q, 2) > 0 &&
                int.TryParse(FilterValue(q, 2), out int parsedFineness))
            {
                fineness = parsedFineness;
            }

            var ps = new (string, object?)[]
            {
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@article", article),
                ("@material", material),
                ("@fineness", fineness)
            };

            var rows = Select($@"
                SELECT j.Article, j.Name, m.Name, j.Fineness,
                       SUM(oi.Quantity), SUM(oi.Quantity * oi.Price)
                {SalesFrom}
                WHERE {SalesWhere}
                GROUP BY j.Id
                ORDER BY SUM(oi.Quantity * oi.Price) DESC", ps);

            int receipts = Scalar(
                $"SELECT COUNT(DISTINCT o.Id) {SalesFrom} WHERE {SalesWhere}", ps);

            var data = new ReportData
            {
                Title = "Продажі за період",
                Subtitle =
                    $"Період: {q.PeriodText} | " +
                    $"Виріб: {FilterValue(q, 0)} | " +
                    $"Метал: {FilterValue(q, 1)} | " +
                    $"Проба: {FilterValue(q, 2)}"
            };

            data.AddColumn("Артикул", 1.1f);
            data.AddColumn("Виріб", 3f);
            data.AddColumn("Метал, проба", 1.8f);
            data.AddColumn("К-сть", 0.8f, true);
            data.AddColumn("Виручка, грн", 1.5f, true);

            int quantity = 0;
            int revenue = 0;

            foreach (var r in rows)
            {
                int count = I(r[4]);
                int sum = I(r[5]);

                quantity += count;
                revenue += sum;

                data.Rows.Add(new[]
                {
                    S(r[0]), S(r[1]), Metal(S(r[2]), I(r[3])),
                    count.ToString(), N(sum)
                });
            }

            data.Summary.Add(("Продано виробів", $"{quantity} шт."));
            data.Summary.Add(("Виручка", $"{N(revenue)} грн"));
            data.Summary.Add(("Чеків", receipts.ToString()));

            if (receipts > 0)
                data.Summary.Add(("Середній чек", $"{N(revenue / receipts)} грн"));

            return data;
        }

        private static ReportData BuildZReport(ReportQuery q)
        {
            var today = DateTime.Today;

            var receipts = Select(@"
                SELECT o.Id, substr(o.CreatedAt, 12, 5),
                       o.PaymentMethod, o.Total
                FROM Orders o
                WHERE substr(o.CreatedAt, 1, 10) = @d
                ORDER BY o.CreatedAt",
                ("@d", D(today)));

            int items = Scalar(@"
                SELECT COALESCE(SUM(oi.Quantity), 0)
                FROM OrderItems oi
                JOIN Orders o ON o.Id = oi.OrderId
                WHERE substr(o.CreatedAt, 1, 10) = @d",
                ("@d", D(today)));

            int total = receipts.Sum(r => I(r[3]));
            int cash = receipts.Where(r => S(r[2]) == "Готівка").Sum(r => I(r[3]));
            int card = receipts.Where(r => S(r[2]) == "Картка").Sum(r => I(r[3]));

            var data = new ReportData
            {
                Title = "Z-ЗВІТ (закриття зміни)",
                Subtitle = $"Дата: {today:dd.MM.yyyy} Сформовано: {DateTime.Now:HH:mm}",
                ReceiptStyle = true,
                Note = "Службовий звіт закриття зміни. Не є фіскальним документом РРО."
            };

            data.AddColumn("№ чека", 1.2f);
            data.AddColumn("Час", 1f);
            data.AddColumn("Оплата", 1.2f);
            data.AddColumn("Сума, грн", 1.3f, true);

            foreach (var r in receipts)
            {
                data.Rows.Add(new[]
                {
                    I(r[0]).ToString("D6"), S(r[1]), S(r[2]), N(I(r[3]))
                });
            }

            data.Summary.Add(("Чеків за зміну", receipts.Count.ToString()));
            data.Summary.Add(("Продано виробів", $"{items} шт."));
            data.Summary.Add(("Готівка", $"{N(cash)} грн"));
            data.Summary.Add(("Картка", $"{N(card)} грн"));
            data.Summary.Add(("РАЗОМ ЗА ЗМІНУ", $"{N(total)} грн"));

            return data;
        }

        // =====================================================
        // ПОКУПАТЕЛИ
        // =====================================================

        private static bool schemaChecked;

        private static void EnsureSchema()
        {
            if (schemaChecked)
                return;

            using var connection = Database.OpenConnection();

            bool hasCreatedAt = false;

            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(Clients)";

                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    if (string.Equals(reader.GetString(1), "CreatedAt",
                        StringComparison.OrdinalIgnoreCase))
                        hasCreatedAt = true;
                }
            }

            if (!hasCreatedAt)
            {
                using var alter = connection.CreateCommand();

                alter.CommandText = @"
                    ALTER TABLE Clients ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT '2000-01-01';
                    UPDATE Clients SET CreatedAt = date('now', '-' || (Id % 90) || ' days');";

                alter.ExecuteNonQuery();
            }

            schemaChecked = true;
        }

        private static ReportData BuildCustomers(ReportQuery q)
        {
            EnsureSchema();

            bool onlyNew = FilterIndex(q, 0) == 1;

            string from = D(q.From);
            string to = D(q.To);

            var rows = Select(@"
                SELECT c.Id, c.FullName, c.CreatedAt,
                       (SELECT COUNT(*) FROM Sales s WHERE s.ClientId = c.Id) +
                       (SELECT COUNT(*) FROM Orders o JOIN OrderItems oi ON oi.OrderId = o.Id
                        WHERE o.ClientId = c.Id)
                FROM Clients c
                ORDER BY c.CreatedAt DESC");

            var data = new ReportData
            {
                Title = onlyNew ? "Нові покупці за період" : "Усі покупці",
                Subtitle = $"Період для нових покупців: {q.PeriodText} | Показано: {FilterValue(q, 0)}"
            };

            data.AddColumn("ID", 0.8f);
            data.AddColumn("Покупець", 3f);
            data.AddColumn("Дата реєстрації", 1.6f);
            data.AddColumn("Покупок", 1f, true);
            data.AddColumn("Статус", 1.2f);

            int newCount = 0;

            foreach (var r in rows)
            {
                string created = S(r[2]);

                bool isNew =
                    string.CompareOrdinal(created, from) >= 0 &&
                    string.CompareOrdinal(created, to) <= 0;

                if (isNew)
                    newCount++;

                if (onlyNew && !isNew)
                    continue;

                data.Rows.Add(new[]
                {
                    S(r[0]), S(r[1]), Dt(created), I(r[3]).ToString(),
                    isNew ? "Новий" : "—"
                });
            }

            data.Summary.Add(("Усього покупців", rows.Count.ToString()));
            data.Summary.Add(("Нових за період", newCount.ToString()));
            data.Summary.Add(("Показано у звіті", data.Rows.Count.ToString()));

            return data;
        }

        // =====================================================
        // СКЛАД
        // =====================================================

        private static ReportData BuildStock(ReportQuery q)
        {
            string? type = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0)
                : null;

            int status = FilterIndex(q, 1);

            var rows = Select(@"
                SELECT
                    j.Id,
                    j.Article,
                    j.Name,
                    jt.Name,
                    m.Name,
                    j.Fineness,
                    j.Weight,
                    j.Price,
                    j.Stock
                FROM Jewelry j
                JOIN JewelryTypes jt
                    ON jt.Id = j.JewelryTypeId
                JOIN Materials m
                    ON m.Id = j.MaterialId
                WHERE (@type IS NULL OR jt.Name = @type)
                  AND (
                       @status = 0
                       OR (@status = 1 AND j.Stock > 0)
                       OR (@status = 2 AND j.Stock = 0)
                       OR (@status = 3 AND j.Stock BETWEEN 1 AND 2)
                  )
                ORDER BY j.Stock, j.Name",
                ("@type", type),
                ("@status", status));

            // Все доступные размеры колец берём из таблицы JewelryRingSizes
            var ringSizesByJewelryId = new Dictionary<int, List<double>>();

            var sizeRows = Select(@"
                SELECT JewelryId, RingSize
                FROM JewelryRingSizes
                WHERE RingSize > 0
                ORDER BY RingSize");

            foreach (var sr in sizeRows)
            {
                int jewelryId = I(sr[0]);
                double size = Convert.ToDouble(sr[1], CultureInfo.InvariantCulture);

                if (!ringSizesByJewelryId.TryGetValue(jewelryId, out var list))
                {
                    list = new List<double>();
                    ringSizesByJewelryId[jewelryId] = list;
                }

                if (!list.Contains(size))
                    list.Add(size);
            }

            var data = new ReportData
            {
                Title = "Наявність товарів у магазині",
                Subtitle =
                    $"Станом на {DateTime.Now:dd.MM.yyyy HH:mm} | " +
                    $"Тип: {FilterValue(q, 0)} | " +
                    $"Наявність: {FilterValue(q, 1)}"
            };

            data.AddColumn("Артикул", 1f);
            data.AddColumn("Виріб", 2.8f);
            data.AddColumn("Тип", 1.2f);
            data.AddColumn("Метал, проба", 1.5f);
            data.AddColumn("Вага, г", 0.8f, true);
            data.AddColumn("Розмір кільця", 1.5f);
            data.AddColumn("Ціна, грн", 1f, true);
            data.AddColumn("К-сть", 0.7f, true);
            data.AddColumn("Вартість, грн", 1.2f, true);

            int units = 0;
            int value = 0;
            int missing = 0;

            foreach (var r in rows)
            {
                int jewelryId = I(r[0]);
                string typeName = S(r[3]);
                int price = I(r[7]);
                int stock = I(r[8]);

                string ringSize = "—";

                if (typeName == "Каблучки" && stock > 0 &&
                    ringSizesByJewelryId.TryGetValue(jewelryId, out var sizes) &&
                    sizes.Count > 0)
                {
                    ringSize = string.Join(", ", sizes.Select(FormatReportRingSize));
                }

                units += stock;
                value += price * stock;

                if (stock == 0)
                    missing++;

                data.Rows.Add(new[]
                {
                    S(r[1]),
                    S(r[2]),
                    typeName,
                    Metal(S(r[4]), I(r[5])),
                    Convert.ToDouble(
                        r[6],
                        CultureInfo.InvariantCulture
                    ).ToString(
                        "0.0",
                        CultureInfo.InvariantCulture),
                    ringSize,
                    N(price),
                    stock.ToString(),
                    N(price * stock)
                });
            }

            data.Summary.Add(("Позицій у звіті", rows.Count.ToString()));
            data.Summary.Add(("Усього одиниць у магазині", $"{units} шт."));
            data.Summary.Add(("Вартість залишків", $"{N(value)} грн"));
            data.Summary.Add(("Немає в наявності", $"{missing} поз."));

            return data;
        }

        // =====================================================
        // ПОСТАВКИ
        // =====================================================

        private static ReportData BuildDeliveries(ReportQuery q)
        {
            string? docNumber = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0)
                : null;

            var rows = Select(@"
                SELECT d.DeliveryDate, d.DocNumber,
                       j.Article, j.Name, di.Quantity
                FROM DeliveryItems di
                JOIN Deliveries d ON d.Id = di.DeliveryId
                JOIN Jewelry j ON j.Id = di.JewelryId
                WHERE date(d.DeliveryDate) BETWEEN @from AND @to
                  AND (@docNumber IS NULL OR d.DocNumber = @docNumber)
                ORDER BY d.DeliveryDate DESC, d.DocNumber, j.Name",
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@docNumber", docNumber));

            var data = new ReportData
            {
                Title = "Поставки (накладні від генерального менеджера)",
                Subtitle = $"Період: {q.PeriodText} | Накладна: {FilterValue(q, 0)}",
                Note = "У звіті відображаються вироби, зазначені в накладних."
            };

            data.AddColumn("Дата", 1.2f);
            data.AddColumn("№ накладної", 1.3f);
            data.AddColumn("Артикул", 1f);
            data.AddColumn("Виріб", 3f);
            data.AddColumn("К-сть", 0.8f, true);

            int quantity = 0;
            var documents = new HashSet<string>();

            foreach (var r in rows)
            {
                int count = I(r[4]);
                quantity += count;
                documents.Add(S(r[1]));

                data.Rows.Add(new[]
                {
                    Dt(S(r[0])),
                    S(r[1]),
                    S(r[2]),
                    S(r[3]),
                    count.ToString()
                });
            }

            var today = DateTime.Today;

            data.Summary.Add(("Накладних за період", documents.Count.ToString()));
            data.Summary.Add(("Виробів у накладних", $"{quantity} шт."));
            data.Summary.Add(("За сьогодні", $"{Delivered(today, today)} шт."));
            data.Summary.Add(("За тиждень", $"{Delivered(today.AddDays(-6), today)} шт."));
            data.Summary.Add(("За місяць", $"{Delivered(today.AddDays(-29), today)} шт."));

            return data;
        }

        // =====================================================
        // ЗАЯВКИ
        // =====================================================

        private static ReportData BuildMissing(ReportQuery q)
        {
            var rows = Select(@"
                SELECT CreatedAt, Name, JewelryType,
                       Material, Comment, IsProcessed
                FROM MissingRequests
                WHERE substr(CreatedAt, 1, 10) BETWEEN @from AND @to
                ORDER BY CreatedAt DESC",
                ("@from", D(q.From)), ("@to", D(q.To)));

            var data = new ReportData
            {
                Title = "Заявки генеральному менеджеру (відсутні прикраси)",
                Subtitle = $"Період: {q.PeriodText}"
            };

            data.AddColumn("Дата", 1.4f);
            data.AddColumn("Назва / опис", 3f);
            data.AddColumn("Тип", 1.2f);
            data.AddColumn("Матеріал", 1.2f);
            data.AddColumn("Коментар", 2.2f);
            data.AddColumn("Статус", 1.1f);

            foreach (var r in rows)
            {
                string created = S(r[0]);
                string time = created.Length >= 16 ? created.Substring(11, 5) : "";

                data.Rows.Add(new[]
                {
                    Dt(created) + (time.Length > 0 ? " " + time : ""),
                    S(r[1]),
                    string.IsNullOrWhiteSpace(S(r[2])) ? "—" : S(r[2]),
                    string.IsNullOrWhiteSpace(S(r[3])) ? "—" : S(r[3]),
                    string.IsNullOrWhiteSpace(S(r[4])) ? "—" : S(r[4]),
                    I(r[5]) == 1 ? "Опрацьована" : "Нова"
                });
            }

            data.Summary.Add(("Заявок за період", rows.Count.ToString()));
            data.Summary.Add(("Нових (не опрацьовано)", rows.Count(r => I(r[5]) == 0).ToString()));

            return data;
        }

        // =====================================================
        // РЕМОНТ (старий відомчий звіт за Status/ClientId)
        // =====================================================

        private static ReportData BuildRepairs(ReportQuery q)
        {
            string? status = FilterIndex(q, 0) > 0 ? FilterValue(q, 0) : null;

            var rows = Select(@"
                SELECT r.Id, r.ReceivedDate, c.FullName,
                       r.JewelryName, r.Problem, r.Status, r.Cost
                FROM Repairs r
                JOIN Clients c ON c.Id = r.ClientId
                WHERE r.ReceivedDate BETWEEN @from AND @to
                  AND (@status IS NULL OR r.Status = @status)
                ORDER BY r.ReceivedDate DESC",
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@status", status));

            var data = new ReportData
            {
                Title = "Ремонт виробів",
                Subtitle = $"Період прийому: {q.PeriodText} | Статус: {FilterValue(q, 0)}"
            };

            data.AddColumn("№", 0.5f);
            data.AddColumn("Прийнято", 1.2f);
            data.AddColumn("Покупець", 2f);
            data.AddColumn("Виріб", 2.2f);
            data.AddColumn("Проблема", 2.2f);
            data.AddColumn("Статус", 1.1f);
            data.AddColumn("Вартість, грн", 1.2f, true);

            int cost = 0;

            foreach (var r in rows)
            {
                cost += I(r[6]);

                data.Rows.Add(new[]
                {
                    I(r[0]).ToString(), Dt(S(r[1])), S(r[2]), S(r[3]),
                    S(r[4]), S(r[5]), I(r[6]) > 0 ? N(I(r[6])) : "—"
                });
            }

            data.Summary.Add(("Виробів у звіті", rows.Count.ToString()));
            data.Summary.Add(("Очікують або в роботі",
                rows.Count(r => S(r[5]) == "Прийнято" || S(r[5]) == "В роботі").ToString()));
            data.Summary.Add(("Готові до видачі",
                rows.Count(r => S(r[5]) == "Готово").ToString()));
            data.Summary.Add(("Вартість ремонту", $"{N(cost)} грн"));

            return data;
        }

        // =====================================================
        // РЕМОНТ (реальний воркфлоу майстра: MasterRepository)
        // =====================================================

        // Той самий критерій видимості заявок, що і в MasterRepository:
        // "своя" заявка або ще нічия (без призначеного майстра).
        private const string RepairOwner =
            "COALESCE(AssignedMasterId,(SELECT MasterId FROM RepairEstimates e WHERE e.RepairId=Repairs.Id))";

        private const string RepairScope =
            "(" + RepairOwner + " = @user OR " + RepairOwner + " IS NULL)";

        private const string RepairActiveWhere =
            "Status <> 'Скасовано' AND PaymentStatus = 'Оплачено' AND " + RepairScope;

        private static ReportData BuildRepairsCompletedMaster(ReportQuery q)
        {
            var ps = new (string, object?)[]
            {
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@user", CurrentSession.UserId)
            };

            var rows = Select($@"
                SELECT Id,
                       COALESCE((SELECT FullName FROM Clients c WHERE c.Id = Repairs.ClientId), ''),
                       JewelryName, COALESCE(ItemType, ''), ReceivedDate, MasterCompletedAt
                FROM Repairs
                WHERE MasterStatus = 'Готово'
                  AND MasterCompletedAt IS NOT NULL
                  AND substr(MasterCompletedAt, 1, 10) BETWEEN @from AND @to
                  AND {RepairActiveWhere}
                ORDER BY MasterCompletedAt DESC", ps);

            var data = new ReportData
            {
                Title = "Виконані ремонти",
                Subtitle = $"Період завершення ремонту: {q.PeriodText}"
            };

            data.AddColumn("№", 0.6f);
            data.AddColumn("Клієнт", 2.2f);
            data.AddColumn("Виріб", 2.4f);
            data.AddColumn("Тип", 1.2f);
            data.AddColumn("Прийнято", 1.3f);
            data.AddColumn("Завершено", 1.3f);
            data.AddColumn("Термін, дн.", 1.1f, true);

            int totalDays = 0;
            int counted = 0;

            foreach (var r in rows)
            {
                string received = S(r[4]);
                string completed = S(r[5]);
                string term = "—";

                if (TryStamp(received, out DateTime rd) && TryStamp(completed, out DateTime cd))
                {
                    int days = Math.Max(0, (cd.Date - rd.Date).Days);
                    term = days.ToString();
                    totalDays += days;
                    counted++;
                }

                data.Rows.Add(new[]
                {
                    I(r[0]).ToString(), S(r[1]), S(r[2]), S(r[3]),
                    Dt(received), Dt(completed), term
                });
            }

            data.Summary.Add(("Виконано ремонтів", rows.Count.ToString()));

            if (counted > 0)
                data.Summary.Add(("Середній термін виконання, дн.", (totalDays / counted).ToString()));

            return data;
        }

        private static ReportData BuildRepairsOverdueMaster(ReportQuery q)
        {
            var ps = new (string, object?)[]
            {
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@today", D(DateTime.Today)),
                ("@user", CurrentSession.UserId)
            };

            var rows = Select($@"
                SELECT Id,
                       COALESCE((SELECT FullName FROM Clients c WHERE c.Id = Repairs.ClientId), ''),
                       JewelryName, COALESCE(ItemType, ''), ReceivedDate, EstimatedReadyAt, MasterStatus
                FROM Repairs
                WHERE MasterStatus <> 'Готово'
                  AND EstimatedReadyAt IS NOT NULL AND EstimatedReadyAt <> ''
                  AND substr(EstimatedReadyAt, 1, 10) < @today
                  AND substr(EstimatedReadyAt, 1, 10) BETWEEN @from AND @to
                  AND {RepairActiveWhere}
                ORDER BY EstimatedReadyAt", ps);

            var data = new ReportData
            {
                Title = "Прострочені ремонти",
                Subtitle = $"Плановий термін готовності у періоді: {q.PeriodText}",
                Note = "Прострочений — якщо плановий термін готовності вже минув, а ремонт ще не позначено «Готово»."
            };

            data.AddColumn("№", 0.6f);
            data.AddColumn("Клієнт", 2f);
            data.AddColumn("Виріб", 2.2f);
            data.AddColumn("Тип", 1.2f);
            data.AddColumn("Прийнято", 1.2f);
            data.AddColumn("Планова дата", 1.3f);
            data.AddColumn("Прострочення, дн.", 1.4f, true);
            data.AddColumn("Статус", 1.3f);

            int totalOverdueDays = 0;

            foreach (var r in rows)
            {
                string due = S(r[5]);
                int overdueDays = 0;

                if (TryStamp(due, out DateTime dueDate))
                    overdueDays = Math.Max(0, (DateTime.Today - dueDate.Date).Days);

                totalOverdueDays += overdueDays;

                data.Rows.Add(new[]
                {
                    I(r[0]).ToString(), S(r[1]), S(r[2]), S(r[3]),
                    Dt(S(r[4])), Dt(due), overdueDays.ToString(), S(r[6])
                });
            }

            data.Summary.Add(("Прострочених ремонтів", rows.Count.ToString()));

            if (rows.Count > 0)
                data.Summary.Add(("Середнє прострочення, дн.", (totalOverdueDays / rows.Count).ToString()));

            return data;
        }

        private static ReportData BuildRepairsNewMaster(ReportQuery q)
        {
            var ps = new (string, object?)[]
            {
                ("@from", D(q.From)),
                ("@to", D(q.To)),
                ("@user", CurrentSession.UserId)
            };

            var rows = Select($@"
                SELECT Id,
                       COALESCE((SELECT FullName FROM Clients c WHERE c.Id = Repairs.ClientId), ''),
                       JewelryName, COALESCE(ItemType, ''), ReceivedDate, MasterStatus
                FROM Repairs
                WHERE substr(ReceivedDate, 1, 10) BETWEEN @from AND @to
                  AND {RepairActiveWhere}
                ORDER BY ReceivedDate DESC", ps);

            var data = new ReportData
            {
                Title = "Нові заявки на ремонт",
                Subtitle = $"Період надходження: {q.PeriodText}"
            };

            data.AddColumn("№", 0.6f);
            data.AddColumn("Клієнт", 2.2f);
            data.AddColumn("Виріб", 2.4f);
            data.AddColumn("Тип", 1.3f);
            data.AddColumn("Прийнято", 1.4f);
            data.AddColumn("Поточний статус", 1.5f);

            foreach (var r in rows)
            {
                data.Rows.Add(new[]
                {
                    I(r[0]).ToString(), S(r[1]), S(r[2]), S(r[3]), Dt(S(r[4])), S(r[5])
                });
            }

            data.Summary.Add(("Заявок за період", rows.Count.ToString()));

            return data;
        }

        // =====================================================
        // РАБОЧЕЕ ВРЕМЯ
        // =====================================================

        private const int ShiftRate = 1500;
        private const int MinShiftMinutes = 60;

        private sealed class WorkDay
        {
            public DateTime Date;
            public DateTime First;
            public DateTime Last;
            public TimeSpan Total;

            public bool IsShift => Total.TotalMinutes >= MinShiftMinutes;
        }

        private static List<WorkDay> LoadWorkDays(DateTime from, DateTime to)
        {
            var rows = Select(@"
                SELECT Id, StartedAt, COALESCE(EndedAt, LastSeen),
                       (EndedAt IS NULL), @active
                FROM WorkShifts
                WHERE UserId = @user AND date(StartedAt) <= @to
                    AND (date(COALESCE(EndedAt, LastSeen)) >= @from OR Id = @active)
                ORDER BY StartedAt",
                ("@from", D(from)), ("@to", D(to)),
                ("@user", CurrentSession.UserId), ("@active", ShiftTracker.ActiveShiftId));

            var days = new Dictionary<DateTime, WorkDay>();

            foreach (var r in rows)
            {
                if (!TryStamp(S(r[1]), out DateTime start) ||
                    !TryStamp(S(r[2]), out DateTime end))
                    continue;

                bool running = I(r[3]) == 1 && Convert.ToInt64(r[0]) == Convert.ToInt64(r[4]);

                if (running)
                    end = DateTime.Now;

                if (end < start)
                    end = start;

                DateTime rangeStart = from.Date;
                DateTime rangeEnd = to.Date.AddDays(1);
                DateTime cursor = start > rangeStart ? start : rangeStart;
                DateTime limit = end < rangeEnd ? end : rangeEnd;

                while (cursor < limit)
                {
                    DateTime key = cursor.Date;
                    DateTime nextDay = key.AddDays(1);
                    DateTime partEnd = limit < nextDay ? limit : nextDay;
                    if (!days.TryGetValue(key, out var day))
                    {
                        day = new WorkDay { Date = key, First = cursor, Last = partEnd };
                        days[key] = day;
                    }
                    day.Total += partEnd - cursor;
                    if (cursor < day.First) day.First = cursor;
                    if (partEnd > day.Last) day.Last = partEnd;
                    cursor = partEnd;
                }
            }

            return days.Values.OrderBy(d => d.Date).ToList();
        }

        private static (int Shifts, TimeSpan Time, int Pay) WorkTotals(DateTime from, DateTime to)
        {
            var days = LoadWorkDays(from, to);
            int shifts = days.Count(d => d.IsShift);
            var time = TimeSpan.FromSeconds(days.Sum(d => d.Total.TotalSeconds));

            return (shifts, time, shifts * ShiftRate);
        }

        private static ReportData BuildWorkTime(ReportQuery q)
        {
            var days = LoadWorkDays(q.From, q.To);

            var data = new ReportData
            {
                Title = "Робочий час і орієнтовна зарплата",
                Subtitle = $"Період: {q.PeriodText}",
                Note = $"Оплата рахується за змінами: {N(ShiftRate)} грн за зміну. " +
                       $"День вважається зміною, якщо відпрацьовано не менше {MinShiftMinutes} хв."
            };

            data.AddColumn("Дата", 1.3f);
            data.AddColumn("Початок", 1f);
            data.AddColumn("Кінець", 1f);
            data.AddColumn("Відпрацьовано", 1.5f);
            data.AddColumn("Зміна", 1.5f);
            data.AddColumn("Нараховано, грн", 1.4f, true);

            foreach (var day in days.OrderByDescending(d => d.Date))
            {
                data.Rows.Add(new[]
                {
                    day.Date.ToString("dd.MM.yyyy"),
                    day.First.ToString("HH:mm"),
                    day.Last.ToString("HH:mm"),
                    Hours(day.Total),
                    day.IsShift ? "Так" : $"Ні (< {MinShiftMinutes} хв)",
                    day.IsShift ? N(ShiftRate) : "—"
                });
            }

            var period = WorkTotals(q.From, q.To);

            data.Summary.Add(("Змін за період", period.Shifts.ToString()));
            data.Summary.Add(("Відпрацьовано за період", Hours(period.Time)));
            data.Summary.Add(("Орієнтовна зарплата за період", $"{N(period.Pay)} грн"));

            var today = DateTime.Today;

            data.Summary.Add(("Сьогодні", WorkLine(WorkTotals(today, today))));
            data.Summary.Add(("Тиждень (7 днів)", WorkLine(WorkTotals(today.AddDays(-6), today))));
            data.Summary.Add(("Місяць (30 днів)", WorkLine(WorkTotals(today.AddDays(-29), today))));
            data.Summary.Add(("Квартал (90 днів)", WorkLine(WorkTotals(today.AddDays(-89), today))));

            return data;
        }

        // =====================================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // =====================================================

        private static string FormatReportRingSize(double size) =>
            Math.Abs(size % 1) < 0.001
                ? size.ToString("0", CultureInfo.InvariantCulture)
                : size.ToString("0.0", CultureInfo.InvariantCulture);

        private static int Delivered(DateTime from, DateTime to) =>
            Scalar(@"
                SELECT COALESCE(SUM(di.Quantity), 0)
                FROM DeliveryItems di
                JOIN Deliveries d ON d.Id = di.DeliveryId
                WHERE date(d.DeliveryDate) BETWEEN @from AND @to",
                ("@from", D(from)), ("@to", D(to)));

        private static string D(DateTime date) => date.ToString("yyyy-MM-dd");

        private static string Dt(string iso) =>
            DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                ? dt.ToString("dd.MM.yyyy")
                : iso;

        private static bool TryStamp(string value, out DateTime dt) =>
            DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt) ||
            DateTime.TryParse(value, out dt);

        private static string S(object? value) =>
            value == null || value == DBNull.Value ? "" : value.ToString() ?? "";

        private static int I(object? value) =>
            value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);

        private static string N(int value) => value.ToString("N0");

        private static string Metal(string material, int fineness) =>
            fineness > 0 ? $"{material}, {fineness}" : material;

        private static string Hours(TimeSpan span)
        {
            int totalMinutes = (int)Math.Round(span.TotalMinutes);
            return $"{totalMinutes / 60} год {totalMinutes % 60:D2} хв";
        }

        private static string WorkLine((int Shifts, TimeSpan Time, int Pay) t) =>
            $"{t.Shifts} змін · {Hours(t.Time)} · {N(t.Pay)} грн";

        private static int Scalar(string sql, params (string Name, object? Value)[] ps)
        {
            using var connection = Database.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;

            foreach (var (name, value) in ps)
                cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

            var res = cmd.ExecuteScalar();
            return res == null || res == DBNull.Value ? 0 : Convert.ToInt32(res, CultureInfo.InvariantCulture);
        }

        private static List<object?[]> Select(string sql, params (string Name, object? Value)[] ps)
        {
            var list = new List<object?[]>();

            using var connection = Database.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;

            foreach (var (name, value) in ps)
                cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var row = new object?[reader.FieldCount];
                for (int i = 0; i < reader.FieldCount; i++)
                    row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                list.Add(row);
            }

            return list;
        }
    }
}
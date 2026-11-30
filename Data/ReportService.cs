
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

            new ReportDefinition("materials", "Продажі", "Матеріали та проби",
                "Який метал і яка проба продаються найкраще: кількість, виручка і частка від усіх продажів.",
                true, 2, new List<ReportFilter>(), BuildMaterials),

            new ReportDefinition("counts", "Продажі", "Кількість продажів",
                "Кількість чеків і проданих виробів за сьогодні, тиждень, місяць і квартал.",
                false, 0, new List<ReportFilter>(), BuildSalesCounts),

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
                "Скільки і яких виробів зараз у магазині. Можна показати лише відсутні або ті, що закінчуються.",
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
                "Накладні від генерального менеджера: що і скільки надійшло, щоб викласти на вітрину.",
                true, 2, new List<ReportFilter>(), BuildDeliveries),

            new ReportDefinition("missing", "Склад і поставки", "Заявки менеджеру",
                "Заявки про відсутні прикраси, які надіслано генеральному менеджеру.",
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
                BuildRepairs)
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
        // СТАТИСТИКА ДЛЯ ГЛАВНОЙ СТРАНИЦЫ
        // =====================================================

        public static (int Catalog, int SoldMonth, int DeliveredWeek, int Clients)
            GetHomeStats()
        {
            var today = DateTime.Today;

            int catalog = Scalar(
                "SELECT COUNT(*) FROM Jewelry");

            int sold = Scalar(@"
                SELECT COALESCE(SUM(oi.Quantity), 0)
                FROM OrderItems oi
                JOIN Orders o ON o.Id = oi.OrderId
                WHERE substr(o.CreatedAt, 1, 10) BETWEEN @from AND @to",
                ("@from", D(today.AddDays(-29))),
                ("@to", D(today)));

            int delivered = Delivered(today.AddDays(-6), today);

            int clients = Scalar(
                "SELECT COUNT(*) FROM Clients");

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

        // Безопасное получение значения фильтра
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
            string article = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0).Split(' ')[0]
                : null;

            string material = FilterIndex(q, 1) > 0
                ? FilterValue(q, 1)
                : null;

            object fineness = null;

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
                    S(r[0]),
                    S(r[1]),
                    Metal(S(r[2]), I(r[3])),
                    count.ToString(),
                    N(sum)
                });
            }

            data.Summary.Add(("Продано виробів", $"{quantity} шт."));
            data.Summary.Add(("Виручка", $"{N(revenue)} грн"));
            data.Summary.Add(("Чеків", receipts.ToString()));

            if (receipts > 0)
                data.Summary.Add(("Середній чек", $"{N(revenue / receipts)} грн"));

            return data;
        }

        private static ReportData BuildMaterials(ReportQuery q)
        {
            var rows = Select($@"
                SELECT m.Name, j.Fineness,
                       SUM(oi.Quantity), SUM(oi.Quantity * oi.Price)
                {SalesFrom}
                WHERE {PeriodWhere}
                GROUP BY m.Id, j.Fineness
                ORDER BY SUM(oi.Quantity * oi.Price) DESC",
                ("@from", D(q.From)),
                ("@to", D(q.To)));

            int totalRevenue = rows.Sum(r => I(r[3]));
            int totalQty = rows.Sum(r => I(r[2]));

            var data = new ReportData
            {
                Title = "Матеріали та проби: що продається краще",
                Subtitle = $"Період: {q.PeriodText}"
            };

            data.AddColumn("№", 0.5f);
            data.AddColumn("Метал", 2f);
            data.AddColumn("Проба", 1f);
            data.AddColumn("Продано, шт.", 1.3f, true);
            data.AddColumn("Виручка, грн", 1.5f, true);
            data.AddColumn("Частка, %", 1f, true);

            int place = 1;

            foreach (var r in rows)
            {
                int fineness = I(r[1]);
                int revenue = I(r[3]);

                double share = totalRevenue > 0
                    ? revenue * 100.0 / totalRevenue
                    : 0;

                data.Rows.Add(new[]
                {
                    (place++).ToString(),
                    S(r[0]),
                    fineness > 0 ? fineness.ToString() : "—",
                    I(r[2]).ToString(),
                    N(revenue),
                    share.ToString("0.0")
                });
            }

            if (rows.Count > 0)
            {
                var top = rows[0];

                data.Summary.Add(("Лідер продажів",
                    Metal(S(top[0]), I(top[1])) +
                    $" ({N(I(top[3]))} грн)"));
            }

            data.Summary.Add(("Продано виробів", $"{totalQty} шт."));
            data.Summary.Add(("Загальна виручка", $"{N(totalRevenue)} грн"));

            return data;
        }

        private static ReportData BuildSalesCounts(ReportQuery q)
        {
            var today = DateTime.Today;

            var periods = new (string Name, int Days)[]
            {
                ("Сьогодні", 0),
                ("Тиждень (7 днів)", 6),
                ("Місяць (30 днів)", 29),
                ("Квартал (90 днів)", 89)
            };

            var data = new ReportData
            {
                Title = "Кількість продажів",
                Subtitle = $"Станом на {today:dd.MM.yyyy}"
            };

            data.AddColumn("Період", 2.2f);
            data.AddColumn("Чеків", 1f, true);
            data.AddColumn("Продано виробів", 1.5f, true);
            data.AddColumn("Виручка, грн", 1.5f, true);
            data.AddColumn("Середній чек, грн", 1.6f, true);

            foreach (var p in periods)
            {
                var result = Select(@"
                    SELECT COUNT(DISTINCT o.Id),
                           COALESCE(SUM(oi.Quantity), 0),
                           COALESCE(SUM(oi.Quantity * oi.Price), 0)
                    FROM Orders o
                    LEFT JOIN OrderItems oi ON oi.OrderId = o.Id
                    WHERE substr(o.CreatedAt, 1, 10) BETWEEN @from AND @to",
                    ("@from", D(today.AddDays(-p.Days))),
                    ("@to", D(today)));

                object[] row = result.Count > 0
                    ? result[0]
                    : new object[] { 0, 0, 0 };

                int receipts = I(row[0]);
                int revenue = I(row[2]);

                data.Rows.Add(new[]
                {
                    p.Name,
                    receipts.ToString(),
                    I(row[1]).ToString(),
                    N(revenue),
                    receipts > 0 ? N(revenue / receipts) : "—"
                });
            }

            data.Note = "Періоди рахуються від сьогоднішнього дня назад.";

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
            int cash = receipts.Where(r => S(r[2]) == "Готівка")
                .Sum(r => I(r[3]));
            int card = receipts.Where(r => S(r[2]) == "Картка")
                .Sum(r => I(r[3]));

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
                    I(r[0]).ToString("D6"),
                    S(r[1]),
                    S(r[2]),
                    N(I(r[3]))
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

        private static ReportData BuildCustomers(ReportQuery q)
        {
            bool onlyNew = FilterIndex(q, 0) == 1;

            string from = D(q.From);
            string to = D(q.To);

            var rows = Select(@"
                SELECT c.Id, c.FullName, c.CreatedAt,
                       (SELECT COUNT(*)
                        FROM Sales s
                        WHERE s.ClientId = c.Id)
                FROM Clients c
                ORDER BY c.CreatedAt DESC");

            var data = new ReportData
            {
                Title = onlyNew ? "Нові покупці за період" : "Усі покупці",
                Subtitle =
                    $"Період для нових покупців: {q.PeriodText} | " +
                    $"Показано: {FilterValue(q, 0)}"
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
                    S(r[0]),
                    S(r[1]),
                    Dt(created),
                    I(r[3]).ToString(),
                    isNew ? "Новий" : "—"
                });
            }

            data.Summary.Add(("Усього покупців", rows.Count.ToString()));
            data.Summary.Add(("Нових за період", newCount.ToString()));
            data.Summary.Add(("Показано у звіті", data.Rows.Count.ToString()));

            return data;
        }

        // =====================================================
        // СКЛАД И ПОСТАВКИ
        // =====================================================

        private static ReportData BuildStock(ReportQuery q)
        {
            string type = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0)
                : null;

            int status = FilterIndex(q, 1);

            var rows = Select(@"
                SELECT j.Article, j.Name, jt.Name, m.Name,
                       j.Fineness, j.Weight, j.Price, j.Stock
                FROM Jewelry j
                JOIN JewelryTypes jt ON jt.Id = j.JewelryTypeId
                JOIN Materials m ON m.Id = j.MaterialId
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
            data.AddColumn("Ціна, грн", 1f, true);
            data.AddColumn("К-сть", 0.7f, true);
            data.AddColumn("Вартість, грн", 1.2f, true);

            int units = 0;
            int value = 0;
            int missing = 0;

            foreach (var r in rows)
            {
                int price = I(r[6]);
                int stock = I(r[7]);

                units += stock;
                value += price * stock;

                if (stock == 0)
                    missing++;

                data.Rows.Add(new[]
                {
                    S(r[0]),
                    S(r[1]),
                    S(r[2]),
                    Metal(S(r[3]), I(r[4])),
                    Convert.ToDouble(r[5], CultureInfo.InvariantCulture)
                        .ToString("0.0", CultureInfo.InvariantCulture),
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

        private static ReportData BuildDeliveries(ReportQuery q)
        {
            var rows = Select(@"
                SELECT d.DeliveryDate, d.DocNumber,
                       j.Article, j.Name, di.Quantity
                FROM DeliveryItems di
                JOIN Deliveries d ON d.Id = di.DeliveryId
                JOIN Jewelry j ON j.Id = di.JewelryId
                WHERE d.DeliveryDate BETWEEN @from AND @to
                ORDER BY d.DeliveryDate DESC, d.DocNumber, j.Name",
                ("@from", D(q.From)),
                ("@to", D(q.To)));

            var data = new ReportData
            {
                Title = "Поставки (накладні від генерального менеджера)",
                Subtitle = $"Період: {q.PeriodText}",
                Note = "Викладіть вироби на вітрину відповідно до накладної та поставте позначку в колонці «Викладено»."
            };

            data.AddColumn("Дата", 1.2f);
            data.AddColumn("№ накладної", 1.3f);
            data.AddColumn("Артикул", 1f);
            data.AddColumn("Виріб", 3f);
            data.AddColumn("К-сть", 0.8f, true);
            data.AddColumn("Викладено", 1.1f);

            int quantity = 0;
            var documents = new HashSet<string>();

            foreach (var r in rows)
            {
                quantity += I(r[4]);
                documents.Add(S(r[1]));

                data.Rows.Add(new[]
                {
                    Dt(S(r[0])),
                    S(r[1]),
                    S(r[2]),
                    S(r[3]),
                    I(r[4]).ToString(),
                    "[   ]"
                });
            }

            var today = DateTime.Today;

            data.Summary.Add(("Накладних за період", documents.Count.ToString()));
            data.Summary.Add(("Виробів отримано", $"{quantity} шт."));
            data.Summary.Add(("За сьогодні", $"{Delivered(today, today)} шт."));
            data.Summary.Add(("За тиждень", $"{Delivered(today.AddDays(-6), today)} шт."));
            data.Summary.Add(("За місяць", $"{Delivered(today.AddDays(-29), today)} шт."));

            return data;
        }

        private static ReportData BuildMissing(ReportQuery q)
        {
            var rows = Select(@"
                SELECT CreatedAt, Name, JewelryType,
                       Material, Comment, IsProcessed
                FROM MissingRequests
                WHERE substr(CreatedAt, 1, 10) BETWEEN @from AND @to
                ORDER BY CreatedAt DESC",
                ("@from", D(q.From)),
                ("@to", D(q.To)));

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
                string time = created.Length >= 16
                    ? created.Substring(11, 5)
                    : "";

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
            data.Summary.Add(("Нових (не опрацьовано)",
                rows.Count(r => I(r[5]) == 0).ToString()));

            return data;
        }

        // =====================================================
        // РЕМОНТ
        // =====================================================

        private static ReportData BuildRepairs(ReportQuery q)
        {
            string status = FilterIndex(q, 0) > 0
                ? FilterValue(q, 0)
                : null;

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
                Subtitle =
                    $"Період прийому: {q.PeriodText} | " +
                    $"Статус: {FilterValue(q, 0)}"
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
                    I(r[0]).ToString(),
                    Dt(S(r[1])),
                    S(r[2]),
                    S(r[3]),
                    S(r[4]),
                    S(r[5]),
                    I(r[6]) > 0 ? N(I(r[6])) : "—"
                });
            }

            data.Summary.Add(("Виробів у звіті", rows.Count.ToString()));

            data.Summary.Add(("Очікують або в роботі",
                rows.Count(r =>
                    S(r[5]) == "Прийнято" ||
                    S(r[5]) == "В роботі").ToString()));

            data.Summary.Add(("Готові до видачі",
                rows.Count(r => S(r[5]) == "Готово").ToString()));

            data.Summary.Add(("Вартість ремонту", $"{N(cost)} грн"));

            return data;
        }

        // =====================================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // =====================================================

        private static int Delivered(DateTime from, DateTime to)
        {
            return Scalar(@"
                SELECT COALESCE(SUM(di.Quantity), 0)
                FROM DeliveryItems di
                JOIN Deliveries d ON d.Id = di.DeliveryId
                WHERE d.DeliveryDate BETWEEN @from AND @to",
                ("@from", D(from)),
                ("@to", D(to)));
        }

        // Выполнение SELECT с выводом подробной ошибки SQL
        private static List<object[]> Select(
            string sql,
            params (string Name, object? Value)[] ps)
        {
            var rows = new List<object[]>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = sql;

            foreach (var (name, value) in ps)
            {
                command.Parameters.AddWithValue(
                    name,
                    value ?? DBNull.Value);
            }

            try
            {
                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    var row = new object[reader.FieldCount];
                    reader.GetValues(row);
                    rows.Add(row);
                }
            }
            catch (SqliteException ex)
            {
                string parameters = string.Join(
                    Environment.NewLine,
                    ps.Select(p =>
                        $"{p.Name} = {p.Value ?? "NULL"}"));

                throw new Exception(
                    "Помилка виконання SQL-запиту." +
                    Environment.NewLine +
                    Environment.NewLine +
                    "Причина: " + ex.Message +
                    Environment.NewLine +
                    Environment.NewLine +
                    "SQL-запит:" +
                    Environment.NewLine + sql +
                    Environment.NewLine +
                    Environment.NewLine +
                    "Параметри:" +
                    Environment.NewLine + parameters,
                    ex);
            }

            return rows;
        }

        private static int Scalar(
            string sql,
            params (string Name, object? Value)[] ps)
        {
            var rows = Select(sql, ps);

            return rows.Count == 0
                ? 0
                : I(rows[0][0]);
        }

        private static string D(DateTime date) =>
            date.ToString("yyyy-MM-dd");

        private static int I(object value) =>
            Convert.ToInt32(value);

        private static string S(object value) =>
            Convert.ToString(value) ?? "";

        private static string N(int value) =>
            value.ToString("N0");

        private static string Metal(string material, int fineness) =>
            fineness > 0
                ? $"{material} {fineness}"
                : material;

        private static string Dt(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso) || iso.Length < 10)
                return iso ?? "";

            if (DateTime.TryParseExact(
                iso.Substring(0, 10),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime date))
            {
                return date.ToString("dd.MM.yyyy");
            }

            return iso;
        }
    }
}

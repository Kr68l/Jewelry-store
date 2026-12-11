using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    // Статусы поставки
    public static class DeliveryStatus
    {
        public const string New = "Нова";                 // ждёт подтверждения
        public const string Received = "Отримана";        // подтверждена, идёт разбор
        public const string NotReceived = "Не отримана";
        public const string Completed = "Завершена";      // разобрана и выложена
    }

    public sealed class DeliveryInfo
    {
        public int Id { get; }
        public string DocNumber { get; }
        public string Date { get; }              // yyyy-MM-dd
        public string Status { get; }
        public int Items { get; }
        public int TotalQty { get; }
        public string CompletedAt { get; }       // yyyy-MM-dd HH:mm или ""

        public string DateText => FormatDate(Date, "dd.MM.yyyy");

        public string CompletedText =>
            CompletedAt.Length >= 16
                ? FormatDate(CompletedAt.Substring(0, 10), "dd.MM.yyyy") + " " + CompletedAt.Substring(11, 5)
                : "";

        public string Title =>
            $"{DocNumber}   •   {DateText}   •   {Status}   •   {TotalQty} шт.";

        public DeliveryInfo(
            int id, string docNumber, string date, string status,
            int items, int totalQty, string completedAt)
        {
            Id = id;
            DocNumber = docNumber;
            Date = date;
            Status = status;
            Items = items;
            TotalQty = totalQty;
            CompletedAt = completedAt;
        }

        private static string FormatDate(string iso, string format) =>
            DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var d)
                ? d.ToString(format)
                : iso;
    }

    // Строка накладной
    public sealed class DeliveryLine
    {
        public int LineId { get; }
        public JewelryItem Item { get; }
        public int Expected { get; }             // сколько должно прийти по накладной
        public int? Received { get; set; }       // сколько пришло фактически
        public bool Placed { get; set; }         // выложено на витрину

        public DeliveryLine(int lineId, JewelryItem item, int expected, int? received, bool placed)
        {
            LineId = lineId;
            Item = item;
            Expected = expected;
            Received = received;
            Placed = placed;
        }
    }

    public static class DeliveryRepository
    {
        // Незавершённые поставки сверху, затем последние завершённые
        public static List<DeliveryInfo> GetDeliveries(int limit = 25)
        {
            var list = new List<DeliveryInfo>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT d.Id, d.DocNumber, d.DeliveryDate, d.Status,
                       COUNT(di.Id), COALESCE(SUM(di.Quantity), 0),
                       COALESCE(d.CompletedAt, '')
                FROM Deliveries d
                LEFT JOIN DeliveryItems di ON di.DeliveryId = d.Id
                GROUP BY d.Id
                ORDER BY (d.Status = @done), d.DeliveryDate DESC, d.Id DESC
                LIMIT @limit";

            command.Parameters.AddWithValue("@done", DeliveryStatus.Completed);
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new DeliveryInfo(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetInt32(4),
                    reader.GetInt32(5),
                    reader.GetString(6)));
            }

            return list;
        }

        // Сколько поставок ждёт подтверждения или разбора (для красного значка)
        public static int PendingCount()
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText =
                "SELECT COUNT(*) FROM Deliveries WHERE Status IN (@a, @b)";

            command.Parameters.AddWithValue("@a", DeliveryStatus.New);
            command.Parameters.AddWithValue("@b", DeliveryStatus.Received);

            return Convert.ToInt32(command.ExecuteScalar());
        }

        public static List<DeliveryLine> GetLines(int deliveryId)
        {
            var items = JewelryRepository.GetJewelry(null, null, null)
                .ToDictionary(j => j.Id);

            var list = new List<DeliveryLine>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, JewelryId, Quantity, ReceivedQty, Placed
                FROM DeliveryItems
                WHERE DeliveryId = @d
                ORDER BY Id";

            command.Parameters.AddWithValue("@d", deliveryId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                if (!items.TryGetValue(reader.GetInt32(1), out var item))
                    continue;

                int? received = reader.IsDBNull(3) ? null : reader.GetInt32(3);

                list.Add(new DeliveryLine(
                    reader.GetInt32(0),
                    item,
                    reader.GetInt32(2),
                    received,
                    reader.GetInt32(4) == 1));
            }

            return list;
        }

        // Администратор подтверждает или отклоняет получение поставки
        public static void SetStatus(int deliveryId, string status)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                UPDATE Deliveries SET Status = @status, ConfirmedAt = @now
                WHERE Id = @id AND (
                    (Status = @new AND @status IN (@received, @missing)) OR
                    (Status = @missing AND @status = @received))";
            command.Parameters.AddWithValue("@status", status);
            command.Parameters.AddWithValue("@new", DeliveryStatus.New);
            command.Parameters.AddWithValue("@received", DeliveryStatus.Received);
            command.Parameters.AddWithValue("@missing", DeliveryStatus.NotReceived);
            command.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            command.Parameters.AddWithValue("@id", deliveryId);
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Недопустима зміна статусу поставки.");
        }

        // Фактичні кількості та залишки змінюються в одній транзакції.
        public static void Complete(int deliveryId, IEnumerable<DeliveryLine> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var submitted = lines.Select(line => (line.LineId, JewelryId: line.Item.Id,
                line.Expected, Received: line.Received ?? line.Expected, line.Placed)).ToList();

            using var connection = Database.OpenConnection();
            using var tx = connection.BeginTransaction();
            using (var check = connection.CreateCommand())
            {
                check.Transaction = tx;
                check.CommandText = "SELECT Status FROM Deliveries WHERE Id = @id";
                check.Parameters.AddWithValue("@id", deliveryId);
                if (Convert.ToString(check.ExecuteScalar()) != DeliveryStatus.Received)
                    throw new InvalidOperationException(
                        "Поставку можна завершити лише після підтвердження її отримання.");
            }

            var expected = new Dictionary<int, (int JewelryId, int Quantity)>();
            using (var check = connection.CreateCommand())
            {
                check.Transaction = tx;
                check.CommandText = "SELECT Id, JewelryId, Quantity FROM DeliveryItems WHERE DeliveryId = @id";
                check.Parameters.AddWithValue("@id", deliveryId);
                using var reader = check.ExecuteReader();
                while (reader.Read())
                    expected.Add(reader.GetInt32(0), (reader.GetInt32(1), reader.GetInt32(2)));
            }

            if (expected.Count == 0 || submitted.Count != expected.Count)
                throw new InvalidOperationException("Необхідно опрацювати всі позиції накладної.");

            foreach (var line in submitted)
            {
                if (!expected.Remove(line.LineId, out var original) ||
                    original.JewelryId != line.JewelryId || original.Quantity != line.Expected)
                    throw new InvalidOperationException("Позиція не належить накладній або повторюється.");
                if (line.Received < 0 || (line.Received > 0 && !line.Placed))
                    throw new InvalidOperationException("Перевірте фактичну кількість та викладення виробів.");
            }

            foreach (var line in submitted)
            {
                Run(connection, tx, @"
                    UPDATE DeliveryItems SET ReceivedQty = @r, Placed = @p
                    WHERE Id = @id AND DeliveryId = @d",
                    ("@r", line.Received), ("@p", line.Placed ? 1 : 0),
                    ("@id", line.LineId), ("@d", deliveryId));
                Run(connection, tx,
                    "UPDATE Jewelry SET Stock = Stock + @r WHERE Id = @j",
                    ("@r", line.Received), ("@j", line.JewelryId));
            }

            Run(connection, tx, @"
                UPDATE Deliveries SET Status = @status, CompletedAt = @now WHERE Id = @id",
                ("@status", DeliveryStatus.Completed),
                ("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm")), ("@id", deliveryId));
            tx.Commit();
        }

        public static string NextDocNumber()
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT COALESCE(MAX(CAST(substr(DocNumber, 4) AS INTEGER)), 0)
                FROM Deliveries
                WHERE DocNumber LIKE 'ПН-%'";

            int last = Convert.ToInt32(command.ExecuteScalar());

            return $"ПН-{last + 1:D4}";
        }

        public static bool DocExists(string docNumber)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM Deliveries WHERE DocNumber = @doc";
            command.Parameters.AddWithValue("@doc", docNumber);

            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }

        // Новая накладная (имитирует бумагу от генерального менеджера)
        public static int CreateDelivery(
            string docNumber, DateTime date, IEnumerable<(int JewelryId, int Qty)> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            docNumber = docNumber.Trim();
            var positions = lines.ToList();
            if (docNumber.Length == 0 || positions.Count == 0 ||
                positions.Any(line => line.JewelryId <= 0 || line.Qty <= 0) ||
                positions.Select(line => line.JewelryId).Distinct().Count() != positions.Count)
                throw new InvalidOperationException("Перевірте номер накладної та кількість її позицій.");

            using var connection = Database.OpenConnection();
            using var tx = connection.BeginTransaction();
            using (var check = connection.CreateCommand())
            {
                check.Transaction = tx;
                check.CommandText = "SELECT COUNT(*) FROM Deliveries WHERE DocNumber = @doc";
                check.Parameters.AddWithValue("@doc", docNumber);
                if (Convert.ToInt32(check.ExecuteScalar()) != 0)
                    throw new InvalidOperationException("Накладна з таким номером уже існує.");
            }

            long id;

            using (var command = connection.CreateCommand())
            {
                command.Transaction = tx;
                command.CommandText = @"
                    INSERT INTO Deliveries (DocNumber, DeliveryDate, Status)
                    VALUES (@doc, @date, @status);
                    SELECT last_insert_rowid();";

                command.Parameters.AddWithValue("@doc", docNumber);
                command.Parameters.AddWithValue("@date", date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@status", DeliveryStatus.New);

                id = Convert.ToInt64(command.ExecuteScalar());
            }

            foreach (var (jewelryId, qty) in positions)
            {
                Run(connection, tx, @"
                    INSERT INTO DeliveryItems (DeliveryId, JewelryId, Quantity)
                    VALUES (@d, @j, @q)",
                    ("@d", id),
                    ("@j", jewelryId),
                    ("@q", qty));
            }

            tx.Commit();

            return (int)id;
        }

        // Акт приёма поставки (для PDF)
        public static ReportData BuildAct(DeliveryInfo delivery, List<DeliveryLine> lines)
        {
            var data = new ReportData
            {
                Title = $"Акт прийому поставки № {delivery.DocNumber}",
                Subtitle =
                    $"Дата накладної: {delivery.DateText}   |   Статус: {delivery.Status}" +
                    (delivery.CompletedText.Length > 0
                        ? $"   |   Розібрано: {delivery.CompletedText}"
                        : ""),
                Note = "Звіт для генерального менеджера. Підпис адміністратора: ______________________"
            };

            data.AddColumn("Артикул", 1.1f);
            data.AddColumn("Виріб", 3f);
            data.AddColumn("Метал, проба", 1.7f);
            data.AddColumn("За накладною", 1.2f, true);
            data.AddColumn("Прийшло", 1.1f, true);
            data.AddColumn("Різниця", 1f, true);
            data.AddColumn("Викладено", 1.1f);

            int expected = 0, received = 0, mismatches = 0;

            foreach (var line in lines)
            {
                int got = line.Received ?? line.Expected;
                int diff = got - line.Expected;

                expected += line.Expected;
                received += got;

                if (diff != 0)
                    mismatches++;

                data.Rows.Add(new[]
                {
                    line.Item.Article,
                    line.Item.Name,
                    line.Item.MetalText,
                    line.Expected.ToString(),
                    got.ToString(),
                    diff > 0 ? "+" + diff : diff.ToString(),
                    line.Placed ? "Так" : "Ні"
                });
            }

            data.Summary.Add(("Позицій у накладній", lines.Count.ToString()));
            data.Summary.Add(("За накладною", $"{expected} шт."));
            data.Summary.Add(("Фактично прийшло", $"{received} шт."));
            data.Summary.Add(("Позицій з розбіжністю", mismatches.ToString()));

            return data;
        }

        private static void Run(
            SqliteConnection connection,
            SqliteTransaction tx,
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
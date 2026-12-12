using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace JewelryStore
{
    public static class JewelryRepository
    {
        // Получение списка ювелирных изделий
        public static List<JewelryItem> GetJewelry(
            string? type,
            string? material,
            bool? inStock)
        {
            var list = new List<JewelryItem>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    j.Id,
                    j.Name,
                    j.Article,
                    jt.Name,
                    m.Name,
                    j.Weight,
                    j.Stone,
                    j.Description,
                    j.Price,
                    j.Stock,
                    j.ImageFile,
                    j.Fineness,
                    j.RingSize
                FROM Jewelry j
                INNER JOIN JewelryTypes jt
                    ON jt.Id = j.JewelryTypeId
                INNER JOIN Materials m
                    ON m.Id = j.MaterialId
                WHERE
                    (@type IS NULL OR jt.Name = @type)
                    AND (@material IS NULL OR m.Name = @material)
                    AND (
                        @stock IS NULL
                        OR (@stock = 1 AND j.Stock > 0)
                        OR (@stock = 0 AND j.Stock = 0)
                    )
                ORDER BY (j.Stock = 0), j.Name";

            command.Parameters.AddWithValue(
                "@type", (object?)type ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@material", (object?)material ?? DBNull.Value);

            object stockFilter = DBNull.Value;
            if (inStock.HasValue)
                stockFilter = inStock.Value ? 1 : 0;
            command.Parameters.AddWithValue("@stock", stockFilter);

            try
            {
                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    list.Add(new JewelryItem(
                        id: reader.GetInt32(0),
                        name: reader.GetString(1),
                        article: reader.GetString(2),
                        typeName: reader.GetString(3),
                        materialName: reader.GetString(4),
                        weight: reader.GetDouble(5),
                        stone: reader.GetString(6),
                        description: reader.GetString(7),
                        price: reader.GetInt32(8),
                        stock: reader.GetInt32(9),
                        imageFile: reader.GetString(10),
                        fineness: reader.GetInt32(11),
                        ringSize: reader.IsDBNull(12)
                            ? null
                            : reader.GetDouble(12)
                    ));
                }
            }
            catch (SqliteException ex)
            {
                throw new InvalidOperationException(
                    "Ошибка загрузки ювелирных изделий." +
                    Environment.NewLine +
                    "Причина: " + ex.Message +
                    Environment.NewLine +
                    "SQL-запрос:" +
                    Environment.NewLine +
                    command.CommandText,
                    ex);
            }

            return list;
        }

        // Получение всех доступных размеров кольца из JewelryRingSizes
        public static List<double> GetAvailableRingSizes(JewelryItem item)
        {
            var sizes = new List<double>();

            if (item.TypeName != "Каблучки" || item.Stock <= 0)
                return sizes;

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT DISTINCT RingSize
                FROM JewelryRingSizes
                WHERE JewelryId = @id
                  AND RingSize > 0
                ORDER BY RingSize";

            command.Parameters.AddWithValue("@id", item.Id);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                sizes.Add(reader.GetDouble(0));
            }

            // Резерв: если в JewelryRingSizes пусто, но в самой таблице Jewelry размер есть
            if (sizes.Count == 0 && item.RingSize.HasValue && item.RingSize.Value > 0)
                sizes.Add(item.RingSize.Value);

            return sizes;
        }

        // Заявка генеральному менеджеру об отсутствующей прикрасе
        public static void AddMissingRequest(
            string name,
            string type,
            string material,
            string comment)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO MissingRequests
                    (Name, JewelryType, Material, Comment, CreatedAt)
                VALUES
                    (@name, @type, @material, @comment, @date)";

            command.Parameters.AddWithValue("@name", name);
            command.Parameters.AddWithValue("@type", type);
            command.Parameters.AddWithValue("@material", material);
            command.Parameters.AddWithValue("@comment", comment);
            command.Parameters.AddWithValue(
                "@date",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm"));

            command.ExecuteNonQuery();
        }

        // Оформление покупки (с удалением проданного размера кольца из базы)
        public static int CreateOrder(
            IEnumerable<CartLine> lines,
            string paymentMethod,
            int total,
            int? clientId = null)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var orderLines = new List<CartLine>();
            foreach (var line in lines)
            {
                int quantity = line.Quantity;
                if (quantity <= 0)
                {
                    throw new InvalidOperationException(
                        "Кількість товару повинна бути більшою за нуль.");
                }

                // Snapshot the validated quantity before beginning the transaction.
                orderLines.Add(new CartLine(line.Item, quantity, line.SelectedRingSize));
            }

            if (orderLines.Count == 0)
                throw new InvalidOperationException("Кошик порожній.");

            Database.Initialize();

            using var connection = Database.OpenConnection();
            using var tx = connection.BeginTransaction();

            long calculatedTotal = 0;
            foreach (var line in orderLines)
            {
                using var priceCommand = connection.CreateCommand();
                priceCommand.Transaction = tx;
                priceCommand.CommandText = "SELECT Price FROM Jewelry WHERE Id = @id";
                priceCommand.Parameters.AddWithValue("@id", line.Item.Id);
                var value = priceCommand.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                    throw new InvalidOperationException("Виріб відсутній у каталозі.");
                int price = Convert.ToInt32(value);
                if (price < 0 || price != line.Item.Price)
                    throw new InvalidOperationException("Ціна виробу змінилася. Оновіть кошик.");
                calculatedTotal = checked(calculatedTotal + (long)price * line.Quantity);
            }
            if (calculatedTotal != total || calculatedTotal > int.MaxValue)
                throw new InvalidOperationException("Сума замовлення не відповідає вартості виробів.");

            int orderId;

            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = tx;

                cmd.CommandText = @"
                    INSERT INTO Orders
                        (BranchId, CreatedAt, PaymentMethod, Total, ClientId)
                    VALUES
                        (1, @date, @method, @total, @client);

                    SELECT last_insert_rowid();";

                cmd.Parameters.AddWithValue(
                    "@date",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm"));

                cmd.Parameters.AddWithValue("@method", paymentMethod);
                cmd.Parameters.AddWithValue("@total", total);
                cmd.Parameters.AddWithValue(
                    "@client",
                    (object?)clientId ?? DBNull.Value);

                orderId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            foreach (var line in orderLines)
            {
                using (var stock = connection.CreateCommand())
                {
                    stock.Transaction = tx;

                    stock.CommandText = @"
                        UPDATE Jewelry
                        SET Stock = Stock - @q
                        WHERE Id = @id AND @q > 0 AND Stock >= @q";

                    stock.Parameters.AddWithValue("@q", line.Quantity);
                    stock.Parameters.AddWithValue("@id", line.Item.Id);

                    if (stock.ExecuteNonQuery() == 0)
                    {
                        throw new InvalidOperationException(
                            $"Недостатньо товару «{line.DisplayName}» у наявності.");
                    }
                }

                // Если куплено кольцо с выбранным размером — убираем этот размер из наличия
                if (line.SelectedRingSize.HasValue)
                {
                    using var delSize = connection.CreateCommand();
                    delSize.Transaction = tx;

                    delSize.CommandText = @"
                        DELETE FROM JewelryRingSizes
                        WHERE JewelryId = @id
                          AND ABS(RingSize - @size) < 0.001;";

                    delSize.Parameters.AddWithValue("@id", line.Item.Id);
                    delSize.Parameters.AddWithValue("@size", line.SelectedRingSize.Value);
                    delSize.ExecuteNonQuery();

                    // Обновляем основной RingSize в Jewelry (берём следующий доступный или NULL)
                    using var syncMainSize = connection.CreateCommand();
                    syncMainSize.Transaction = tx;

                    syncMainSize.CommandText = @"
                        UPDATE Jewelry
                        SET RingSize = (
                            SELECT MIN(RingSize)
                            FROM JewelryRingSizes
                            WHERE JewelryId = @id
                        )
                        WHERE Id = @id;";

                    syncMainSize.Parameters.AddWithValue("@id", line.Item.Id);
                    syncMainSize.ExecuteNonQuery();
                }

                using (var itemCommand = connection.CreateCommand())
                {
                    itemCommand.Transaction = tx;

                    itemCommand.CommandText = @"
                        INSERT INTO OrderItems
                            (OrderId, JewelryId, Quantity, Price)
                        VALUES
                            (@order, @jewelry, @q, @price)";

                    itemCommand.Parameters.AddWithValue("@order", orderId);
                    itemCommand.Parameters.AddWithValue("@jewelry", line.Item.Id);
                    itemCommand.Parameters.AddWithValue("@q", line.Quantity);
                    itemCommand.Parameters.AddWithValue("@price", line.Item.Price);

                    itemCommand.ExecuteNonQuery();
                }
            }

            tx.Commit();

            return orderId;
        }
    }
}
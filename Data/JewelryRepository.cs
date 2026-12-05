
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
                    j.Fineness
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

            command.Parameters.AddWithValue(
                "@stock",
                inStock == null
                    ? DBNull.Value
                    : (object)(inStock.Value ? 1 : 0));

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
                        fineness: reader.GetInt32(11)
                    ));
                }
            }
            catch (SqliteException ex)
            {
                throw new Exception(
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

        // Оформление покупки
        public static int CreateOrder(
            IEnumerable<CartLine> lines,
            string paymentMethod,
            int total,
            int? clientId = null)
        {
            Database.Initialize();
            using var connection = Database.OpenConnection();
            using var tx = connection.BeginTransaction();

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
                cmd.Parameters.AddWithValue("@client", (object?)clientId ?? DBNull.Value);

                orderId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            foreach (var line in lines)
            {
                using (var stock = connection.CreateCommand())
                {
                    stock.Transaction = tx;

                    stock.CommandText = @"
                        UPDATE Jewelry
                        SET Stock = Stock - @q
                        WHERE Id = @id AND Stock >= @q";

                    stock.Parameters.AddWithValue("@q", line.Quantity);
                    stock.Parameters.AddWithValue("@id", line.Item.Id);

                    if (stock.ExecuteNonQuery() == 0)
                    {
                        throw new InvalidOperationException(
                            $"Недостатньо товару «{line.Item.Name}» у наявності.");
                    }
                }

                using (var item = connection.CreateCommand())
                {
                    item.Transaction = tx;

                    item.CommandText = @"
                        INSERT INTO OrderItems
                            (OrderId, JewelryId, Quantity, Price)
                        VALUES
                            (@order, @jewelry, @q, @price)";

                    item.Parameters.AddWithValue("@order", orderId);
                    item.Parameters.AddWithValue("@jewelry", line.Item.Id);
                    item.Parameters.AddWithValue("@q", line.Quantity);
                    item.Parameters.AddWithValue("@price", line.Item.Price);

                    item.ExecuteNonQuery();
                }
            }

            tx.Commit();

            return orderId;
        }
    }
}

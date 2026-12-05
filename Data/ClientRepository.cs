using System;
using System.Collections.Generic;

namespace JewelryStore
{
    public static class ClientRepository
    {
        public static List<string> GetCities() =>
            GetStrings("SELECT Name FROM Cities ORDER BY Name");

        public static List<string> GetBranchNumbers() =>
            GetStrings("SELECT DISTINCT CAST(Number AS TEXT) FROM Branches ORDER BY Number");

        public static List<string> GetJewelryTypes() =>
            GetStrings("SELECT Name FROM JewelryTypes ORDER BY Id");

        public static List<string> GetMaterials() =>
            GetStrings("SELECT Name FROM Materials ORDER BY Id");

        // type / material = null означает "усі"
        public static List<ClientRecord> GetClients(
            string city,
            string branch,
            string? type,
            string? material)
        {
            var result = new List<ClientRecord>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                WITH Purchases AS (
                    SELECT ClientId, JewelryTypeId, MaterialId FROM Sales
                    UNION ALL
                    SELECT o.ClientId, j.JewelryTypeId, j.MaterialId
                    FROM Orders o JOIN OrderItems oi ON oi.OrderId = o.Id
                    JOIN Jewelry j ON j.Id = oi.JewelryId
                    WHERE o.ClientId IS NOT NULL
                )
                SELECT c.Id,
                       c.FullName,
                       ci.Name,
                       CAST(b.Number AS TEXT),
                       GROUP_CONCAT(DISTINCT jt.Name),
                       GROUP_CONCAT(DISTINCT m.Name),
                       COUNT(*)
                FROM Clients c
                JOIN Branches     b  ON b.Id  = c.BranchId
                JOIN Cities       ci ON ci.Id = b.CityId
                JOIN Purchases    s  ON s.ClientId = c.Id
                JOIN JewelryTypes jt ON jt.Id = s.JewelryTypeId
                JOIN Materials    m  ON m.Id  = s.MaterialId
                WHERE ci.Name = @city
                  AND b.Number = @branch
                  AND (@type     IS NULL OR jt.Name = @type)
                  AND (@material IS NULL OR m.Name  = @material)
                GROUP BY c.Id
                ORDER BY c.FullName";

            command.Parameters.AddWithValue("@city", city);
            command.Parameters.AddWithValue("@branch", branch);
            command.Parameters.AddWithValue("@type", (object?)type ?? DBNull.Value);
            command.Parameters.AddWithValue("@material", (object?)material ?? DBNull.Value);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                result.Add(new ClientRecord(
                    fullName: reader.GetString(1),
                    city: reader.GetString(2),
                    branch: reader.GetString(3),
                    jewelryType: reader.GetString(4).Replace(",", ", "),
                    material: reader.GetString(5).Replace(",", ", "),
                    salesCount: reader.GetInt32(6),
                    clientId: reader.GetInt32(0).ToString()));
            }

            return result;
        }

        private static List<string> GetStrings(string sql)
        {
            var list = new List<string>();

            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = sql;

            using var reader = command.ExecuteReader();

            while (reader.Read())
                list.Add(reader.GetString(0));

            return list;
        }
    }
}
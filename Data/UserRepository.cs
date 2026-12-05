using System;
using JewelryStore.Models;

namespace JewelryStore.Data
{
    public static class UserRepository
    {
        public static UserAccount? TryLogin(string login, string password)
        {
            using var connection = Database.OpenConnection();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, Login, Password, Role, DisplayName
                FROM Users
                WHERE Login = @login AND Password = @password";

            command.Parameters.AddWithValue("@login", login);
            command.Parameters.AddWithValue("@password", password);

            using var reader = command.ExecuteReader();
            if (!reader.Read())
                return null;

            return new UserAccount
            {
                Id = reader.GetInt32(0),
                Login = reader.GetString(1),
                Password = reader.GetString(2),
                Role = Enum.Parse<UserRole>(reader.GetString(3)),
                DisplayName = reader.GetString(4)
            };
        }

        // Создаёт таблицу Users и двух тестовых пользователей, если их ещё нет.
        // Вызывается один раз из Program.cs после Database.Initialize().
        public static void EnsureSeedUsers()
        {
            using var connection = Database.OpenConnection();

            using (var createCmd = connection.CreateCommand())
            {
                createCmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Login TEXT NOT NULL UNIQUE,
                        Password TEXT NOT NULL,
                        Role TEXT NOT NULL,
                        DisplayName TEXT NOT NULL
                    );";
                createCmd.ExecuteNonQuery();
            }

            using (var checkCmd = connection.CreateCommand())
            {
                checkCmd.CommandText = "SELECT COUNT(*) FROM Users";
                var count = Convert.ToInt32(checkCmd.ExecuteScalar());
                if (count > 0) return;
            }

            using var seedCmd = connection.CreateCommand();
            seedCmd.CommandText = @"
                INSERT INTO Users (Login, Password, Role, DisplayName) VALUES
                ('admin', 'admin123', 'Admin', 'Адміністратор 1'),
                ('master', 'master123', 'Master', 'Майстер Олег');";
            seedCmd.ExecuteNonQuery();
        }
    }
}
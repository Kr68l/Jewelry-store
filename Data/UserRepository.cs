
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using JewelryStore.Models;

namespace JewelryStore.Data
{
    public static class UserRepository
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 210000;
        private const string HashPrefix = "PBKDF2$";

        public static UserAccount? TryLogin(string login, string password)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, Login, Password, Role, DisplayName
                FROM Users
                WHERE Login = @login
                LIMIT 1";

            command.Parameters.AddWithValue("@login", login);

            using var reader = command.ExecuteReader();

            if (!reader.Read())
                return null;

            int id = reader.GetInt32(0);
            string savedLogin = reader.GetString(1);
            string savedPassword = reader.GetString(2);
            string role = reader.GetString(3);
            string displayName = reader.GetString(4);

            reader.Close();

            // Проверяем пароль: поддерживаются и старые,
            // и уже хешированные пароли.
            if (!VerifyPassword(password, savedPassword))
                return null;

            // Если пароль ещё хранится открытым текстом,
            // сразу заменяем его хешем.
            if (!IsHashed(savedPassword))
            {
                string newHash = HashPassword(password);

                using var updateCommand = connection.CreateCommand();
                updateCommand.CommandText = @"
                    UPDATE Users
                    SET Password = @newPassword
                    WHERE Id = @id AND Password = @oldPassword";

                updateCommand.Parameters.AddWithValue("@newPassword", newHash);
                updateCommand.Parameters.AddWithValue("@id", id);
                updateCommand.Parameters.AddWithValue("@oldPassword", savedPassword);

                updateCommand.ExecuteNonQuery();
            }

            return new UserAccount
            {
                Id = id,
                Login = savedLogin,
                Password = IsHashed(savedPassword)
                    ? savedPassword
                    : HashPassword(password),
                Role = Enum.Parse<UserRole>(role),
                DisplayName = displayName
            };
        }

        // Создаёт таблицу Users, переносит старые пароли
        // в хешированный формат и добавляет тестовые аккаунты,
        // если таблица ещё пуста.
        public static void EnsureSeedUsers()
        {
            using var connection = Database.OpenConnection();

            using (var createCommand = connection.CreateCommand())
            {
                createCommand.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Login TEXT NOT NULL UNIQUE,
                        Password TEXT NOT NULL,
                        Role TEXT NOT NULL,
                        DisplayName TEXT NOT NULL
                    );";

                createCommand.ExecuteNonQuery();
            }

            // Сначала обновляем пароли существующих пользователей.
            MigrateOldPasswords(connection);

            using var checkCommand = connection.CreateCommand();
            checkCommand.CommandText = "SELECT COUNT(*) FROM Users";

            int count = Convert.ToInt32(checkCommand.ExecuteScalar());

            if (count > 0)
                return;

            // Тестовые пользователи сразу создаются с хешами.
            using var seedCommand = connection.CreateCommand();

            seedCommand.CommandText = @"
                INSERT INTO Users (Login, Password, Role, DisplayName)
                VALUES
                (@adminLogin, @adminPassword, 'Admin', 'Адміністратор 1'),
                (@masterLogin, @masterPassword, 'Master', 'Майстер Олег');";

            seedCommand.Parameters.AddWithValue("@adminLogin", "admin");
            seedCommand.Parameters.AddWithValue(
                "@adminPassword", HashPassword("admin123"));

            seedCommand.Parameters.AddWithValue("@masterLogin", "master");
            seedCommand.Parameters.AddWithValue(
                "@masterPassword", HashPassword("master123"));

            seedCommand.ExecuteNonQuery();
        }

        // Миграция всех старых паролей.
        private static void MigrateOldPasswords(
            Microsoft.Data.Sqlite.SqliteConnection connection)
        {
            var users = new List<(int Id, string Password)>();

            using (var selectCommand = connection.CreateCommand())
            {
                selectCommand.CommandText =
                    "SELECT Id, Password FROM Users";

                using var reader = selectCommand.ExecuteReader();

                while (reader.Read())
                {
                    users.Add((
                        reader.GetInt32(0),
                        reader.GetString(1)
                    ));
                }
            }

            foreach (var user in users)
            {
                if (IsHashed(user.Password))
                    continue;

                string newHash = HashPassword(user.Password);

                using var updateCommand = connection.CreateCommand();

                updateCommand.CommandText = @"
                    UPDATE Users
                    SET Password = @newPassword
                    WHERE Id = @id AND Password = @oldPassword";

                updateCommand.Parameters.AddWithValue("@newPassword", newHash);
                updateCommand.Parameters.AddWithValue("@id", user.Id);
                updateCommand.Parameters.AddWithValue("@oldPassword", user.Password);

                updateCommand.ExecuteNonQuery();
            }
        }

        // Создание хеша пароля с уникальной случайной солью.
        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize
            );

            return $"{HashPrefix}{Iterations}$" +
                   $"{Convert.ToBase64String(salt)}$" +
                   $"{Convert.ToBase64String(hash)}";
        }

        // Проверка пароля.
        private static bool VerifyPassword(
            string password,
            string savedPassword)
        {
            if (!IsHashed(savedPassword))
            {
                // Совместимость со старыми паролями.
                return string.Equals(
                    password,
                    savedPassword,
                    StringComparison.Ordinal
                );
            }

            try
            {
                string[] parts = savedPassword.Split('$');

                if (parts.Length != 4 || parts[0] != "PBKDF2")
                    return false;

                if (!int.TryParse(parts[1], out int iterations))
                    return false;

                if (iterations < 100000 || iterations > 1000000)
                    return false;

                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] savedHash = Convert.FromBase64String(parts[3]);

                if (salt.Length != SaltSize || savedHash.Length != HashSize)
                    return false;

                byte[] enteredHash = Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    HashSize
                );

                return CryptographicOperations.FixedTimeEquals(
                    enteredHash,
                    savedHash
                );
            }
            catch
            {
                return false;
            }
        }

        private static bool IsHashed(string password)
        {
            return password.StartsWith(
                HashPrefix,
                StringComparison.Ordinal
            );
        }
    }
}

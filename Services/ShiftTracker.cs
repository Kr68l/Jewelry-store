using System;
using System.Windows.Forms;

namespace JewelryStore
{
    // Учёт рабочего времени администратора.
    // Смена стартует автоматически при запуске программы и закрывается при выходе.
    public static class ShiftTracker
    {
        private static bool started;
        private static bool ended;
        private static long shiftId = -1;
        private static long earlierTodaySeconds;
        private static System.Windows.Forms.Timer? heartbeat;

        // Когда началась текущая смена
        public static DateTime StartedAt { get; private set; } = DateTime.Now;

        // Сколько длится текущая смена
        public static TimeSpan Elapsed => DateTime.Now - StartedAt;

        // Всего за сегодня: прошлые сессии + текущая
        public static TimeSpan TodayTotal => TimeSpan.FromSeconds(earlierTodaySeconds) + Elapsed;

        // Безопасно вызывать много раз: смена запускается только один раз
        public static void Start()
        {
            if (started)
                return;

            started = true;
            StartedAt = DateTime.Now;

            try
            {
                Database.Initialize();

                using var connection = Database.OpenConnection();

                using (var create = connection.CreateCommand())
                {
                    create.CommandText = @"
                        CREATE TABLE IF NOT EXISTS WorkShifts (
                            Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                            StartedAt TEXT NOT NULL,
                            LastSeen  TEXT NOT NULL,
                            EndedAt   TEXT
                        )";

                    create.ExecuteNonQuery();
                }

                using (var insert = connection.CreateCommand())
                {
                    insert.CommandText = @"
                        INSERT INTO WorkShifts (StartedAt, LastSeen) VALUES (@now, @now);
                        SELECT last_insert_rowid();";

                    insert.Parameters.AddWithValue("@now", Stamp(StartedAt));

                    shiftId = Convert.ToInt64(insert.ExecuteScalar());
                }

                // Сколько админ уже отработал сегодня в предыдущих сессиях
                using (var sum = connection.CreateCommand())
                {
                    sum.CommandText = @"
                        SELECT COALESCE(SUM(CAST(
                            (julianday(COALESCE(EndedAt, LastSeen)) - julianday(StartedAt)) * 86400
                            AS INTEGER)), 0)
                        FROM WorkShifts
                        WHERE substr(StartedAt, 1, 10) = @day AND Id <> @id";

                    sum.Parameters.AddWithValue("@day", StartedAt.ToString("yyyy-MM-dd"));
                    sum.Parameters.AddWithValue("@id", shiftId);

                    earlierTodaySeconds = Convert.ToInt64(sum.ExecuteScalar());
                }
            }
            catch
            {
                // Если база недоступна, таймер всё равно работает в памяти
                shiftId = -1;
            }

            // Раз в минуту отмечаем, что смена ещё идёт (на случай аварийного закрытия)
            heartbeat = new System.Windows.Forms.Timer { Interval = 60_000 };
            heartbeat.Tick += (s, e) => Save(false);
            heartbeat.Start();

            Application.ApplicationExit += (s, e) => End();
        }

        // Закрывает смену (вызывается автоматически при выходе из программы)
        public static void End()
        {
            if (!started || ended)
                return;

            ended = true;
            heartbeat?.Stop();

            Save(true);
        }

        private static void Save(bool finish)
        {
            if (shiftId < 0)
                return;

            try
            {
                using var connection = Database.OpenConnection();
                using var command = connection.CreateCommand();

                command.CommandText = finish
                    ? "UPDATE WorkShifts SET LastSeen = @now, EndedAt = @now WHERE Id = @id"
                    : "UPDATE WorkShifts SET LastSeen = @now WHERE Id = @id";

                command.Parameters.AddWithValue("@now", Stamp(DateTime.Now));
                command.Parameters.AddWithValue("@id", shiftId);

                command.ExecuteNonQuery();
            }
            catch
            {
                // не мешаем работе программы
            }
        }

        // 03:25:41
        public static string Format(TimeSpan time) =>
            $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";

        // 5 год 12 хв
        public static string FormatShort(TimeSpan time) =>
            $"{(int)time.TotalHours} год {time.Minutes:00} хв";

        private static string Stamp(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
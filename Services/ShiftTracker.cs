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
        private static int shiftUserId;
        internal static long ActiveShiftId => started && !ended ? shiftId : -1;
        private static long earlierTodaySeconds;
        private static DateTime totalsDay;
        private static System.Windows.Forms.Timer? heartbeat;

        // Когда началась текущая смена
        public static DateTime StartedAt { get; private set; } = DateTime.Now;

        // Сколько длится текущая смена
        public static TimeSpan Elapsed => started ? DateTime.Now - StartedAt : TimeSpan.Zero;

        // Всего за сегодня: прошлые сессии + текущая
        public static TimeSpan TodayTotal
        {
            get
            {
                if (!started)
                    return TimeSpan.Zero;

                DateTime now = DateTime.Now;
                if (totalsDay != now.Date)
                {
                    using var db = Database.OpenConnection();
                    earlierTodaySeconds = ReadEarlierSeconds(db, null, now.Date, shiftId);
                    totalsDay = now.Date;
                }

                DateTime start = StartedAt > now.Date ? StartedAt : now.Date;
                return TimeSpan.FromSeconds(earlierTodaySeconds) +
                    (now > start ? now - start : TimeSpan.Zero);
            }
        }

        private static long ReadEarlierSeconds(Microsoft.Data.Sqlite.SqliteConnection db,
            Microsoft.Data.Sqlite.SqliteTransaction? tx, DateTime day, long activeId)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"SELECT COALESCE(SUM(MAX(0, ROUND(
                (MIN(julianday(COALESCE(EndedAt, LastSeen)), julianday(@next)) -
                 MAX(julianday(StartedAt), julianday(@day))) * 86400))), 0)
                FROM WorkShifts WHERE UserId=@user AND Id<>@id
                AND julianday(StartedAt)<julianday(@next)
                AND julianday(COALESCE(EndedAt, LastSeen))>julianday(@day)";
            cmd.Parameters.AddWithValue("@user", shiftUserId);
            cmd.Parameters.AddWithValue("@day", Stamp(day));
            cmd.Parameters.AddWithValue("@next", Stamp(day.AddDays(1)));
            cmd.Parameters.AddWithValue("@id", activeId);
            return Convert.ToInt64(cmd.ExecuteScalar());
        }

        // Старые смены сохраняются без владельца; новые связаны с Users.
        internal static void EnsureSchema()
        {
            using var db = Database.OpenConnection();
            using var tx = db.BeginTransaction();
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS WorkShifts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL REFERENCES Users(Id),
                StartedAt TEXT NOT NULL, LastSeen TEXT NOT NULL, EndedAt TEXT)";
            cmd.ExecuteNonQuery();
            cmd.CommandText = "PRAGMA table_info(WorkShifts)";
            bool hasUser = false;
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    if (string.Equals(r.GetString(1), "UserId", StringComparison.OrdinalIgnoreCase))
                        hasUser = true;
            if (!hasUser)
            {
                cmd.CommandText = "ALTER TABLE WorkShifts ADD COLUMN UserId INTEGER REFERENCES Users(Id)";
                cmd.ExecuteNonQuery();
            }
            cmd.CommandText = @"CREATE INDEX IF NOT EXISTS IX_WorkShifts_User_Start ON WorkShifts(UserId, StartedAt);
                CREATE TRIGGER IF NOT EXISTS TR_WorkShifts_RequireUser_Insert
                BEFORE INSERT ON WorkShifts WHEN NEW.UserId IS NULL
                BEGIN SELECT RAISE(ABORT, 'WorkShifts.UserId is required'); END;
                CREATE TRIGGER IF NOT EXISTS TR_WorkShifts_RequireUser_Update
                BEFORE UPDATE OF UserId ON WorkShifts WHEN NEW.UserId IS NULL
                BEGIN SELECT RAISE(ABORT, 'WorkShifts.UserId is required'); END;";
            cmd.ExecuteNonQuery();
            tx.Commit();
        }

        public static void Start()
        {
            if (CurrentSession.UserId <= 0)
                return;

            if (started)
            {
                if (shiftUserId != CurrentSession.UserId)
                    throw new InvalidOperationException("Спочатку завершіть попередню зміну.");
                return;
            }

            shiftUserId = CurrentSession.UserId;
            StartedAt = DateTime.Now;
            using (var db = Database.OpenConnection())
            using (var tx = db.BeginTransaction())
            using (var cmd = db.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO WorkShifts (UserId, StartedAt, LastSeen)
                    VALUES (@user, @now, @now); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("@user", shiftUserId);
                cmd.Parameters.AddWithValue("@now", Stamp(StartedAt));
                long newId = Convert.ToInt64(cmd.ExecuteScalar());
                earlierTodaySeconds = ReadEarlierSeconds(db, tx, StartedAt.Date, newId);
                totalsDay = StartedAt.Date;
                tx.Commit();
                shiftId = newId;
            }
            started = true;
            ended = false;
            heartbeat = new System.Windows.Forms.Timer { Interval = 60_000 };
            heartbeat.Tick += (s, e) => Save(false);
            heartbeat.Start();
        }

        // A session can end without terminating the application.
        public static void End(bool requireSaved = false)
        {
            if (!started || ended)
                return;

            // On explicit logout, do not discard the active shift if saving fails.
            Save(true, requireSaved);
            ended = true;
            started = false;
            heartbeat?.Stop();
            heartbeat?.Dispose();
            heartbeat = null;
            shiftId = -1;
            shiftUserId = 0;
            earlierTodaySeconds = 0;
            totalsDay = default;
        }

        private static void Save(bool finish, bool requireSaved = false)
        {
            if (shiftId < 0)
                return;

            try
            {
                using var connection = Database.OpenConnection();
                using var command = connection.CreateCommand();

                command.CommandText = finish
                    ? "UPDATE WorkShifts SET LastSeen = @now, EndedAt = @now WHERE Id = @id AND UserId = @user AND EndedAt IS NULL"
                    : "UPDATE WorkShifts SET LastSeen = @now WHERE Id = @id AND UserId = @user AND EndedAt IS NULL";

                command.Parameters.AddWithValue("@now", Stamp(DateTime.Now));
                command.Parameters.AddWithValue("@id", shiftId);
                command.Parameters.AddWithValue("@user", shiftUserId);

                int updated = command.ExecuteNonQuery();
                if (requireSaved && updated != 1)
                    throw new InvalidOperationException("Активну зміну не знайдено.");
            }
            catch when (!requireSaved)
            {
                // Preserve the last successful heartbeat if Windows is closing.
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
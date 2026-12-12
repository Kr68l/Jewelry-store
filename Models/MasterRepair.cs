using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace JewelryStore
{
    public sealed record MasterRepair(
        int Id,
        string Name,
        string Problem,
        string WorkType,
        string Material,
        string Fineness,
        string Status,
        string AdminStatus,
        string ReadyDate)
    {
        public string Number => $"РМ-{Id:000000}";
        public string ReceivedDate { get; init; } = "";
        public string EstimateNumber { get; init; } = "";
        public string ItemType { get; init; } = "";
        public string PaymentStatus { get; init; } = "";
        public string StartedAt { get; init; } = "";
        public string CompletedAt { get; init; } = "";
        public string HandoverAt { get; init; } = "";
        public int? MasterId { get; init; }
        public string ClientName { get; init; } = "";
        public string AssessmentNotes { get; init; } = "";
        public int NoticeCount { get; init; }
        public int UnreadCount { get; init; }
        public bool Handed => AdminStatus is "Отримано від майстра" or "Клієнта повідомлено" or "Видано" || !string.IsNullOrWhiteSpace(HandoverAt);
        public bool Ready => Status == "Готово" || Handed;
        public bool Paid => PaymentStatus == "Оплачено";
        public bool Active => !Ready;
        public bool Waiting => Ready && !Handed;
        public bool Overdue => Active && Due.HasValue && Due.Value.Date < DateTime.Today;
        public bool DueToday => Active && Due.HasValue && Due.Value.Date == DateTime.Today;
        public DateTime? Due => Parse(ReadyDate);
        public string DisplayStatus => Handed ? "Передано адміну" : Status;
        public string NoticeState
        {
            get
            {
                if (NoticeCount == 0)
                    return "Немає сповіщень";
                return UnreadCount > 0 ? $"Непрочитані: {UnreadCount}" : "Прочитано";
            }
        }

        public static DateTime? Parse(string? s) => DateTime.TryParseExact(s, new[]
        {
            "yyyy-MM-dd",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "dd.MM.yyyy"
        }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        public static string DateLabel(string? s, bool time = false) => Parse(s)?.ToString(time ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy") ?? "Не вказано";

        public override string ToString() => $"{Number} | {Name} | {DisplayStatus}";
    }
    public sealed record MasterHistoryEntry(string Date, string User, string Action, string Details);

    // Shared in-memory filtering for the three views and future reports. Unknown dates are never guessed.
    public sealed record MasterRepairFilter(
        string Query = "",
        string Status = "",
        string Type = "",
        string Material = "",
        string Fineness = "",
        string Work = "",
        string Urgency = "",
        DateTime? From = null,
        DateTime? To = null,
        string DateField = "Надходження",
        string Sort = "Найновіші")
    {
        public IEnumerable<MasterRepair> Apply(IEnumerable<MasterRepair> source)
        {
            static bool Match(string? a, string b) => string.IsNullOrEmpty(b) || string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase);
            var result = source.Where(r =>
            {
                var date = MasterRepair.Parse(DateField switch
                {
                    "Завершення" => r.CompletedAt,
                    "Передача" => r.HandoverAt,
                    "Термін" => r.ReadyDate,
                    _ => r.ReceivedDate
                });
                return (string.IsNullOrWhiteSpace(Query) || new[]
                {
                    r.Number,
                    r.EstimateNumber,
                    r.Name,
                    r.Problem,
                    r.ClientName,
                    r.ItemType,
                    r.Material,
                    r.Fineness,
                    r.WorkType,
                    r.DisplayStatus,
                    r.AdminStatus,
                    r.AssessmentNotes
                }.Any(s => s.Contains(Query.Trim(), StringComparison.CurrentCultureIgnoreCase)))
                    && (Status == "В роботі" ? r.Active && r.Status != "Не почато" : Match(r.DisplayStatus, Status))
                    && Match(r.ItemType, Type) && Match(r.Material, Material) && Match(r.Fineness, Fineness) && Match(r.WorkType, Work)
                    && (Urgency switch
                    {
                        "Прострочено" => r.Overdue,
                        "Термін сьогодні" => r.DueToday,
                        "Потребують уваги" => r.Overdue || r.DueToday,
                        "Без терміну" => !r.Due.HasValue,
                        _ => true
                    })
                    && (!From.HasValue || date.HasValue && date.Value.Date >= From.Value.Date) && (!To.HasValue || date.HasValue && date.Value.Date <= To.Value.Date);
            });
            return Sort switch
            {
                "За терміном" => result.OrderBy(r => r.Due ?? DateTime.MaxValue).ThenByDescending(r => r.Id),
                "За назвою" => result.OrderBy(r => r.Name).ThenByDescending(r => r.Id),
                "Найстаріші" => result.OrderBy(r => r.Id),
                _ => result.OrderByDescending(r => r.Id)
            };
        }
    }
}

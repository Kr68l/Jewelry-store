using System;
using System.Collections.Generic;

namespace JewelryStore
{
    // Готовый отчёт: и для таблицы на экране, и для PDF
    public sealed class ReportData
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Note { get; set; } = "";
        public bool ReceiptStyle { get; set; }          // true = PDF в виде узкого чека

        public List<string> Columns { get; } = new();
        public List<float> Weights { get; } = new();    // относительная ширина колонок
        public HashSet<int> RightAligned { get; } = new();
        public List<string[]> Rows { get; } = new();
        public List<(string Label, string Value)> Summary { get; } = new();

        public void AddColumn(string name, float weight = 1f, bool right = false)
        {
            if (right)
                RightAligned.Add(Columns.Count);

            Columns.Add(name);
            Weights.Add(weight);
        }
    }

    // Один дополнительный фильтр отчёта (выпадающий список, первая опция = "усі")
    public sealed class ReportFilter
    {
        public string Label { get; }
        public Func<List<string>> Options { get; }

        public ReportFilter(string label, Func<List<string>> options)
        {
            Label = label;
            Options = options;
        }
    }

    // Описание отчёта
    public sealed class ReportDefinition
    {
        public string Id { get; }
        public string Group { get; }
        public string Title { get; }
        public string Description { get; }
        public bool UsesPeriod { get; }
        public int DefaultPeriod { get; }
        public List<ReportFilter> Filters { get; }
        public Func<ReportQuery, ReportData> Build { get; }

        public ReportDefinition(
            string id, string group, string title, string description,
            bool usesPeriod, int defaultPeriod,
            List<ReportFilter> filters, Func<ReportQuery, ReportData> build)
        {
            Id = id;
            Group = group;
            Title = title;
            Description = description;
            UsesPeriod = usesPeriod;
            DefaultPeriod = defaultPeriod;
            Filters = filters;
            Build = build;
        }
    }

    // Что выбрал пользователь в фильтрах
    public sealed class ReportQuery
    {
        public DateTime From { get; set; } = DateTime.Today;
        public DateTime To { get; set; } = DateTime.Today;
        public string PeriodText { get; set; } = "";

        public List<string> Values { get; } = new();    // выбранный текст в каждом доп. фильтре
        public List<int> Indexes { get; } = new();      // выбранный индекс (0 = "усі")
    }
}
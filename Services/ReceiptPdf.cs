using System;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JewelryStore
{
    // Выгрузка любого отчёта в PDF
    public static class ReportPdf
    {
        public static void Create(string path, ReportData data)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            if (data.ReceiptStyle)
                CreateReceiptStyle(path, data);
            else
                CreateTable(path, data);
        }

        // ---------- Обычный отчёт-таблица ----------
        private static void CreateTable(string path, ReportData data)
        {
            bool landscape = data.Columns.Count >= 6;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("JEWELRYSTORE").FontSize(10).Bold().FontColor("#3070E1");
                        col.Item().Text(data.Title).FontSize(18).Bold();

                        if (data.Subtitle.Length > 0)
                            col.Item().Text(data.Subtitle);

                        col.Item().Text(
                            $"Дата формування: {DateTime.Now:dd.MM.yyyy HH:mm}   |   Харків, 1-ше відділення")
                            .FontColor(Colors.Grey.Darken1);
                    });

                    page.Content().PaddingVertical(14).Column(col =>
                    {
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                foreach (var weight in data.Weights)
                                    columns.RelativeColumn(weight);
                            });

                            table.Header(header =>
                            {
                                for (int i = 0; i < data.Columns.Count; i++)
                                    HeaderCell(header, data.Columns[i], data.RightAligned.Contains(i));
                            });

                            foreach (var row in data.Rows)
                            {
                                for (int i = 0; i < row.Length; i++)
                                    BodyCell(table, row[i], data.RightAligned.Contains(i));
                            }
                        });

                        if (data.Rows.Count == 0)
                        {
                            col.Item().PaddingTop(10)
                                .Text("За обраними умовами даних немає.").Italic();
                        }

                        if (data.Summary.Count > 0)
                        {
                            col.Item().PaddingTop(16).Column(sum =>
                            {
                                sum.Spacing(3);

                                foreach (var (label, value) in data.Summary)
                                {
                                    sum.Item().Row(row =>
                                    {
                                        row.ConstantItem(210).Text(label).Bold();
                                        row.RelativeItem().Text(value);
                                    });
                                }
                            });
                        }

                        if (data.Note.Length > 0)
                        {
                            col.Item().PaddingTop(14)
                                .Text(data.Note).Italic().FontColor(Colors.Grey.Darken1);
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("JewelryStore  •  Сторінка ");
                        text.CurrentPageNumber();
                        text.Span(" з ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf(path);
        }

        // ---------- Z-звіт в виде узкого чека ----------
        private static void CreateReceiptStyle(string path, ReportData data)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Если строка подсвечивается ошибкой (старая версия QuestPDF),
                    // замени на: page.Size(new PageSize(226, 700));
                    page.ContinuousSize(226);

                    page.Margin(12);
                    page.DefaultTextStyle(x => x.FontSize(8.5f));

                    page.Content().Column(col =>
                    {
                        col.Spacing(3);

                        col.Item().AlignCenter().Text("JEWELRYSTORE").Bold().FontSize(15);
                        col.Item().AlignCenter().Text("м. Харків, 1-ше відділення").FontSize(8);

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        col.Item().AlignCenter().Text(data.Title).Bold().FontSize(11);
                        col.Item().AlignCenter().Text(data.Subtitle).FontSize(8);

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        foreach (var row in data.Rows)
                        {
                            col.Item().Row(r =>
                            {
                                r.RelativeItem().Text(string.Join("  ", row.Take(row.Length - 1)));
                                r.ConstantItem(62).AlignRight().Text(row[^1]);
                            });
                        }

                        if (data.Rows.Count == 0)
                            col.Item().AlignCenter().Text("Продажів за сьогодні немає").Italic();

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        for (int i = 0; i < data.Summary.Count; i++)
                        {
                            var (label, value) = data.Summary[i];
                            bool last = i == data.Summary.Count - 1;

                            col.Item().Row(r =>
                            {
                                var left = r.RelativeItem().Text(label);
                                var right = r.ConstantItem(90).AlignRight().Text(value);

                                if (last)
                                {
                                    left.Bold().FontSize(10);
                                    right.Bold().FontSize(10);
                                }
                            });
                        }

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        if (data.Note.Length > 0)
                            col.Item().AlignCenter().Text(data.Note).FontSize(7.5f).Italic();
                    });
                });
            }).GeneratePdf(path);
        }

        private static void HeaderCell(TableCellDescriptor header, string value, bool right)
        {
            var cell = header.Cell().Background("#3070E1").Padding(6);

            if (right)
                cell = cell.AlignRight();

            cell.Text(value).FontColor(Colors.White).Bold();
        }

        private static void BodyCell(TableDescriptor table, string value, bool right)
        {
            var cell = table.Cell().BorderBottom(1).BorderColor("#E6E9EF").Padding(6);

            if (right)
                cell = cell.AlignRight();

            cell.Text(value);
        }
    }
}
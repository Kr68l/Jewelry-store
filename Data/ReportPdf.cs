
using System;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JewelryStore
{
    public static class ReceiptPdf
    {
        public static void Create(string path, ReportData data)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            bool landscape = data.Columns.Count > 5;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(landscape
                        ? PageSizes.A4.Landscape()
                        : PageSizes.A4);

                    page.Margin(25);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(header =>
                    {
                        header.Item()
                            .Text("JEWELRYSTORE")
                            .Bold().FontSize(18);

                        header.Item()
                            .Text("Звіт ювелірного магазину")
                            .FontSize(11);

                        header.Item()
                            .Text("Дата формування: " +
                                  DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                    });

                    page.Content().PaddingVertical(15).Column(column =>
                    {
                        column.Spacing(8);

                        column.Item().Text("Звіт").Bold().FontSize(14);

                        if (data.Summary.Count > 0)
                        {
                            column.Item().Text(string.Join("     |     ",
                                data.Summary.Select(s =>
                                    $"{s.Label}: {s.Value}")));
                        }

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                foreach (var weight in data.Weights)
                                    columns.RelativeColumn(weight);
                            });

                            table.Header(header =>
                            {
                                foreach (var name in data.Columns)
                                {
                                    header.Cell()
                                        .Background(Colors.Grey.Lighten2)
                                        .Padding(5)
                                        .Text(name)
                                        .Bold();
                                }
                            });

                            foreach (var row in data.Rows)
                            {
                                foreach (var value in row)
                                {
                                    table.Cell()
                                        .BorderBottom(0.5f)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5)
                                        .Text(Convert.ToString(value) ?? "");
                                }
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("JewelryStore  •  ");
                        text.Span("Сторінка ");
                        text.CurrentPageNumber();
                        text.Span(" з ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf(path);
        }
    }
}

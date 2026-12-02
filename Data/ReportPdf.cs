
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JewelryStore
{
    public static class ReceiptPdf
    {
        // Создание обычного отчёта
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

                        column.Item()
                            .Text("Звіт")
                            .Bold()
                            .FontSize(14);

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

        // Создание чека покупки
        public static void Create(
            string path,
            int orderId,
            DateTime date,
            IEnumerable<CartLine> lines,
            string method,
            int total,
            int given)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var items = lines.ToList();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Content().Column(column =>
                    {
                        column.Spacing(10);

                        column.Item()
                            .AlignCenter()
                            .Text("JEWELRYSTORE")
                            .Bold()
                            .FontSize(22);

                        column.Item()
                            .AlignCenter()
                            .Text("ЧЕК ПОКУПКИ")
                            .Bold()
                            .FontSize(16);

                        column.Item().Text($"Замовлення № {orderId}");
                        column.Item().Text($"Дата: {date:dd.MM.yyyy HH:mm}");
                        column.Item().Text($"Спосіб оплати: {method}");

                        column.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell()
                                    .Background(Colors.Grey.Lighten2)
                                    .Padding(5)
                                    .Text("Товар").Bold();

                                header.Cell()
                                    .Background(Colors.Grey.Lighten2)
                                    .Padding(5)
                                    .Text("Артикул").Bold();

                                header.Cell()
                                    .Background(Colors.Grey.Lighten2)
                                    .Padding(5)
                                    .Text("К-сть").Bold();

                                header.Cell()
                                    .Background(Colors.Grey.Lighten2)
                                    .Padding(5)
                                    .Text("Ціна").Bold();

                                header.Cell()
                                    .Background(Colors.Grey.Lighten2)
                                    .Padding(5)
                                    .Text("Сума").Bold();
                            });

                            foreach (var line in items)
                            {
                                table.Cell()
                                    .Padding(5)
                                    .Text(line.Item.Name);

                                table.Cell()
                                    .Padding(5)
                                    .Text(line.Item.Article);

                                table.Cell()
                                    .Padding(5)
                                    .Text(line.Quantity.ToString());

                                table.Cell()
                                    .Padding(5)
                                    .Text($"{line.Item.Price} грн");

                                table.Cell()
                                    .Padding(5)
                                    .Text($"{line.Total} грн");
                            }
                        });

                        column.Item()
                            .PaddingTop(15)
                            .AlignRight()
                            .Text($"Разом: {total} грн")
                            .Bold()
                            .FontSize(14);

                        column.Item()
                            .AlignRight()
                            .Text($"Отримано: {given} грн");

                        column.Item()
                            .AlignRight()
                            .Text($"Решта: {Math.Max(0, given - total)} грн");

                        column.Item()
                            .PaddingTop(20)
                            .AlignCenter()
                            .Text("Дякуємо за покупку!");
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

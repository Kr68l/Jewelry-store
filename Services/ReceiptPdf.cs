using System;
using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace JewelryStore
{
    // Чек в формате кассовой ленты (ширина ~80 мм)
    public static class ReceiptPdf
    {
        public static void Create(
            string path,
            int orderId,
            DateTime date,
            List<CartLine> lines,
            string paymentMethod,
            int total,
            int given)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Если эта строка подсвечивается ошибкой (старая версия QuestPDF),
                    // замени на: page.Size(new PageSize(226, 600));
                    page.ContinuousSize(226);

                    page.Margin(12);
                    page.DefaultTextStyle(x => x.FontSize(8.5f));

                    page.Content().Column(col =>
                    {
                        col.Spacing(3);

                        col.Item().AlignCenter().Text("JEWELRYSTORE").Bold().FontSize(15);
                        col.Item().AlignCenter().Text("Ювелірний магазин").FontSize(8);
                        col.Item().AlignCenter().Text("м. Харків, 1-ше відділення").FontSize(8);

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        col.Item().Text($"Чек № {orderId:D6}").Bold();
                        col.Item().Text($"Дата: {date:dd.MM.yyyy HH:mm}");

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        foreach (var line in lines)
                        {
                            col.Item().Text(line.Item.Name).Bold();

                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Text(
                                    $"{line.Quantity} × {line.Item.Price:N0} грн");

                                row.ConstantItem(80).AlignRight().Text(
                                    $"{line.Total:N0} грн");
                            });
                        }

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("РАЗОМ").Bold().FontSize(11);

                            row.ConstantItem(90).AlignRight()
                                .Text($"{total:N0} грн").Bold().FontSize(11);
                        });

                        col.Item().Text($"Спосіб оплати: {paymentMethod}");

                        if (paymentMethod == "Готівка")
                        {
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Text("Отримано");
                                row.ConstantItem(90).AlignRight().Text($"{given:N0} грн");
                            });

                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Text("Решта");
                                row.ConstantItem(90).AlignRight().Text($"{given - total:N0} грн");
                            });
                        }

                        col.Item().PaddingVertical(2).LineHorizontal(0.5f);

                        col.Item().AlignCenter().Text("Дякуємо за покупку!").Bold();
                    });
                });
            }).GeneratePdf(path);
        }
    }
}
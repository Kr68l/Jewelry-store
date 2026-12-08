
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JewelryStore
{
    public static class RepairDocumentPrinter
    {
        private sealed class PrintLine
        {
            public string Text { get; set; } = "";
            public float Size { get; set; } = 10;
            public bool Bold { get; set; }
            public float SpaceAfter { get; set; } = 7;
        }

        public static void PrintPickup(RepairOrderRecord order)
        {
            var lines = new List<PrintLine>();

            Add(lines, "JEWELRYSTORE", 18, true, 12);
            Add(lines, "КВИТАНЦІЯ ПРО ПРИЙНЯТТЯ ВИРОБУ",
                13, true, 16);

            Add(lines, $"Заявка: {order.OrderNumber}", 12, true);
            Add(lines, $"Дата прийняття: {order.ReceivedAt:dd.MM.yyyy}");
            Add(lines, "");

            Add(lines, "ДАНІ КЛІЄНТА", 11, true);
            Add(lines, $"ПІБ: {order.ClientName}");
            Add(lines, $"Телефон: {order.ClientPhone}");
            Add(lines, "");

            Add(lines, "ЮВЕЛІРНИЙ ВИРІБ", 11, true);
            Add(lines, $"Тип виробу: {order.ItemType}");
            Add(lines, $"Матеріал: {order.Material}");
            Add(lines, $"Проба: {Value(order.Fineness)}");

            if (order.PurchaseId.HasValue)
                Add(lines,
                    $"Пов'язана покупка: №{order.PurchaseId.Value}");

            Add(lines, "");
            Add(lines, "ВІДОМОСТІ ПРО РЕМОНТ", 11, true);
            Add(lines, $"Тип роботи: {order.WorkType}");
            Add(lines, $"Опис: {order.ProblemDescription}");

            Add(lines,
                $"Орієнтовна готовність: " +
                $"{order.EstimatedReadyAt:dd.MM.yyyy}");

            Add(lines, $"Вартість ремонту: {Money(order.Amount)}");
            Add(lines, $"Статус заявки: {order.Status}");
            Add(lines, $"Оплата: {order.PaymentStatus}");

            if (!string.IsNullOrWhiteSpace(order.Notes))
            {
                Add(lines, "");
                Add(lines, $"Примітки: {order.Notes}");
            }

            Add(lines, "", 10, false, 15);

            Add(lines,
                "Збережіть цю квитанцію до отримання виробу.",
                10, true);

            Add(lines,
                "Для отримання виробу зверніться до працівника " +
                "магазину та пред'явіть квитанцію.");

            Add(lines,
                "Зазначена дата готовності є орієнтовною.");

            Add(lines, "", 10, false, 20);
            Add(lines, "Підпис працівника: _______________________");

            PrintDocumentLines(
                $"Квитанція {order.OrderNumber}",
                lines);
        }

        public static void PrintPayment(RepairOrderRecord order)
        {
            var lines = new List<PrintLine>();

            Add(lines, "JEWELRYSTORE", 18, true, 12);

            Add(lines,
                "ПІДТВЕРДЖЕННЯ ОПЛАТИ РЕМОНТУ",
                13, true, 8);

            Add(lines, "НЕФІСКАЛЬНИЙ ДОКУМЕНТ", 10, true, 17);

            Add(lines, $"Номер заявки: {order.OrderNumber}", 11, true);
            Add(lines, $"Дата оплати: {order.PaidAt:dd.MM.yyyy HH:mm}");

            Add(lines, "");
            Add(lines, $"Клієнт: {order.ClientName}");
            Add(lines, $"Телефон: {order.ClientPhone}");

            Add(lines, "");
            Add(lines, "ОПЛАЧЕНА ПОСЛУГА", 11, true);

            Add(lines, $"Тип роботи: {order.WorkType}");
            Add(lines, $"Виріб: {order.ItemType}");
            Add(lines, $"Матеріал: {order.Material}");

            Add(lines, "", 10, false, 15);
            Add(lines, $"СПЛАЧЕНО: {Money(order.Amount)}",
                16, true, 15);

            Add(lines, $"Статус: {order.PaymentStatus}", 11, true);

            Add(lines, "", 10, false, 17);

            Add(lines,
                "Документ підтверджує запис про оплату " +
                "в інформаційній системі JewelryStore.");

            Add(lines, "Не є фіскальним чеком.");

            Add(lines, "", 10, false, 18);
            Add(lines, "Підпис працівника: _______________________");

            PrintDocumentLines(
                $"Оплата {order.OrderNumber}",
                lines);
        }

        private static void PrintDocumentLines(
            string documentName,
            List<PrintLine> lines)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти документ PDF",
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = documentName + ".pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;
            QuestPDF.Settings.License = LicenseType.Community;
            Document.Create(doc => doc.Page(page =>
            {
                page.Size(PageSizes.A4); page.Margin(36);
                page.DefaultTextStyle(t => t.FontSize(10));
                page.Content().Column(column =>
                {
                    foreach (var line in lines)
                    {
                        var text = column.Item().PaddingBottom(line.SpaceAfter).Text(string.IsNullOrWhiteSpace(line.Text) ? " " : line.Text).FontSize(line.Size);
                        if (line.Bold) text.Bold();
                    }
                });
                page.Footer().AlignCenter().Text(t => { t.Span("JewelryStore • "); t.CurrentPageNumber(); });
            })).GeneratePdf(dialog.FileName);
        }

        private static void Add(
            List<PrintLine> lines,
            string text,
            float size = 10,
            bool bold = false,
            float spaceAfter = 7)
        {
            lines.Add(new PrintLine
            {
                Text = text,
                Size = size,
                Bold = bold,
                SpaceAfter = spaceAfter
            });
        }

        private static string Value(string text)
        {
            return string.IsNullOrWhiteSpace(text)
                ? "Не вказано"
                : text;
        }

        private static string Money(decimal amount)
        {
            return amount.ToString(
                "N2",
                CultureInfo.GetCultureInfo("uk-UA")) + " грн";
        }
    }
}

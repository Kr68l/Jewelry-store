using System;
using System.Windows.Forms;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace JewelryStore.Printing
{
    // One label layout for both roles. No customer contacts or prices.
    public static class RepairLabelPdf
    {
        public static void Save(RepairOrderRecord repair, string estimateNumber, IWin32Window owner)
        {
            if (repair.PaymentStatus != "Оплачено" || repair.Status == "Скасовано")
                throw new InvalidOperationException("Етикетка доступна лише для оплаченої заявки.");
            SaveCore(repair.OrderNumber, repair.ItemType, repair.JewelryName, repair.Material,
                repair.Fineness, repair.WorkType,
                repair.EstimatedReadyAt == DateTime.MinValue ? "Не вказано" : repair.EstimatedReadyAt.ToString("dd.MM.yyyy"), estimateNumber, owner);
        }

        public static void Save(MasterRepair repair, IWin32Window owner)
        {
            if (!repair.Paid || repair.AdminStatus == "Скасовано")
                throw new InvalidOperationException("Етикетка доступна лише для оплаченої заявки.");
            SaveCore(repair.Number, repair.ItemType, repair.Name, repair.Material, repair.Fineness,
                repair.WorkType, MasterRepair.DateLabel(repair.ReadyDate), repair.EstimateNumber, owner);
        }

        private static string Short(string? text, int length)
        {
            var value = string.IsNullOrWhiteSpace(text) ? "—" : string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return value.Length > length ? value[..(length - 1)] + "…" : value;
        }

        private static void SaveCore(string number, string type, string name, string material,
            string fineness, string work, string deadline, string estimate, IWin32Window owner)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти етикетку виробу",
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = $"Етикетка_{number}.pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(owner) != DialogResult.OK) return;
            QuestPDF.Settings.License = LicenseType.Community;
            Document.Create(doc => doc.Page(page =>
            {
                page.Size(50, 30, Unit.Millimetre);
                page.Margin(2, Unit.Millimetre);
                page.DefaultTextStyle(t => t.FontSize(7));
                page.Content().ScaleToFit().Column(c =>
                {
                    c.Item().AlignCenter().Text("JEWELRYSTORE").FontSize(6);
                    c.Item().AlignCenter().Text(number).FontSize(14).Bold();
                    c.Item().PaddingVertical(1).LineHorizontal(0.5f);
                    c.Item().Text(Short(string.IsNullOrWhiteSpace(type) ? name : type, 26)).Bold();
                    c.Item().Text(Short(material, 16) + " · " + Short(fineness, 8));
                    c.Item().Text("Робота: " + Short(work, 24));
                    c.Item().Text("Термін: " + deadline);
                    if (!string.IsNullOrWhiteSpace(estimate)) c.Item().Text("Оцінка: " + estimate).FontSize(6);
                });
            })).GeneratePdf(dialog.FileName);
        }
    }
}

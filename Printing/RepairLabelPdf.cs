using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Windows.Forms;

namespace JewelryStore.Printing
{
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

        private static string Clean(string? text)
        {
            return string.IsNullOrWhiteSpace(text)
                ? "—"
                : string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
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

            byte[] BuildPdf(bool extended) => Document.Create(doc => doc.Page(page =>
            {
                if (extended)
                {
                    page.ContinuousSize(50, Unit.Millimetre);
                    page.MinSize(new PageSize(50 * 72f / 25.4f, 30 * 72f / 25.4f));
                }
                else
                {
                    page.MinSize(new PageSize(50 * 72f / 25.4f, 30 * 72f / 25.4f));
                    page.MaxSize(new PageSize(50 * 72f / 25.4f, 60 * 72f / 25.4f));
                }

                page.Margin(2, Unit.Millimetre);
                page.DefaultTextStyle(t => t.FontSize(7));
                page.Content().ShowEntire().Column(c =>
                {
                    c.Spacing(1);
                    c.Item().AlignCenter().Text("JEWELRYSTORE").FontSize(6);
                    c.Item().AlignCenter().Text(Clean(number)).FontSize(14).Bold();
                    c.Item().PaddingVertical(1).LineHorizontal(0.5f);
                    c.Item().Text(Clean(string.IsNullOrWhiteSpace(type) ? name : type)).Bold();
                    c.Item().Text(Clean(material) + " · " + Clean(fineness));
                    c.Item().Text("Робота: " + Clean(work));
                    c.Item().Text("Термін: " + Clean(deadline));
                    if (!string.IsNullOrWhiteSpace(estimate))
                        c.Item().Text("Оцінка: " + Clean(estimate)).FontSize(6);
                });
            })).GeneratePdf();

            byte[] pdf;
            try
            {
                pdf = BuildPdf(false);
            }
            catch (DocumentLayoutException)
            {
                var answer = MessageBox.Show(owner,
                    "Вміст не поміщається на етикетці заввишки 60 мм. " +
                    "Зберегти довшу етикетку без скорочення тексту?",
                    "Розмір етикетки", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) return;
                pdf = BuildPdf(true);
            }

            System.IO.File.WriteAllBytes(dialog.FileName, pdf);
        }
    }
}

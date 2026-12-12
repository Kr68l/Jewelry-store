using System.Windows.Forms;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace JewelryStore.Printing
{
    public static class RepairEstimatePdf
    {
        public static void Save(RepairEstimate e, IWin32Window owner)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти квитанцію оцінки",
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = $"Оцінка_{e.Number}.pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(owner) != DialogResult.OK)
                return;
            QuestPDF.Settings.License = LicenseType.Community;
            Document.Create(doc => doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(t => t.FontSize(11));
                page.Header().Column(c =>
                {
                    c.Item().Text("JewelryStore").FontSize(22).Bold().FontColor("#3070E1");
                    c.Item().Text("КВИТАНЦІЯ ПОПЕРЕДНЬОЇ ОЦІНКИ ВИРОБУ").FontSize(16).Bold();
                    c.Item().Text($"№ {e.Number} • {e.CreatedAt:dd.MM.yyyy HH:mm}");
                });
                page.Content().PaddingVertical(15).Column(c =>
                {
                    c.Spacing(7);
                    void Line(string title, string value) => c.Item().Text($"{title}: {(string.IsNullOrWhiteSpace(value) ? "Не вказано" : value)}");
                    Line("Майстер", e.MasterName);
                    Line("Клієнт", e.ClientName);
                    Line("Телефон", e.Phone);
                    Line("Виріб", e.ItemName);
                    Line("Тип", e.ItemType);
                    Line("Матеріал", e.Material);
                    Line("Проба", e.Fineness);
                    Line("Вага, г", e.Weight);
                    Line("Походження", e.PurchaseId.HasValue ? "Історія покупок" : "Введено вручну");
                    Line("Зовнішній стан", e.Condition);
                    Line("Несправність", e.Problem);
                    Line("Роботи", e.Work);
                    Line("Примітки", e.Notes);
                    Line("Орієнтовна дата готовності", e.ReadyAt.ToString("dd.MM.yyyy"));
                    c.Item().Background("#EDF3FF").Padding(12).Text($"Погоджена вартість: {e.Amount:N2} грн").Bold().FontSize(16);
                    c.Item().Text("Клієнт погодив вартість та умови ремонту. Для оформлення заявки, оплати та передачі виробу зверніться до адміністратора разом із виробом. Документ не підтверджує оплату або прийняття виробу на ремонт.").Bold();
                    c.Item().Text("Підпис майстра: ____________    Підпис клієнта: ____________");
                });
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("JewelryStore • ");
                    t.CurrentPageNumber();
                });
            })).GeneratePdf(dialog.FileName);
        }
    }
}

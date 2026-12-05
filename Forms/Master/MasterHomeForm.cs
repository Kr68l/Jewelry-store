using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterHomeForm : MasterBaseForm
    {
        // ДЕМО-ДАННЫЕ. Как только пришлёшь Models/RepairOrderRecord.cs и
        // Data/JewelryRepository.cs, заменю этот список на настоящий запрос к базе.
        private class RepairDemoItem
        {
            public string Name;
            public string Article;
            public string Status;
        }

        private static readonly List<RepairDemoItem> DemoItems = new()
        {
            new RepairDemoItem { Name = "Каблучка «Аврора»", Article = "J-001", Status = "В процесі" },
            new RepairDemoItem { Name = "Браслет «Мілан»", Article = "J-003", Status = "Прийнято в роботу" },
            new RepairDemoItem { Name = "Підвіска «Крапля»", Article = "J-012", Status = "Готово" },
            new RepairDemoItem { Name = "Сережки «Крапельки»", Article = "J-006", Status = "Не почато" },
            new RepairDemoItem { Name = "Каблучка «Класика»", Article = "J-009", Status = "Готово" },
        };

        public MasterHomeForm() : base("Головна")
        {
            BuildContent();
        }

        private void BuildContent()
        {
            int inRepair = DemoItems.Count(i => i.Status == "В процесі" || i.Status == "Прийнято в роботу");
            int doneNotReceived = DemoItems.Count(i => i.Status == "Готово");
            int notStarted = DemoItems.Count(i => i.Status == "Не почато");

            var title = new Label
            {
                Text = "Статистика ремонту",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Top = 20,
                Left = 20
            };

            var cardsPanel = new FlowLayoutPanel
            {
                Top = 55,
                Left = 20,
                Width = 1000,
                Height = 140,
                FlowDirection = FlowDirection.LeftToRight
            };

            cardsPanel.Controls.Add(BuildStatCard("В ремонті", inRepair));
            cardsPanel.Controls.Add(BuildStatCard("Готово, не отримано", doneNotReceived));
            cardsPanel.Controls.Add(BuildStatCard("Не почато", notStarted));

            var tableTitle = new Label
            {
                Text = "Список прикрас у ремонті",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Top = 210,
                Left = 20
            };

            var table = new DataGridView
            {
                Top = 245,
                Left = 20,
                Width = 1000,
                Height = 400,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            table.Columns.Add("Name", "Назва виробу");
            table.Columns.Add("Article", "Артикул");
            table.Columns.Add("Status", "Статус");

            foreach (var item in DemoItems)
                table.Rows.Add(item.Name, item.Article, item.Status);

            ContentPanel.Controls.Add(title);
            ContentPanel.Controls.Add(cardsPanel);
            ContentPanel.Controls.Add(tableTitle);
            ContentPanel.Controls.Add(table);
        }

        private static Panel BuildStatCard(string title, int value)
        {
            var panel = new Panel
            {
                Width = 300,
                Height = 120,
                Margin = new Padding(10, 0, 10, 0),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.Controls.Add(new Label
            {
                Text = title,
                Top = 12,
                Left = 12,
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            });
            panel.Controls.Add(new Label
            {
                Text = value.ToString(),
                Top = 42,
                Left = 12,
                AutoSize = true,
                Font = new Font("Segoe UI", 24, FontStyle.Bold)
            });
            return panel;
        }
    }
}
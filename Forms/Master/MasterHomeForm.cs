using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterHomeForm : MasterBaseForm
    {
        private class RepairDemoItem
        {
            public string Name = "";
            public string Article = "";
            public string Status = "";
        }

        private static readonly List<RepairDemoItem> AllItems = new()
        {
            new RepairDemoItem { Name = "Каблучка «Аврора»", Article = "J-001", Status = "В процесі" },
            new RepairDemoItem { Name = "Браслет «Мілан»", Article = "J-003", Status = "Прийнято в роботу" },
            new RepairDemoItem { Name = "Підвіска «Крапля»", Article = "J-012", Status = "Готово" },
            new RepairDemoItem { Name = "Сережки «Крапельки»", Article = "J-006", Status = "Не почато" },
            new RepairDemoItem { Name = "Каблучка «Класика»", Article = "J-009", Status = "Готово" },
        };

        private DataGridView _table = null!;

        public MasterHomeForm() : base("Головна")
        {
            BuildContent();
        }

        private void BuildContent()
        {
            int inRepair = AllItems.Count(i => i.Status is "В процесі" or "Прийнято в роботу");
            int doneNotReceived = AllItems.Count(i => i.Status == "Готово");
            int notStarted = AllItems.Count(i => i.Status == "Не почато");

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

            _table = new DataGridView
            {
                Top = 245,
                Left = 20,
                Width = 1000,
                Height = 280,                 // компактнее, без растягивания на всё окно
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Color.FromArgb(230, 230, 230),
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 36,
                RowTemplate = { Height = 32 }
            };

            _table.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
            _table.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _table.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _table.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            _table.DefaultCellStyle.SelectionForeColor = Color.Black;
            _table.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);

            _table.Columns.Add("Name", "Назва виробу");
            _table.Columns.Add("Article", "Артикул");
            _table.Columns.Add("Status", "Статус");

            _table.CellPainting += Table_CellPainting;

            FillTable(AllItems);

            ContentPanel.Controls.Add(title);
            ContentPanel.Controls.Add(cardsPanel);
            ContentPanel.Controls.Add(tableTitle);
            ContentPanel.Controls.Add(_table);
        }

        // Поиск из шапки (общей для всех страниц мастера) фильтрует эту таблицу.
        protected override void OnSearch(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                FillTable(AllItems);
                return;
            }

            var filtered = AllItems.Where(i =>
                i.Name.Contains(query, System.StringComparison.OrdinalIgnoreCase) ||
                i.Article.Contains(query, System.StringComparison.OrdinalIgnoreCase) ||
                i.Status.Contains(query, System.StringComparison.OrdinalIgnoreCase)
            ).ToList();

            FillTable(filtered);
        }

        private void FillTable(IEnumerable<RepairDemoItem> items)
        {
            _table.Rows.Clear();
            foreach (var item in items)
                _table.Rows.Add(item.Name, item.Article, item.Status);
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

        // --- Цветные бейджи статуса, как у админа ---
        private void Table_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 2) // колонка "Статус"
                return;

            e.PaintBackground(e.ClipBounds, true);

            var status = e.Value?.ToString() ?? "";
            var (bg, fg) = GetStatusColors(status);

            var badgeRect = new Rectangle(
                e.CellBounds.X + 8, e.CellBounds.Y + 6,
                e.CellBounds.Width - 16, e.CellBounds.Height - 12);

            using var path = RoundedRect(badgeRect, 10);
            using var brush = new SolidBrush(bg);
            e.Graphics!.FillPath(brush, path);

            TextRenderer.DrawText(
                e.Graphics, status, new Font("Segoe UI", 9, FontStyle.Bold),
                badgeRect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            e.Handled = true;
        }

        private static (Color bg, Color fg) GetStatusColors(string status) => status switch
        {
            "Готово" => (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 163, 74)),
            "В процесі" => (Color.FromArgb(219, 234, 254), Color.FromArgb(37, 99, 235)),
            "Прийнято в роботу" => (Color.FromArgb(254, 243, 199), Color.FromArgb(217, 119, 6)),
            "Не почато" => (Color.FromArgb(243, 244, 246), Color.FromArgb(107, 114, 128)),
            _ => (Color.FromArgb(243, 244, 246), Color.FromArgb(55, 65, 81))
        };

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
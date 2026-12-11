using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterHomeForm : MasterBaseForm
    {
        private readonly MasterRepository repository = new();
        private readonly RepairEstimateRepository estimates = new();

        private readonly Label[] counts = new Label[4];
        private readonly Label[] todayCounts = new Label[3];

        private readonly Color blue = Color.FromArgb(37, 99, 235);

        private readonly FlowLayoutPanel attention = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(12)
        };

        public MasterHomeForm() : base("Головна")
        {
            InitializeDashboard();

            VisibleChanged += (_, _) =>
            {
                if (Visible)
                {
                    ReloadSafe();
                }
            };

            ReloadSafe();
        }

        // Побудова головної сторінки

        private void InitializeDashboard()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(18),
                BackColor = Color.FromArgb(244, 245, 247)
            };

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 78));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 118));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 108));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 154));

            root.Controls.Add(CreateHeader(), 0, 0);
            root.Controls.Add(CreateSummaryCards(), 0, 1);

            root.Controls.Add(
                CreateSection("Швидкі дії", CreateQuickActions()),
                0, 2);

            root.Controls.Add(
                CreateSection("Потребують уваги", attention),
                0, 3);

            root.Controls.Add(
                CreateSection(
                    "Результати за сьогодні",
                    CreateDailyResults()),
                0, 4);

            ContentPanel.Controls.Add(root);
        }

        // Заголовок та дата

        private TableLayoutPanel CreateHeader()
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2
            };

            header.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            header.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 140));

            header.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 40));

            header.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var title = new Label
            {
                Text = "Робочий кабінет майстра",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                Dock = DockStyle.Fill
            };

            var date = new Label
            {
                Text = DateTime.Today.ToString(
                    "dddd, d MMMM yyyy",
                    new System.Globalization.CultureInfo("uk-UA")),
                ForeColor = Color.DimGray,
                Dock = DockStyle.Fill
            };

            var refresh = CreateActionButton(
                "Оновити",
                ReloadSafe);

            header.Controls.Add(title, 0, 0);
            header.Controls.Add(date, 0, 1);
            header.Controls.Add(refresh, 1, 0);

            header.SetRowSpan(refresh, 2);

            return header;
        }

        // Основні показники ремонту

        private TableLayoutPanel CreateSummaryCards()
        {
            var cards = CreateColumns(4);

            cards.Controls.Add(
                CreateSummaryCard(
                    0,
                    "Нові заявки",
                    blue,
                    () => Navigator.Open<ItemStatusForm>(this, page => page.OpenCategory("Не почато"))),
                0, 0);

            cards.Controls.Add(
                CreateSummaryCard(
                    1,
                    "В роботі",
                    blue,
                    () => Navigator.Open<ItemStatusForm>(this, page => page.OpenCategory("В роботі"))),
                1, 0);

            cards.Controls.Add(
                CreateSummaryCard(
                    2,
                    "Готові до передачі",
                    Color.SeaGreen,
                    () => Navigator.Open<GiveItemForm>(this, page => page.OpenWaiting())),
                2, 0);

            cards.Controls.Add(
                CreateSummaryCard(
                    3,
                    "Потребують уваги",
                    Color.DarkGoldenrod,
                    () => Navigator.Open<ItemStatusForm>(this, page => page.OpenCategory(urgency: "Потребують уваги"))),
                3, 0);

            return cards;
        }

        private Panel CreateSummaryCard(
            int index,
            string title,
            Color color,
            Action action)
        {
            var card = UiHelper.CreatePanel(Color.White, 12);

            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(10);
            card.Margin = new Padding(4);
            card.Cursor = Cursors.Hand;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0)
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 55));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 45));

            counts[index] = new Label
            {
                Text = "—",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = color
            };

            var caption = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };

            layout.Controls.Add(counts[index], 0, 0);
            layout.Controls.Add(caption, 0, 1);

            card.Controls.Add(layout);

            Control[] clickableControls =
            {
                card,
                layout,
                counts[index],
                caption
            };

            foreach (Control control in clickableControls)
            {
                control.Cursor = Cursors.Hand;
                control.Click += (_, _) => action();
            }

            return card;
        }

        // Швидкі дії

        private TableLayoutPanel CreateQuickActions()
        {
            var quick = CreateColumns(4);

            quick.Controls.Add(
                CreateActionButton(
                    "Оцінити виріб",
                    () => Navigator.Open<RepairEstimateForm>(this)),
                0, 0);

            quick.Controls.Add(
                CreateActionButton(
                    "Перейти до ремонтів",
                    () => Navigator.Open<ItemStatusForm>(this)),
                1, 0);

            quick.Controls.Add(
                CreateActionButton(
                    "Передача виробів",
                    () => Navigator.Open<GiveItemForm>(this)),
                2, 0);

            quick.Controls.Add(
                CreateActionButton(
                    "Сформувати звіт",
                    () => Navigator.Open<MasterReportsForm>(this)),
                3, 0);

            return quick;
        }

        // Результати роботи за поточний день

        private TableLayoutPanel CreateDailyResults()
        {
            var daily = CreateColumns(3);

            string[] titles =
            {
                "Оцінено виробів",
                "Завершено ремонтів",
                "Передано адміністратору"
            };

            for (int i = 0; i < titles.Length; i++)
            {
                var cell = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 2,
                    Margin = new Padding(3, 0, 3, 0)
                };

                cell.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 55));

                cell.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 45));

                todayCounts[i] = new Label
                {
                    Text = "—",
                    Font = new Font("Segoe UI", 22, FontStyle.Bold),
                    ForeColor = blue,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0)
                };

                var caption = new Label
                {
                    Text = titles[i],
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    ForeColor = Color.FromArgb(55, 65, 81),
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0)
                };

                cell.Controls.Add(todayCounts[i], 0, 0);
                cell.Controls.Add(caption, 0, 1);

                daily.Controls.Add(cell, i, 0);
            }

            return daily;
        }

        // Допоміжні елементи інтерфейсу

        private static TableLayoutPanel CreateColumns(int count)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = count,
                RowCount = 1,
                Margin = new Padding(0)
            };

            for (int i = 0; i < count; i++)
            {
                layout.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100f / count));
            }

            return layout;
        }

        private static Panel CreateSection(
            string title,
            Control content)
        {
            var panel = UiHelper.CreatePanel(Color.White, 12);

            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(4, 5, 4, 5);
            panel.Padding = new Padding(10);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0)
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 28));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var heading = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            content.Dock = DockStyle.Fill;

            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(content, 0, 1);

            panel.Controls.Add(layout);

            return panel;
        }

        private Button CreateActionButton(
            string text,
            Action action)
        {
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = blue,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Margin = new Padding(4),
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderColor =
                Color.FromArgb(211, 222, 238);

            button.Click += (_, _) => action();

            return button;
        }

        // Оновлення даних головної сторінки

        private void ReloadSafe()
        {
            try
            {
                var rows = repository.GetRepairs(true);

                var urgent = rows
                    .Where(r => r.Overdue || r.DueToday)
                    .OrderBy(r => r.Due)
                    .ToList();

                var today = DateTime.Today;

                counts[0].Text = rows.Count(
                    r => r.Active && r.Status == "Не почато")
                    .ToString();

                counts[1].Text = rows.Count(
                    r => r.Active && r.Status != "Не почато")
                    .ToString();

                counts[2].Text = rows.Count(
                    r => r.Waiting)
                    .ToString();

                counts[3].Text = urgent.Count.ToString();

                todayCounts[0].Text = estimates.GetMine()
                    .Count(e => e.CreatedAt.Date == today)
                    .ToString();

                todayCounts[1].Text = rows.Count(
                    r => MasterRepair.Parse(r.CompletedAt)?.Date == today)
                    .ToString();

                todayCounts[2].Text = rows.Count(
                    r => MasterRepair.Parse(r.HandoverAt)?.Date == today)
                    .ToString();

                ClearAttention();

                if (urgent.Count == 0)
                {
                    ShowEmptyAttention();
                    return;
                }

                foreach (var repair in urgent)
                {
                    AddAttentionItem(
                        repair.Number,
                        repair.Name,
                        repair.Overdue);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    ex.Message,
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        // Ремонти, що потребують уваги

        private void ClearAttention()
        {
            while (attention.Controls.Count > 0)
            {
                attention.Controls[0].Dispose();
            }
        }

        private void ShowEmptyAttention()
        {
            attention.Controls.Add(new Label
            {
                Text = "Термінових ремонтів немає.",
                AutoSize = true,
                ForeColor = Color.DimGray
            });
        }

        private void AddAttentionItem(
            string number,
            string name,
            bool overdue)
        {
            string status = overdue
                ? "Прострочено"
                : "Термін сьогодні";

            var button = CreateActionButton(
                $"{number} · {name} — {status}",
                () => OpenRepair(number));

            button.Dock = DockStyle.None;
            button.Width = Math.Max(
                450,
                attention.ClientSize.Width - 35);

            button.Height = 42;
            button.TextAlign = ContentAlignment.MiddleLeft;

            button.ForeColor = overdue
                ? Color.Firebrick
                : Color.DarkGoldenrod;

            attention.Controls.Add(button);
        }

        private void OpenRepair(string number)
        {
            Navigator.Open<ItemStatusForm>(this);

            var page = Application.OpenForms
                .OfType<ItemStatusForm>()
                .FirstOrDefault(form => form.Visible);

            page?.OpenRepair(number);
        }
    }
}

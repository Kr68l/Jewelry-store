using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace JewelryStore.Forms.Admin
{
    // Главная страница
    public class show_home : BaseShellForm
    {
        private readonly TextBox homeSearch = new();
        private readonly DataGridView grid = new();
        private readonly Label countBadge = new();

        private readonly Label[] statValues =
            { new Label(), new Label(), new Label(), new Label() };

        private readonly Font pillFont = new("Segoe UI", 8.5F, FontStyle.Bold);

        private List<JewelryItem> all = new();
        private bool syncing;

        // 0 = пункт меню "Головна"
        public show_home() : base(selectedMenuIndex: 0)
        {
            Text = "JewelryStore — Головна";

            searchBox.PlaceholderText = "Пошук прикраси...";
            searchBox.Visible = false; // на Головній верхній пошук приховано — є свій нижче

            Database.Initialize();

            BuildContent();
            LoadData();

            VisibleChanged += (s, e) =>
            {
                if (Visible)
                    LoadData();
            };
        }

        // Поиск сверху и поиск в карточке работают как один
        protected override void OnSearchChanged() => SetSearch(searchBox.Text);

        private void SetSearch(string text)
        {
            if (syncing)
                return;

            syncing = true;

            if (searchBox.Text != text) searchBox.Text = text;
            if (homeSearch.Text != text) homeSearch.Text = text;

            syncing = false;

            ApplyFilter();
        }

        // =====================================================
        // ИНТЕРФЕЙС
        // =====================================================

        private void BuildContent()
        {
            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = background
            };

            contentHost.Controls.Add(scroll);

            var page = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = background,
                Margin = new Padding(0)
            };

            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));   // поиск
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));    // заголовок "Статистика"
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));   // карточки
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));   // управление покупателями
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 480));   // таблица

            scroll.Controls.Add(page);

            page.Controls.Add(BuildSearchCard(), 0, 0);

            page.Controls.Add(new Label
            {
                Text = "Статистика магазину",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor,
                Margin = new Padding(2, 0, 0, 8)
            }, 0, 1);

            page.Controls.Add(BuildStats(), 0, 2);
            page.Controls.Add(BuildManageCard(), 0, 3);
            page.Controls.Add(BuildListCard(), 0, 4);
        }

        private Panel BuildSearchCard()
        {
            var card = CreatePanel(Color.White, 12);

            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 12);

            card.Controls.Add(new Label
            {
                Text = "Пошук прикраси",
                Location = new Point(20, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            });

            homeSearch.PlaceholderText = "Назва, артикул, метал, категорія...";
            homeSearch.Font = new Font("Segoe UI", 10.5F);
            homeSearch.BorderStyle = BorderStyle.FixedSingle;
            homeSearch.Location = new Point(20, 58);
            homeSearch.Width = 600;

            homeSearch.TextChanged += (s, e) => SetSearch(homeSearch.Text);
            homeSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                    ApplyFilter();
            };

            card.Controls.Add(homeSearch);

            var button = new Button
            {
                Text = "Пошук",
                Size = new Size(96, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => ApplyFilter();

            card.Controls.Add(button);

            card.Resize += (s, e) =>
            {
                button.Location = new Point(card.Width - 20 - button.Width, 56);
                homeSearch.Width = Math.Max(200, card.Width - 40 - button.Width - 12);
            };

            return card;
        }

        private Control BuildStats()
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = background,
                Margin = new Padding(0, 0, 0, 12)
            };

            for (int i = 0; i < 4; i++)
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            row.Controls.Add(CreateStatCard("Всього виробів", statValues[0],
                "Ювелірні вироби в каталозі",
                () => Navigator.OpenReport(this, "stock"), 12), 0, 0);

            row.Controls.Add(CreateStatCard("Продано за місяць", statValues[1],
                "Продані вироби за 30 днів",
                () => Navigator.OpenReport(this, "sales"), 12), 1, 0);

            row.Controls.Add(CreateStatCard("Нові поставки", statValues[2],
                "Нові надходження за тиждень",
                () => Navigator.OpenReport(this, "deliveries"), 12), 2, 0);

            row.Controls.Add(CreateStatCard("Список покупців", statValues[3],
                "Зареєстровані покупці",
                () => Navigator.OpenReport(this, "customers"), 0), 3, 0);

            return row;
        }

        private Panel CreateStatCard(
            string title, Label valueLabel, string subtitle, Action onClick, int rightMargin)
        {
            var card = CreatePanel(Color.White, 12);

            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, rightMargin, 0);

            card.Controls.Add(new Label
            {
                Text = title,
                Location = new Point(20, 18),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray
            });

            valueLabel.Text = "0";
            valueLabel.Location = new Point(20, 44);
            valueLabel.Size = new Size(240, 40);
            valueLabel.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            valueLabel.ForeColor = textColor;

            card.Controls.Add(valueLabel);

            card.Controls.Add(new Label
            {
                Text = subtitle,
                Location = new Point(20, 98),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(150, 154, 163)
            });

            MakeClickable(card, onClick);

            return card;
        }

        private Panel BuildManageCard()
        {
            var card = CreatePanel(Color.White, 12);

            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 12);

            card.Controls.Add(new Label
            {
                Text = "Управління покупцями",
                Location = new Point(20, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            });

            var find = new Button
            {
                Text = "Пошук покупця",
                Location = new Point(20, 60),
                Size = new Size(150, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            find.FlatAppearance.BorderSize = 0;
            find.Click += (s, e) => Navigator.Open<show_all_people>(this);

            var list = new Button
            {
                Text = "Список усіх покупців",
                Location = new Point(182, 60),
                Size = new Size(190, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = accent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            list.FlatAppearance.BorderColor = accent;
            list.Click += (s, e) => Navigator.Open<show_all_people>(this);

            card.Controls.Add(find);
            card.Controls.Add(list);

            return card;
        }

        private Panel BuildListCard()
        {
            var card = CreatePanel(Color.White, 12);

            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(20, 64, 20, 18);
            card.Margin = new Padding(0, 0, 0, 12);

            card.Controls.Add(new Label
            {
                Text = "Список ювелірних прикрас",
                Location = new Point(20, 18),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            });

            countBadge.Size = new Size(120, 28);
            countBadge.TextAlign = ContentAlignment.MiddleCenter;
            countBadge.BackColor = Color.FromArgb(232, 240, 255);
            countBadge.ForeColor = accent;
            countBadge.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            card.Controls.Add(countBadge);

            card.Resize += (s, e) =>
                countBadge.Location = new Point(card.Width - 20 - countBadge.Width, 16);

            ConfigureGrid();

            grid.Dock = DockStyle.Fill;
            card.Controls.Add(grid);

            return card;
        }

        private void ConfigureGrid()
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;

            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(235, 237, 241);

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 42;
            grid.RowTemplate.Height = 46;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(246, 247, 250);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(90, 94, 104);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);

            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            grid.DefaultCellStyle.ForeColor = textColor;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 246, 255);
            grid.DefaultCellStyle.SelectionForeColor = textColor;

            AddColumn("Назва виробу", 28);
            AddColumn("Категорія", 12);
            AddColumn("Метал", 14);
            AddColumn("Вага (г)", 9);
            AddColumn("Ціна (₴)", 11);
            AddColumn("Статус", 17);
            AddColumn("Артикул", 10);

            // Статус рисуем как цветную "таблетку"
            grid.CellPainting += PaintStatusPill;
        }

        private void AddColumn(string header, float weight)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private void PaintStatusPill(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 5 || e.Value is null)
                return;

            var g = e.Graphics;

            if (g == null)
                return;

            e.Handled = true;
            e.PaintBackground(e.CellBounds, true);

            string text = Convert.ToString(e.Value) ?? "";

            var (back, fore) = text switch
            {
                "В наявності" => (Color.FromArgb(222, 247, 233), Color.FromArgb(24, 125, 66)),
                "Закінчується" => (Color.FromArgb(255, 240, 214), Color.FromArgb(178, 100, 10)),
                _ => (Color.FromArgb(255, 228, 228), Color.FromArgb(200, 50, 50))
            };

            var size = TextRenderer.MeasureText(text, pillFont);

            var pill = new Rectangle(
                e.CellBounds.X + 8,
                e.CellBounds.Y + (e.CellBounds.Height - 26) / 2,
                size.Width + 22,
                26);

            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var path = RoundedPath(pill, 13);
            using var brush = new SolidBrush(back);

            g.FillPath(brush, path);

            TextRenderer.DrawText(g, text, pillFont, pill, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            return path;
        }

        // =====================================================
        // ДАННЫЕ
        // =====================================================

        private void LoadData()
        {
            all = JewelryRepository.GetJewelry(null, null, null);

            var stats = ReportService.GetHomeStats();

            statValues[0].Text = stats.Catalog.ToString("N0");
            statValues[1].Text = stats.SoldMonth.ToString("N0");
            statValues[2].Text = stats.DeliveredWeek.ToString("N0");
            statValues[3].Text = stats.Clients.ToString("N0");

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string query = homeSearch.Text.Trim();

            var items = all.Where(i =>
                query.Length == 0 ||
                i.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.Article.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.TypeName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.MetalText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.Stone.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();

            grid.Rows.Clear();

            foreach (var i in items)
            {
                grid.Rows.Add(
                    i.Name,
                    i.TypeName,
                    i.MetalText,
                    i.Weight.ToString("0.0"),
                    i.Price.ToString("N0"),
                    StatusText(i),
                    i.Article);
            }

            countBadge.Text = $"{items.Count} виробів";
        }

        private static string StatusText(JewelryItem item) => item.Stock switch
        {
            > 2 => "В наявності",
            > 0 => "Закінчується",
            _ => "Немає в наявності"
        };

        private static void MakeClickable(Control control, Action action)
        {
            control.Cursor = Cursors.Hand;
            control.Click += (s, e) => action();

            foreach (Control child in control.Controls)
                MakeClickable(child, action);
        }
    }
}
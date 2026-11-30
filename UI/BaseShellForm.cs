using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace JewelryStore
{
    // Общий каркас окна: верхняя панель с поиском + левое меню.
    // Каждое окно наследуется от этого класса и кладёт своё содержимое в contentHost.
    public class BaseShellForm : Form
    {
        // Общие цвета
        protected static readonly Color background = Color.FromArgb(244, 245, 247);
        protected static readonly Color accent = Color.FromArgb(48, 112, 225);
        protected static readonly Color textColor = Color.FromArgb(45, 47, 53);

        // Поиск из верхней панели
        protected readonly TextBox searchBox = new();

        // Рабочая область справа — сюда наследники добавляют свои элементы
        protected readonly Panel contentHost = new();

        private const int ReportsIndex = 6;

        private static readonly string[] MenuItems =
        {
            "Головна",
            "Покупці",
            "Ювелірні вироби",
            "Продажі та замовлення",
            "Постачання",
            "Ремонт виробів",
            "Звіти"
        };

        private static readonly string[] MenuIcons =
        {
            "▦", "👤", "◇", "⇄", "♧", "⚒", "▤"
        };

        private readonly int selectedMenuIndex;
        private readonly List<Button> reportButtons = new();
        private FlowLayoutPanel? reportMenu;

        // selectedMenuIndex — какой пункт меню подсветить в этом окне
        public BaseShellForm(int selectedMenuIndex = 0)
        {
            this.selectedMenuIndex = selectedMenuIndex;

            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1150, 720);
            Size = new Size(1380, 850);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildShell();

            // Запоминаем окно, чтобы можно было переключаться между страницами
            Navigator.Register(this);
        }

        // Наследники переопределяют, если нужна реакция на поиск
        protected virtual void OnSearchChanged() { }

        // Клик по отчёту в раскрытом списке "Звіти":
        // с любой страницы открывает страницу отчётов на нужном отчёте
        protected virtual void OnReportMenuClick(int index) =>
            Navigator.OpenReport(this, ReportService.All[index].Id);

        // Подсветить выбранный отчёт в левом списке
        protected void HighlightReport(int index)
        {
            for (int i = 0; i < reportButtons.Count; i++)
            {
                bool selected = i == index;

                reportButtons[i].BackColor = selected ? Color.FromArgb(232, 240, 255) : Color.White;
                reportButtons[i].ForeColor = selected ? accent : textColor;
                reportButtons[i].Font = new Font(
                    "Segoe UI", 8.5F, selected ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        // Клик по пункту меню
        protected virtual void OnMenuItemClick(int index)
        {
            switch (index)
            {
                case 0:
                    Navigator.Open<show_home>(this);
                    break;

                case 1:
                    Navigator.Open<show_all_people>(this);
                    break;

                case 2:
                    Navigator.Open<show_jewelry>(this);
                    break;

                case ReportsIndex:
                    // "Звіти" раскрывает / сворачивает список отчётов прямо в левой панели
                    if (reportMenu != null)
                        reportMenu.Visible = !reportMenu.Visible;
                    break;
            }
        }

        protected static Panel CreatePanel(Color color, int radius)
            => UiHelper.CreatePanel(color, radius);

        private void BuildShell()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 2,
                BackColor = background
            };

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Controls.Add(root);

            // ----- Верхняя панель -----
            var top = CreatePanel(Color.White, 12);

            top.Dock = DockStyle.Fill;
            top.Margin = new Padding(0, 0, 0, 12);

            root.Controls.Add(top, 0, 0);

            var brand = new Label
            {
                Text = "Адміністратор 1  ▼",
                Dock = DockStyle.Left,
                Width = 250,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = accent
            };

            top.Controls.Add(brand);

            searchBox.PlaceholderText = "Пошук клієнта...";
            searchBox.Font = new Font("Segoe UI", 10F);
            searchBox.BorderStyle = BorderStyle.FixedSingle;
            searchBox.Size = new Size(260, 29);
            searchBox.Location = new Point(265, 14);
            searchBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            searchBox.TextChanged += (s, e) => OnSearchChanged();

            top.Controls.Add(searchBox);

            // ----- Меню слева + рабочая область справа -----
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = background,
                Margin = new Padding(0)
            };

            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            root.Controls.Add(body, 0, 1);

            var side = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, 0, 12, 0),
                BackColor = background,
                Margin = new Padding(0)
            };

            side.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));

            body.Controls.Add(side, 0, 0);

            var navigation = CreatePanel(Color.White, 12);

            navigation.Dock = DockStyle.Fill;
            navigation.Padding = new Padding(8);

            side.Controls.Add(navigation, 0, 0);

            var navigationList = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            navigation.Controls.Add(navigationList);

            for (int i = 0; i < MenuItems.Length; i++)
            {
                int index = i;
                bool selected = i == selectedMenuIndex;

                var button = new Button
                {
                    Text = MenuIcons[i] + "    " + MenuItems[i],
                    Width = 200,
                    Height = 41,
                    AutoEllipsis = true,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 2, 0),

                    BackColor = selected
                        ? Color.FromArgb(232, 240, 255)
                        : Color.White,

                    ForeColor = selected ? accent : textColor,

                    Font = new Font(
                        "Segoe UI",
                        9F,
                        selected ? FontStyle.Bold : FontStyle.Regular),

                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 2, 0, 2),
                    UseVisualStyleBackColor = false
                };

                button.FlatAppearance.BorderSize = 0;
                button.Click += (s, e) => OnMenuItemClick(index);

                navigationList.Controls.Add(button);

                // Под пунктом "Звіти" находится список отчётов
                if (i == ReportsIndex)
                {
                    reportMenu = BuildReportMenu();
                    navigationList.Controls.Add(reportMenu);
                }
            }

            // Кнопки растягиваются по ширине панели (чтобы подписи не обрезались)
            void FitButtons()
            {
                int width = navigationList.ClientSize.Width;

                if (width <= 60)
                    return;

                foreach (Control control in navigationList.Controls)
                {
                    if (control is Button button)
                    {
                        button.Width = width - button.Margin.Horizontal;
                    }
                    else if (control is FlowLayoutPanel menu)
                    {
                        foreach (Control sub in menu.Controls)
                            sub.Width = width - menu.Margin.Horizontal - sub.Margin.Horizontal;
                    }
                }
            }

            navigationList.ClientSizeChanged += (s, e) => FitButtons();
            FitButtons();

            var sideFooter = CreatePanel(Color.White, 12);

            sideFooter.Dock = DockStyle.Fill;

            side.Controls.Add(sideFooter, 0, 1);

            sideFooter.Controls.Add(new Label
            {
                Text = "Активність робочого дня --- -",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8F)
            });

            // Рабочая область справа
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = background;
            contentHost.Margin = new Padding(0);

            body.Controls.Add(contentHost, 1, 0);
        }

        // Список отчётов под пунктом "Звіти"
        private FlowLayoutPanel BuildReportMenu()
        {
            var menu = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Margin = new Padding(16, 0, 0, 6),
                Padding = new Padding(0),

                // На странице отчётов список раскрыт сразу, на остальных — свёрнут
                Visible = selectedMenuIndex == ReportsIndex
            };

            for (int r = 0; r < ReportService.All.Count; r++)
            {
                int reportIndex = r;

                var sub = new Button
                {
                    Text = ReportService.All[r].Title,
                    Width = 170,
                    Height = 30,
                    AutoEllipsis = true,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(8, 0, 0, 0),
                    BackColor = Color.White,
                    ForeColor = textColor,
                    Font = new Font("Segoe UI", 8.5F),
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 1, 0, 1),
                    UseVisualStyleBackColor = false
                };

                sub.FlatAppearance.BorderSize = 0;
                sub.Click += (s, e) => OnReportMenuClick(reportIndex);

                reportButtons.Add(sub);
                menu.Controls.Add(sub);
            }

            return menu;
        }
    }
}
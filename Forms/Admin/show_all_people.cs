using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace JewelryStore.Forms.Admin
{
    public class show_all_people : BaseShellForm
    {
        private const string AllTypes = "Усі типи";
        private const string AllMaterials = "Усі матеріали";

        private readonly DataGridView peopleGrid = new();

        private readonly ComboBox cityFilter = new();
        private readonly ComboBox branchFilter = new();
        private readonly ComboBox typeFilter = new();
        private readonly ComboBox materialFilter = new();

        private readonly Label countLabel = new();
        private readonly Label salesLabel = new();

        private readonly Button exportPdfButton = new();

        // 1 = пункт меню "Покупці"
        public show_all_people() : base(selectedMenuIndex: 1)
        {
            Text = "JewelryStore — All People";

            QuestPDF.Settings.License = LicenseType.Community;

            Database.Initialize();   // безопасно вызывать повторно

            BuildContent();
            ApplyFilters();
        }

        // Поиск из общей верхней панели
        protected override void OnSearchChanged() => ApplyFilters();

        private void BuildContent()
        {
            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = background,
                Margin = new Padding(0)
            };

            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 95));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            contentHost.Controls.Add(content);

            // ---------- Карточки ----------
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = background,
                Margin = new Padding(0, 0, 0, 8)
            };

            content.Controls.Add(actions, 0, 0);

            actions.Controls.Add(CreateActionCard("⌕", "Знайти людину", false));
            actions.Controls.Add(CreateActionCard("👤", "Всі покупці", true));

            // ---------- Статистика и кнопка PDF ----------
            var stats = CreatePanel(Color.White, 12);

            stats.Dock = DockStyle.Fill;
            stats.Padding = new Padding(14);
            stats.Margin = new Padding(0, 0, 0, 10);

            content.Controls.Add(stats, 0, 1);

            stats.Controls.Add(new Label
            {
                Text = "List of active people",
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            });

            salesLabel.Text = "Кількість продажів: 0";
            salesLabel.Location = new Point(0, 38);
            salesLabel.Size = new Size(280, 32);
            salesLabel.TextAlign = ContentAlignment.MiddleLeft;
            salesLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            salesLabel.ForeColor = accent;

            stats.Controls.Add(salesLabel);

            exportPdfButton.Text = "Завантажити звіт PDF";
            exportPdfButton.Size = new Size(190, 36);
            exportPdfButton.Location = new Point(0, 35);
            exportPdfButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            exportPdfButton.FlatStyle = FlatStyle.Flat;
            exportPdfButton.FlatAppearance.BorderSize = 0;
            exportPdfButton.BackColor = accent;
            exportPdfButton.ForeColor = Color.White;
            exportPdfButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            exportPdfButton.Cursor = Cursors.Hand;
            exportPdfButton.Click += ExportPdf;

            stats.Controls.Add(exportPdfButton);

            stats.Resize += (s, e) =>
            {
                exportPdfButton.Location = new Point(
                    stats.ClientSize.Width - exportPdfButton.Width - 14,
                    38);
            };

            // ---------- Фильтры ----------
            var filterPanel = CreatePanel(Color.White, 12);

            filterPanel.Dock = DockStyle.Fill;
            filterPanel.Padding = new Padding(12);
            filterPanel.Margin = new Padding(0, 0, 0, 10);

            content.Controls.Add(filterPanel, 0, 2);

            filterPanel.Controls.Add(new Label
            {
                Text = "Фільтри звіту",
                Dock = DockStyle.Top,
                Height = 25,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = textColor
            });

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = Color.White
            };

            filterPanel.Controls.Add(filterFlow);
            filterFlow.BringToFront();

            // Списки фильтров берутся из базы данных
            AddFilter(filterFlow, "Місто:", cityFilter,
                ClientRepository.GetCities().ToArray(), 170);

            AddFilter(filterFlow, "Номер відділення:", branchFilter,
                ClientRepository.GetBranchNumbers().ToArray(), 150);

            AddFilter(filterFlow, "Тип прикраси:", typeFilter,
                new[] { AllTypes }.Concat(ClientRepository.GetJewelryTypes()).ToArray(), 190);

            AddFilter(filterFlow, "Матеріал:", materialFilter,
                new[] { AllMaterials }.Concat(ClientRepository.GetMaterials()).ToArray(), 190);

            cityFilter.SelectedIndexChanged += (s, e) => ApplyFilters();
            branchFilter.SelectedIndexChanged += (s, e) => ApplyFilters();
            typeFilter.SelectedIndexChanged += (s, e) => ApplyFilters();
            materialFilter.SelectedIndexChanged += (s, e) => ApplyFilters();

            var clearButton = new Button
            {
                Text = "Очистити фільтри",
                Size = new Size(145, 32),
                Margin = new Padding(12, 22, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textColor,
                Cursor = Cursors.Hand
            };

            clearButton.Click += (s, e) =>
            {
                searchBox.Clear();

                cityFilter.SelectedIndex = 0;
                branchFilter.SelectedIndex = 0;
                typeFilter.SelectedIndex = 0;
                materialFilter.SelectedIndex = 0;

                ApplyFilters();
            };

            filterFlow.Controls.Add(clearButton);

            // ---------- Заголовок таблицы ----------
            var tableHeader = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = background,
                Margin = new Padding(0)
            };

            content.Controls.Add(tableHeader, 0, 3);

            countLabel.Text = "Клієнтів у звіті: 0";
            countLabel.Dock = DockStyle.Left;
            countLabel.Width = 260;
            countLabel.TextAlign = ContentAlignment.MiddleLeft;
            countLabel.Font = new Font("Segoe UI", 10F);
            countLabel.ForeColor = textColor;

            tableHeader.Controls.Add(countLabel);

            // ---------- Таблица ----------
            var tablePanel = CreatePanel(Color.White, 12);

            tablePanel.Dock = DockStyle.Fill;
            tablePanel.Padding = new Padding(8);

            content.Controls.Add(tablePanel, 0, 4);

            ConfigureGrid();

            peopleGrid.Dock = DockStyle.Fill;
            tablePanel.Controls.Add(peopleGrid);

            // Начальные значения фильтров
            cityFilter.SelectedIndex = 0;
            branchFilter.SelectedIndex = 0;
            typeFilter.SelectedIndex = 0;
            materialFilter.SelectedIndex = 0;
        }

        private void AddFilter(
            FlowLayoutPanel parent,
            string caption,
            ComboBox combo,
            string[] options,
            int width)
        {
            var container = new Panel
            {
                Width = width,
                Height = 65,
                Margin = new Padding(0, 0, 10, 0),
                BackColor = Color.White
            };

            container.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 23,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            });

            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Font = new Font("Segoe UI", 9F);
            combo.Width = container.Width - 5;
            combo.Location = new Point(0, 27);

            combo.Items.AddRange(options);

            container.Controls.Add(combo);
            parent.Controls.Add(container);
        }

        private void ConfigureGrid()
        {
            peopleGrid.AllowUserToAddRows = false;
            peopleGrid.AllowUserToDeleteRows = false;
            peopleGrid.AllowUserToResizeRows = false;
            peopleGrid.ReadOnly = true;
            peopleGrid.RowHeadersVisible = false;
            peopleGrid.MultiSelect = false;

            peopleGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            peopleGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            peopleGrid.BackgroundColor = Color.White;
            peopleGrid.BorderStyle = BorderStyle.None;
            peopleGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            peopleGrid.GridColor = Color.FromArgb(235, 237, 241);

            peopleGrid.EnableHeadersVisualStyles = false;
            peopleGrid.ColumnHeadersHeight = 38;
            peopleGrid.RowTemplate.Height = 35;

            peopleGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 238, 243);
            peopleGrid.ColumnHeadersDefaultCellStyle.ForeColor = textColor;
            peopleGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            peopleGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            peopleGrid.DefaultCellStyle.ForeColor = textColor;
            peopleGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 237, 255);
            peopleGrid.DefaultCellStyle.SelectionForeColor = textColor;

            peopleGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 252);

            peopleGrid.Columns.Add("FullName", "Клієнт");
            peopleGrid.Columns.Add("City", "Місто");
            peopleGrid.Columns.Add("Branch", "Відділення");
            peopleGrid.Columns.Add("JewelryType", "Тип прикраси");
            peopleGrid.Columns.Add("Material", "Матеріал");
            peopleGrid.Columns.Add("SalesCount", "Кількість продажів");
            peopleGrid.Columns.Add("ClientId", "ID клієнта");
        }

        // Данные берутся из базы; фильтры города/отделения/типа/материала выполняет SQL
        private List<ClientRecord> GetFilteredClients()
        {
            string query = searchBox.Text.Trim();

            string city = Convert.ToString(cityFilter.SelectedItem) ?? "";
            string branch = Convert.ToString(branchFilter.SelectedItem) ?? "";

            string? type = typeFilter.SelectedItem as string;
            if (type == AllTypes) type = null;

            string? material = materialFilter.SelectedItem as string;
            if (material == AllMaterials) material = null;

            // Текстовый поиск делаем здесь: SQLite не умеет регистронезависимый поиск по кириллице
            return ClientRepository.GetClients(city, branch, type, material)
                .Where(c =>
                    query.Length == 0 ||
                    c.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    c.ClientId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    c.JewelryType.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    c.Material.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private void ApplyFilters()
        {
            if (peopleGrid.Columns.Count == 0)
                return;

            var filtered = GetFilteredClients();

            peopleGrid.Rows.Clear();

            foreach (var client in filtered)
            {
                peopleGrid.Rows.Add(
                    client.FullName,
                    client.City,
                    client.BranchDisplay,
                    client.JewelryType,
                    client.Material,
                    client.SalesCount,
                    client.ClientId);
            }

            countLabel.Text = $"Клієнтів у звіті: {filtered.Count}";
            salesLabel.Text = $"Кількість продажів: {filtered.Sum(c => c.SalesCount)}";
        }

        private void ExportPdf(object? sender, EventArgs e)
        {
            var filtered = GetFilteredClients();

            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти звіт про продажі",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"zvit_prodazhi_{DateTime.Now:yyyy-MM-dd}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            string city = Convert.ToString(cityFilter.SelectedItem) ?? "";
            string branch = Convert.ToString(branchFilter.SelectedItem) ?? "";
            string type = Convert.ToString(typeFilter.SelectedItem) ?? AllTypes;
            string material = Convert.ToString(materialFilter.SelectedItem) ?? AllMaterials;

            try
            {
                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(28);
                        page.DefaultTextStyle(x => x.FontSize(9));

                        page.Header().Column(column =>
                        {
                            column.Item()
                                .Text("JEWELRYSTORE — ЗВІТ ПРО ПРОДАЖІ")
                                .FontSize(18)
                                .Bold()
                                .FontColor("#3070E1");

                            column.Item().Text(
                                $"Дата формування: {DateTime.Now:dd.MM.yyyy HH:mm}");

                            column.Item().Text(
                                $"Місто: {city}   |   Відділення: №{branch}   |   Тип прикраси: {type}   |   Матеріал: {material}");

                            column.Item()
                                .Text($"Клієнтів у звіті: {filtered.Count}   |   Кількість продажів: {filtered.Sum(c => c.SalesCount)}")
                                .Bold();
                        });

                        page.Content()
                            .PaddingVertical(15)
                            .Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2.4f);
                                    columns.RelativeColumn(1.1f);
                                    columns.RelativeColumn(1.6f);
                                    columns.RelativeColumn(1.4f);
                                    columns.RelativeColumn(1.3f);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1f);
                                });

                                table.Header(header =>
                                {
                                    HeaderCell(header, "Клієнт");
                                    HeaderCell(header, "Місто");
                                    HeaderCell(header, "Відділення");
                                    HeaderCell(header, "Тип прикраси");
                                    HeaderCell(header, "Матеріал");
                                    HeaderCell(header, "К-сть продажів");
                                    HeaderCell(header, "ID клієнта");
                                });

                                foreach (var client in filtered)
                                {
                                    BodyCell(table, client.FullName);
                                    BodyCell(table, client.City);
                                    BodyCell(table, client.BranchDisplay);
                                    BodyCell(table, client.JewelryType);
                                    BodyCell(table, client.Material);
                                    BodyCell(table, client.SalesCount.ToString());
                                    BodyCell(table, client.ClientId);
                                }

                                table.Footer(footer =>
                                {
                                    footer.Cell()
                                        .ColumnSpan(5)
                                        .Background("#E9EFFA")
                                        .Padding(6)
                                        .Text("УСЬОГО")
                                        .Bold();

                                    footer.Cell()
                                        .Background("#E9EFFA")
                                        .Padding(6)
                                        .Text(filtered.Sum(c => c.SalesCount).ToString())
                                        .Bold();

                                    footer.Cell()
                                        .Background("#E9EFFA")
                                        .Padding(6)
                                        .Text($"Клієнтів: {filtered.Count}")
                                        .Bold();
                                });
                            });

                        page.Footer()
                            .AlignCenter()
                            .Text(text =>
                            {
                                text.Span("JewelryStore  •  Сторінка ");
                                text.CurrentPageNumber();
                                text.Span(" з ");
                                text.TotalPages();
                            });
                    });
                }).GeneratePdf(dialog.FileName);

                MessageBox.Show(
                    "PDF-звіт успішно збережено.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося створити PDF-звіт:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void HeaderCell(TableCellDescriptor header, string value)
        {
            header.Cell()
                .Background("#3070E1")
                .Padding(6)
                .Text(value)
                .FontColor(Colors.White)
                .Bold();
        }

        private static void BodyCell(TableDescriptor table, string value)
        {
            table.Cell()
                .BorderBottom(1)
                .BorderColor("#E6E9EF")
                .Padding(6)
                .Text(value ?? "");
        }

        private Panel CreateActionCard(string symbol, string caption, bool selected)
        {
            var card = CreatePanel(selected ? accent : Color.White, 12);

            card.Size = new Size(175, 94);
            card.Margin = new Padding(0, 0, 12, 0);

            var icon = new Label
            {
                Text = symbol,
                Dock = DockStyle.Top,
                Height = 51,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Symbol", 22F),
                ForeColor = selected ? Color.White : textColor
            };

            var title = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F),
                ForeColor = selected ? Color.White : textColor
            };

            card.Controls.Add(title);
            card.Controls.Add(icon);

            // Переход на страницу поиска клиента
            if (caption == "Знайти людину")
            {
                card.Cursor = Cursors.Hand;
                icon.Cursor = Cursors.Hand;
                title.Cursor = Cursors.Hand;

                card.Click += (s, e) => Navigator.Open<find_people>(this);
                icon.Click += (s, e) => Navigator.Open<find_people>(this);
                title.Click += (s, e) => Navigator.Open<find_people>(this);
            }


            return card;
        }
    }
}
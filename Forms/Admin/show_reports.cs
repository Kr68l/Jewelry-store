using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace JewelryStore.Forms.Admin
{
    // Страница "Звіти": список отчётов в левом меню, фильтры, таблица, выгрузка в PDF
    public class show_reports : BaseShellForm
    {
        private ReportDefinition current = ReportService.All[0];

        private ReportData? currentData;   // отчёт целиком
        private ReportData? shownData;     // то, что на экране (с учётом поиска)

        private TableLayoutPanel root = null!;
        private Panel filterPanel = null!;

        private readonly Label titleLabel = new();
        private readonly Label descLabel = new();
        private readonly Label summaryLabel = new();
        private readonly FlowLayoutPanel filterFlow = new();
        private readonly DataGridView grid = new();

        private ComboBox? periodCombo;
        private DateTimePicker? fromPicker;
        private DateTimePicker? toPicker;
        private readonly List<ComboBox> extraCombos = new();

        private bool loadingFilters;
        private bool suppressSearch;

        // 5 = пункт меню "Звіти" (в BaseShellForm: ReportsIndex = 5)
        public show_reports() : base(selectedMenuIndex: 5)
        {
            Text = "JewelryStore — Звіти";

            searchBox.PlaceholderText = "Пошук у звіті...";

            Database.Initialize();

            BuildContent();
            SelectReport(ReportService.All[0].Id);

            // Данные могли измениться (новая покупка, заявка), поэтому обновляем при возврате
            VisibleChanged += (s, e) =>
            {
                if (Visible)
                    RefreshReport();
            };
        }

        // Клик по отчёту в левом подменю
        protected override void OnReportMenuClick(int index) =>
            SelectReport(ReportService.All[index].Id);

        // Быстрый поиск из верхней панели
        protected override void OnSearchChanged()
        {
            if (suppressSearch || currentData == null)
                return;

            ApplySearch();
        }

        // =====================================================
        // ИНТЕРФЕЙС
        // =====================================================

        private void BuildContent()
        {
            root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = background,
                Margin = new Padding(0)
            };

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));    // заголовок + кнопка PDF
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));   // фильтры
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));    // итоги
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // таблица

            contentHost.Controls.Add(root);

            // ---------- Заголовок ----------
            var header = CreatePanel(Color.White, 12);

            header.Dock = DockStyle.Fill;
            header.Margin = new Padding(0, 0, 0, 12);

            titleLabel.Location = new Point(20, 12);
            titleLabel.AutoSize = true;
            titleLabel.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            titleLabel.ForeColor = textColor;

            descLabel.Location = new Point(20, 50);
            descLabel.Size = new Size(600, 38);
            descLabel.Font = new Font("Segoe UI", 9F);
            descLabel.ForeColor = Color.Gray;

            var pdfButton = new Button
            {
                Text = "⬇  Завантажити PDF",
                Size = new Size(200, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            pdfButton.FlatAppearance.BorderSize = 0;
            pdfButton.Click += (s, e) => ExportPdf();

            header.Controls.Add(titleLabel);
            header.Controls.Add(descLabel);
            header.Controls.Add(pdfButton);

            header.Resize += (s, e) =>
            {
                pdfButton.Location = new Point(header.Width - 20 - pdfButton.Width, 27);
                descLabel.Width = Math.Max(200, header.Width - 40 - pdfButton.Width - 20);
            };

            root.Controls.Add(header, 0, 0);

            // ---------- Фильтры ----------
            filterPanel = CreatePanel(Color.White, 12);

            filterPanel.Dock = DockStyle.Fill;
            filterPanel.Padding = new Padding(16, 12, 16, 6);
            filterPanel.Margin = new Padding(0, 0, 0, 12);

            filterFlow.Dock = DockStyle.Fill;
            filterFlow.FlowDirection = FlowDirection.LeftToRight;
            filterFlow.WrapContents = true;
            filterFlow.BackColor = Color.White;

            filterPanel.Controls.Add(filterFlow);

            root.Controls.Add(filterPanel, 0, 1);

            // ---------- Итоги ----------
            var summaryPanel = CreatePanel(Color.White, 12);

            summaryPanel.Dock = DockStyle.Fill;
            summaryPanel.Padding = new Padding(18, 6, 18, 6);
            summaryPanel.Margin = new Padding(0, 0, 0, 12);

            summaryLabel.Dock = DockStyle.Fill;
            summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
            summaryLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            summaryLabel.ForeColor = accent;

            summaryPanel.Controls.Add(summaryLabel);

            root.Controls.Add(summaryPanel, 0, 2);

            // ---------- Таблица ----------
            var gridPanel = CreatePanel(Color.White, 12);

            gridPanel.Dock = DockStyle.Fill;
            gridPanel.Padding = new Padding(8);

            ConfigureGrid();

            grid.Dock = DockStyle.Fill;
            gridPanel.Controls.Add(grid);

            root.Controls.Add(gridPanel, 0, 3);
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
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 34;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 238, 243);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = textColor;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            grid.DefaultCellStyle.ForeColor = textColor;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 237, 255);
            grid.DefaultCellStyle.SelectionForeColor = textColor;

            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 252);
        }

        // =====================================================
        // ВЫБОР ОТЧЁТА И ФИЛЬТРЫ
        // =====================================================

        // Вызывается из левого меню и с главной страницы
        public void SelectReport(string id)
        {
            var definition = ReportService.All.FirstOrDefault(r => r.Id == id) ?? ReportService.All[0];

            current = definition;

            // При смене отчёта очищаем быстрый поиск
            suppressSearch = true;
            searchBox.Clear();
            suppressSearch = false;

            HighlightReport(ReportService.All.IndexOf(definition));

            titleLabel.Text = definition.Title;
            descLabel.Text = definition.Description;

            BuildFilters(definition);
            RefreshReport();
        }

        private void BuildFilters(ReportDefinition definition)
        {
            loadingFilters = true;

            var old = filterFlow.Controls.Cast<Control>().ToList();
            filterFlow.Controls.Clear();
            old.ForEach(c => c.Dispose());

            extraCombos.Clear();
            periodCombo = null;
            fromPicker = null;
            toPicker = null;

            bool hasFilters = definition.UsesPeriod || definition.Filters.Count > 0;

            root.RowStyles[1].Height = hasFilters ? 100 : 0;
            filterPanel.Visible = hasFilters;

            if (definition.UsesPeriod)
            {
                periodCombo = AddCombo("Період:", ReportService.PeriodNames, 200);
                periodCombo.SelectedIndex = definition.DefaultPeriod;

                fromPicker = AddPicker("З:", DateTime.Today.AddDays(-29));
                toPicker = AddPicker("По:", DateTime.Today);

                UpdateDateVisibility();

                periodCombo.SelectedIndexChanged += (s, e) =>
                {
                    UpdateDateVisibility();
                    RefreshReport();
                };

                fromPicker.ValueChanged += (s, e) => RefreshReport();
                toPicker.ValueChanged += (s, e) => RefreshReport();
            }

            foreach (var filter in definition.Filters)
            {
                var combo = AddCombo(filter.Label + ":", filter.Options(), 220);

                combo.SelectedIndex = 0;
                combo.SelectedIndexChanged += (s, e) => RefreshReport();

                extraCombos.Add(combo);
            }

            loadingFilters = false;
        }

        private void UpdateDateVisibility()
        {
            bool custom = periodCombo != null && periodCombo.SelectedIndex == 5;

            if (fromPicker?.Parent != null) fromPicker.Parent.Visible = custom;
            if (toPicker?.Parent != null) toPicker.Parent.Visible = custom;
        }

        private ComboBox AddCombo(string caption, IEnumerable<string> options, int width)
        {
            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };

            combo.Items.AddRange(options.Cast<object>().ToArray());

            AddContainer(caption, width, combo);

            return combo;
        }

        private DateTimePicker AddPicker(string caption, DateTime value)
        {
            var picker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Value = value,
                Font = new Font("Segoe UI", 9F)
            };

            AddContainer(caption, 130, picker);

            return picker;
        }

        private void AddContainer(string caption, int width, Control inner)
        {
            var container = new Panel
            {
                Width = width,
                Height = 62,
                Margin = new Padding(0, 0, 12, 0),
                BackColor = Color.White
            };

            container.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            });

            inner.Width = width - 4;
            inner.Location = new Point(0, 26);

            container.Controls.Add(inner);
            filterFlow.Controls.Add(container);
        }

        // =====================================================
        // ФОРМИРОВАНИЕ ОТЧЁТА
        // =====================================================

        private ReportQuery CollectQuery()
        {
            var query = new ReportQuery();

            if (current.UsesPeriod && periodCombo != null)
            {
                var period = ReportService.ResolvePeriod(
                    periodCombo.SelectedIndex,
                    fromPicker?.Value ?? DateTime.Today,
                    toPicker?.Value ?? DateTime.Today);

                query.From = period.From;
                query.To = period.To;
                query.PeriodText = period.Text;
            }

            foreach (var combo in extraCombos)
            {
                query.Values.Add(Convert.ToString(combo.SelectedItem) ?? "");
                query.Indexes.Add(combo.SelectedIndex);
            }

            return query;
        }

        private void RefreshReport()
        {
            if (loadingFilters)
                return;

            ReportData data;

            try
            {
                data = current.Build(CollectQuery());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося сформувати звіт:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            currentData = data;

            ApplySearch();
        }

        // Применяет быстрый поиск к текущему отчёту и показывает результат
        private void ApplySearch()
        {
            if (currentData == null)
                return;

            shownData = FilteredCopy(currentData, searchBox.Text.Trim());

            ShowData(shownData);
        }

        // Копия отчёта, в которой остались только строки с найденным текстом
        private static ReportData FilteredCopy(ReportData source, string query)
        {
            if (query.Length == 0)
                return source;

            var copy = new ReportData
            {
                Title = source.Title,
                Subtitle = source.Subtitle + $"   |   Пошук: «{query}»",
                Note = source.Note,
                ReceiptStyle = source.ReceiptStyle
            };

            copy.Columns.AddRange(source.Columns);
            copy.Weights.AddRange(source.Weights);

            foreach (int index in source.RightAligned)
                copy.RightAligned.Add(index);

            foreach (var row in source.Rows)
            {
                if (row.Any(cell => cell.Contains(query, StringComparison.OrdinalIgnoreCase)))
                    copy.Rows.Add(row);
            }

            copy.Summary.Add(("Знайдено рядків", copy.Rows.Count.ToString()));

            foreach (var item in source.Summary)
                copy.Summary.Add(item);

            return copy;
        }

        private void ShowData(ReportData data)
        {
            grid.SuspendLayout();

            grid.Columns.Clear();
            grid.Rows.Clear();

            for (int i = 0; i < data.Columns.Count; i++)
            {
                var column = new DataGridViewTextBoxColumn
                {
                    HeaderText = data.Columns[i],
                    FillWeight = data.Weights[i] * 100,
                    MinimumWidth = 50,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };

                if (data.RightAligned.Contains(i))
                {
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                grid.Columns.Add(column);
            }

            foreach (var row in data.Rows)
                grid.Rows.Add((object[])row);

            grid.ResumeLayout();

            string summary = string.Join(
                "      •      ",
                data.Summary.Select(s => $"{s.Label}: {s.Value}"));

            if (data.Rows.Count == 0)
                summary = "За обраними умовами даних немає.      " + summary;

            summaryLabel.Text = summary;
        }

        // =====================================================
        // PDF
        // =====================================================

        private void ExportPdf()
        {
            // В PDF попадає те, що зараз на екрані (з урахуванням пошуку)
            if (shownData == null)
                return;

            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти звіт",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"{current.Id}_{DateTime.Now:yyyy-MM-dd}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                ReportPdf.Create(dialog.FileName, shownData);

                Process.Start(new ProcessStartInfo(dialog.FileName)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося створити PDF:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterReportsForm : MasterBaseForm
    {
        // Список отчётов, доступных мастеру. Пока один, но структура
        // рассчитана на добавление новых (например, "Мої ремонти за період").
        private static readonly string[] MasterReportIds = { "worktime" };

        private ReportDefinition _reportDef = null!;

        private ComboBox _reportCombo = null!;
        private ComboBox _periodCombo = null!;
        private Label _titleLabel = null!;
        private Label _descLabel = null!;
        private Label _summaryLabel = null!;
        private DataGridView _grid = null!;
        private TableLayoutPanel _root = null!;

        private ReportData? _currentData;
        private ReportData? _shownData;

        public MasterReportsForm() : base("Звіти")
        {
            BuildContent();
            SelectReport(MasterReportIds[0]);
        }

        private void BuildContent()
        {
            _root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(20),
                BackColor = Color.White
            };

            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // заголовок + PDF
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // фильтры (вибір звіту + період)
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // итоги (авто-высота!)
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // таблица — остальное место

            ContentPanel.Controls.Add(_root);

            // ---------- Заголовок ----------
            var headerPanel = new Panel { Dock = DockStyle.Fill, Height = 90, Margin = new Padding(0, 0, 0, 12) };

            _titleLabel = new Label { Font = new Font("Segoe UI", 22, FontStyle.Bold), AutoSize = true, Location = new Point(0, 0) };
            _descLabel = new Label { Font = new Font("Segoe UI", 12), ForeColor = Color.Gray, AutoSize = true, Location = new Point(0, 44) };

            var pdfButton = new Button
            {
                Text = "⬇  Завантажити PDF",
                Size = new Size(200, 42),
                Location = new Point(0, 0),
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            pdfButton.FlatAppearance.BorderSize = 0;
            pdfButton.Click += (s, e) => ExportPdf();

            var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            head.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); head.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _titleLabel.Dock = _descLabel.Dock = DockStyle.Fill; pdfButton.Dock = DockStyle.Fill;
            head.Controls.Add(_titleLabel, 0, 0); head.Controls.Add(_descLabel, 0, 1); head.Controls.Add(pdfButton, 1, 0); head.SetRowSpan(pdfButton, 2); headerPanel.Controls.Add(head);
            _root.Controls.Add(headerPanel, 0, 0);

            // ---------- Фильтры: вибір звіту + період ----------
            var filterPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 0, 0, 12) };

            var reportContainer = new Panel { Width = 300, Height = 74, Margin = new Padding(0, 0, 20, 0) };
            reportContainer.Controls.Add(new Label { Text = "Звіт:", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12, FontStyle.Bold) });
            _reportCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 296, Top = 32 };
            foreach (var id in MasterReportIds)
                _reportCombo.Items.Add(ReportService.All.First(r => r.Id == id).Title);
            _reportCombo.SelectedIndexChanged += (s, e) => SelectReport(MasterReportIds[_reportCombo.SelectedIndex]);
            reportContainer.Controls.Add(_reportCombo);

            var periodContainer = new Panel { Width = 240, Height = 74 };
            periodContainer.Controls.Add(new Label { Text = "Період:", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12, FontStyle.Bold) });
            _periodCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 236, Top = 32 };
            _periodCombo.Items.AddRange(ReportService.PeriodNames.Cast<object>().ToArray());
            _periodCombo.SelectedIndexChanged += (s, e) => RefreshReport();
            periodContainer.Controls.Add(_periodCombo);

            filterPanel.Controls.Add(reportContainer);
            filterPanel.Controls.Add(periodContainer);
            _root.Controls.Add(filterPanel, 0, 1);

            // ---------- Итоги: авто-высота, перенос строк, НЕ перекрывает таблицу ----------
            _summaryLabel = new Label
            {
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                MaximumSize = new Size(1000, 0),   // перенос строк внутри этой ширины
                Margin = new Padding(0, 0, 0, 12)
            };
            _root.Controls.Add(_summaryLabel, 0, 2);

            // ---------- Таблица ----------
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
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
                ColumnHeadersHeight = 44,
                RowTemplate = { Height = 42 }
            };
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            _root.Controls.Add(_grid, 0, 3);
        }

        private void SelectReport(string id)
        {
            _reportDef = ReportService.All.First(r => r.Id == id);

            int index = Array.IndexOf(MasterReportIds, id);
            if (_reportCombo.SelectedIndex != index)
                _reportCombo.SelectedIndex = index;

            _titleLabel.Text = _reportDef.Title;
            _descLabel.Text = _reportDef.Description;

            if (_periodCombo.SelectedIndex != _reportDef.DefaultPeriod)
                _periodCombo.SelectedIndex = _reportDef.DefaultPeriod;
            else
                RefreshReport();
        }

        protected override void OnSearch(string query) => ApplySearch(query);

        private void RefreshReport()
        {
            var period = ReportService.ResolvePeriod(
                _periodCombo.SelectedIndex,
                DateTime.Today.AddDays(-29),
                DateTime.Today);

            var query = new ReportQuery { From = period.From, To = period.To, PeriodText = period.Text };

            try
            {
                _currentData = _reportDef.Build(query);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося сформувати звіт:\n" + ex.Message,
                    "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ApplySearch("");
        }

        private void ApplySearch(string query)
        {
            if (_currentData == null)
                return;

            _shownData = query.Length == 0 ? _currentData : FilteredCopy(_currentData, query);
            ShowData(_shownData);
        }

        private static ReportData FilteredCopy(ReportData source, string query)
        {
            var copy = new ReportData { Title = source.Title, Subtitle = source.Subtitle, Note = source.Note };
            copy.Columns.AddRange(source.Columns);
            copy.Weights.AddRange(source.Weights);
            foreach (var i in source.RightAligned) copy.RightAligned.Add(i);

            foreach (var row in source.Rows)
                if (row.Any(cell => cell.Contains(query, StringComparison.OrdinalIgnoreCase)))
                    copy.Rows.Add(row);

            copy.Summary.Add(("Знайдено рядків", copy.Rows.Count.ToString()));
            foreach (var item in source.Summary) copy.Summary.Add(item);

            return copy;
        }

        private void ShowData(ReportData data)
        {
            _grid.Columns.Clear();
            _grid.Rows.Clear();

            for (int i = 0; i < data.Columns.Count; i++)
            {
                var column = new DataGridViewTextBoxColumn
                {
                    HeaderText = data.Columns[i],
                    FillWeight = data.Weights[i] * 100,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };

                if (data.RightAligned.Contains(i))
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

                _grid.Columns.Add(column);
            }

            foreach (var row in data.Rows)
                _grid.Rows.Add((object[])row);

            _summaryLabel.Text = string.Join("      •      ",
                data.Summary.Select(s => $"{s.Label}: {s.Value}"));
        }

        private void ExportPdf()
        {
            if (_shownData == null)
                return;

            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти звіт",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"{_reportDef.Id}_master_{DateTime.Now:yyyy-MM-dd}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                ReportPdf.Create(dialog.FileName, _shownData);
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося створити PDF:\n" + ex.Message,
                    "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
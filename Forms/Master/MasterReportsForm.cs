using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterReportsForm : MasterBaseForm
    {
        public static readonly (string Id, string Title)[] MasterReportMenuItems =
        {
            ("worktime", "Робочий час"),
            ("repairs_completed", "Виконані ремонти"),
            ("repairs_overdue", "Прострочені ремонти"),
            ("repairs_new", "Нові заявки на ремонт")
        };

        private static readonly string[] MasterReportIds =
            MasterReportMenuItems.Select(m => m.Id).ToArray();

        private ReportDefinition _reportDef = null!;

        private ComboBox _periodCombo = null!;
        private DateTimePicker _fromPicker = null!;
        private DateTimePicker _toPicker = null!;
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

            ShowReport(MasterReportIds[0]);
        }

        // Перемикає звіт у ВЖЕ відкритому вікні (викликається напряму з лівої панелі,
        // без повторного відкриття вікна через Navigator).
        public void ShowReport(string id)
        {
            if (!MasterReportIds.Contains(id))
                return;

            if (_reportDef != null && _reportDef.Id == id)
                return;

            _reportDef = ReportService.All.First(r => r.Id == id);

            _titleLabel.Text = _reportDef.Title;
            _descLabel.Text = _reportDef.Description;

            if (_periodCombo.SelectedIndex != _reportDef.DefaultPeriod)
                _periodCombo.SelectedIndex = _reportDef.DefaultPeriod;
            else
                RefreshReport();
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

            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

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

            // ---------- Фільтр: період та довільні дати ----------
            var filterPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 0, 0, 12) };

            var periodContainer = new Panel { Width = 240, Height = 74 };
            periodContainer.Controls.Add(new Label { Text = "Період:", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12, FontStyle.Bold) });
            _periodCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 236, Top = 32 };
            _periodCombo.Items.AddRange(ReportService.PeriodNames.Cast<object>().ToArray());
            periodContainer.Controls.Add(_periodCombo);
            filterPanel.Controls.Add(periodContainer);

            _fromPicker = CreateDatePicker(DateTime.Today.AddDays(-29));
            _toPicker = CreateDatePicker(DateTime.Today);
            var fromContainer = CreateDateContainer("З:", _fromPicker);
            var toContainer = CreateDateContainer("По:", _toPicker);
            filterPanel.Controls.Add(fromContainer);
            filterPanel.Controls.Add(toContainer);

            fromContainer.Visible = false;
            toContainer.Visible = false;

            _periodCombo.SelectedIndexChanged += (s, e) =>
            {
                bool custom = _periodCombo.SelectedIndex == 5;
                fromContainer.Visible = custom;
                toContainer.Visible = custom;
                RefreshReport();
            };
            _fromPicker.ValueChanged += (s, e) => RefreshReport();
            _toPicker.ValueChanged += (s, e) => RefreshReport();

            _root.Controls.Add(filterPanel, 0, 1);

            // ---------- Итоги ----------
            _summaryLabel = new Label
            {
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                MaximumSize = new Size(1000, 0),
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

        private static DateTimePicker CreateDatePicker(DateTime value) => new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            Value = value,
            Width = 176,
            Top = 32
        };

        private static Panel CreateDateContainer(string caption, DateTimePicker picker)
        {
            var container = new Panel { Width = 180, Height = 74 };
            container.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            });
            container.Controls.Add(picker);
            return container;
        }

        protected override void OnSearch(string query) => ApplySearch(query);

        private void RefreshReport()
        {
            if (_reportDef == null || _periodCombo.SelectedIndex < 0)
                return;

            var period = ReportService.ResolvePeriod(
                _periodCombo.SelectedIndex,
                _fromPicker.Value,
                _toPicker.Value);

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

            copy.Rows.AddRange(source.Rows.Where(row =>
                row.Any(cell => cell.Contains(query, StringComparison.OrdinalIgnoreCase))));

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
                ReceiptPdf.Create(dialog.FileName, _shownData);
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
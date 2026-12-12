using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    // Shared controls and filtering; each navigation page keeps its own purpose and data scope.
    public abstract class MasterRepairWorkspace : MasterBaseForm
    {
        protected readonly MasterRepository Repository = new();
        protected readonly DataGridView Grid = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            RowTemplate =
            {
                Height = 40
            }
        };
        protected readonly TableLayoutPanel Root = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(244, 245, 247)
        };
        protected readonly Label CountLabel = new()
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 12, FontStyle.Bold)
        };
        private readonly TextBox search = new()
        {
            PlaceholderText = "№, назва, клієнт, робота...",
            Dock = DockStyle.Fill
        };
        private readonly ComboBox status = Combo(), type = Combo(), material = Combo(), fineness = Combo(), work = Combo(), urgency = Combo(), period = Combo(), dateField = Combo(), sort = Combo();
        private readonly DateTimePicker from = new()
        {
            Format = DateTimePickerFormat.Short,
            Dock = DockStyle.Fill
        }, to = new()
        {
            Format = DateTimePickerFormat.Short,
            Dock = DockStyle.Fill
        };
        private List<MasterRepair> all = new();
        protected List<MasterRepair> Filtered = new();
        private bool updating;
        private bool started;
        private bool expanded;
        private string defaultDateField = "Надходження";
        protected bool Updating => updating;
        protected IReadOnlyList<MasterRepair> AllRows => all;
        protected MasterRepair? Selected => Grid.CurrentRow?.Tag as MasterRepair;
        protected static readonly Color Blue = Color.FromArgb(37, 99, 235);

        protected MasterRepairWorkspace(string title) : base(title)
        {
            MinimumSize = new Size(1100, 760);
            ContentPanel.Controls.Add(Root);
            Grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 242, 249);
            Grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            Grid.ColumnHeadersHeight = 44;
            Grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            Grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            Grid.DefaultCellStyle.Font = new Font("Segoe UI", 12);
            Grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            Grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            Grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            Grid.GridColor = Color.FromArgb(230, 233, 238);
            foreach (var pair in new[]
            {
                ("Number", "№ заявки"),
                ("Name", "Виріб"),
                ("Material", "Матеріал / проба"),
                ("Work", "Робота"),
                ("Status", "Статус"),
                ("Due", "Термін")
            })
                Grid.Columns.Add(pair.Item1, pair.Item2);
            Grid.Columns[0].FillWeight = 80;
            Grid.Columns[5].FillWeight = 75;
            foreach (DataGridViewColumn c in Grid.Columns)
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
            Grid.SelectionChanged += (s, e) =>
            {
                if (!updating)
                    SelectionChanged();
            };
            Fill(status, new[]
            {
                "Не почато",
                "Прийнято в роботу",
                "В процесі",
                "Готово",
                "Передано адміну"
            });
            Fill(urgency, new[]
            {
                "Прострочено",
                "Термін сьогодні",
                "Потребують уваги",
                "Без терміну"
            });
            SetOptions(period, new[]
            {
                "Увесь час",
                "Сьогодні",
                "Цей тиждень",
                "Цей місяць",
                "Цей рік",
                "Власний період"
            });
            SetOptions(dateField, new[]
            {
                "Надходження",
                "Термін",
                "Завершення",
                "Передача"
            });
            SetOptions(sort, new[]
            {
                "Найновіші",
                "Найстаріші",
                "За терміном",
                "За назвою"
            });
            from.Value = DateTime.Today.AddDays(-30);
            to.Value = DateTime.Today;
            from.Enabled = to.Enabled = false;
        }

        private static ComboBox Combo() => new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DropDownWidth = 230,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White
        };

        private static void SetOptions(ComboBox c, IEnumerable<string> options)
        {
            c.Items.Clear();
            c.Items.AddRange(options.Cast<object>().ToArray());
            c.SelectedIndex = 0;
        }

        private static void Fill(ComboBox c, IEnumerable<string> values)
        {
            var old = c.SelectedItem as string;
            SetOptions(c, new[]
            {
                "Усі"
            }.Concat(values.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(x => x)));
            if (old != null && c.Items.Contains(old))
                c.SelectedItem = old;
        }

        private static string Value(ComboBox c) => c.SelectedItem is string v && v != "Усі" ? v : "";

        protected static Button Button(string caption, Action action, bool primary = false)
        {
            var b = new Button
            {
                Text = caption,
                AutoSize = true,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Blue : Color.White,
                ForeColor = primary ? Color.White : Color.FromArgb(35, 45, 65),
                Cursor = Cursors.Hand,
                Margin = new Padding(3)
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(210, 218, 230);
            b.Click += (s, e) => action();
            return b;
        }

        protected static FlowLayoutPanel Actions() => new()
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
            AutoScroll = true,
            BackColor = Color.White
        };

        protected static TextBox DetailsBox() => new()
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle
        };

        protected void AddRow(Control c, SizeType mode, float size)
        {
            int row = Root.RowCount;
            Root.RowCount++;
            Root.RowStyles.Add(new RowStyle(mode, size));
            c.Dock = DockStyle.Fill;
            Root.Controls.Add(c, 0, row);
        }

        protected void AddHeader(string caption, string description)
        {
            var t = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 2
            };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            t.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 22, FontStyle.Bold)
            }, 0, 0);
            t.Controls.Add(new Label
            {
                Text = description,
                Dock = DockStyle.Fill,
                ForeColor = Color.DimGray
            }, 0, 1);
            var b = Button("Оновити", () => Run(Reload));
            b.Dock = DockStyle.Fill;
            t.Controls.Add(b, 1, 0);
            t.SetRowSpan(b, 2);
            AddRow(t, SizeType.Absolute, 74);
        }

        protected void AddFilters(string defaultDate = "Надходження", string[]? statuses = null)
        {
            defaultDateField = defaultDate;
            dateField.SelectedItem = defaultDate;
            if (statuses != null)
                Fill(status, statuses);
            var p = UiHelper.CreatePanel(Color.White, 12);
            p.Padding = new Padding(8);
            p.Margin = new Padding(0, 0, 0, 6);
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 4,
                Margin = new Padding(0)
            };
            foreach (float width in new[]
            {
                30f,
                19f,
                17f,
                17f,
                17f
            })
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
            foreach (float height in new[]
            {
                60f,
                44f,
                0f,
                0f
            })
                t.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            Control Field(string caption, Control c, int col, int row)
            {
                var cell = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 2,
                    Margin = new Padding(4, 1, 4, 1)
                };
                cell.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
                cell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                cell.Controls.Add(new Label
                {
                    Text = caption,
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 12),
                    ForeColor = Color.DimGray
                }, 0, 0);
                cell.Controls.Add(c, 0, 1);
                t.Controls.Add(cell, col, row);
                return cell;
            }
            Field("Пошук", search, 0, 0);
            Field("Статус", status, 1, 0);
            Field("Терміновість", urgency, 2, 0);
            Field("Період", period, 3, 0);
            Field("Сортування", sort, 4, 0);
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Margin = new Padding(0)
            };
            var extra = Button("Додаткові фільтри ▾", () => { });
            var reset = Button("Скинути фільтри", Reset);
            extra.Height = 39;
            reset.Height = 39;
            actions.Controls.Add(extra);
            actions.Controls.Add(reset);
            t.Controls.Add(actions, 0, 1);
            t.SetColumnSpan(actions, 5);
            var advanced = new[]
            {
                Field("Тип виробу", type, 0, 2),
                Field("Матеріал", material, 1, 2),
                Field("Проба", fineness, 2, 2),
                Field("Вид робіт", work, 3, 2),
                Field("Дата для періоду", dateField, 4, 2)
            };
            var dates = new[]
            {
                Field("Від", from, 0, 3),
                Field("До", to, 1, 3)
            };
            p.Controls.Add(t);
            int filterRow = Root.RowCount;
            AddRow(p, SizeType.Absolute, 124);
            void UpdateLayout()
            {
                bool custom = Value(period) == "Власний період";
                foreach (var c in advanced)
                    c.Visible = expanded;
                foreach (var c in dates)
                    c.Visible = custom;
                from.Enabled = to.Enabled = custom;
                t.RowStyles[2].Height = expanded ? 60 : 0;
                t.RowStyles[3].Height = custom ? 60 : 0;
                Root.RowStyles[filterRow].Height = 124 + (expanded ? 60 : 0) + (custom ? 60 : 0);
                int count = new[]
                {
                    type,
                    material,
                    fineness,
                    work
                }.Count(c => Value(c) != "") + (Value(dateField) != defaultDateField ? 1 : 0);
                extra.Text = (expanded ? "Згорнути фільтри ▴" : "Додаткові фільтри ▾") + (count > 0 ? $" ({count})" : "");
                Root.PerformLayout();
            }
            extra.Click += (s, e) =>
            {
                expanded = !expanded;
                UpdateLayout();
            };
            foreach (var c in new[]
            {
                status,
                type,
                material,
                fineness,
                work,
                urgency,
                period,
                dateField,
                sort
            })
                c.SelectedIndexChanged += (s, e) =>
                {
                    UpdateLayout();
                    Changed();
                };
            search.TextChanged += (s, e) => Changed();
            from.ValueChanged += (s, e) => Changed();
            to.ValueChanged += (s, e) => Changed();
            UpdateLayout();
        }
        // Ready page deliberately exposes only handover state, search and archive period.
        protected void AddHandoverFilters()
        {
            defaultDateField = "Передача";
            dateField.SelectedItem = defaultDateField;
            Fill(status, new[]
            {
                "Готово",
                "Передано адміну"
            });
            status.SelectedItem = "Готово";
            var p = UiHelper.CreatePanel(Color.White, 12);
            p.Padding = new Padding(8);
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 2
            };
            foreach (float w in new[]
            {
                34f,
                24f,
                23f,
                19f
            })
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, w));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
            var pending = Button("До передачі", () =>
            {
                status.SelectedItem = "Готово";
            }, true);
            var archive = Button("Архів передач", () =>
            {
                status.SelectedItem = "Передано адміну";
            });
            pending.Dock = archive.Dock = DockStyle.Fill;
            t.Controls.Add(search, 0, 0);
            t.Controls.Add(pending, 1, 0);
            t.Controls.Add(archive, 2, 0);
            t.Controls.Add(period, 3, 0);
            t.Controls.Add(from, 1, 1);
            t.Controls.Add(to, 2, 1);
            p.Controls.Add(t);
            int row = Root.RowCount;
            AddRow(p, SizeType.Absolute, 66);
            void Update()
            {
                bool archived = Value(status) == "Передано адміну";
                if (!archived && period.SelectedIndex != 0)
                    period.SelectedIndex = 0;
                period.Visible = archived;
                bool custom = archived && Value(period) == "Власний період";
                from.Visible = to.Visible = custom;
                from.Enabled = to.Enabled = custom;
                t.RowStyles[1].Height = custom ? 42 : 0;
                Root.RowStyles[row].Height = custom ? 108 : 66;
                pending.BackColor = archived ? Color.White : Blue;
                pending.ForeColor = archived ? Blue : Color.White;
                archive.BackColor = archived ? Blue : Color.White;
                archive.ForeColor = archived ? Color.White : Blue;
                Changed();
            }
            status.SelectedIndexChanged += (a, b) => Update();
            period.SelectedIndexChanged += (a, b) => Update();
            search.TextChanged += (a, b) => Changed();
            from.ValueChanged += (a, b) => Changed();
            to.ValueChanged += (a, b) => Changed();
            Update();
        }

        protected void Start()
        {
            started = true;
            VisibleChanged += (s, e) =>
            {
                if (Visible)
                    Run(Reload);
            };
            Run(Reload);
        }

        protected virtual IEnumerable<MasterRepair> Scope(IEnumerable<MasterRepair> items) => items;

        protected virtual void AfterFilter(IReadOnlyList<MasterRepair> rows) { }

        protected virtual void SelectionChanged() { }

        protected void Run(Action a)
        {
            try
            {
                a();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "JewelryStore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected void Reload()
        {
            all = Scope(Repository.GetRepairs(true)).ToList();
            updating = true;
            try
            {
                Fill(type, all.Select(r => r.ItemType));
                Fill(material, all.Select(r => r.Material));
                Fill(fineness, all.Select(r => r.Fineness));
                Fill(work, all.Select(r => r.WorkType));
            }
            finally
            {
                updating = false;
            }
            Apply();
        }

        private void Changed()
        {
            if (started && !updating)
                Run(Apply);
        }

        protected override void OnSearch(string value)
        {
            search.Text = value;
        }

        protected void Reset()
        {
            updating = true;
            try
            {
                search.Clear();
                foreach (var c in new[]
                {
                    status,
                    type,
                    material,
                    fineness,
                    work,
                    urgency,
                    period,
                    sort
                })
                    c.SelectedIndex = 0;
                dateField.SelectedItem = defaultDateField;
                from.Value = DateTime.Today.AddDays(-30);
                to.Value = DateTime.Today;
            }
            finally
            {
                updating = false;
            }
            Changed();
        }

        protected void SelectQuickFilter(string? newStatus = null, string? newUrgency = null)
        {
            updating = true;
            try
            {
                status.SelectedIndex = 0;
                urgency.SelectedIndex = 0;
                if (newStatus != null)
                    status.SelectedItem = newStatus;
                if (newUrgency != null)
                    urgency.SelectedItem = newUrgency;
            }
            finally
            {
                updating = false;
            }
            Changed();
        }

        private void Apply()
        {
            if (updating)
                return;
            DateTime today = DateTime.Today;
            DateTime? start = null, end = null;
            switch (Value(period))
            {
                case "Сьогодні":
                    start = end = today;
                    break;
                case "Цей тиждень":
                    start = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
                    end = start.Value.AddDays(6);
                    break;
                case "Цей місяць":
                    start = new DateTime(today.Year, today.Month, 1);
                    end = start.Value.AddMonths(1).AddDays(-1);
                    break;
                case "Цей рік":
                    start = new DateTime(today.Year, 1, 1);
                    end = new DateTime(today.Year, 12, 31);
                    break;
                case "Власний період":
                    start = from.Value.Date;
                    end = to.Value.Date;
                    break;
            }
            if (start.HasValue && end.HasValue && start > end)
            {
                Filtered.Clear();
                FillGrid(Filtered);
                CountLabel.Text = "Дата «Від» має бути не пізніше «До».";
                AfterFilter(Filtered);
                SelectionChanged();
                return;
            }
            Filtered = new MasterRepairFilter(
                search.Text,
                Value(status),
                Value(type),
                Value(material),
                Value(fineness),
                Value(work),
                Value(urgency),
                start,
                end,
                Value(dateField),
                Value(sort)).Apply(all).ToList();
            FillGrid(Filtered);
            CountLabel.Text = $"Знайдено: {Filtered.Count} із {all.Count}";
            AfterFilter(Filtered);
            SelectionChanged();
        }

        private void FillGrid(IEnumerable<MasterRepair> rows)
        {
            int? id = Selected?.Id;
            updating = true;
            try
            {
                Grid.Rows.Clear();
                foreach (var r in rows)
                {
                    int i = Grid.Rows.Add(
                        r.Number,
                        r.Name,
                        $"{r.Material} {r.Fineness}".Trim(),
                        r.WorkType,
                        r.DisplayStatus,
                        MasterRepair.DateLabel(Grid.Columns[5].HeaderText == "Передача / завершення" ? (r.Handed ? r.HandoverAt : r.CompletedAt) : r.ReadyDate));
                    var row = Grid.Rows[i];
                    row.Tag = r;
                    if (r.Overdue)
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(185, 28, 28);
                    else if (r.DueToday)
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(161, 98, 7);
                    else if (r.Ready)
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(21, 128, 61);
                }
                Grid.ClearSelection();
                Grid.CurrentCell = null;
                foreach (DataGridViewRow row in Grid.Rows)
                    if (row.Tag is MasterRepair r && r.Id == id)
                    {
                        Grid.CurrentCell = row.Cells[0];
                        break;
                    }
                if (Grid.CurrentCell == null && Grid.Rows.Count > 0)
                    Grid.CurrentCell = Grid.Rows[0].Cells[0];
            }
            finally
            {
                updating = false;
            }
        }

        protected static string Describe(MasterRepair r) => $"{r.Number} — {r.Name}\r\nКлієнт: {r.ClientName}\r\nТип: {r.ItemType} | Матеріал: {r.Material} | Проба: {r.Fineness}\r\nРобота: {r.WorkType}\r\nНесправність: {r.Problem}\r\nНадходження: {MasterRepair.DateLabel(r.ReceivedDate, true)} | Термін: {MasterRepair.DateLabel(r.ReadyDate)}\r\nПочаток: {MasterRepair.DateLabel(r.StartedAt, true)} | Завершення: {MasterRepair.DateLabel(r.CompletedAt, true)}\r\nПередача: {MasterRepair.DateLabel(r.HandoverAt, true)}\r\nСтан передачі: {r.AdminStatus} | {r.NoticeState}\r\n{r.AssessmentNotes}";

        protected void ShowHistory(TextBox box, MasterRepair? r)
        {
            if (r == null)
            {
                box.Text = "Оберіть заявку.";
                return;
            }
            var history = Repository.History(r.Id);
            box.Text = history.Count == 0 ? "Історія ще не записувалася. Старі дати не відновлюються автоматично." : string.Join("\r\n\r\n", history.Select(h => $"{h.Date} | {h.User}\r\n{h.Action}: {h.Details}"));
        }
    }
}

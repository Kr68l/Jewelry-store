using JewelryStore.Models;
using JewelryStore.Printing;
using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public sealed class RepairEstimateForm : MasterBaseForm
    {
        private readonly AdminRepository clients = new();
        private readonly RepairEstimateRepository estimates = new();

        private static readonly Color Accent = Color.FromArgb(48, 112, 225);
        private static readonly Color Background = Color.FromArgb(244, 245, 247);
        private static readonly Color TextColor = Color.FromArgb(39, 49, 66);

        // Основні поля оцінювання
        private readonly TextBox search = new();
        private readonly TextBox name = new();
        private readonly TextBox phone = new();
        private readonly TextBox item = new();
        private readonly TextBox type = new();
        private readonly TextBox material = new();
        private readonly TextBox fine = new();
        private readonly TextBox weight = new();
        private readonly TextBox condition = new();
        private readonly TextBox problem = new();
        private readonly TextBox work = new();
        private readonly TextBox notes = new();
        private readonly TextBox amount = new();

        private readonly ComboBox customer = new();
        private readonly ComboBox purchase = new();

        private readonly DateTimePicker ready = new()
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today.AddDays(7)
        };

        private readonly CheckBox agreed = new()
        {
            Text = "Клієнт погодив вартість та умови ремонту",
            AutoSize = true
        };

        private readonly Button save = new()
        {
            Text = "Зберегти оцінку та PDF"
        };

        private readonly Button reset = new()
        {
            Text = "Нова оцінка"
        };

        // Вкладки
        private readonly TabControl tabs = new();

        private readonly TabPage newEstimateTab = new()
        {
            Text = "Нова оцінка"
        };

        private readonly TabPage historyTab = new()
        {
            Text = "Історія оцінок"
        };

        private readonly FlowLayoutPanel fields = new();

        // Елементи історії оцінок
        private readonly TextBox historySearch = new();

        private readonly ComboBox historyStatus = new();
        private readonly ComboBox historyPeriod = new();
        private readonly ComboBox historySort = new();

        private readonly DateTimePicker historyFrom = new()
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today.AddMonths(-1)
        };

        private readonly DateTimePicker historyTo = new()
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today
        };

        private readonly FlowLayoutPanel customPeriod = new();

        private readonly Label historyCount = new();

        private readonly DataGridView historyGrid = new();

        private readonly TextBox historyDetails = new();

        private readonly Button historyPdf = new()
        {
            Text = "Повторно зберегти PDF"
        };

        private readonly Button historyRefresh = new()
        {
            Text = "Оновити"
        };

        private readonly Button historyReset = new()
        {
            Text = "Скинути фільтри"
        };

        private List<RepairEstimate> historyData = new();

        private bool updating;
        private bool updatingHistory;

        private RepairEstimate? saved;

        public RepairEstimateForm() : base("Оцінка виробу")
        {
            ContentPanel.BackColor = Background;

            BuildInterface();
            BuildNewEstimate();
            BuildHistory();

            LoadCustomers();
            LoadHistory();
            ResizeCards();

            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (tabs.SelectedTab == historyTab)
                    Run(LoadHistory);
            };

            VisibleChanged += (s, e) =>
            {
                if (Visible && tabs.SelectedTab == historyTab)
                    Run(LoadHistory);
            };
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Background,
                Padding = new Padding(18)
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 55));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var title = new Label
            {
                Text = "Оцінка виробу",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = TextColor,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            tabs.Dock = DockStyle.Fill;
            tabs.Font = new Font("Segoe UI", 12);
            tabs.Padding = new Point(18, 8);

            newEstimateTab.BackColor = Background;
            historyTab.BackColor = Background;

            tabs.TabPages.Add(newEstimateTab);
            tabs.TabPages.Add(historyTab);

            root.Controls.Add(title, 0, 0);
            root.Controls.Add(tabs, 0, 1);

            ContentPanel.Controls.Add(root);
        }

        private void StyleButton(Button button, bool primary = true)
        {
            button.Font = new Font("Segoe UI", 12);
            button.AutoSize = true;
            button.MinimumSize = new Size(100, 44);
            button.Padding = new Padding(10, 4, 10, 4);

            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Accent;

            button.BackColor = primary ? Accent : Color.White;
            button.ForeColor = primary ? Color.White : Accent;

            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(4);
        }

        private static void ConfigureCombo(
            ComboBox combo,
            params string[] values)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Font = new Font("Segoe UI", 12);
            combo.Items.AddRange(values);

            if (combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }

        private void BuildNewEstimate()
        {
            fields.Dock = DockStyle.Fill;
            fields.FlowDirection = FlowDirection.TopDown;
            fields.WrapContents = false;
            fields.AutoScroll = true;
            fields.Padding = new Padding(12);

            newEstimateTab.Controls.Add(fields);

            customer.DropDownStyle = ComboBoxStyle.DropDownList;
            purchase.DropDownStyle = ComboBoxStyle.DropDownList;

            var subtitle = new Label
            {
                Text = "Попередній огляд та визначення вартості ремонту",
                Font = new Font("Segoe UI", 12),
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 14)
            };

            fields.Controls.Add(subtitle);

            var c = Section("Клієнт та історія покупок", 5);

            Add(c, 0, "Пошук за ПІБ або телефоном", search);
            Add(c, 1, "Клієнт (або ручне введення)", customer);
            Add(c, 2, "ПІБ *", name);
            Add(c, 3, "Телефон", phone);
            Add(c, 4, "Виріб з історії покупок", purchase);

            var i = Section("Характеристики виробу", 6);

            Add(i, 0, "Назва виробу *", item);
            Add(i, 1, "Тип виробу *", type);
            Add(i, 2, "Матеріал *", material);
            Add(i, 3, "Проба", fine);
            Add(i, 4, "Вага, г", weight);
            Add(i, 5, "Зовнішній стан", condition);

            var r = Section("Результати огляду", 5);

            Add(r, 0, "Несправність *", problem);
            Add(r, 1, "Необхідні роботи *", work);
            Add(r, 2, "Примітки", notes);
            Add(r, 3, "Вартість, грн *", amount);
            Add(r, 4, "Орієнтовна дата готовності", ready);

            agreed.Margin = new Padding(4, 8, 4, 8);
            agreed.Font = new Font("Segoe UI", 12);

            fields.Controls.Add(agreed);

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 8, 0, 12)
            };

            StyleButton(save);
            StyleButton(reset, false);

            buttons.Controls.Add(save);
            buttons.Controls.Add(reset);

            fields.Controls.Add(buttons);

            search.TextChanged += (s, e) => Run(LoadCustomers);

            customer.SelectedIndexChanged +=
                (s, e) => Run(SelectCustomer);

            purchase.SelectedIndexChanged +=
                (s, e) => Run(SelectPurchase);

            save.Click += (s, e) => SaveEstimate();
            reset.Click += (s, e) => ResetEstimate();

            fields.Resize += (s, e) => ResizeCards();
        }

        private TableLayoutPanel Section(string title, int rows)
        {
            var wrapper = UiHelper.CreatePanel(Color.White, 12);

            wrapper.Height = 62 + rows * 44;
            wrapper.Width = 780;
            wrapper.Margin = new Padding(0, 0, 0, 12);
            wrapper.Padding = new Padding(12);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = rows + 1
            };

            table.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 300));

            table.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            for (int j = 0; j <= rows; j++)
            {
                table.RowStyles.Add(
                    new RowStyle(
                        SizeType.Absolute,
                        j == 0 ? 32 : 44));
            }

            var label = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = TextColor,
                Dock = DockStyle.Fill
            };

            table.Controls.Add(label, 0, 0);
            table.SetColumnSpan(label, 2);

            wrapper.Controls.Add(table);
            fields.Controls.Add(wrapper);

            return table;
        }

        private static void Add(
            TableLayoutPanel table,
            int row,
            string caption,
            Control input)
        {
            table.Controls.Add(
                new Label
                {
                    Text = caption,
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 12),
                    TextAlign = ContentAlignment.MiddleLeft
                },
                0,
                row + 1);

            input.Dock = DockStyle.Fill;
            input.Font = new Font("Segoe UI", 12);

            table.Controls.Add(input, 1, row + 1);
        }

        private void ResizeCards()
        {
            foreach (Control control in fields.Controls)
            {
                if (control is Panel &&
                    control is not FlowLayoutPanel)
                {
                    control.Width = Math.Max(
                        420,
                        fields.ClientSize.Width - 55);
                }
            }
        }

        protected override void OnSearch(string query)
        {
            if (tabs.SelectedTab == historyTab)
            {
                historySearch.Text = query;
            }
            else if (saved == null)
            {
                search.Text = query;
            }
        }

        private void LoadCustomers()
        {
            if (updating)
                return;

            updating = true;

            try
            {
                string query = search.Text.Trim();
                string digits = AdminRepository.NormalizePhone(query);

                customer.Items.Clear();
                customer.Items.Add("Ввести клієнта вручну");

                var result = clients.GetCustomers()
                    .Where(x =>
                        query.Length == 0 ||
                        x.FullName.Contains(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) ||
                        (digits.Length > 0 &&
                         AdminRepository.NormalizePhone(x.Phone)
                             .Contains(digits)));

                foreach (var client in result)
                    customer.Items.Add(client);

                customer.SelectedIndex = 0;
            }
            finally
            {
                updating = false;
            }

            SelectCustomer();
        }

        private void SelectCustomer()
        {
            if (updating)
                return;

            updating = true;

            try
            {
                var client = customer.SelectedItem as DemoCustomer;

                name.Text = client?.FullName ?? "";
                phone.Text = client?.Phone ?? "";

                name.ReadOnly = client != null;

                purchase.Items.Clear();
                purchase.Items.Add("Ввести виріб вручну");

                if (client != null)
                {
                    foreach (var product in clients.GetPurchases(client.Id))
                    {
                        purchase.Items.Add(product);
                    }
                }

                purchase.SelectedIndex = 0;
            }
            finally
            {
                updating = false;
            }

            SelectPurchase();
        }

        private void SelectPurchase()
        {
            if (updating)
                return;

            var product = purchase.SelectedItem as DemoPurchase;

            item.Text = product == null
                ? ""
                : string.IsNullOrWhiteSpace(product.JewelryName)
                    ? product.ItemType
                    : product.JewelryName;

            type.Text = product?.ItemType ?? "";
            material.Text = product?.Material ?? "";
            fine.Text = product?.Fineness ?? "";

            item.ReadOnly = product != null;
            type.ReadOnly = product != null;
            material.ReadOnly = product != null;

            fine.ReadOnly =
                product != null &&
                !string.IsNullOrWhiteSpace(product.Fineness);
        }


        private void SaveEstimate()
        {
            Run(() =>
            {
                if (saved != null)
                    return;

                if (!decimal.TryParse(
                    amount.Text.Trim()
                        .Replace(" ", "")
                        .Replace(',', '.'),
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out decimal price))
                {
                    throw new ArgumentException(
                        "Перевірте вартість ремонту.");
                }

                var product = purchase.SelectedItem as DemoPurchase;
                var client = customer.SelectedItem as DemoCustomer;

                saved = estimates.Save(
                    new RepairEstimate
                    {
                        ClientId = client?.Id,
                        ClientName = name.Text.Trim(),
                        Phone = phone.Text.Trim(),

                        PurchaseId = product?.Id,
                        PurchaseSource = product?.Source ?? "",

                        ItemName = item.Text.Trim(),
                        ItemType = type.Text.Trim(),
                        Material = material.Text.Trim(),
                        Fineness = fine.Text.Trim(),
                        Weight = weight.Text.Trim(),
                        Condition = condition.Text.Trim(),

                        Problem = problem.Text.Trim(),
                        Work = work.Text.Trim(),
                        Notes = notes.Text.Trim(),

                        Amount = price,
                        ReadyAt = ready.Value.Date
                    },
                    agreed.Checked);

                Lock(true);

                LoadHistory();

                RepairEstimatePdf.Save(saved, this);
            });
        }

        private void Lock(bool locked)
        {
            foreach (Control control in new Control[]
            {
                search, customer, purchase,
                name, phone, item, type, material,
                fine, weight, condition, problem,
                work, notes, amount, ready, agreed, save
            })
            {
                control.Enabled = !locked;
            }
        }

        private void ResetEstimate()
        {
            saved = null;

            Lock(false);

            search.Clear();
            LoadCustomers();

            foreach (var field in new[]
            {
                weight, condition, problem, work, notes, amount
            })
            {
                field.Clear();
            }

            ready.Value = DateTime.Today.AddDays(7);
            agreed.Checked = false;
        }

        private void BuildHistory()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Background,
                Padding = new Padding(12)
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 48));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 78));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 0));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 40));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            historyTab.Controls.Add(layout);

            // Рядок пошуку

            var searchRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };

            searchRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            searchRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 130));

            historySearch.PlaceholderText =
                "Номер оцінки, ПІБ, телефон або виріб...";

            historySearch.Font = new Font("Segoe UI", 12);
            historySearch.Dock = DockStyle.Fill;

            StyleButton(historyRefresh, false);

            searchRow.Controls.Add(historySearch, 0, 0);
            searchRow.Controls.Add(historyRefresh, 1, 0);

            layout.Controls.Add(searchRow, 0, 0);

            // Фільтри

            ConfigureCombo(
                historyStatus,
                "Усі статуси",
                "Очікує оформлення",
                "Оформлено");

            ConfigureCombo(
                historyPeriod,
                "Увесь час",
                "Сьогодні",
                "Цей тиждень",
                "Цей місяць",
                "Цей рік",
                "Власний період");

            ConfigureCombo(
                historySort,
                "Найновіші",
                "Найстаріші",
                "Вартість за зростанням",
                "Вартість за спаданням");

            var filters = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };

            for (int i = 0; i < 3; i++)
            {
                filters.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100f / 3));
            }

            filters.Controls.Add(
                CreateFilter("Статус", historyStatus), 0, 0);

            filters.Controls.Add(
                CreateFilter("Період", historyPeriod), 1, 0);

            filters.Controls.Add(
                CreateFilter("Сортування", historySort), 2, 0);

            layout.Controls.Add(filters, 0, 1);

            // Власний діапазон дат

            customPeriod.Dock = DockStyle.Fill;
            customPeriod.WrapContents = false;

            historyFrom.Width = 145;
            historyTo.Width = 145;

            customPeriod.Controls.Add(
                new Label
                {
                    Text = "Від:",
                    AutoSize = true,
                    Margin = new Padding(4, 8, 4, 0)
                });

            customPeriod.Controls.Add(historyFrom);

            customPeriod.Controls.Add(
                new Label
                {
                    Text = "До:",
                    AutoSize = true,
                    Margin = new Padding(14, 8, 4, 0)
                });

            customPeriod.Controls.Add(historyTo);

            customPeriod.Visible = false;

            layout.Controls.Add(customPeriod, 0, 2);

            // Кількість знайдених записів

            var counterRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2
            };

            counterRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            counterRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 190));

            historyCount.Dock = DockStyle.Fill;
            historyCount.ForeColor = TextColor;
            historyCount.Font = new Font("Segoe UI", 12);
            historyCount.TextAlign = ContentAlignment.MiddleLeft;

            StyleButton(historyReset, false);

            historyReset.MinimumSize = new Size(100, 32);
            historyReset.Padding = new Padding(4, 0, 4, 0);

            counterRow.Controls.Add(historyCount, 0, 0);
            counterRow.Controls.Add(historyReset, 1, 0);

            layout.Controls.Add(counterRow, 0, 3);

            // Таблиця та деталі

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };

            content.RowStyles.Add(
                new RowStyle(SizeType.Percent, 55));

            content.RowStyles.Add(
                new RowStyle(SizeType.Percent, 45));

            ConfigureHistoryGrid();

            content.Controls.Add(historyGrid, 0, 0);
            content.Controls.Add(BuildHistoryDetails(), 0, 1);

            layout.Controls.Add(content, 0, 4);

            // Події фільтрації

            historySearch.TextChanged +=
                (s, e) => ApplyHistoryFilters();

            historyStatus.SelectedIndexChanged +=
                (s, e) => ApplyHistoryFilters();

            historySort.SelectedIndexChanged +=
                (s, e) => ApplyHistoryFilters();

            historyPeriod.SelectedIndexChanged += (s, e) =>
            {
                bool custom =
                    historyPeriod.Text == "Власний період";

                customPeriod.Visible = custom;

                layout.RowStyles[2].Height = custom ? 48 : 0;

                ApplyHistoryFilters();
            };

            historyFrom.ValueChanged +=
                (s, e) => ApplyHistoryFilters();

            historyTo.ValueChanged +=
                (s, e) => ApplyHistoryFilters();

            historyReset.Click +=
                (s, e) => ResetHistoryFilters();

            historyRefresh.Click +=
                (s, e) => Run(LoadHistory);

            historyGrid.SelectionChanged +=
                (s, e) => ShowHistoryDetails();

            historyPdf.Click +=
                (s, e) => ExportHistoryPdf();
        }

        private Control CreateFilter(string title, ComboBox combo)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(3)
            };

            panel.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 26));

            panel.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var label = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 11)
            };

            combo.Dock = DockStyle.Fill;

            panel.Controls.Add(label, 0, 0);
            panel.Controls.Add(combo, 0, 1);

            return panel;
        }

        private void ConfigureHistoryGrid()
        {
            historyGrid.Dock = DockStyle.Fill;
            historyGrid.BackgroundColor = Color.White;
            historyGrid.BorderStyle = BorderStyle.None;

            historyGrid.ReadOnly = true;
            historyGrid.MultiSelect = false;

            historyGrid.AllowUserToAddRows = false;
            historyGrid.AllowUserToDeleteRows = false;
            historyGrid.AllowUserToResizeRows = false;

            historyGrid.RowHeadersVisible = false;

            historyGrid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            historyGrid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            historyGrid.AutoSizeRowsMode =
                DataGridViewAutoSizeRowsMode.AllCells;

            historyGrid.EnableHeadersVisualStyles = false;

            historyGrid.ColumnHeadersHeight = 42;

            historyGrid.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            historyGrid.RowTemplate.Height = 40;

            historyGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 12, FontStyle.Bold);

            historyGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 239, 245);

            historyGrid.ColumnHeadersDefaultCellStyle.ForeColor =
                TextColor;

            historyGrid.ColumnHeadersDefaultCellStyle.WrapMode =
                DataGridViewTriState.True;

            historyGrid.DefaultCellStyle.Font =
                new Font("Segoe UI", 12);

            historyGrid.DefaultCellStyle.WrapMode =
                DataGridViewTriState.True;

            historyGrid.DefaultCellStyle.Padding =
                new Padding(5);

            historyGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 237, 255);

            historyGrid.DefaultCellStyle.SelectionForeColor =
                TextColor;

            historyGrid.DefaultCellStyle.ForeColor = TextColor;

            historyGrid.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(249, 250, 252);

            historyGrid.GridColor =
                Color.FromArgb(230, 234, 240);

            historyGrid.Columns.Add("Number", "№ оцінки");
            historyGrid.Columns.Add("Client", "Клієнт");
            historyGrid.Columns.Add("Item", "Виріб");
            historyGrid.Columns.Add("Date", "Дата");
            historyGrid.Columns.Add("Amount", "Сума, грн");
            historyGrid.Columns.Add("Status", "Статус");

            historyGrid.Columns[0].FillWeight = 90;
            historyGrid.Columns[1].FillWeight = 130;
            historyGrid.Columns[2].FillWeight = 125;
            historyGrid.Columns[3].FillWeight = 90;
            historyGrid.Columns[4].FillWeight = 85;
            historyGrid.Columns[5].FillWeight = 125;

            foreach (DataGridViewColumn column in historyGrid.Columns)
            {
                column.SortMode =
                    DataGridViewColumnSortMode.NotSortable;
            }
        }


        private Control BuildHistoryDetails()
        {
            var panel = UiHelper.CreatePanel(Color.White, 12);

            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(12);
            panel.Margin = new Padding(0, 12, 0, 0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 34));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 54));

            var title = new Label
            {
                Text = "Деталі оцінки",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = TextColor,
                Dock = DockStyle.Fill
            };

            historyDetails.Dock = DockStyle.Fill;
            historyDetails.Multiline = true;
            historyDetails.ReadOnly = true;
            historyDetails.BackColor = Color.White;
            historyDetails.ForeColor = TextColor;
            historyDetails.Font = new Font("Segoe UI", 12);
            historyDetails.ScrollBars = ScrollBars.Vertical;
            historyDetails.BorderStyle = BorderStyle.None;

            StyleButton(historyPdf);

            historyPdf.Enabled = false;

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };

            buttons.Controls.Add(historyPdf);

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(historyDetails, 0, 1);
            layout.Controls.Add(buttons, 0, 2);

            panel.Controls.Add(layout);

            return panel;
        }

        private void LoadHistory()
        {
            historyData = estimates.GetMine();

            ApplyHistoryFilters();
        }

        private void ApplyHistoryFilters()
        {
            if (updatingHistory)
                return;

            int? selectedId = GetSelectedEstimate()?.Id;

            string query = historySearch.Text.Trim();

            string digits =
                AdminRepository.NormalizePhone(query);

            bool phoneQuery =
                query.Length > 0 &&
                query.Any(char.IsDigit) &&
                query.All(c =>
                    char.IsDigit(c) ||
                    char.IsWhiteSpace(c) ||
                    "+()-".Contains(c));

            IEnumerable<RepairEstimate> result = historyData;

            // Пошук за номером, клієнтом, телефоном та виробом

            if (!string.IsNullOrWhiteSpace(query))
            {
                result = result.Where(x =>
                    x.Number.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    x.ClientName.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    x.Phone.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    (phoneQuery &&
                     digits.Length > 0 &&
                     AdminRepository.NormalizePhone(x.Phone)
                         .Contains(digits)) ||

                    x.ItemName.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    x.ItemType.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    x.Material.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||

                    x.Work.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase));
            }

            // Фільтрація за статусом

            if (historyStatus.SelectedIndex > 0)
            {
                result = result.Where(x =>
                    x.Status == historyStatus.Text);
            }

            // Фільтрація за датою створення оцінки

            DateTime? from = null;
            DateTime? to = null;

            DateTime today = DateTime.Today;

            switch (historyPeriod.Text)
            {
                case "Сьогодні":

                    from = today;
                    to = today;
                    break;

                case "Цей тиждень":

                    int offset =
                        ((int)today.DayOfWeek + 6) % 7;

                    from = today.AddDays(-offset);
                    to = from.Value.AddDays(6);
                    break;

                case "Цей місяць":

                    from = new DateTime(
                        today.Year,
                        today.Month,
                        1);

                    to = from.Value.AddMonths(1).AddDays(-1);
                    break;

                case "Цей рік":

                    from = new DateTime(today.Year, 1, 1);
                    to = new DateTime(today.Year, 12, 31);
                    break;

                case "Власний період":

                    from = historyFrom.Value.Date;
                    to = historyTo.Value.Date;
                    break;
            }

            if (from.HasValue &&
                to.HasValue &&
                from.Value > to.Value)
            {
                FillHistoryGrid(
                    new List<RepairEstimate>(),
                    null);

                historyCount.Text =
                    "Некоректний діапазон дат.";

                return;
            }

            if (from.HasValue)
            {
                result = result.Where(x =>
                    x.CreatedAt.Date >= from.Value.Date);
            }

            if (to.HasValue)
            {
                result = result.Where(x =>
                    x.CreatedAt.Date <= to.Value.Date);
            }

            // Сортування

            result = historySort.SelectedIndex switch
            {
                1 => result
                    .OrderBy(x => x.CreatedAt)
                    .ThenBy(x => x.Id),

                2 => result
                    .OrderBy(x => x.Amount)
                    .ThenByDescending(x => x.Id),

                3 => result
                    .OrderByDescending(x => x.Amount)
                    .ThenByDescending(x => x.Id),

                _ => result
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
            };

            FillHistoryGrid(
                result.ToList(),
                selectedId);
        }

        private void FillHistoryGrid(
            List<RepairEstimate> result,
            int? selectedId)
        {
            updatingHistory = true;

            DataGridViewRow? selectedRow = null;

            try
            {
                historyGrid.Rows.Clear();

                foreach (var estimate in result)
                {
                    int index = historyGrid.Rows.Add(
                        estimate.Number,
                        estimate.ClientName,
                        estimate.ItemName,
                        estimate.CreatedAt.ToString("dd.MM.yyyy"),
                        estimate.Amount.ToString("N2"),
                        estimate.Status);

                    var row = historyGrid.Rows[index];

                    row.Tag = estimate;

                    row.Cells["Status"].Style.ForeColor =
                        estimate.Status == "Оформлено"
                            ? Color.FromArgb(39, 135, 91)
                            : Color.FromArgb(170, 115, 25);

                    if (estimate.Id == selectedId)
                        selectedRow = row;
                }

                historyGrid.ClearSelection();
                historyGrid.CurrentCell = null;

                if (selectedRow != null)
                {
                    historyGrid.CurrentCell =
                        selectedRow.Cells[0];

                    selectedRow.Selected = true;
                }
                else if (historyGrid.Rows.Count > 0)
                {
                    historyGrid.CurrentCell =
                        historyGrid.Rows[0].Cells[0];

                    historyGrid.Rows[0].Selected = true;
                }

                historyCount.Text =
                    $"Знайдено оцінок: {result.Count} з {historyData.Count}";
            }
            finally
            {
                updatingHistory = false;
            }

            ShowHistoryDetails();
        }

        private void ResetHistoryFilters()
        {
            updatingHistory = true;

            try
            {
                historySearch.Clear();

                historyStatus.SelectedIndex = 0;
                historyPeriod.SelectedIndex = 0;
                historySort.SelectedIndex = 0;

                historyFrom.Value =
                    DateTime.Today.AddMonths(-1);

                historyTo.Value = DateTime.Today;
            }
            finally
            {
                updatingHistory = false;
            }

            ApplyHistoryFilters();
        }


        private RepairEstimate? GetSelectedEstimate()
        {
            return historyGrid.CurrentRow?.Tag
                as RepairEstimate;
        }

        private void ShowHistoryDetails()
        {
            if (updatingHistory)
                return;

            var estimate = GetSelectedEstimate();

            historyPdf.Enabled = estimate != null;

            if (estimate == null)
            {
                historyDetails.Text =
                    "Оберіть оцінку зі списку.";

                return;
            }

            string ValueOrEmpty(string value)
            {
                return string.IsNullOrWhiteSpace(value)
                    ? "Не вказано"
                    : value;
            }

            historyDetails.Text =
                $"Номер оцінки: {estimate.Number}\r\n" +
                $"Статус: {estimate.Status}\r\n" +
                $"Дата створення: {estimate.CreatedAt:dd.MM.yyyy HH:mm}\r\n" +
                $"Майстер: {estimate.MasterName}\r\n\r\n" +

                $"КЛІЄНТ\r\n" +
                $"ПІБ: {estimate.ClientName}\r\n" +
                $"Телефон: {ValueOrEmpty(estimate.Phone)}\r\n\r\n" +

                $"ХАРАКТЕРИСТИКИ ВИРОБУ\r\n" +
                $"Назва: {estimate.ItemName}\r\n" +
                $"Тип: {estimate.ItemType}\r\n" +
                $"Матеріал: {estimate.Material}\r\n" +
                $"Проба: {ValueOrEmpty(estimate.Fineness)}\r\n" +
                $"Вага, г: {ValueOrEmpty(estimate.Weight)}\r\n" +

                $"Походження: " +
                $"{(estimate.PurchaseId.HasValue
                    ? "Виріб з історії покупок"
                    : "Характеристики введено вручну")}\r\n" +

                $"Стан виробу: {ValueOrEmpty(estimate.Condition)}\r\n\r\n" +

                $"РЕЗУЛЬТАТИ ОГЛЯДУ\r\n" +
                $"Несправність: {estimate.Problem}\r\n" +
                $"Необхідні роботи: {estimate.Work}\r\n" +
                $"Примітки: {ValueOrEmpty(estimate.Notes)}\r\n\r\n" +

                $"ПОГОДЖЕНА ВАРТІСТЬ: {estimate.Amount:N2} грн\r\n" +
                $"Орієнтовна дата готовності: {estimate.ReadyAt:dd.MM.yyyy}";
        }

        private void ExportHistoryPdf()
        {
            Run(() =>
            {
                var estimate = GetSelectedEstimate();

                if (estimate == null)
                {
                    MessageBox.Show(
                        this,
                        "Оберіть оцінку зі списку.",
                        "JewelryStore",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }

                RepairEstimatePdf.Save(estimate, this);
            });
        }

        private void Run(Action action)
        {
            try
            {
                action();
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
    }
}
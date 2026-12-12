using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    public class find_people : BaseShellForm
    {
        private readonly AdminRepository repository = new();

        private TextBox quickSearch => searchBox;
        private readonly TextBox nameBox = new();
        private readonly TextBox phoneBox = new();
        private readonly TextBox emailBox = new();
        private readonly TextBox idBox = new();

        private readonly DateTimePicker dateFrom = new();
        private readonly DateTimePicker dateTo = new();

        private readonly ComboBox purchaseFilter = new();
        private readonly ComboBox sortFilter = new();

        private readonly DataGridView peopleGrid = new();
        private readonly Label countLabel = new();
        private readonly Label emptyLabel = new();
        private readonly Button detailsButton = new();

        private bool resetting;
        private int? repairClientId;

        public find_people() : base(selectedMenuIndex: 1)
        {
            Text = "JewelryStore - Find person";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1380, 850);
            MinimumSize = new Size(1100, 740);
            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
            idBox.TextChanged += (s, e) => { if (!resetting) repairClientId = null; };
            ClearResults();
        }

        // Called by the repair page, including when this window is already cached.
        internal void OpenClientById(int clientId)
        {
            if (clientId <= 0) throw new ArgumentOutOfRangeException(nameof(clientId));
            ClearFilters();
            resetting = true;
            try
            {
                idBox.Text = clientId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                repairClientId = clientId;
            }
            finally { resetting = false; }
            SearchClients();
        }

        private void BuildInterface()
        {
            searchBox.PlaceholderText = "Швидкий пошук клієнта...";
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                BackColor = background
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            contentHost.Controls.Add(body);
            BuildContent(body);
            VisibleChanged += (s, e) => { if (Visible) SearchClients(); };
        }

        protected override void OnSearchChanged()
        {
            if (!resetting && peopleGrid != null && peopleGrid.Columns.Count > 0)
                SearchClients();
        }

        private void BuildContent(TableLayoutPanel body)
        {
            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                BackColor = background
            };

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 105));

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 350));

            content.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            body.Controls.Add(content, 0, 0);

            BuildTabs(content);
            BuildFilters(content);
            BuildResults(content);
        }

        private void BuildTabs(TableLayoutPanel content)
        {
            var tabs = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = background
            };

            content.Controls.Add(tabs, 0, 0);

            AddTab(tabs, "⌕", "Знайти людину", true, null);

            AddTab(tabs, "👤", "Всі покупці", false,
                OpenAllPeople);
        }

        private void AddTab(
            FlowLayoutPanel parent,
            string symbol,
            string title,
            bool selected,
            Action? action)
        {
            var panel = new Panel
            {
                Size = new Size(190, 94),
                BackColor = selected ? accent : Color.White,
                Margin = new Padding(0, 0, 12, 0),
                Cursor = action == null
                    ? Cursors.Default
                    : Cursors.Hand
            };

            var icon = new Label
            {
                Text = symbol,
                Dock = DockStyle.Top,
                Height = 55,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Symbol", 22F),
                ForeColor = selected ? Color.White : Color.Gray
            };

            var caption = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(
                    "Segoe UI",
                    9F,
                    selected ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = selected ? Color.White : textColor
            };

            panel.Controls.Add(caption);
            panel.Controls.Add(icon);
            parent.Controls.Add(panel);

            if (action != null)
            {
                panel.Click += (s, e) => action();
                icon.Click += (s, e) => action();
                caption.Click += (s, e) => action();

                icon.Cursor = Cursors.Hand;
                caption.Cursor = Cursors.Hand;
            }
        }


        private void OpenAllPeople()
        {
            Navigator.Open<show_all_people>(this);
        }

        private void BuildFilters(TableLayoutPanel content)
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(20, 13, 20, 12),
                Margin = new Padding(0, 0, 0, 12),
                BackColor = Color.White
            };

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 45));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 45));

            content.Controls.Add(card, 0, 1);

            var heading = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            card.Controls.Add(heading, 0, 0);

            heading.Controls.Add(new Label
            {
                Text = "Фільтри пошуку",
                Dock = DockStyle.Left,
                Width = 240,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = textColor
            });

            var addButton = CreateButton(
                "+ Додати клієнта", true, 165);

            addButton.Dock = DockStyle.Right;
            addButton.Click += (s, e) => AddCustomer();

            heading.Controls.Add(addButton);

            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Margin = new Padding(0)
            };

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            for (int i = 0; i < 4; i++)
                fields.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 25));

            card.Controls.Add(fields, 0, 1);

            ConfigureTextBox(nameBox, "Введіть ПІБ...");
            ConfigureTextBox(phoneBox, "+380...");
            ConfigureTextBox(emailBox, "example@email.com");
            ConfigureTextBox(idBox, "Введіть ID...");

            ConfigureDate(dateFrom);
            ConfigureDate(dateTo);

            ConfigureCombo(purchaseFilter,
                "Усі клієнти", "Є покупки", "Без покупок");

            ConfigureCombo(sortFilter,
                "ПІБ: А-Я",
                "ПІБ: Я-А",
                "Спочатку нові",
                "Спочатку старі",
                "Найбільше покупок");

            fields.Controls.Add(Field("ПІБ клієнта", nameBox), 0, 0);
            fields.Controls.Add(Field("Номер телефону", phoneBox), 1, 0);
            fields.Controls.Add(Field("Email", emailBox), 0, 1);
            fields.Controls.Add(Field("ID клієнта", idBox), 1, 1);
            fields.Controls.Add(Field("Реєстрація від", dateFrom), 0, 2);
            fields.Controls.Add(Field("Реєстрація до", dateTo), 1, 2);
            fields.Controls.Add(Field("Наявність покупок", purchaseFilter), 0, 3);
            fields.Controls.Add(Field("Сортування", sortFilter), 1, 3);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0)
            };

            card.Controls.Add(actions, 0, 2);

            var searchButton = CreateButton("Пошук", true, 130);
            searchButton.Click += (s, e) => SearchClients();

            var clearButton = CreateButton("Очистити", false, 130);
            clearButton.Click += (s, e) => ClearFilters();

            actions.Controls.Add(searchButton);
            actions.Controls.Add(clearButton);
        }

        private void BuildResults(TableLayoutPanel content)
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(15),
                BackColor = Color.White
            };

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 45));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            content.Controls.Add(card, 0, 2);

            var heading = new Panel { Dock = DockStyle.Fill };
            card.Controls.Add(heading, 0, 0);

            countLabel.Text = "Знайдено клієнтів: 0";
            countLabel.Dock = DockStyle.Left;
            countLabel.Width = 260;
            countLabel.TextAlign = ContentAlignment.MiddleLeft;
            countLabel.Font = new Font(
                "Segoe UI", 11F, FontStyle.Bold);

            heading.Controls.Add(countLabel);

            detailsButton.Text = "Переглянути клієнта";
            detailsButton.Dock = DockStyle.Right;
            detailsButton.Width = 180;
            detailsButton.Enabled = false;

            detailsButton.BackColor = accent;
            detailsButton.ForeColor = Color.White;
            detailsButton.FlatStyle = FlatStyle.Flat;
            detailsButton.FlatAppearance.BorderSize = 0;
            detailsButton.Cursor = Cursors.Hand;

            detailsButton.Click += (s, e) => ShowDetails();
            heading.Controls.Add(detailsButton);

            var gridPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            card.Controls.Add(gridPanel, 0, 1);

            peopleGrid.Dock = DockStyle.Fill;
            peopleGrid.ReadOnly = true;
            peopleGrid.AllowUserToAddRows = false;
            peopleGrid.AllowUserToDeleteRows = false;
            peopleGrid.RowHeadersVisible = false;
            peopleGrid.MultiSelect = false;
            peopleGrid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            peopleGrid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            peopleGrid.BackgroundColor = Color.White;
            peopleGrid.BorderStyle = BorderStyle.None;
            peopleGrid.EnableHeadersVisualStyles = false;
            peopleGrid.ColumnHeadersHeight = 38;
            peopleGrid.RowTemplate.Height = 36;

            peopleGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 238, 243);

            peopleGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            peopleGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 237, 255);

            peopleGrid.DefaultCellStyle.SelectionForeColor =
                textColor;

            peopleGrid.Columns.Add("Id", "ID");
            peopleGrid.Columns.Add("FullName", "ПІБ клієнта");
            peopleGrid.Columns.Add("Phone", "Телефон");
            peopleGrid.Columns.Add("Email", "Email");
            peopleGrid.Columns.Add("Date", "Дата реєстрації");
            peopleGrid.Columns.Add("Count", "Покупки");

            peopleGrid.Columns["Id"]!.FillWeight = 55;
            peopleGrid.Columns["FullName"]!.FillWeight = 175;
            peopleGrid.Columns["Phone"]!.FillWeight = 130;
            peopleGrid.Columns["Email"]!.FillWeight = 155;
            peopleGrid.Columns["Date"]!.FillWeight = 120;
            peopleGrid.Columns["Count"]!.FillWeight = 75;

            peopleGrid.SelectionChanged += (s, e) =>
            {
                detailsButton.Enabled =
                    peopleGrid.SelectedRows.Count > 0;
            };

            peopleGrid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    ShowDetails();
            };

            gridPanel.Controls.Add(peopleGrid);

            emptyLabel.Dock = DockStyle.Fill;
            emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            emptyLabel.BackColor = Color.White;
            emptyLabel.ForeColor = Color.Gray;

            gridPanel.Controls.Add(emptyLabel);
            emptyLabel.BringToFront();
        }

        private void SearchClients()
        {
            if (dateFrom.Checked && dateTo.Checked &&
                dateFrom.Value.Date > dateTo.Value.Date)
            {
                MessageBox.Show(
                    "Перевірте діапазон дат.",
                    "JewelryStore");
                return;
            }

            string name = nameBox.Text.Trim();
            string phone = phoneBox.Text.Trim();
            string email = emailBox.Text.Trim();
            string id = idBox.Text.Trim();
            string quick = quickSearch.Text.Trim();

            string phoneDigits =
                AdminRepository.NormalizePhone(phone);

            string quickDigits =
                AdminRepository.NormalizePhone(quick);

            var filtered = repository.GetCustomers().Where(c =>
            {
                if (name.Length > 0 && !Contains(c.FullName, name))
                    return false;

                if (phone.Length > 0 &&
                    (phoneDigits.Length == 0 ||
                     !AdminRepository.NormalizePhone(c.Phone)
                         .Contains(phoneDigits)))
                    return false;

                if (email.Length > 0 && !Contains(c.Email, email))
                    return false;

                if (repairClientId.HasValue)
                {
                    if (c.Id != repairClientId.Value) return false;
                }
                else if (id.Length > 0 && !c.Id.ToString().Contains(id))
                    return false;

                if (dateFrom.Checked &&
                    c.RegisteredAt.Date < dateFrom.Value.Date)
                    return false;

                if (dateTo.Checked &&
                    c.RegisteredAt.Date > dateTo.Value.Date)
                    return false;

                int purchases = repository.GetPurchases(c.Id).Count;

                if (purchaseFilter.SelectedIndex == 1 && purchases == 0)
                    return false;

                if (purchaseFilter.SelectedIndex == 2 && purchases > 0)
                    return false;

                if (quick.Length > 0)
                {
                    bool found =
                        Contains(c.FullName, quick) ||
                        Contains(c.Email, quick) ||
                        c.Id.ToString().Contains(quick);

                    if (quickDigits.Length > 0)
                        found |= AdminRepository
                            .NormalizePhone(c.Phone)
                            .Contains(quickDigits);

                    if (!found)
                        return false;
                }

                return true;
            });

            IEnumerable<DemoCustomer> ordered =
                sortFilter.SelectedIndex switch
                {
                    1 => filtered.OrderByDescending(c => c.FullName),
                    2 => filtered.OrderByDescending(c => c.RegisteredAt),
                    3 => filtered.OrderBy(c => c.RegisteredAt),
                    4 => filtered.OrderByDescending(
                        c => repository.GetPurchases(c.Id).Count),
                    _ => filtered.OrderBy(c => c.FullName)
                };

            DisplayResults(ordered.ToList());
        }

        private void DisplayResults(List<DemoCustomer> clients)
        {
            peopleGrid.Rows.Clear();

            foreach (var client in clients)
            {
                int index = peopleGrid.Rows.Add(
                    client.Id,
                    client.FullName,
                    client.Phone,
                    string.IsNullOrWhiteSpace(client.Email)
                        ? "Не вказано" : client.Email,
                    client.RegisteredAt.ToString("dd.MM.yyyy"),
                    repository.GetPurchases(client.Id).Count);

                peopleGrid.Rows[index].Tag = client;
            }

            peopleGrid.ClearSelection();
            detailsButton.Enabled = false;

            countLabel.Text =
                $"Знайдено клієнтів: {clients.Count}";

            emptyLabel.Text =
                "За заданими параметрами клієнтів не знайдено.";

            emptyLabel.Visible = clients.Count == 0;

            if (repairClientId.HasValue && peopleGrid.Rows.Count == 1)
            {
                peopleGrid.CurrentCell = peopleGrid.Rows[0].Cells[0];
                peopleGrid.Rows[0].Selected = true;
                detailsButton.Enabled = true;
            }
        }

        private void AddCustomer()
        {
            using var form = new AddCustomerForm();

            if (form.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                DemoCustomer customer = repository.AddCustomer(
                    form.FullNameValue,
                    form.PhoneValue,
                    form.EmailValue);

                ClearFilters();
                idBox.Text = customer.Id.ToString();
                SearchClients();

                MessageBox.Show(
                    "Клієнта успішно додано.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Не вдалося додати клієнта",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void ShowDetails()
        {
            if (peopleGrid.CurrentRow?.Tag is not DemoCustomer client)
                return;

            using var form = new DemoCustomerDetailsForm(
                client,
                repository.GetPurchases(client.Id));

            form.ShowDialog(this);
        }

        private void ClearFilters()
        {
            repairClientId = null;
            resetting = true;

            quickSearch.Clear();
            nameBox.Clear();
            phoneBox.Clear();
            emailBox.Clear();
            idBox.Clear();

            dateFrom.Checked = false;
            dateTo.Checked = false;

            purchaseFilter.SelectedIndex = 0;
            sortFilter.SelectedIndex = 0;

            resetting = false;
            ClearResults();
        }

        private void ClearResults()
        {
            peopleGrid.Rows.Clear();
            detailsButton.Enabled = false;
            countLabel.Text = "Знайдено клієнтів: 0";

            emptyLabel.Text =
                "Вкажіть параметри пошуку та натисніть «Пошук».";

            emptyLabel.Visible = true;
            emptyLabel.BringToFront();
        }

        private static bool Contains(string value, string query)
        {
            return value.IndexOf(
                query,
                StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static void ConfigureTextBox(
            TextBox input,
            string placeholder)
        {
            input.PlaceholderText = placeholder;
            input.BorderStyle = BorderStyle.FixedSingle;
            input.BackColor = Color.FromArgb(247, 248, 250);
            input.Font = new Font("Segoe UI", 9F);
        }

        private static void ConfigureDate(DateTimePicker picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dd.MM.yyyy";
            picker.ShowCheckBox = true;
            picker.Checked = false;
        }

        private static void ConfigureCombo(
            ComboBox combo,
            params string[] options)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Items.AddRange(options);
            combo.SelectedIndex = 0;
        }

        private Control Field(string title, Control input)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 18, 5)
            };

            container.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 22));

            container.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            container.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                ForeColor = textColor
            }, 0, 0);

            input.Dock = DockStyle.Fill;
            container.Controls.Add(input, 0, 1);

            return container;
        }

        private Button CreateButton(
            string title,
            bool primary,
            int width)
        {
            var button = new Button
            {
                Text = title,
                Width = width,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? accent : Color.White,
                ForeColor = primary ? Color.White : textColor,
                Font = new Font(
                    "Segoe UI",
                    9F,
                    primary ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };

            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
        }
    }

    internal sealed class DemoCustomerDetailsForm : Form
    {
        public DemoCustomerDetailsForm(
            DemoCustomer customer,
            List<DemoPurchase> purchases)
        {
            Text = "JewelryStore - Картка клієнта";
            StartPosition = FormStartPosition.CenterParent;

            Size = new Size(900, 590);
            MinimumSize = new Size(720, 470);

            BackColor = Color.FromArgb(244, 245, 247);
            Font = new Font("Segoe UI", 9F);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(20)
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 170));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            Controls.Add(root);

            var info = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18),
                Margin = new Padding(0, 0, 0, 12)
            };

            root.Controls.Add(info, 0, 0);

            info.Controls.Add(new Label
            {
                Text =
                    $"{customer.FullName}\n" +
                    $"ID: {customer.Id}\n" +
                    $"Телефон: {customer.Phone}\n" +
                    $"Email: {(customer.Email.Length == 0 ? "Не вказано" : customer.Email)}\n" +
                    $"Дата реєстрації: {customer.RegisteredAt:dd.MM.yyyy}",

                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(45, 47, 53)
            });

            var history = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(14),
                BackColor = Color.White
            };

            history.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 42));

            history.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.Controls.Add(history, 0, 1);

            decimal total = purchases.Sum(p => p.Price);

            history.Controls.Add(new Label
            {
                Text = $"Історія покупок ({purchases.Count})  |  " +
                       $"Загальна сума: {total:N2} грн",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            }, 0, 0);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            grid.Columns.Add("Id", "№ продажу");
            grid.Columns.Add("Date", "Дата");
            grid.Columns.Add("Item", "Назва виробу");
            grid.Columns.Add("Type", "Тип виробу");
            grid.Columns.Add("Material", "Матеріал");
            grid.Columns.Add("Fineness", "Проба");
            grid.Columns.Add("Price", "Сума, грн");

            grid.Columns["Id"].FillWeight = 65;
            grid.Columns["Date"].FillWeight = 95;
            grid.Columns["Item"].FillWeight = 210;
            grid.Columns["Type"].FillWeight = 95;
            grid.Columns["Material"].FillWeight = 90;
            grid.Columns["Fineness"].FillWeight = 55;
            grid.Columns["Price"].FillWeight = 100;
            grid.Columns["Item"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            foreach (var purchase in purchases)
            {
                string itemName = string.IsNullOrWhiteSpace(purchase.JewelryName)
                    ? "Назву не вказано"
                    : purchase.JewelryName;

                grid.Rows.Add(
                    purchase.Id,
                    purchase.Date.ToString("dd.MM.yyyy"),
                    itemName,
                    purchase.ItemType,
                    purchase.Material,
                    purchase.Fineness,
                    purchase.Price.ToString("N2"));
            }

            history.Controls.Add(grid, 0, 1);
        }
    }
}

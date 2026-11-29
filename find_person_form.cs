
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace JewelryStore
{
    public class find_people : Form
    {
        private readonly Color background = Color.FromArgb(244, 245, 247);
        private readonly Color accent = Color.FromArgb(48, 112, 225);
        private readonly Color textColor = Color.FromArgb(45, 47, 53);
        private readonly Color inputColor = Color.FromArgb(247, 248, 250);

        private readonly TextBox quickSearch = new();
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

        private readonly List<CustomerRecord> customers = new();

        public find_people()
        {
            Text = "JewelryStore - Find person";
            StartPosition = FormStartPosition.CenterScreen;

            Size = new Size(1380, 850);
            MinimumSize = new Size(1150, 740);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            AddSampleCustomers();
            BuildInterface();
            ClearResults();
        }

        private void BuildInterface()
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

            BuildHeader(root);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                BackColor = background
            };

            body.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 220));

            body.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            root.Controls.Add(body, 0, 1);

            BuildSidebar(body);
            BuildContent(body);
        }

        private void BuildHeader(TableLayoutPanel root)
        {
            var header = CreatePanel(Color.White, 12);

            header.Dock = DockStyle.Fill;
            header.Margin = new Padding(0, 0, 0, 12);

            root.Controls.Add(header, 0, 0);

            var administrator = new Label
            {
                Text = "Адміністратор 1  ▼",
                Dock = DockStyle.Left,
                Width = 190,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = accent
            };

            header.Controls.Add(administrator);

            quickSearch.PlaceholderText = "Швидкий пошук клієнта...";
            quickSearch.Font = new Font("Segoe UI", 10F);
            quickSearch.BorderStyle = BorderStyle.FixedSingle;
            quickSearch.BackColor = inputColor;
            quickSearch.Size = new Size(270, 29);
            quickSearch.Location = new Point(205, 14);

            header.Controls.Add(quickSearch);

            quickSearch.TextChanged += (s, e) =>
            {
                if (quickSearch.TextLength > 0 ||
                    peopleGrid.Rows.Count > 0)
                {
                    SearchCustomers();
                }
            };
        }

        private void BuildSidebar(TableLayoutPanel body)
        {
            var sidebar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, 0, 12, 0),
                Margin = new Padding(0),
                BackColor = background
            };

            sidebar.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            sidebar.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 65));

            body.Controls.Add(sidebar, 0, 0);

            var navigation = CreatePanel(Color.White, 12);

            navigation.Dock = DockStyle.Fill;
            navigation.Padding = new Padding(8);

            sidebar.Controls.Add(navigation, 0, 0);

            var navigationList = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(0)
            };

            navigation.Controls.Add(navigationList);

            string[] menuItems =
            {
                "Головна",
                "Покупці",
                "Ювелірні вироби",
                "Продажі та замовлення",
                "Постачання",
                "Ремонт виробів"
            };

            string[] menuIcons =
            {
                "▦",
                "●",
                "◇",
                "⇄",
                "▤",
                "⚒"
            };

            for (int i = 0; i < menuItems.Length; i++)
            {
                bool selected = i == 1;

                var item = new Label
                {
                    Text = menuIcons[i] + "    " + menuItems[i],
                    Width = 185,
                    Height = 43,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(13, 0, 0, 0),
                    Margin = new Padding(0, 2, 0, 2),

                    BackColor = selected
                        ? Color.FromArgb(232, 240, 255)
                        : Color.White,

                    ForeColor = selected
                        ? accent
                        : textColor,

                    Font = new Font(
                        "Segoe UI",
                        9F,
                        selected ? FontStyle.Bold : FontStyle.Regular)
                };

                navigationList.Controls.Add(item);
            }

            var footer = CreatePanel(Color.White, 12);

            footer.Dock = DockStyle.Fill;

            sidebar.Controls.Add(footer, 0, 1);

            var footerLabel = new Label
            {
                Text = "JewelryStore",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = accent
            };

            footer.Controls.Add(footerLabel);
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
                new RowStyle(SizeType.Absolute, 365));

            content.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            body.Controls.Add(content, 1, 0);

            BuildTabs(content);
            BuildFilters(content);
            BuildResults(content);
        }

        private void BuildTabs(TableLayoutPanel content)
        {
            var tabs = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 10),
                BackColor = background
            };

            content.Controls.Add(tabs, 0, 0);

            tabs.Controls.Add(
                CreateTab("⌕", "Find person", true, null));

            tabs.Controls.Add(
                CreateTab("●●", "All people", false, () =>
                {
                    using var allPeople = new show_all_people();
                    allPeople.ShowDialog(this);
                }));
        }

        private Panel CreateTab(
            string symbol,
            string caption,
            bool selected,
            Action? action)
        {
            var card = CreatePanel(
                selected ? accent : Color.White, 12);

            card.Size = new Size(190, 95);
            card.Margin = new Padding(0, 0, 12, 0);
            card.Cursor = action == null
                ? Cursors.Default
                : Cursors.Hand;

            var icon = new Label
            {
                Text = symbol,
                Dock = DockStyle.Top,
                Height = 57,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Symbol", 25F),
                ForeColor = selected ? Color.White : Color.Gray
            };

            var title = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(
                    "Segoe UI",
                    9F,
                    selected ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = selected ? Color.White : textColor
            };

            card.Controls.Add(title);
            card.Controls.Add(icon);

            if (action != null)
            {
                card.Click += (s, e) => action();
                icon.Click += (s, e) => action();
                title.Click += (s, e) => action();

                icon.Cursor = Cursors.Hand;
                title.Cursor = Cursors.Hand;
            }

            return card;
        }

        private void BuildFilters(TableLayoutPanel content)
        {
            var filterPanel = CreatePanel(Color.White, 12);

            filterPanel.Dock = DockStyle.Fill;
            filterPanel.Margin = new Padding(0, 0, 0, 12);

            content.Controls.Add(filterPanel, 0, 1);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(22, 12, 22, 12),
                BackColor = Color.White
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 38));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 45));

            filterPanel.Controls.Add(layout);

            //var title = new Label
            //{
            //    Text = "Фільтри пошуку",
            //    Dock = DockStyle.Fill,
            //    TextAlign = ContentAlignment.MiddleLeft,
            //    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            //    ForeColor = textColor
            //};

            //layout.Controls.Add(title, 0, 0);


            var titlePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            var title = new Label
            {
                Text = "Фільтри пошуку",
                Dock = DockStyle.Left,
                Width = 240,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = textColor
            };

            titlePanel.Controls.Add(title);

            var addCustomerButton = new Button
            {
                Text = "+  Додати клієнта",
                Dock = DockStyle.Right,
                Width = 170,
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            addCustomerButton.FlatAppearance.BorderSize = 0;

            addCustomerButton.Click += (s, e) => AddNewCustomer();

            titlePanel.Controls.Add(addCustomerButton);

            layout.Controls.Add(titlePanel, 0, 0);


            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Margin = new Padding(0),
                BackColor = Color.White
            };

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            for (int i = 0; i < 4; i++)
            {
                fields.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 25));
            }

            layout.Controls.Add(fields, 0, 1);

            ConfigureTextBox(nameBox, "Введіть ім'я або прізвище...");
            ConfigureTextBox(phoneBox, "+380...");
            ConfigureTextBox(emailBox, "example@email.com");
            ConfigureTextBox(idBox, "Введіть ID клієнта...");

            AddField(fields, "ПІБ клієнта", nameBox, 0, 0);
            AddField(fields, "Номер телефону", phoneBox, 1, 0);

            AddField(fields, "Email", emailBox, 0, 1);
            AddField(fields, "ID клієнта", idBox, 1, 1);

            ConfigureDatePicker(dateFrom);
            ConfigureDatePicker(dateTo);

            AddField(fields, "Дата реєстрації від", dateFrom, 0, 2);
            AddField(fields, "Дата реєстрації до", dateTo, 1, 2);

            ConfigureComboBox(
                purchaseFilter,
                "Усі клієнти",
                "Є покупки",
                "Без покупок");

            ConfigureComboBox(
                sortFilter,
                "ПІБ: А-Я",
                "ПІБ: Я-А",
                "Дата реєстрації: нові спочатку",
                "Дата реєстрації: старі спочатку",
                "Кількість покупок: за спаданням");

            AddField(fields, "Наявність покупок", purchaseFilter, 0, 3);
            AddField(fields, "Сортування", sortFilter, 1, 3);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.White,
                Padding = new Padding(0, 4, 0, 0)
            };

            layout.Controls.Add(buttons, 0, 2);

            var searchButton = new Button
            {
                Text = "Пошук",
                Size = new Size(130, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(8, 0, 0, 0)
            };

            searchButton.FlatAppearance.BorderSize = 0;
            searchButton.Click += (s, e) => SearchCustomers();

            buttons.Controls.Add(searchButton);

            var clearButton = new Button
            {
                Text = "Очистити",
                Size = new Size(125, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textColor,
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };

            clearButton.FlatAppearance.BorderColor =
                Color.FromArgb(180, 184, 190);

            clearButton.Click += (s, e) => ClearFilters();

            buttons.Controls.Add(clearButton);
        }

        private void ConfigureTextBox(TextBox box, string placeholder)
        {
            box.PlaceholderText = placeholder;
            box.Font = new Font("Segoe UI", 10F);
            box.BackColor = inputColor;
            box.ForeColor = textColor;
            box.BorderStyle = BorderStyle.FixedSingle;
        }

        private void ConfigureComboBox(
            ComboBox box,
            params string[] values)
        {
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.Font = new Font("Segoe UI", 9F);
            box.BackColor = inputColor;
            box.FlatStyle = FlatStyle.Flat;

            box.Items.AddRange(values);
            box.SelectedIndex = 0;
        }

        private void ConfigureDatePicker(DateTimePicker picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dd.MM.yyyy";

            picker.ShowCheckBox = true;
            picker.Checked = false;

            picker.Font = new Font("Segoe UI", 9F);
            picker.CalendarMonthBackground = Color.White;
        }

        private void AddField(
            TableLayoutPanel parent,
            string caption,
            Control input,
            int column,
            int row)
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 20, 7),
                BackColor = Color.White
            };

            var label = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 23,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F)
            };

            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0);

            container.Controls.Add(input);
            container.Controls.Add(label);

            parent.Controls.Add(container, column, row);
        }

        private void BuildResults(TableLayoutPanel content)
        {
            var resultsPanel = CreatePanel(Color.White, 12);

            resultsPanel.Dock = DockStyle.Fill;
            resultsPanel.Margin = new Padding(0);

            content.Controls.Add(resultsPanel, 0, 2);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(15, 10, 15, 12),
                BackColor = Color.White
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 48));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            resultsPanel.Controls.Add(layout);

            var heading = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            layout.Controls.Add(heading, 0, 0);

            countLabel.Text = "Знайдено клієнтів: 0";
            countLabel.Dock = DockStyle.Left;
            countLabel.Width = 260;
            countLabel.TextAlign = ContentAlignment.MiddleLeft;

            countLabel.Font = new Font(
                "Segoe UI", 11F, FontStyle.Bold);

            countLabel.ForeColor = textColor;

            heading.Controls.Add(countLabel);

            detailsButton.Text = "Переглянути клієнта";
            detailsButton.Dock = DockStyle.Right;
            detailsButton.Width = 180;
            detailsButton.Height = 34;
            detailsButton.Enabled = false;

            detailsButton.FlatStyle = FlatStyle.Flat;
            detailsButton.FlatAppearance.BorderSize = 0;

            detailsButton.BackColor = accent;
            detailsButton.ForeColor = Color.White;

            detailsButton.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            detailsButton.Cursor = Cursors.Hand;

            detailsButton.Click += (s, e) => ShowCustomerDetails();

            heading.Controls.Add(detailsButton);

            var gridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            layout.Controls.Add(gridContainer, 0, 1);

            ConfigureGrid();

            peopleGrid.Dock = DockStyle.Fill;
            gridContainer.Controls.Add(peopleGrid);

            emptyLabel.Text =
                "Задайте параметри пошуку та натисніть «Пошук».";

            emptyLabel.Dock = DockStyle.Fill;
            emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            emptyLabel.BackColor = Color.White;
            emptyLabel.ForeColor = Color.Gray;
            emptyLabel.Font = new Font("Segoe UI", 10F);

            gridContainer.Controls.Add(emptyLabel);
            emptyLabel.BringToFront();
        }

        private void ConfigureGrid()
        {
            peopleGrid.AllowUserToAddRows = false;
            peopleGrid.AllowUserToDeleteRows = false;
            peopleGrid.AllowUserToResizeRows = false;

            peopleGrid.ReadOnly = true;
            peopleGrid.RowHeadersVisible = false;
            peopleGrid.MultiSelect = false;

            peopleGrid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            peopleGrid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            peopleGrid.BackgroundColor = Color.White;
            peopleGrid.BorderStyle = BorderStyle.None;

            peopleGrid.CellBorderStyle =
                DataGridViewCellBorderStyle.SingleHorizontal;

            peopleGrid.GridColor =
                Color.FromArgb(235, 237, 241);

            peopleGrid.EnableHeadersVisualStyles = false;

            peopleGrid.ColumnHeadersHeight = 38;
            peopleGrid.RowTemplate.Height = 37;

            peopleGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 238, 243);

            peopleGrid.ColumnHeadersDefaultCellStyle.ForeColor =
                textColor;

            peopleGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            peopleGrid.DefaultCellStyle.Font =
                new Font("Segoe UI", 9F);

            peopleGrid.DefaultCellStyle.ForeColor = textColor;

            peopleGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 237, 255);

            peopleGrid.DefaultCellStyle.SelectionForeColor =
                textColor;

            peopleGrid.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(249, 250, 252);

            AddGridColumn("Id", "ID", 60);
            AddGridColumn("FullName", "ПІБ клієнта", 175);
            AddGridColumn("Phone", "Телефон", 140);
            AddGridColumn("Email", "Email", 175);
            AddGridColumn("RegistrationDate", "Дата реєстрації", 125);
            AddGridColumn("Purchases", "К-сть покупок", 115);

            peopleGrid.SelectionChanged += (s, e) =>
            {
                detailsButton.Enabled =
                    peopleGrid.SelectedRows.Count > 0;
            };

            peopleGrid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    ShowCustomerDetails();
            };
        }

        private void AddGridColumn(
            string name,
            string caption,
            int minimumWidth)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = caption,
                MinimumWidth = minimumWidth,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            peopleGrid.Columns.Add(column);
        }

        private void SearchCustomers()
        {
            if (dateFrom.Checked &&
                dateTo.Checked &&
                dateFrom.Value.Date > dateTo.Value.Date)
            {
                MessageBox.Show(
                    "Початкова дата не може бути пізнішою за кінцеву.",
                    "Перевірка дат",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            string name = nameBox.Text.Trim();
            string phone = phoneBox.Text.Trim();
            string email = emailBox.Text.Trim();
            string id = idBox.Text.Trim();
            string quick = quickSearch.Text.Trim();

            string phoneDigits = OnlyDigits(phone);
            string quickDigits = OnlyDigits(quick);

            var filtered = customers.Where(c =>
            {
                if (name.Length > 0 &&
                    !ContainsText(c.FullName, name))
                    return false;

                if (phone.Length > 0 &&
                    (phoneDigits.Length == 0 ||
                     !OnlyDigits(c.Phone).Contains(phoneDigits)))
                    return false;

                if (email.Length > 0 &&
                    !ContainsText(c.Email, email))
                    return false;

                if (id.Length > 0 &&
                    !c.Id.ToString().Contains(id))
                    return false;

                if (dateFrom.Checked &&
                    c.RegistrationDate.Date < dateFrom.Value.Date)
                    return false;

                if (dateTo.Checked &&
                    c.RegistrationDate.Date > dateTo.Value.Date)
                    return false;

                if (purchaseFilter.SelectedIndex == 1 &&
                    c.Purchases.Count == 0)
                    return false;

                if (purchaseFilter.SelectedIndex == 2 &&
                    c.Purchases.Count > 0)
                    return false;

                if (quick.Length > 0)
                {
                    bool found =
                        ContainsText(c.FullName, quick) ||
                        ContainsText(c.Email, quick) ||
                        c.Id.ToString().Contains(quick);

                    if (quickDigits.Length > 0)
                    {
                        found |= OnlyDigits(c.Phone)
                            .Contains(quickDigits);
                    }

                    if (!found)
                        return false;
                }

                return true;
            });

            IEnumerable<CustomerRecord> sorted;

            switch (sortFilter.SelectedIndex)
            {
                case 1:
                    sorted = filtered.OrderByDescending(
                        c => c.FullName,
                        StringComparer.CurrentCultureIgnoreCase);
                    break;

                case 2:
                    sorted = filtered.OrderByDescending(
                        c => c.RegistrationDate);
                    break;

                case 3:
                    sorted = filtered.OrderBy(
                        c => c.RegistrationDate);
                    break;

                case 4:
                    sorted = filtered.OrderByDescending(
                        c => c.Purchases.Count);
                    break;

                default:
                    sorted = filtered.OrderBy(
                        c => c.FullName,
                        StringComparer.CurrentCultureIgnoreCase);
                    break;
            }

            ShowResults(sorted.ToList());
        }

        private static bool ContainsText(string value, string search)
        {
            return value.IndexOf(
                search,
                StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static string OnlyDigits(string value)
        {
            return new string(value.Where(char.IsDigit).ToArray());
        }

        private void ShowResults(List<CustomerRecord> result)
        {
            peopleGrid.Rows.Clear();

            foreach (var customer in result)
            {
                int index = peopleGrid.Rows.Add(
                    customer.Id,
                    customer.FullName,
                    customer.Phone,
                    string.IsNullOrWhiteSpace(customer.Email)
                        ? "-"
                        : customer.Email,
                    customer.RegistrationDate.ToString("dd.MM.yyyy"),
                    customer.Purchases.Count);

                peopleGrid.Rows[index].Tag = customer;
            }

            peopleGrid.ClearSelection();
            detailsButton.Enabled = false;

            countLabel.Text =
                $"Знайдено клієнтів: {result.Count}";

            emptyLabel.Text = "За заданими параметрами клієнтів не знайдено.";
            emptyLabel.Visible = result.Count == 0;
        }

        private void ClearFilters()
        {
            nameBox.Clear();
            phoneBox.Clear();
            emailBox.Clear();
            idBox.Clear();

            dateFrom.Checked = false;
            dateTo.Checked = false;

            purchaseFilter.SelectedIndex = 0;
            sortFilter.SelectedIndex = 0;

            quickSearch.Clear();

            ClearResults();
        }

        private void ClearResults()
        {
            peopleGrid.Rows.Clear();

            countLabel.Text = "Знайдено клієнтів: 0";
            detailsButton.Enabled = false;

            emptyLabel.Text =
                "Задайте параметри пошуку та натисніть «Пошук».";

            emptyLabel.Visible = true;
            emptyLabel.BringToFront();
        }

        private void ShowCustomerDetails()
        {
            if (peopleGrid.CurrentRow?.Tag is not CustomerRecord customer)
                return;

            using var details = new CustomerDetailsForm(customer);
            details.ShowDialog(this);
        }


        private void AddNewCustomer()
        {
            using var form = new AddCustomerForm(
                customers.Select(c => c.Phone));

            if (form.ShowDialog(this) != DialogResult.OK)
                return;

            int newId = customers.Count == 0
                ? 1001
                : customers.Max(c => c.Id) + 1;

            var customer = new CustomerRecord(
                newId,
                form.CustomerFullName,
                form.CustomerPhone,
                form.CustomerEmail,
                form.CustomerRegistrationDate
            );

            customers.Add(customer);

            ClearFilters();

            nameBox.Text = customer.FullName;
            SearchCustomers();

            foreach (DataGridViewRow row in peopleGrid.Rows)
            {
                if (ReferenceEquals(row.Tag, customer))
                {
                    peopleGrid.CurrentCell = row.Cells["FullName"];
                    row.Selected = true;
                    break;
                }
            }

            MessageBox.Show(
                "Нового клієнта успішно додано.",
                "JewelryStore",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }


        private void AddSampleCustomers()
        {
            customers.AddRange(new[]
            {
                new CustomerRecord(
                    1001,
                    "Олена Коваль",
                    "+380 67 123 45 67",
                    "olena.koval@gmail.com",
                    new DateTime(2025, 3, 12),
                    new PurchaseRecord(
                        "Золота каблучка",
                        new DateTime(2025, 5, 18),
                        1,
                        12500m),
                    new PurchaseRecord(
                        "Срібні сережки",
                        new DateTime(2025, 8, 24),
                        1,
                        2800m),
                    new PurchaseRecord(
                        "Золотий браслет",
                        new DateTime(2026, 2, 10),
                        1,
                        16900m)),

                new CustomerRecord(
                    1002,
                    "Андрій Мельник",
                    "+380 50 234 56 78",
                    "andrii.melnyk@gmail.com",
                    new DateTime(2025, 6, 4),
                    new PurchaseRecord(
                        "Срібний ланцюжок",
                        new DateTime(2025, 7, 15),
                        1,
                        3400m),
                    new PurchaseRecord(
                        "Золота підвіска",
                        new DateTime(2026, 1, 20),
                        1,
                        8900m)),

                new CustomerRecord(
                    1003,
                    "Марія Шевченко",
                    "+380 93 345 67 89",
                    "maria.shevchenko@gmail.com",
                    new DateTime(2025, 1, 22),
                    new PurchaseRecord(
                        "Золота каблучка з фіанітом",
                        new DateTime(2025, 4, 3),
                        1,
                        14800m),
                    new PurchaseRecord(
                        "Срібний браслет",
                        new DateTime(2025, 9, 12),
                        2,
                        1950m)),

                new CustomerRecord(
                    1004,
                    "Іван Бондар",
                    "+380 66 456 78 90",
                    "",
                    new DateTime(2026, 3, 8),
                    new PurchaseRecord(
                        "Золотий ланцюжок",
                        new DateTime(2026, 4, 16),
                        1,
                        18500m)),

                new CustomerRecord(
                    1005,
                    "Софія Ткаченко",
                    "+380 98 567 89 01",
                    "sofia.tkachenko@gmail.com",
                    new DateTime(2025, 11, 7),
                    new PurchaseRecord(
                        "Срібна каблучка",
                        new DateTime(2025, 12, 14),
                        1,
                        2300m),
                    new PurchaseRecord(
                        "Золоті сережки",
                        new DateTime(2026, 3, 5),
                        1,
                        13200m)),

                new CustomerRecord(
                    1006,
                    "Дмитро Кравець",
                    "+380 63 678 90 12",
                    "dmytro.kravets@gmail.com",
                    new DateTime(2026, 5, 20)),

                new CustomerRecord(
                    1007,
                    "Анна Мороз",
                    "+380 97 789 01 23",
                    "anna.moroz@gmail.com",
                    new DateTime(2026, 7, 11),
                    new PurchaseRecord(
                        "Золота підвіска",
                        new DateTime(2026, 7, 25),
                        1,
                        9700m))
            });
        }

        private Panel CreatePanel(Color color, int radius)
        {
            var panel = new Panel
            {
                BackColor = color,
                Margin = new Padding(0)
            };

            panel.Resize += (s, e) =>
            {
                if (panel.Width <= 0 || panel.Height <= 0)
                    return;

                using var path = new GraphicsPath();

                int diameter = Math.Min(
                    radius * 2,
                    Math.Min(panel.Width, panel.Height));

                path.AddArc(
                    0, 0,
                    diameter, diameter,
                    180, 90);

                path.AddArc(
                    panel.Width - diameter, 0,
                    diameter, diameter,
                    270, 90);

                path.AddArc(
                    panel.Width - diameter,
                    panel.Height - diameter,
                    diameter, diameter,
                    0, 90);

                path.AddArc(
                    0,
                    panel.Height - diameter,
                    diameter, diameter,
                    90, 90);

                path.CloseFigure();

                var oldRegion = panel.Region;
                panel.Region = new Region(path);
                oldRegion?.Dispose();
            };

            return panel;
        }
    }

    internal sealed class CustomerRecord
    {
        public int Id { get; }
        public string FullName { get; }
        public string Phone { get; }
        public string Email { get; }
        public DateTime RegistrationDate { get; }

        public List<PurchaseRecord> Purchases { get; }

        public CustomerRecord(
            int id,
            string fullName,
            string phone,
            string email,
            DateTime registrationDate,
            params PurchaseRecord[] purchases)
        {
            Id = id;
            FullName = fullName;
            Phone = phone;
            Email = email;
            RegistrationDate = registrationDate;

            Purchases = purchases.ToList();
        }
    }

    internal sealed class PurchaseRecord
    {
        public string ItemName { get; }
        public DateTime SaleDate { get; }
        public int Quantity { get; }
        public decimal UnitPrice { get; }

        public decimal TotalAmount => UnitPrice * Quantity;

        public PurchaseRecord(
            string itemName,
            DateTime saleDate,
            int quantity,
            decimal unitPrice)
        {
            ItemName = itemName;
            SaleDate = saleDate;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }
    }

    internal sealed class CustomerDetailsForm : Form
    {
        private readonly CustomerRecord customer;

        private readonly Color background =
            Color.FromArgb(244, 245, 247);

        private readonly Color textColor =
            Color.FromArgb(45, 47, 53);

        private readonly Color accent =
            Color.FromArgb(48, 112, 225);

        public CustomerDetailsForm(CustomerRecord customer)
        {
            this.customer = customer;

            Text = "JewelryStore - Інформація про клієнта";
            StartPosition = FormStartPosition.CenterParent;

            Size = new Size(900, 600);
            MinimumSize = new Size(720, 480);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
        }

        private void BuildInterface()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 1,
                RowCount = 2,
                BackColor = background
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 175));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            Controls.Add(layout);

            var informationPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 12)
            };

            layout.Controls.Add(informationPanel, 0, 0);

            var nameLabel = new Label
            {
                Text = customer.FullName,
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font(
                    "Segoe UI",
                    17F,
                    FontStyle.Bold),
                ForeColor = accent
            };

            informationPanel.Controls.Add(nameLabel);

            var infoLabel = new Label
            {
                Text =
                    $"ID клієнта: {customer.Id}\n" +
                    $"Телефон: {customer.Phone}\n" +
                    $"Email: {(string.IsNullOrEmpty(customer.Email) ? "Не вказано" : customer.Email)}\n" +
                    $"Дата реєстрації: {customer.RegistrationDate:dd.MM.yyyy}",

                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F),
                ForeColor = textColor
            };

            informationPanel.Controls.Add(infoLabel);
            infoLabel.BringToFront();
            nameLabel.BringToFront();

            var historyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14)
            };

            layout.Controls.Add(historyPanel, 0, 1);

            decimal total = customer.Purchases.Sum(
                p => p.TotalAmount);

            var culture = CultureInfo.GetCultureInfo("uk-UA");

            var historyTitle = new Label
            {
                Text =
                    $"Історія покупок ({customer.Purchases.Count})  |  " +
                    $"Загальна сума: {total.ToString("N2", culture)} грн",

                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font(
                    "Segoe UI",
                    11F,
                    FontStyle.Bold),
                ForeColor = textColor
            };

            var historyGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,

                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,

                RowHeadersVisible = false,
                MultiSelect = false,

                SelectionMode =
                    DataGridViewSelectionMode.FullRowSelect,

                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,

                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,

                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 35 },

                EnableHeadersVisualStyles = false
            };

            historyGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 238, 243);

            historyGrid.ColumnHeadersDefaultCellStyle.ForeColor =
                textColor;

            historyGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            historyGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 237, 255);

            historyGrid.DefaultCellStyle.SelectionForeColor =
                textColor;

            historyGrid.Columns.Add("Number", "№");
            historyGrid.Columns.Add("Date", "Дата покупки");
            historyGrid.Columns.Add("Item", "Ювелірний виріб");
            historyGrid.Columns.Add("Quantity", "К-сть");
            historyGrid.Columns.Add("Price", "Ціна");
            historyGrid.Columns.Add("Total", "Сума");

            historyGrid.Columns["Number"]!.FillWeight = 35;
            historyGrid.Columns["Date"]!.FillWeight = 100;
            historyGrid.Columns["Item"]!.FillWeight = 200;
            historyGrid.Columns["Quantity"]!.FillWeight = 55;
            historyGrid.Columns["Price"]!.FillWeight = 95;
            historyGrid.Columns["Total"]!.FillWeight = 95;

            int number = 1;

            foreach (var purchase in customer.Purchases
                .OrderByDescending(p => p.SaleDate))
            {
                historyGrid.Rows.Add(
                    number++,
                    purchase.SaleDate.ToString("dd.MM.yyyy"),
                    purchase.ItemName,
                    purchase.Quantity,
                    purchase.UnitPrice.ToString("N2", culture),
                    purchase.TotalAmount.ToString("N2", culture));
            }

            historyPanel.Controls.Add(historyGrid);
            historyPanel.Controls.Add(historyTitle);

            if (customer.Purchases.Count == 0)
            {
                var emptyHistory = new Label
                {
                    Text = "У цього клієнта ще немає покупок.",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.Gray,
                    BackColor = Color.White,
                    Font = new Font("Segoe UI", 10F)
                };

                historyPanel.Controls.Add(emptyHistory);
                emptyHistory.BringToFront();
                historyTitle.BringToFront();
            }
        }
    }
}

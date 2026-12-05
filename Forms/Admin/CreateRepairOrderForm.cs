using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    public class CreateRepairOrderForm : BaseShellForm
    {
        private readonly AdminRepository repository = new();


        private readonly Label orderLabel = new();

        private readonly TextBox clientSearch = new();
        private readonly ListBox clientList = new();
        private readonly Label chosenClientLabel = new();

        private readonly ComboBox purchaseBox = new();
        private readonly ComboBox itemTypeBox = new();
        private readonly ComboBox materialBox = new();
        private readonly TextBox finenessBox = new();

        private readonly ComboBox workTypeBox = new();
        private readonly TextBox amountBox = new();
        private readonly TextBox problemBox = new();
        private readonly TextBox notesBox = new();

        private readonly DateTimePicker receivedDate = new();
        private readonly DateTimePicker readyDate = new();

        private readonly CheckBox agreedCheck = new();
        private readonly CheckBox paidCheck = new();

        private readonly Button addClientButton = new();
        private readonly Button editPhoneButton = new();
        private readonly Button saveButton = new();
        private readonly Button newButton = new();
        private readonly Button printPickupButton = new();
        private readonly Button printPaymentButton = new();

        private readonly DataGridView ordersGrid = new();

        private DemoCustomer? chosenClient;
        private RepairOrderRecord? savedOrder;
        private RepairOrderRecord? printOrder;

        private bool resetting;

        public CreateRepairOrderForm() : base(selectedMenuIndex: 4)
        {
            Text = "JewelryStore - Оформлення ремонту";
            StartPosition = FormStartPosition.CenterScreen;

            Size = new Size(1380, 850);
            MinimumSize = new Size(1150, 720);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
            LoadClients();
            LoadOrders();
            VisibleChanged += (s, e) => { if (Visible) { if (savedOrder == null) LoadClients(chosenClient?.Id); LoadOrders(); } };
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = background
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 70));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 75));

            contentHost.Controls.Add(root);

            var header = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = background
            };

            root.Controls.Add(header, 0, 0);

            header.Controls.Add(new Label
            {
                Text = "Оформлення заявки на ремонт",
                Dock = DockStyle.Top,
                Height = 38,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = textColor
            });

            orderLabel.Text =
                "Нова заявка | Вартість ремонту вже погоджена з майстром";

            orderLabel.Dock = DockStyle.Bottom;
            orderLabel.Height = 25;
            orderLabel.ForeColor = Color.Gray;

            header.Controls.Add(orderLabel);

            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = background
            };

            root.Controls.Add(scroll, 0, 1);

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 995,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(0, 0, 8, 0),
                BackColor = background
            };

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 220));

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 180));

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 390));

            content.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 205));

            scroll.Controls.Add(content);

            BuildClientSection(content);
            BuildItemSection(content);
            BuildRepairSection(content);
            BuildOrdersSection(content);
            BuildFooter(root);
        }

        private void BuildClientSection(TableLayoutPanel content)
        {
            var card = AddCard(content, 0, 4);

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 32));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 43));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 27));

            card.Controls.Add(SectionTitle("Клієнт"), 0, 0);

            var searchRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };

            searchRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            searchRow.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 170));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));

            card.Controls.Add(searchRow, 0, 1);

            ConfigureTextBox(
                clientSearch,
                "Пошук за ПІБ, телефоном або ID");

            clientSearch.Dock = DockStyle.Fill;
            clientSearch.Margin = new Padding(0, 0, 10, 5);

            searchRow.Controls.Add(clientSearch, 0, 0);

            ConfigureButton(
                addClientButton, "+ Додати клієнта", true);

            addClientButton.Dock = DockStyle.Fill;
            addClientButton.Margin = new Padding(0, 0, 0, 5);

            searchRow.Controls.Add(addClientButton, 1, 0);

            ConfigureButton(editPhoneButton, "Змінити телефон", false);
            editPhoneButton.Dock = DockStyle.Fill;
            editPhoneButton.Margin = new Padding(6, 0, 0, 5);
            editPhoneButton.Click += (s, e) => EditClientPhone();
            searchRow.Controls.Add(editPhoneButton, 2, 0);

            clientList.Dock = DockStyle.Fill;
            clientList.Font = new Font("Segoe UI", 10F);
            clientList.IntegralHeight = false;
            clientList.BorderStyle = BorderStyle.FixedSingle;

            card.Controls.Add(clientList, 0, 2);

            chosenClientLabel.Text = "Клієнта не обрано";
            chosenClientLabel.Dock = DockStyle.Fill;
            chosenClientLabel.ForeColor = accent;
            chosenClientLabel.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            card.Controls.Add(chosenClientLabel, 0, 3);

            clientSearch.TextChanged += (s, e) =>
            {
                if (!resetting)
                    LoadClients();
            };

            clientList.SelectedIndexChanged += (s, e) =>
            {
                if (!resetting)
                    SelectClient();
            };

            addClientButton.Click += (s, e) => AddClient();
        }

        private void BuildItemSection(TableLayoutPanel content)
        {
            var card = AddCard(content, 1, 3);

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 32));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 60));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            card.Controls.Add(
                SectionTitle("Інформація про виріб"), 0, 0);

            purchaseBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            purchaseBox.Items.Add("Інший виріб (ввести вручну)");
            purchaseBox.SelectedIndex = 0;

            card.Controls.Add(
                MakeField("Виріб з історії покупок", purchaseBox),
                0, 1);

            var fields = MakeColumns(3);
            card.Controls.Add(fields, 0, 2);

            ConfigureCombo(itemTypeBox, new[]
            {
                "Каблучка",
                "Сережки",
                "Браслет",
                "Ланцюжок",
                "Підвіска",
                "Інше"
            });

            ConfigureCombo(materialBox, new[]
            {
                "Золото",
                "Срібло",
                "Платина",
                "Сплав",
                "Інше"
            });

            ConfigureTextBox(finenessBox, "Наприклад, 585");

            fields.Controls.Add(
                MakeField("Тип виробу *", itemTypeBox), 0, 0);

            fields.Controls.Add(
                MakeField("Матеріал *", materialBox), 1, 0);

            fields.Controls.Add(
                MakeField("Проба", finenessBox), 2, 0);

            purchaseBox.SelectedIndexChanged += (s, e) =>
                SelectPurchase();
        }

        private void BuildRepairSection(TableLayoutPanel content)
        {
            var card = AddCard(content, 2, 5);

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 32));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 65));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 105));

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 67));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            card.Controls.Add(
                SectionTitle("Умови ремонту"), 0, 0);

            var firstRow = MakeColumns(2);
            card.Controls.Add(firstRow, 0, 1);

            workTypeBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            workTypeBox.Items.AddRange(new[]
            {
                "Ремонт",
                "Реставрація",
                "Чищення",
                "Зміна розміру",
                "Інше"
            });

            ConfigureTextBox(amountBox, "Наприклад, 850,00");

            firstRow.Controls.Add(
                MakeField("Тип роботи *", workTypeBox), 0, 0);

            firstRow.Controls.Add(
                MakeField("Погоджена вартість, грн *", amountBox),
                1, 0);

            var descriptions = MakeColumns(2);
            card.Controls.Add(descriptions, 0, 2);

            ConfigureTextBox(problemBox,
                "Опис несправності або необхідної роботи");

            problemBox.Multiline = true;
            problemBox.ScrollBars = ScrollBars.Vertical;

            ConfigureTextBox(notesBox, "Необов'язкові примітки");
            notesBox.Multiline = true;
            notesBox.ScrollBars = ScrollBars.Vertical;

            descriptions.Controls.Add(
                MakeField("Опис несправності *", problemBox),
                0, 0);

            descriptions.Controls.Add(
                MakeField("Додаткові примітки", notesBox),
                1, 0);

            var dateRow = MakeColumns(2);
            card.Controls.Add(dateRow, 0, 3);

            ConfigureDate(receivedDate, DateTime.Today);
            ConfigureDate(readyDate, DateTime.Today.AddDays(7));

            dateRow.Controls.Add(
                MakeField("Дата прийняття", receivedDate),
                0, 0);

            dateRow.Controls.Add(
                MakeField("Орієнтовна дата готовності", readyDate),
                1, 0);

            var confirmations = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };

            confirmations.RowStyles.Add(
                new RowStyle(SizeType.Percent, 50));

            confirmations.RowStyles.Add(
                new RowStyle(SizeType.Percent, 50));

            card.Controls.Add(confirmations, 0, 4);

            agreedCheck.Text =
                "Майстер визначив вартість, клієнт погодив ремонт";

            agreedCheck.Dock = DockStyle.Fill;

            paidCheck.Text =
                "Підтверджую отримання повної оплати від клієнта";

            paidCheck.Dock = DockStyle.Fill;
            paidCheck.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            confirmations.Controls.Add(agreedCheck, 0, 0);
            confirmations.Controls.Add(paidCheck, 0, 1);
        }

        private void BuildOrdersSection(TableLayoutPanel content)
        {
            var card = AddCard(content, 3, 2);

            card.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 40));

            card.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            card.Controls.Add(
                SectionTitle("Оформлені заявки"), 0, 0);

            ordersGrid.Dock = DockStyle.Fill;
            ordersGrid.ReadOnly = true;
            ordersGrid.AllowUserToAddRows = false;
            ordersGrid.AllowUserToDeleteRows = false;
            ordersGrid.RowHeadersVisible = false;
            ordersGrid.MultiSelect = false;
            ordersGrid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            ordersGrid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            ordersGrid.BackgroundColor = Color.White;
            ordersGrid.BorderStyle = BorderStyle.None;
            ordersGrid.EnableHeadersVisualStyles = false;
            ordersGrid.ColumnHeadersHeight = 36;

            ordersGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 238, 243);

            ordersGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 237, 255);

            ordersGrid.DefaultCellStyle.SelectionForeColor = textColor;

            ordersGrid.Columns.Add("Number", "№ заявки");
            ordersGrid.Columns.Add("Client", "Клієнт");
            ordersGrid.Columns.Add("Item", "Виріб");
            ordersGrid.Columns.Add("Amount", "Вартість");
            ordersGrid.Columns.Add("Status", "Статус");

            card.Controls.Add(ordersGrid, 0, 1);

            ordersGrid.SelectionChanged += (s, e) =>
            {
                if (ordersGrid.SelectedRows.Count > 0 && ordersGrid.SelectedRows[0].Tag is RepairOrderRecord order)
                    printOrder = order;
                else
                    printOrder = savedOrder;
                printPickupButton.Enabled = printOrder != null && printOrder.EstimatedReadyAt != DateTime.MinValue;
                printPaymentButton.Enabled = printOrder != null && printOrder.PaymentStatus == "Оплачено" && printOrder.PaidAt != DateTime.MinValue;
            };
        }

        private void BuildFooter(TableLayoutPanel root)
        {
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 15, 0, 0),
                BackColor = background
            };

            root.Controls.Add(footer, 0, 2);

            ConfigureButton(saveButton, "Зберегти заявку", true);
            ConfigureButton(newButton, "Нова заявка", false);
            ConfigureButton(printPickupButton, "Друк квитанції", false);
            ConfigureButton(printPaymentButton, "Друк оплати", false);

            saveButton.Width = 165;
            newButton.Width = 125;
            printPickupButton.Width = 165;
            printPaymentButton.Width = 150;

            printPickupButton.Enabled = false;
            printPaymentButton.Enabled = false;

            footer.Controls.Add(saveButton);
            footer.Controls.Add(printPickupButton);
            footer.Controls.Add(printPaymentButton);
            footer.Controls.Add(newButton);

            saveButton.Click += (s, e) => SaveOrder();
            newButton.Click += (s, e) => ResetForm();

            printPickupButton.Click += (s, e) =>
                PrintOrder(false);

            printPaymentButton.Click += (s, e) =>
                PrintOrder(true);
        }

        private void LoadClients(int? selectId = null)
        {
            string query = clientSearch.Text.Trim();
            string digits = AdminRepository.NormalizePhone(query);

            var clients = repository.GetCustomers()
                .Where(c =>
                    query.Length == 0 ||
                    c.FullName.Contains(
                        query,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    c.Id.ToString().Contains(query) ||
                    (digits.Length > 0 &&
                     AdminRepository.NormalizePhone(c.Phone)
                         .Contains(digits)))
                .ToList();

            clientList.BeginUpdate();
            clientList.Items.Clear();

            foreach (var client in clients)
                clientList.Items.Add(client);

            clientList.EndUpdate();

            if (selectId.HasValue)
            {
                for (int i = 0; i < clientList.Items.Count; i++)
                {
                    if (clientList.Items[i] is DemoCustomer c &&
                        c.Id == selectId.Value)
                    {
                        clientList.SelectedIndex = i;
                        return;
                    }
                }
            }

            chosenClient = null;
            chosenClientLabel.Text = "Клієнта не обрано";
            ResetPurchases();
        }

        private void SelectClient()
        {
            chosenClient = clientList.SelectedItem as DemoCustomer;

            if (chosenClient == null)
            {
                chosenClientLabel.Text = "Клієнта не обрано";
                ResetPurchases();
                return;
            }

            chosenClientLabel.Text =
                $"Обрано: {chosenClient.FullName}, ID {chosenClient.Id} | " +
                (string.IsNullOrWhiteSpace(chosenClient.Phone) ? "Телефон не вказано" : chosenClient.Phone);

            purchaseBox.Items.Clear();
            purchaseBox.Items.Add("Інший виріб (ввести вручну)");

            foreach (var purchase in repository.GetPurchases(chosenClient.Id))
                purchaseBox.Items.Add(purchase);

            purchaseBox.SelectedIndex = 0;
        }

        private void ResetPurchases()
        {
            purchaseBox.Items.Clear();
            purchaseBox.Items.Add("Інший виріб (ввести вручну)");
            purchaseBox.SelectedIndex = 0;
        }

        private void SelectPurchase()
        {
            if (purchaseBox.SelectedItem is DemoPurchase purchase)
            {
                itemTypeBox.Text = purchase.ItemType;
                materialBox.Text = purchase.Material;
                finenessBox.Text = purchase.Fineness;

                itemTypeBox.Enabled = false;
                materialBox.Enabled = false;
            }
            else
            {
                itemTypeBox.Enabled = true;
                materialBox.Enabled = true;

                itemTypeBox.Text = "";
                materialBox.Text = "";
                finenessBox.Clear();
            }
        }

        private void AddClient()
        {
            using var form = new AddCustomerForm();

            if (form.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                var customer = repository.AddCustomer(
                    form.FullNameValue,
                    form.PhoneValue,
                    form.EmailValue);

                resetting = true;
                clientSearch.Text = customer.Id.ToString();
                resetting = false;

                LoadClients(customer.Id);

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

        private void EditClientPhone()
        {
            if (chosenClient == null || savedOrder != null)
            {
                ShowWarning("Спочатку оберіть клієнта для редагування телефону.");
                return;
            }

            var customer = chosenClient;
            using var dialog = new Form
            {
                Text = "Телефон клієнта",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(420, 160),
                MaximizeBox = false,
                MinimizeBox = false,
                Font = new Font("Segoe UI", 10F),
                BackColor = background
            };
            var label = new Label { Text = customer.FullName, Location = new Point(20, 15), Size = new Size(380, 28) };
            var input = new TextBox { Text = customer.Phone, PlaceholderText = "+380 67 123 45 67", Location = new Point(20, 50), Width = 380 };
            var save = new Button { Text = "Зберегти", Location = new Point(160, 105), Size = new Size(115, 34) };
            var cancel = new Button { Text = "Скасувати", Location = new Point(285, 105), Size = new Size(115, 34), DialogResult = DialogResult.Cancel };
            save.Click += (sender, args) =>
            {
                try
                {
                    customer.Phone = repository.UpdateCustomerPhone(customer.Id, input.Text);
                    dialog.DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(dialog, ex.Message, "Перевірка даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    input.Focus();
                }
            };
            dialog.Controls.AddRange(new Control[] { label, input, save, cancel });
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            int index = clientList.SelectedIndex;
            resetting = true;
            try
            {
                if (index >= 0)
                {
                    clientList.Items[index] = customer;
                    clientList.SelectedIndex = index;
                }
                chosenClient = customer;
                chosenClientLabel.Text = $"Обрано: {customer.FullName}, ID {customer.Id} | {customer.Phone}";
            }
            finally { resetting = false; }
            LoadOrders();
            if (printOrder?.ClientId == customer.Id) printOrder.ClientPhone = customer.Phone;
        }

        private void SaveOrder()
        {
            if (savedOrder != null)
                return;

            if (chosenClient == null)
            {
                ShowWarning("Спочатку оберіть клієнта.");
                return;
            }

            string itemType = itemTypeBox.Text.Trim();
            string material = materialBox.Text.Trim();
            string fineness = finenessBox.Text.Trim();
            string workType = workTypeBox.Text.Trim();
            string problem = problemBox.Text.Trim();

            if (itemType.Length == 0 || material.Length == 0)
            {
                ShowWarning("Вкажіть тип і матеріал виробу.");
                return;
            }

            if (fineness.Length > 0 &&
                (fineness.Length != 3 ||
                 !fineness.All(char.IsDigit)))
            {
                ShowWarning("Проба повинна містити три цифри.");
                return;
            }

            if (workType.Length == 0 || problem.Length == 0)
            {
                ShowWarning("Вкажіть тип роботи та опис несправності.");
                return;
            }

            string amountText = amountBox.Text
                .Trim()
                .Replace(" ", "")
                .Replace(",", ".");

            bool validAmount = decimal.TryParse(
                amountText,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal amount);

            if (!validAmount ||
                amount <= 0 ||
                amount > 99999999m ||
                decimal.Round(amount, 2) != amount)
            {
                ShowWarning(
                    "Введіть коректну суму ремонту, до двох знаків після коми.");
                return;
            }

            if (readyDate.Value.Date < receivedDate.Value.Date)
            {
                ShowWarning(
                    "Дата готовності не може бути раніше дати прийняття.");
                return;
            }

            if (!agreedCheck.Checked)
            {
                ShowWarning(
                    "Підтвердіть погодження вартості з клієнтом.");
                return;
            }

            if (!paidCheck.Checked)
            {
                ShowWarning(
                    "Спочатку необхідно підтвердити отримання оплати.");
                return;
            }

            var order = new RepairOrderRecord
            {
                ClientId = chosenClient.Id,

                PurchaseId =
                    purchaseBox.SelectedItem is DemoPurchase purchase
                        ? purchase.Id
                        : null,

                PurchaseSource = (purchaseBox.SelectedItem as DemoPurchase)?.Source ?? "",
                JewelryName = (purchaseBox.SelectedItem as DemoPurchase)?.JewelryName ?? "",
                ItemType = itemType,
                Material = material,
                Fineness = fineness,

                WorkType = workType,
                ProblemDescription = problem,
                Notes = notesBox.Text.Trim(),

                Amount = amount,

                ReceivedAt = receivedDate.Value.Date,
                EstimatedReadyAt = readyDate.Value.Date,
                PaidAt = DateTime.Now
            };

            try
            {
                savedOrder = repository.SaveRepairOrder(order);
                printOrder = savedOrder;

                orderLabel.Text =
                    $"Заявка {savedOrder.OrderNumber} | " +
                    "Статус: Прийнято | Оплата: Оплачено";

                LockFields(true);

                saveButton.Enabled = false;
                printPickupButton.Enabled = printOrder?.EstimatedReadyAt != DateTime.MinValue && printOrder != null;
                printPaymentButton.Enabled = printOrder?.PaymentStatus == "Оплачено" && printOrder.PaidAt != DateTime.MinValue;

                LoadOrders();

                MessageBox.Show(
                    $"Заявку {savedOrder.OrderNumber} збережено.\n" +
                    "Тепер можна роздрукувати документи.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося зберегти заявку:\n" + ex.Message,
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadOrders()
        {
            ordersGrid.Rows.Clear();

            foreach (var order in repository.GetRepairOrders())
            {
                int index = ordersGrid.Rows.Add(
                    order.OrderNumber,
                    order.ClientName,
                    order.ItemType,
                    order.Amount.ToString("N2") + " грн",
                    order.Status);

                ordersGrid.Rows[index].Tag = order;
            }

            ordersGrid.ClearSelection();
        }

        private void PrintOrder(bool payment)
        {
            if (printOrder == null)
            {
                ShowWarning("Спочатку збережіть або оберіть заявку.");
                return;
            }

            try
            {
                if (payment)
                {
                    if (printOrder.PaymentStatus != "Оплачено" || printOrder.PaidAt == DateTime.MinValue)
                    { ShowWarning("Оплату не підтверджено."); return; }
                    RepairDocumentPrinter.PrintPayment(printOrder);
                }
                else
                {
                    if (printOrder.EstimatedReadyAt == DateTime.MinValue)
                    { ShowWarning("Для старої заявки не вказано дату готовності."); return; }
                    RepairDocumentPrinter.PrintPickup(printOrder);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка друку:\n" + ex.Message,
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LockFields(bool locked)
        {
            foreach (Control control in new Control[]
            {
                clientSearch, clientList, addClientButton, editPhoneButton,
                purchaseBox, itemTypeBox, materialBox, finenessBox,
                workTypeBox, amountBox, problemBox, notesBox,
                receivedDate, readyDate, agreedCheck, paidCheck
            })
            {
                control.Enabled = !locked;
            }
        }

        private void ResetForm()
        {
            resetting = true;

            savedOrder = null;
            printOrder = null;
            chosenClient = null;

            LockFields(false);

            clientSearch.Clear();
            clientList.ClearSelected();
            chosenClientLabel.Text = "Клієнта не обрано";

            ResetPurchases();

            itemTypeBox.Text = "";
            materialBox.Text = "";
            finenessBox.Clear();

            workTypeBox.SelectedIndex = -1;
            amountBox.Clear();
            problemBox.Clear();
            notesBox.Clear();

            receivedDate.Value = DateTime.Today;
            readyDate.Value = DateTime.Today.AddDays(7);

            agreedCheck.Checked = false;
            paidCheck.Checked = false;

            saveButton.Enabled = true;
            printPickupButton.Enabled = false;
            printPaymentButton.Enabled = false;

            orderLabel.Text =
                "Нова заявка | Вартість ремонту вже погоджена з майстром";

            ordersGrid.ClearSelection();

            resetting = false;

            LoadClients();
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

        private static void ConfigureCombo(
            ComboBox combo,
            string[] values)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDown;
            combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            combo.AutoCompleteSource = AutoCompleteSource.ListItems;

            combo.Items.AddRange(values);
        }

        private static void ConfigureDate(
            DateTimePicker picker,
            DateTime value)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dd.MM.yyyy";
            picker.Value = value;
        }

        private void ConfigureButton(
            Button button,
            string text,
            bool primary)
        {
            button.Text = text;
            button.Size = new Size(160, 38);

            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;

            button.BackColor = primary ? accent : Color.White;
            button.ForeColor = primary ? Color.White : textColor;

            button.Font = new Font(
                "Segoe UI", 9F,
                primary ? FontStyle.Bold : FontStyle.Regular);

            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(0, 0, 10, 0);
        }

        private static TableLayoutPanel MakeColumns(int count)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = count,
                RowCount = 1,
                Margin = new Padding(0)
            };

            for (int i = 0; i < count; i++)
            {
                panel.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100f / count));
            }

            return panel;
        }

        private Control MakeField(string caption, Control input)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 12, 5)
            };

            panel.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 23));

            panel.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            panel.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                ForeColor = textColor
            }, 0, 0);

            input.Dock = DockStyle.Fill;
            panel.Controls.Add(input, 0, 1);

            return panel;
        }

        private TableLayoutPanel AddCard(
            TableLayoutPanel parent,
            int row,
            int rows)
        {
            var wrapper = CreatePanel(Color.White, 12);
            wrapper.Dock = DockStyle.Fill;
            wrapper.Margin = new Padding(0, 0, 0, 12);

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = rows,
                Padding = new Padding(16),
                Margin = new Padding(0),
                BackColor = Color.White
            };

            wrapper.Controls.Add(card);
            parent.Controls.Add(wrapper, 0, row);
            return card;
        }

        private Label SectionTitle(string title)
        {
            return new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            };
        }

        private static void ShowWarning(string text)
        {
            MessageBox.Show(
                text,
                "Перевірка даних",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    // One checkout only: cancelling never creates an order.
    public sealed class PaymentCustomerForm : Form
    {
        private readonly AdminRepository repository = new();
        private readonly RadioButton guest = new()
        {
            Text = "Разовий покупець",
            AutoSize = true,
            Checked = true
        };
        private readonly RadioButton regular = new()
        {
            Text = "Постійний клієнт",
            AutoSize = true
        };
        private readonly TextBox search = new()
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "ПІБ або номер телефону"
        };
        private readonly ListBox results = new()
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            HorizontalScrollbar = true
        };
        private readonly Label info = new()
        {
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Button add = new()
        {
            Text = "+ Додати клієнта",
            AutoSize = true
        };
        private readonly Button phone = new()
        {
            Text = "Змінити телефон",
            AutoSize = true
        };
        private readonly Button confirm = new()
        {
            Text = "Підтвердити оплату",
            AutoSize = true
        };
        private List<DemoCustomer> customers;
        public DemoCustomer? SelectedCustomer { get; private set; }

        public PaymentCustomerForm(int total, string method)
        {
            Text = "JewelryStore — Оформлення оплати";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(680, 460);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.FromArgb(244, 245, 247);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                ColumnCount = 1,
                RowCount = 7
            };
            foreach (int h in new[]
            {
                48,
                40,
                40
            })
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (int h in new[]
            {
                34,
                46,
                52
            })
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            Controls.Add(root);
            root.Controls.Add(new Label
            {
                Text = $"До сплати: {total:N0} грн  |  {method}",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 112, 225)
            }, 0, 0);
            var modes = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill
            };
            modes.Controls.AddRange([guest, regular]);
            root.Controls.Add(modes, 0, 1);
            root.Controls.Add(search, 0, 2);
            root.Controls.Add(results, 0, 3);
            root.Controls.Add(info, 0, 4);
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill
            };
            actions.Controls.AddRange([add, phone]);
            root.Controls.Add(actions, 0, 5);
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };
            var cancel = new Button
            {
                Text = "Скасувати",
                AutoSize = true,
                DialogResult = DialogResult.Cancel
            };
            confirm.BackColor = Color.FromArgb(48, 112, 225);
            confirm.ForeColor = Color.White;
            confirm.FlatStyle = FlatStyle.Flat;
            confirm.FlatAppearance.BorderSize = 0;
            foreach (Button button in new[]
            {
                add,
                phone,
                cancel,
                confirm
            })
            {
                button.Height = 36;
                button.Cursor = Cursors.Hand;
            }
            footer.Controls.AddRange([confirm, cancel]);
            root.Controls.Add(footer, 0, 6);
            CancelButton = cancel;
            // No default accept action: Enter in the search must not charge the customer.
            results.Format += (s, e) =>
            {
                if (e.ListItem is DemoCustomer c)
                    e.Value = $"{c.FullName} | {(string.IsNullOrWhiteSpace(c.Phone) ? "Телефон не вказано" : c.Phone)} | {c.Email} | ID {c.Id}";
            };
            results.FormattingEnabled = true;
            customers = repository.GetCustomers();
            regular.CheckedChanged += (s, e) =>
            {
                RefreshResults();
                UpdateState();
                if (regular.Checked)
                    search.Focus();
            };
            search.TextChanged += (s, e) => RefreshResults();
            results.SelectedIndexChanged += (s, e) => UpdateState();
            add.Click += (s, e) => AddCustomer();
            phone.Click += (s, e) => EditPhone();
            confirm.Click += (s, e) =>
            {
                if (regular.Checked && results.SelectedItem is not DemoCustomer)
                    return;
                SelectedCustomer = regular.Checked ? results.SelectedItem as DemoCustomer : null;
                DialogResult = DialogResult.OK;
            };
            RefreshResults();
            UpdateState();
        }

        private void RefreshResults(int? selectId = null)
        {
            string query = search.Text.Trim();
            string digits = AdminRepository.NormalizePhone(query);
            bool phoneQuery = digits.Length > 0 && query.All(c => char.IsDigit(c) || char.IsWhiteSpace(c) || "+()-".Contains(c));
            results.BeginUpdate();
            try
            {
                results.Items.Clear();
                if (regular.Checked)
                    foreach (var c in customers.Where(c => query.Length == 0 || c.FullName.Contains(query, StringComparison.CurrentCultureIgnoreCase) || (phoneQuery && AdminRepository.NormalizePhone(c.Phone).Contains(digits))))
                        results.Items.Add(c);
                results.ClearSelected();
                if (selectId.HasValue)
                    for (int i = 0; i < results.Items.Count; i++)
                        if (results.Items[i] is DemoCustomer c && c.Id == selectId.Value)
                        {
                            results.SelectedIndex = i;
                            break;
                        }
            }
            finally
            {
                results.EndUpdate();
            }
            UpdateState();
        }

        private void UpdateState()
        {
            bool active = regular.Checked;
            var c = results.SelectedItem as DemoCustomer;
            search.Enabled = results.Enabled = add.Enabled = active;
            phone.Enabled = active && c != null;
            confirm.Enabled = !active || c != null;
            if (!active)
                info.Text = "Покупка без прив'язки до клієнта.";
            else if (c == null)
                info.Text = "Оберіть клієнта. За однакових ПІБ уточніть особу.";
            else
                info.Text = $"Обрано: {c.FullName} | {c.Phone}";
        }

        private void AddCustomer()
        {
            using var form = new AddCustomerForm();
            if (form.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                var c = repository.AddCustomer(form.FullNameValue, form.PhoneValue, form.EmailValue);
                customers = repository.GetCustomers();
                search.Clear();
                RefreshResults(c.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void EditPhone()
        {
            if (results.SelectedItem is not DemoCustomer c)
                return;
            using var dialog = new Form
            {
                Text = "Телефон клієнта",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(420, 160),
                Font = Font
            };
            var label = new Label
            {
                Text = c.FullName,
                Location = new Point(20, 15),
                Size = new Size(380, 28)
            };
            var input = new TextBox
            {
                Text = c.Phone,
                PlaceholderText = "+380 67 123 45 67",
                Location = new Point(20, 50),
                Width = 380
            };
            var save = new Button
            {
                Text = "Зберегти",
                Location = new Point(155, 105),
                Size = new Size(120, 34)
            };
            var cancel = new Button
            {
                Text = "Скасувати",
                Location = new Point(280, 105),
                Size = new Size(120, 34),
                DialogResult = DialogResult.Cancel
            };
            save.Click += (s, e) =>
            {
                try
                {
                    c.Phone = repository.UpdateCustomerPhone(c.Id, input.Text);
                    dialog.DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(dialog, ex.Message, "Перевірка даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            dialog.Controls.AddRange([label, input, save, cancel]);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                search.Clear();
                RefreshResults(c.Id);
            }
        }

        private void ShowError(Exception ex) => MessageBox.Show(this, ex.Message, "Перевірка даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}


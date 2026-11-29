
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;

namespace JewelryStore
{
    public partial class AddCustomerForm : Form
    {
        private readonly Color background = Color.FromArgb(244, 245, 247);
        private readonly Color accent = Color.FromArgb(48, 112, 225);
        private readonly Color textColor = Color.FromArgb(45, 47, 53);
        private readonly Color inputColor = Color.FromArgb(247, 248, 250);

        private readonly TextBox nameBox = new();
        private readonly TextBox phoneBox = new();
        private readonly TextBox emailBox = new();

        private readonly Label errorLabel = new();

        private readonly HashSet<string> existingPhones;

        public string CustomerFullName { get; private set; } = "";
        public string CustomerPhone { get; private set; } = "";
        public string CustomerEmail { get; private set; } = "";

        public DateTime CustomerRegistrationDate { get; private set; }

        public AddCustomerForm(IEnumerable<string> phones)
        {
            InitializeComponent();

            existingPhones = new HashSet<string>(
                phones.Select(NormalizePhone),
                StringComparer.Ordinal);

            Text = "JewelryStore - Додати клієнта";
            StartPosition = FormStartPosition.CenterParent;

            Size = new Size(680, 540);
            MinimumSize = new Size(620, 520);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            BuildInterface();
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(24),
                BackColor = background
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 85));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 65));

            Controls.Add(root);

            BuildHeader(root);
            BuildCustomerFields(root);
            BuildButtons(root);
        }

        private void BuildHeader(TableLayoutPanel root)
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                BackColor = background
            };

            header.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 42));

            header.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 30));

            root.Controls.Add(header, 0, 0);

            var title = new Label
            {
                Text = "Додати нового клієнта",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = textColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            header.Controls.Add(title, 0, 0);

            var subtitle = new Label
            {
                Text = "Заповніть основну інформацію про покупця",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft
            };

            header.Controls.Add(subtitle, 0, 1);
        }

        private void BuildCustomerFields(TableLayoutPanel root)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22),
                Margin = new Padding(0)
            };

            ApplyRoundedCorners(card, 12);
            root.Controls.Add(card, 0, 1);

            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            card.Controls.Add(fields);

            var sectionTitle = new Label
            {
                Text = "Основна інформація",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = textColor
            };

            fields.Controls.Add(sectionTitle, 0, 0);

            AddLabel(fields, "ПІБ клієнта *", 1);
            AddInput(fields, nameBox, 2, "Введіть ім'я та прізвище...");

            AddLabel(fields, "Номер телефону *", 3);
            AddInput(fields, phoneBox, 4, "+380 67 123 45 67");

            AddLabel(fields, "Електронна пошта", 5);
            AddInput(fields, emailBox, 6, "example@email.com");

            var infoPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            fields.Controls.Add(infoPanel, 0, 7);

            var dateLabel = new Label
            {
                Text = $"Дата реєстрації: {DateTime.Today:dd.MM.yyyy}",
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 9F)
            };

            infoPanel.Controls.Add(dateLabel);

            errorLabel.Dock = DockStyle.Fill;
            errorLabel.ForeColor = Color.FromArgb(200, 55, 55);
            errorLabel.Font = new Font("Segoe UI", 9F);
            errorLabel.TextAlign = ContentAlignment.BottomLeft;

            infoPanel.Controls.Add(errorLabel);
            errorLabel.BringToFront();
            dateLabel.BringToFront();
        }

        private void AddLabel(
            TableLayoutPanel parent,
            string caption,
            int row)
        {
            var label = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F),
                TextAlign = ContentAlignment.MiddleLeft
            };

            parent.Controls.Add(label, 0, row);
        }

        private void AddInput(
            TableLayoutPanel parent,
            TextBox textBox,
            int row,
            string placeholder)
        {
            var inputPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = inputColor,
                Padding = new Padding(12, 9, 12, 5),
                Margin = new Padding(0, 0, 0, 4)
            };

            textBox.Dock = DockStyle.Fill;
            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = inputColor;
            textBox.ForeColor = textColor;
            textBox.Font = new Font("Segoe UI", 10F);
            textBox.PlaceholderText = placeholder;

            textBox.TextChanged += (s, e) =>
            {
                errorLabel.Text = "";
            };

            inputPanel.Controls.Add(textBox);
            parent.Controls.Add(inputPanel, 0, row);
        }

        private void BuildButtons(TableLayoutPanel root)
        {
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = background,
                Padding = new Padding(0, 14, 0, 0),
                Margin = new Padding(0)
            };

            root.Controls.Add(buttons, 0, 2);

            var saveButton = new Button
            {
                Text = "Зберегти клієнта",
                Size = new Size(170, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(10, 0, 0, 0)
            };

            saveButton.FlatAppearance.BorderSize = 0;

            saveButton.Click += SaveCustomer;

            buttons.Controls.Add(saveButton);

            var cancelButton = new Button
            {
                Text = "Скасувати",
                Size = new Size(125, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };

            cancelButton.FlatAppearance.BorderColor =
                Color.FromArgb(190, 194, 200);

            buttons.Controls.Add(cancelButton);

            AcceptButton = saveButton;
            CancelButton = cancelButton;
        }

        private void SaveCustomer(object? sender, EventArgs e)
        {
            string fullName = string.Join(
                " ",
                nameBox.Text.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries));

            string phone = phoneBox.Text.Trim();
            string email = emailBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ShowError("Введіть ПІБ клієнта.", nameBox);
                return;
            }

            if (fullName.Split(' ').Length < 2)
            {
                ShowError(
                    "Вкажіть ім'я та прізвище клієнта.",
                    nameBox);

                return;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowError("Введіть номер телефону.", phoneBox);
                return;
            }

            bool validCharacters = phone.All(c =>
                char.IsDigit(c) ||
                char.IsWhiteSpace(c) ||
                "+()-".Contains(c));

            string normalizedPhone = NormalizePhone(phone);

            if (!validCharacters ||
                normalizedPhone.Length < 9 ||
                normalizedPhone.Length > 15)
            {
                ShowError(
                    "Перевірте правильність номера телефону.",
                    phoneBox);

                return;
            }

            if (existingPhones.Contains(normalizedPhone))
            {
                ShowError(
                    "Клієнт із таким номером телефону вже існує.",
                    phoneBox);

                return;
            }

            if (email.Length > 0)
            {
                if (!MailAddress.TryCreate(email, out var address) ||
                    !string.Equals(
                        address.Address,
                        email,
                        StringComparison.OrdinalIgnoreCase) ||
                    !address.Host.Contains('.'))
                {
                    ShowError(
                        "Введіть коректну адресу електронної пошти.",
                        emailBox);

                    return;
                }
            }

            CustomerFullName = fullName;
            CustomerPhone = phone;
            CustomerEmail = email;
            CustomerRegistrationDate = DateTime.Today;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void ShowError(string message, TextBox field)
        {
            errorLabel.Text = message;
            field.Focus();
        }

        private static string NormalizePhone(string phone)
        {
            string digits = new string(
                phone.Where(char.IsDigit).ToArray());

            if (digits.Length == 10 && digits.StartsWith("0"))
                return "38" + digits;

            if (digits.Length == 11 && digits.StartsWith("80"))
                return "3" + digits;

            return digits;
        }

        private static void ApplyRoundedCorners(
            Panel panel,
            int radius)
        {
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
        }
    }
}

using System;
using System.Drawing;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;

namespace JewelryStore
{
    public partial class AddCustomerForm : Form
    {
        private readonly TextBox fullNameInput = new();
        private readonly TextBox phoneInput = new();
        private readonly TextBox emailInput = new();
        private readonly Label errorLabel = new();

        private readonly Color accent =
            Color.FromArgb(48, 112, 225);

        public string FullNameValue { get; private set; } = "";
        public string PhoneValue { get; private set; } = "";
        public string EmailValue { get; private set; } = "";

        public AddCustomerForm()
        {
            Text = "JewelryStore - Додати клієнта";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(620, 480);

            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            BackColor = Color.FromArgb(244, 245, 247);
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(22),
                BackColor = BackColor
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 75));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 60));

            Controls.Add(root);

            var header = new Label
            {
                Text = "Новий клієнт\nЗаповніть контактні дані покупця",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 47, 53)
            };

            root.Controls.Add(header, 0, 0);

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                Padding = new Padding(20, 14, 20, 12),
                BackColor = Color.White
            };

            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            root.Controls.Add(card, 0, 1);

            card.Controls.Add(MakeLabel("ПІБ клієнта *"), 0, 0);
            card.Controls.Add(MakeInput(fullNameInput,
                "Ім'я та прізвище"), 0, 1);

            card.Controls.Add(MakeLabel("Номер телефону *"), 0, 2);
            card.Controls.Add(MakeInput(phoneInput,
                "+380 67 123 45 67"), 0, 3);

            card.Controls.Add(MakeLabel("Email"), 0, 4);
            card.Controls.Add(MakeInput(emailInput,
                "example@email.com"), 0, 5);

            errorLabel.Dock = DockStyle.Fill;
            errorLabel.ForeColor = Color.Firebrick;
            errorLabel.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(errorLabel, 0, 6);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 0)
            };

            root.Controls.Add(footer, 0, 2);

            var saveButton = new Button
            {
                Text = "Зберегти клієнта",
                Size = new Size(175, 37),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            saveButton.FlatAppearance.BorderSize = 0;
            saveButton.Click += SaveCustomer;

            var cancelButton = new Button
            {
                Text = "Скасувати",
                Size = new Size(120, 37),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };

            footer.Controls.Add(saveButton);
            footer.Controls.Add(cancelButton);

            AcceptButton = saveButton;
            CancelButton = cancelButton;
        }

        private static Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(45, 47, 53)
            };
        }

        private static Control MakeInput(
            TextBox box,
            string placeholder)
        {
            box.PlaceholderText = placeholder;
            box.Dock = DockStyle.Fill;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Color.FromArgb(247, 248, 250);
            box.Font = new Font("Segoe UI", 10F);

            return box;
        }

        private void SaveCustomer(object? sender, EventArgs e)
        {
            string fullName = string.Join(
                " ",
                fullNameInput.Text.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries));

            string phone = phoneInput.Text.Trim();
            string email = emailInput.Text.Trim();

            if (fullName.Split(' ').Length < 2)
            {
                ShowError("Введіть ім'я та прізвище.", fullNameInput);
                return;
            }

            if (!phone.All(c =>
                char.IsDigit(c) ||
                char.IsWhiteSpace(c) ||
                "+()-".Contains(c)))
            {
                ShowError("Телефон містить недопустимі символи.", phoneInput);
                return;
            }

            string digits = DemoJewelryRepository.NormalizePhone(phone);

            if (digits.Length < 9 || digits.Length > 15)
            {
                ShowError("Перевірте номер телефону.", phoneInput);
                return;
            }

            if (email.Length > 0 &&
                (!MailAddress.TryCreate(email, out var address) ||
                 !string.Equals(
                     address.Address,
                     email,
                     StringComparison.OrdinalIgnoreCase) ||
                 !address.Host.Contains('.')))
            {
                ShowError("Вкажіть коректний email.", emailInput);
                return;
            }

            FullNameValue = fullName;
            PhoneValue = phone;
            EmailValue = email;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void ShowError(string message, TextBox input)
        {
            errorLabel.Text = message;
            input.Focus();
        }
    }
}

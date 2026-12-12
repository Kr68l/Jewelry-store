using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    // Формуляр "повідомити генеральному менеджеру про відсутність прикраси"
    public class MissingItemForm : Form
    {
        private readonly TextBox nameBox = new();
        private readonly ComboBox typeBox = new();
        private readonly ComboBox materialBox = new();
        private readonly TextBox commentBox = new();

        public MissingItemForm(string? prefillName = null)
        {
            Text = "Повідомлення про відсутність прикраси";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, 420);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new Label
            {
                Text = "Повідомити генеральному менеджеру",
                Location = new Point(20, 16),
                Size = new Size(420, 28),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 112, 225)
            });

            Controls.Add(new Label
            {
                Text = "Вкажіть прикрасу, якої немає в наявності або яку шукає покупець.",
                Location = new Point(20, 48),
                Size = new Size(420, 34),
                ForeColor = Color.Gray
            });

            Controls.Add(Caption("Назва / опис прикраси", 20, 90));

            nameBox.Location = new Point(20, 112);
            nameBox.Size = new Size(420, 27);
            nameBox.Text = prefillName ?? "";
            Controls.Add(nameBox);

            Controls.Add(Caption("Тип прикраси", 20, 150));
            Controls.Add(Caption("Матеріал", 240, 150));

            typeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            typeBox.Location = new Point(20, 172);
            typeBox.Size = new Size(200, 27);
            typeBox.Items.Add("Не вказано");
            typeBox.Items.AddRange(ClientRepository.GetJewelryTypes().ToArray());
            typeBox.SelectedIndex = 0;
            Controls.Add(typeBox);

            materialBox.DropDownStyle = ComboBoxStyle.DropDownList;
            materialBox.Location = new Point(240, 172);
            materialBox.Size = new Size(200, 27);
            materialBox.Items.Add("Не вказано");
            materialBox.Items.AddRange(ClientRepository.GetMaterials().ToArray());
            materialBox.SelectedIndex = 0;
            Controls.Add(materialBox);

            Controls.Add(Caption("Коментар", 20, 212));

            commentBox.Location = new Point(20, 234);
            commentBox.Size = new Size(420, 100);
            commentBox.Multiline = true;
            commentBox.ScrollBars = ScrollBars.Vertical;
            Controls.Add(commentBox);

            var send = new Button
            {
                Text = "Надіслати",
                Location = new Point(240, 360),
                Size = new Size(120, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(48, 112, 225),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            send.FlatAppearance.BorderSize = 0;
            send.Click += Send;
            Controls.Add(send);

            var cancel = new Button
            {
                Text = "Скасувати",
                Location = new Point(370, 360),
                Size = new Size(70, 36),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };

            Controls.Add(cancel);

            CancelButton = cancel;
        }

        private static Label Caption(string text, int x, int y) => new()
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(45, 47, 53)
        };

        private void Send(object? sender, EventArgs e)
        {
            string name = nameBox.Text.Trim();

            if (name.Length == 0)
            {
                MessageBox.Show("Вкажіть назву або опис прикраси.", "JewelryStore",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                nameBox.Focus();
                return;
            }

            try
            {
                JewelryRepository.AddMissingRequest(
                    name,
                    typeBox.SelectedIndex > 0 ? typeBox.Text : "",
                    materialBox.SelectedIndex > 0 ? materialBox.Text : "",
                    commentBox.Text.Trim());

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося зберегти заявку:\n" + ex.Message, "Помилка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
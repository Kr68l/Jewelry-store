using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    public class JewelryDetailsForm : Form
    {
        private readonly ComboBox? sizeCombo;
        private readonly List<double> sizes = new();

        public double? SelectedRingSize =>
            sizeCombo != null && sizeCombo.SelectedIndex >= 0 && sizeCombo.SelectedIndex < sizes.Count
                ? sizes[sizeCombo.SelectedIndex]
                : null;

        public JewelryDetailsForm(
            JewelryItem item,
            IEnumerable<double>? availableRingSizes = null)
        {
            bool available = item.InStock;
            bool isRing = item.TypeName == "Каблучки";

            Text = item.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(880, 565);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new PictureBox
            {
                Location = new Point(0, 0),
                Size = new Size(450, 565),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Image = ImageProvider.Get(item, 450, 565, !available)
            });

            Color textColor = Color.FromArgb(45, 47, 53);

            Controls.Add(new Label
            {
                Text = item.Name,
                Location = new Point(474, 18),
                Size = new Size(382, 52),
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = textColor
            });

            string stone = !string.IsNullOrWhiteSpace(item.Stone)
                ? item.Stone
                : "—";

            string details =
                $"Артикул: {item.Article}\n" +
                $"Тип: {item.TypeName}\n" +
                $"Матеріал: {item.MaterialName}\n" +
                $"Вага: {item.Weight:0.0} г\n" +
                $"Вставка: {stone}";

            if (isRing)
            {
                sizes = (availableRingSizes ?? JewelryRepository.GetAvailableRingSizes(item))
                    .Where(x => x > 0)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                string sizesText = sizes.Count > 0
                    ? string.Join(", ", sizes.Select(CartLine.FormatSize))
                    : "Немає в наявності";

                details += $"\nРозміри в наявності: {sizesText}";
            }

            Controls.Add(new Label
            {
                Text = details,
                Location = new Point(474, 76),
                Size = new Size(382, 165),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = textColor
            });

            // Выбор размера для покупки (только если это кольцо и есть размеры)
            if (isRing && available && sizes.Count > 0)
            {
                Controls.Add(new Label
                {
                    Text = "Оберіть розмір:",
                    Location = new Point(474, 248),
                    Size = new Size(125, 26),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = textColor
                });

                sizeCombo = new ComboBox
                {
                    Location = new Point(605, 247),
                    Width = 120,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9.5F)
                };

                foreach (double s in sizes)
                    sizeCombo.Items.Add(CartLine.FormatSize(s));

                sizeCombo.SelectedIndex = 0;
                Controls.Add(sizeCombo);
            }

            Controls.Add(new Label
            {
                Text = "Опис",
                Location = new Point(474, 286),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = textColor
            });

            Controls.Add(new Label
            {
                Text = item.Description,
                Location = new Point(474, 310),
                Size = new Size(382, 82),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(110, 113, 122)
            });

            Controls.Add(new Label
            {
                Text = $"{item.Price:N0} грн",
                Location = new Point(474, 405),
                Size = new Size(220, 34),
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 112, 225)
            });

            bool canBuy = available && (!isRing || sizes.Count > 0);

            Controls.Add(new Label
            {
                Text = canBuy
                    ? $"В наявності: {item.Stock} шт."
                    : "Немає в наявності",
                Location = new Point(474, 444),
                Size = new Size(382, 24),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = canBuy
                    ? Color.FromArgb(40, 140, 70)
                    : Color.FromArgb(200, 55, 55)
            });

            var primary = new Button
            {
                Text = canBuy
                    ? "Додати до кошика"
                    : "Повідомити менеджеру",
                Location = new Point(474, 488),
                Size = new Size(225, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = canBuy
                    ? Color.FromArgb(48, 112, 225)
                    : Color.FromArgb(214, 120, 40),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                DialogResult = DialogResult.Yes,
                Cursor = Cursors.Hand
            };

            primary.FlatAppearance.BorderSize = 0;
            Controls.Add(primary);

            var close = new Button
            {
                Text = "Закрити",
                Location = new Point(711, 488),
                Size = new Size(145, 40),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };

            Controls.Add(close);

            CancelButton = close;
        }
    }
}
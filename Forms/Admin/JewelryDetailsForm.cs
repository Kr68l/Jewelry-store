using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    // Детальная карточка украшения. DialogResult.Yes = нажата главная кнопка
    // ("Додати до кошика" или "Повідомити менеджеру", если товара нет).
    public class JewelryDetailsForm : Form
    {
        public JewelryDetailsForm(JewelryItem item)
        {
            bool available = item.InStock;

            Text = item.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(820, 480);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new PictureBox
            {
                Location = new Point(0, 0),
                Size = new Size(440, 480),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Image = ImageProvider.Get(item, 440, 480, !available)
            });

            Color textColor = Color.FromArgb(45, 47, 53);

            Controls.Add(new Label
            {
                Text = item.Name,
                Location = new Point(468, 24),
                Size = new Size(330, 56),
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = textColor
            });

            string stone = item.Stone.Length > 0 ? item.Stone : "—";

            Controls.Add(new Label
            {
                Text =
                    $"Артикул: {item.Article}\n" +
                    $"Тип: {item.TypeName}\n" +
                    $"Матеріал: {item.MaterialName}\n" +
                    $"Вага: {item.Weight:0.0} г\n" +
                    $"Вставка: {stone}",
                Location = new Point(468, 88),
                Size = new Size(330, 110),
                ForeColor = textColor
            });

            Controls.Add(new Label
            {
                Text = "Опис",
                Location = new Point(468, 204),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = textColor
            });

            Controls.Add(new Label
            {
                Text = item.Description,
                Location = new Point(468, 228),
                Size = new Size(330, 120),
                ForeColor = Color.FromArgb(110, 113, 122)
            });

            Controls.Add(new Label
            {
                Text = $"{item.Price:N0} грн",
                Location = new Point(468, 356),
                Size = new Size(200, 34),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 112, 225)
            });

            Controls.Add(new Label
            {
                Text = available ? $"В наявності: {item.Stock} шт." : "Немає в наявності",
                Location = new Point(468, 394),
                Size = new Size(330, 22),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = available ? Color.FromArgb(40, 140, 70) : Color.FromArgb(200, 55, 55)
            });

            var primary = new Button
            {
                Text = available ? "Додати до кошика" : "Повідомити менеджеру",
                Location = new Point(468, 428),
                Size = new Size(200, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = available ? Color.FromArgb(48, 112, 225) : Color.FromArgb(214, 120, 40),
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
                Location = new Point(678, 428),
                Size = new Size(120, 36),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };

            Controls.Add(close);

            CancelButton = close;
        }
    }
}
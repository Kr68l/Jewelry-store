using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace JewelryStore.Forms.Admin
{
    public class show_jewelry : BaseShellForm
    {
        private const string AllTypes = "Усі типи";
        private const string AllMaterials = "Усі матеріали";

        // Каталог
        private readonly ComboBox typeFilter = new();
        private readonly ComboBox materialFilter = new();
        private readonly ComboBox stockFilter = new();
        private readonly FlowLayoutPanel catalogFlow = new();
        private readonly Label resultLabel = new();

        private TableLayoutPanel catalogBody = null!;
        private Panel cartPanel = null!;

        // Корзина / чек
        private readonly List<CartLine> cart = new();
        private readonly DataGridView cartGrid = new();
        private readonly Label cartTitle = new();
        private readonly Label totalLabel = new();
        private readonly Label cashLabel = new();
        private readonly Label changeLabel = new();
        private readonly NumericUpDown cashGiven = new();
        private readonly RadioButton cashRadio = new();
        private readonly RadioButton cardRadio = new();

        public show_jewelry() : base(selectedMenuIndex: 2)
        {
            Text = "JewelryStore — Ювелірні вироби";

            searchBox.PlaceholderText = "Пошук прикраси...";

            Database.Initialize();

            BuildContent();
            LoadCatalog();

            VisibleChanged += (s, e) =>
            {
                if (Visible)
                    LoadCatalog();
            };
        }

        protected override void OnSearchChanged() => LoadCatalog();

        // =====================================================
        // ПОСТРОЕНИЕ ИНТЕРФЕЙСА
        // =====================================================

        private void BuildContent()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = background,
                Margin = new Padding(0)
            };

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            contentHost.Controls.Add(root);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = background,
                Margin = new Padding(0, 0, 0, 8)
            };

            root.Controls.Add(actions, 0, 0);

            actions.Controls.Add(CreateActionCard(
                "⚠", "Повідомити про відсутність", false,
                () => ShowMissingDialog(null)));

            actions.Controls.Add(CreateActionCard(
                "◇", "Каталог прикрас", true,
                ResetCatalogFilters));

            actions.Controls.Add(CreateActionCard(
                "🛒", "Нова покупка", false,
                () => SetCartVisible(!cartPanel.Visible)));

            catalogBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = background,
                Margin = new Padding(0)
            };

            catalogBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            catalogBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 370));

            root.Controls.Add(catalogBody, 0, 1);

            catalogBody.Controls.Add(BuildCatalogPanel(), 0, 0);

            cartPanel = BuildCartPanel();
            catalogBody.Controls.Add(cartPanel, 1, 0);

            RefreshCart();
        }

        private Panel BuildCatalogPanel()
        {
            var panel = CreatePanel(Color.White, 12);

            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(14);
            panel.Margin = new Padding(0, 0, 12, 0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            panel.Controls.Add(layout);

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            layout.Controls.Add(filterFlow, 0, 0);

            AddFilter(filterFlow, "Тип прикраси:", typeFilter,
                new[] { AllTypes }.Concat(ClientRepository.GetJewelryTypes()).ToArray(), 190);

            AddFilter(filterFlow, "Матеріал:", materialFilter,
                new[] { AllMaterials }.Concat(ClientRepository.GetMaterials()).ToArray(), 190);

            AddFilter(filterFlow, "Наявність:", stockFilter,
                new[] { "Усі", "В наявності", "Немає в наявності" }, 190);

            typeFilter.SelectedIndex = 0;
            materialFilter.SelectedIndex = 0;
            stockFilter.SelectedIndex = 0;

            typeFilter.SelectedIndexChanged += (s, e) => LoadCatalog();
            materialFilter.SelectedIndexChanged += (s, e) => LoadCatalog();
            stockFilter.SelectedIndexChanged += (s, e) => LoadCatalog();

            resultLabel.Dock = DockStyle.Fill;
            resultLabel.TextAlign = ContentAlignment.MiddleLeft;
            resultLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            resultLabel.ForeColor = textColor;

            layout.Controls.Add(resultLabel, 0, 1);

            catalogFlow.Dock = DockStyle.Fill;
            catalogFlow.AutoScroll = true;
            catalogFlow.WrapContents = true;
            catalogFlow.FlowDirection = FlowDirection.LeftToRight;
            catalogFlow.BackColor = Color.White;
            catalogFlow.Margin = new Padding(0);

            layout.Controls.Add(catalogFlow, 0, 2);

            return panel;
        }

        private Panel BuildCartPanel()
        {
            var panel = CreatePanel(Color.White, 12);

            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(14);
            panel.Margin = new Padding(0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

            panel.Controls.Add(layout);

            cartTitle.Dock = DockStyle.Fill;
            cartTitle.TextAlign = ContentAlignment.MiddleLeft;
            cartTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            cartTitle.ForeColor = textColor;

            layout.Controls.Add(cartTitle, 0, 0);

            ConfigureCartGrid();
            cartGrid.Dock = DockStyle.Fill;

            layout.Controls.Add(cartGrid, 0, 1);

            var qty = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            qty.Controls.Add(CreateSmallButton("−", 40, () => ChangeQuantity(-1)));
            qty.Controls.Add(CreateSmallButton("+", 40, () => ChangeQuantity(1)));
            qty.Controls.Add(CreateSmallButton("Видалити", 90, RemoveSelected));
            qty.Controls.Add(CreateSmallButton("Очистити", 90, ClearCart));

            layout.Controls.Add(qty, 0, 2);

            var payment = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            totalLabel.Location = new Point(0, 2);
            totalLabel.Size = new Size(330, 38);
            totalLabel.TextAlign = ContentAlignment.MiddleLeft;
            totalLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            totalLabel.ForeColor = accent;

            payment.Controls.Add(totalLabel);

            cashRadio.Text = "Готівка";
            cashRadio.Checked = true;
            cashRadio.AutoSize = true;
            cashRadio.Location = new Point(0, 48);
            cashRadio.Font = new Font("Segoe UI", 9.5F);

            cardRadio.Text = "Картка";
            cardRadio.AutoSize = true;
            cardRadio.Location = new Point(110, 48);
            cardRadio.Font = new Font("Segoe UI", 9.5F);

            payment.Controls.Add(cashRadio);
            payment.Controls.Add(cardRadio);

            cashLabel.Text = "Отримано від покупця:";
            cashLabel.AutoSize = false;
            cashLabel.Location = new Point(0, 84);
            cashLabel.Size = new Size(158, 26);
            cashLabel.TextAlign = ContentAlignment.MiddleLeft;
            cashLabel.ForeColor = textColor;
            cashLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);

            cashGiven.Location = new Point(162, 82);
            cashGiven.Width = 158;
            cashGiven.Maximum = 10_000_000;
            cashGiven.Increment = 100;
            cashGiven.ThousandsSeparator = true;

            changeLabel.Location = new Point(0, 116);
            changeLabel.Size = new Size(330, 24);
            changeLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            changeLabel.ForeColor = textColor;

            payment.Controls.Add(cashLabel);
            payment.Controls.Add(cashGiven);
            payment.Controls.Add(changeLabel);

            cashRadio.CheckedChanged += (s, e) => UpdateChange();
            cashGiven.ValueChanged += (s, e) => UpdateChange();

            layout.Controls.Add(payment, 0, 3);

            var pay = new Button
            {
                Text = "Оплата",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            pay.FlatAppearance.BorderSize = 0;
            pay.Click += (s, e) => Pay();

            layout.Controls.Add(pay, 0, 4);

            return panel;
        }

        private void ConfigureCartGrid()
        {
            cartGrid.AllowUserToAddRows = false;
            cartGrid.AllowUserToDeleteRows = false;
            cartGrid.AllowUserToResizeRows = false;
            cartGrid.ReadOnly = true;
            cartGrid.RowHeadersVisible = false;
            cartGrid.MultiSelect = false;

            cartGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            cartGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            cartGrid.BackgroundColor = Color.White;
            cartGrid.BorderStyle = BorderStyle.None;
            cartGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            cartGrid.GridColor = Color.FromArgb(235, 237, 241);

            cartGrid.EnableHeadersVisualStyles = false;
            cartGrid.ColumnHeadersHeight = 30;
            cartGrid.RowTemplate.Height = 32;

            cartGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 238, 243);
            cartGrid.ColumnHeadersDefaultCellStyle.ForeColor = textColor;
            cartGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            cartGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            cartGrid.DefaultCellStyle.ForeColor = textColor;
            cartGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 237, 255);
            cartGrid.DefaultCellStyle.SelectionForeColor = textColor;

            var name = new DataGridViewTextBoxColumn { HeaderText = "Назва", FillWeight = 55 };
            var qty = new DataGridViewTextBoxColumn { HeaderText = "К-сть", FillWeight = 15 };
            var sum = new DataGridViewTextBoxColumn { HeaderText = "Сума", FillWeight = 30 };

            cartGrid.Columns.AddRange(name, qty, sum);
        }

        // =====================================================
        // КАТАЛОГ
        // =====================================================

        private void LoadCatalog()
        {
            string? type = typeFilter.SelectedItem as string;
            if (type == AllTypes) type = null;

            string? material = materialFilter.SelectedItem as string;
            if (material == AllMaterials) material = null;

            bool? inStock = stockFilter.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            string query = searchBox.Text.Trim();

            var items = JewelryRepository.GetJewelry(type, material, inStock);

            if (query.Length > 0)
            {
                items = items.Where(i =>
                    i.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    i.Article.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    i.TypeName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    i.MetalText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    i.Stone.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    i.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            catalogFlow.SuspendLayout();

            var old = catalogFlow.Controls.Cast<Control>().ToList();
            catalogFlow.Controls.Clear();
            old.ForEach(c => c.Dispose());

            foreach (var item in items)
                catalogFlow.Controls.Add(CreateJewelryCard(item));

            catalogFlow.ResumeLayout();

            resultLabel.Text = $"Знайдено прикрас: {items.Count}";
        }

        private void ResetCatalogFilters()
        {
            searchBox.Clear();

            typeFilter.SelectedIndex = 0;
            materialFilter.SelectedIndex = 0;
            stockFilter.SelectedIndex = 0;

            LoadCatalog();
        }

        private Panel CreateJewelryCard(JewelryItem item)
        {
            bool available = item.InStock;

            var card = CreatePanel(
                available ? Color.FromArgb(249, 250, 252) : Color.FromArgb(255, 238, 238),
                14);

            card.Size = new Size(250, 400);
            card.Margin = new Padding(0, 0, 14, 14);

            var picture = new PictureBox
            {
                Location = new Point(0, 0),
                Size = new Size(250, 210),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Image = ImageProvider.Get(item, 250, 210, !available),
                Cursor = Cursors.Hand
            };

            picture.Click += (s, e) => ShowDetails(item);

            card.Controls.Add(picture);

            if (!available)
            {
                var badge = new Label
                {
                    Text = "НЕМАЄ В НАЯВНОСТІ",
                    Location = new Point(0, 184),
                    Size = new Size(250, 26),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.FromArgb(200, 55, 55),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
                };

                card.Controls.Add(badge);
                badge.BringToFront();
            }

            card.Controls.Add(new Label
            {
                Text = item.Name,
                Location = new Point(12, 218),
                Size = new Size(226, 24),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = textColor
            });

            card.Controls.Add(new Label
            {
                Text = $"{item.TypeName} · {item.MetalText} · {item.Article}",
                Location = new Point(12, 243),
                Size = new Size(226, 18),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.Gray
            });

            string specs = $"{item.Weight:0.0} г" +
                           (item.Stone.Length > 0 ? $" · {item.Stone}" : "");

            card.Controls.Add(new Label
            {
                Text = specs,
                Location = new Point(12, 262),
                Size = new Size(226, 18),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = textColor
            });

            string description = item.Description.Length > 95
                ? item.Description.Substring(0, 92) + "…"
                : item.Description;

            card.Controls.Add(new Label
            {
                Text = description,
                Location = new Point(12, 284),
                Size = new Size(226, 44),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(110, 113, 122)
            });

            card.Controls.Add(new Label
            {
                Text = Money(item.Price),
                Location = new Point(12, 332),
                Size = new Size(112, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = accent
            });

            card.Controls.Add(new Label
            {
                Text = available ? $"В наявності: {item.Stock} шт." : "Немає в наявності",
                Location = new Point(126, 332),
                Size = new Size(112, 26),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = available ? Color.FromArgb(40, 140, 70) : Color.FromArgb(200, 55, 55)
            });

            var detailsButton = new Button
            {
                Text = "Детальніше",
                Location = new Point(12, 364),
                Size = new Size(104, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textColor,
                Cursor = Cursors.Hand
            };

            detailsButton.FlatAppearance.BorderColor = Color.FromArgb(210, 214, 222);
            detailsButton.Click += (s, e) => ShowDetails(item);

            var actionButton = new Button
            {
                Text = available ? "До кошика" : "Повідомити",
                Location = new Point(124, 364),
                Size = new Size(114, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = available ? accent : Color.FromArgb(214, 120, 40),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            actionButton.FlatAppearance.BorderSize = 0;

            actionButton.Click += (s, e) =>
            {
                if (!available)
                {
                    ShowMissingDialog(item.Name);
                    return;
                }

                // Для колец сначала открываем выбор размера
                if (item.TypeName == "Каблучки")
                    ShowDetails(item);
                else
                    AddToCart(item, null);
            };

            card.Controls.Add(detailsButton);
            card.Controls.Add(actionButton);

            return card;
        }

        private void ShowDetails(JewelryItem item)
        {
            List<double> availableSizes = item.TypeName == "Каблучки"
                ? JewelryRepository.GetAvailableRingSizes(item)
                : new List<double>();

            using var dialog = new JewelryDetailsForm(item, availableSizes);

            if (dialog.ShowDialog(this) != DialogResult.Yes)
                return;

            bool canBuy = item.InStock && (item.TypeName != "Каблучки" || availableSizes.Count > 0);

            if (canBuy)
                AddToCart(item, dialog.SelectedRingSize);
            else
                ShowMissingDialog(item.Name);
        }

        private void ShowMissingDialog(string? name)
        {
            using var dialog = new MissingItemForm(name);

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                MessageBox.Show(
                    "Заявку збережено. Генеральний менеджер побачить її пізніше.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        // =====================================================
        // КОРЗИНА / ЧЕК
        // =====================================================

        private void SetCartVisible(bool visible)
        {
            cartPanel.Visible = visible;
            catalogBody.ColumnStyles[1].Width = visible ? 370 : 0;
        }

        private void AddToCart(JewelryItem item, double? selectedRingSize)
        {
            var line = cart.FirstOrDefault(l =>
                l.Item.Id == item.Id &&
                Nullable.Equals(l.SelectedRingSize, selectedRingSize));

            int totalInCartForItem = cart
                .Where(l => l.Item.Id == item.Id)
                .Sum(l => l.Quantity);

            if (selectedRingSize.HasValue && line != null)
            {
                MessageBox.Show(
                    $"«{item.Name}» (розмір {CartLine.FormatSize(selectedRingSize.Value)}) вже додано до кошика.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (totalInCartForItem >= item.Stock)
            {
                MessageBox.Show(
                    $"«{item.Name}»: більше немає в наявності.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (line == null)
                cart.Add(new CartLine(item, 1, selectedRingSize));
            else
                line.Quantity++;

            SetCartVisible(true);
            RefreshCart(cart.FindIndex(l =>
                l.Item.Id == item.Id &&
                Nullable.Equals(l.SelectedRingSize, selectedRingSize)));
        }

        private void ChangeQuantity(int delta)
        {
            int index = cartGrid.CurrentRow?.Index ?? -1;

            if (index < 0 || index >= cart.Count)
                return;

            var line = cart[index];
            int quantity = line.Quantity + delta;

            if (quantity <= 0)
            {
                cart.RemoveAt(index);
                RefreshCart(Math.Min(index, cart.Count - 1));
                return;
            }

            if (line.SelectedRingSize.HasValue && quantity > 1)
            {
                MessageBox.Show(
                    "Кожен розмір каблучки в наявності в 1 екземплярі. Оберіть інший розмір у каталозі.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            int totalInCartForItem = cart
                .Where(l => l.Item.Id == line.Item.Id)
                .Sum(l => l.Quantity);

            if (delta > 0 && totalInCartForItem >= line.Item.Stock)
            {
                MessageBox.Show(
                    $"«{line.Item.Name}»: у наявності лише {line.Item.Stock} шт.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            line.Quantity = quantity;
            RefreshCart(index);
        }

        private void RemoveSelected()
        {
            int index = cartGrid.CurrentRow?.Index ?? -1;

            if (index < 0 || index >= cart.Count)
                return;

            cart.RemoveAt(index);
            RefreshCart(Math.Min(index, cart.Count - 1));
        }

        private void ClearCart()
        {
            cart.Clear();
            RefreshCart();
        }

        private void RefreshCart(int selectIndex = -1)
        {
            cartGrid.Rows.Clear();

            foreach (var line in cart)
                cartGrid.Rows.Add(line.DisplayName, line.Quantity, Money(line.Total));

            if (selectIndex >= 0 && selectIndex < cartGrid.Rows.Count)
                cartGrid.CurrentCell = cartGrid.Rows[selectIndex].Cells[0];

            int count = cart.Sum(l => l.Quantity);

            cartTitle.Text = count > 0 ? $"Чек / Кошик ({count})" : "Чек / Кошик";
            totalLabel.Text = $"Разом: {Money(cart.Sum(l => l.Total))}";

            UpdateChange();
        }

        private void UpdateChange()
        {
            bool cash = cashRadio.Checked;

            cashLabel.Visible = cash;
            cashGiven.Visible = cash;
            changeLabel.Visible = cash;

            int total = cart.Sum(l => l.Total);
            int given = (int)cashGiven.Value;

            changeLabel.Text = given >= total
                ? $"Решта: {Money(given - total)}"
                : $"Не вистачає: {Money(total - given)}";

            changeLabel.ForeColor = given >= total
                ? Color.FromArgb(40, 140, 70)
                : Color.FromArgb(200, 55, 55);
        }

        private void Pay()
        {
            if (cart.Count == 0)
            {
                MessageBox.Show(
                    "Кошик порожній. Додайте прикраси з каталогу.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            int total = cart.Sum(l => l.Total);
            bool cash = cashRadio.Checked;
            int given = cash ? (int)cashGiven.Value : total;

            if (cash && given < total)
            {
                MessageBox.Show(
                    "Сума, отримана від покупця, менша за суму чека.",
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string method = cash ? "Готівка" : "Картка";

            int orderId;
            DemoCustomer? customer = null;

            try
            {
                using var buyer = new PaymentCustomerForm(total, method);
                if (buyer.ShowDialog(this) != DialogResult.OK)
                    return;

                customer = buyer.SelectedCustomer;
                orderId = JewelryRepository.CreateOrder(cart, method, total, customer?.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося провести оплату:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                LoadCatalog();
                return;
            }

            var lines = cart.ToList();

            var answer = MessageBox.Show(
                $"Оплату проведено. Чек № {orderId:D6}.\n" +
                $"Покупець: {customer?.FullName ?? "Разовий покупець"}\n\nЗберегти чек у PDF?",
                "JewelryStore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (answer == DialogResult.Yes)
                SaveReceipt(orderId, lines, method, total, given);

            cart.Clear();
            cashGiven.Value = 0;

            RefreshCart();
            LoadCatalog();
        }

        private void SaveReceipt(
            int orderId, List<CartLine> lines, string method, int total, int given)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти чек",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"chek_{orderId:D6}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                ReceiptPdf.Create(dialog.FileName, orderId, DateTime.Now, lines, method, total, given);

                Process.Start(new ProcessStartInfo(dialog.FileName)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося створити чек:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static string Money(int value) => $"{value:N0} грн";

        private void AddFilter(
            FlowLayoutPanel parent,
            string caption,
            ComboBox combo,
            string[] options,
            int width)
        {
            var container = new Panel
            {
                Width = width,
                Height = 60,
                Margin = new Padding(0, 0, 10, 0),
                BackColor = Color.White
            };

            container.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 23,
                ForeColor = textColor,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            });

            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Font = new Font("Segoe UI", 9F);
            combo.Width = container.Width - 5;
            combo.Location = new Point(0, 27);

            combo.Items.AddRange(options);

            container.Controls.Add(combo);
            parent.Controls.Add(container);
        }

        private Button CreateSmallButton(string text, int width, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(width, 30),
                Margin = new Padding(0, 0, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textColor,
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderColor = Color.FromArgb(210, 214, 222);
            button.Click += (s, e) => onClick();

            return button;
        }

        private Panel CreateActionCard(string symbol, string caption, bool selected, Action onClick)
        {
            var card = CreatePanel(selected ? accent : Color.White, 12);

            card.Size = new Size(230, 94);
            card.Margin = new Padding(0, 0, 12, 0);

            var icon = new Label
            {
                Text = symbol,
                Dock = DockStyle.Top,
                Height = 51,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Symbol", 22F),
                ForeColor = selected ? Color.White : textColor
            };

            var title = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F),
                ForeColor = selected ? Color.White : textColor
            };

            card.Controls.Add(title);
            card.Controls.Add(icon);

            MakeClickable(card, onClick);

            return card;
        }

        private static void MakeClickable(Control control, Action action)
        {
            control.Cursor = Cursors.Hand;
            control.Click += (s, e) => action();

            foreach (Control child in control.Controls)
                MakeClickable(child, action);
        }
    }
}
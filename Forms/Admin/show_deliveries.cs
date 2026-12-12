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
    // Страница "Постачання": приём и разбор поставки
    public class show_deliveries : BaseShellForm
    {
        private static readonly Color green = Color.FromArgb(40, 140, 70);
        private static readonly Color red = Color.FromArgb(200, 55, 55);
        private static readonly Color orange = Color.FromArgb(214, 120, 40);

        private TableLayoutPanel root = null!;
        private Panel banner = null!;
        private readonly Label bannerLabel = new();

        private readonly ComboBox deliveryCombo = new();
        private readonly Label statusLabel = new();
        private readonly Button receivedButton = new();
        private readonly Button notReceivedButton = new();

        private readonly FlowLayoutPanel cardsFlow = new();
        private readonly Label finishInfo = new();
        private readonly Button finishButton = new();
        private readonly Button actButton = new();

        private List<DeliveryInfo> deliveries = new();
        private DeliveryInfo? current;
        private List<DeliveryLine> lines = new();
        private bool loading;

        // 3 = пункт меню "Постачання"
        public show_deliveries() : base(selectedMenuIndex: 3)
        {
            Text = "JewelryStore — Постачання";

            searchBox.PlaceholderText = "Пошук у поставці...";

            Database.Initialize();

            BuildContent();
            LoadDeliveries();
        }

        // Быстрый поиск по карточкам поставки
        protected override void OnSearchChanged() => RenderCards();

        // =====================================================
        // ИНТЕРФЕЙС
        // =====================================================

        private void BuildContent()
        {
            root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = background,
                Margin = new Padding(0)
            };

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));     // красная плашка
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));   // выбор поставки и кнопки
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // карточки

            contentHost.Controls.Add(root);

            // ---------- Красное уведомление ----------
            banner = CreatePanel(red, 12);

            banner.Dock = DockStyle.Fill;
            banner.Margin = new Padding(0, 0, 0, 12);
            banner.Visible = false;

            bannerLabel.Dock = DockStyle.Fill;
            bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
            bannerLabel.ForeColor = Color.White;
            bannerLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            bannerLabel.Padding = new Padding(18, 0, 0, 0);

            banner.Controls.Add(bannerLabel);

            MakeClickable(banner, SelectPendingDelivery);

            root.Controls.Add(banner, 0, 0);

            // ---------- Выбор поставки и кнопки ----------
            var controls = CreatePanel(Color.White, 12);

            controls.Dock = DockStyle.Fill;
            controls.Margin = new Padding(0, 0, 0, 12);

            controls.Controls.Add(new Label
            {
                Text = "Поставка:",
                Location = new Point(20, 10),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = textColor
            });

            deliveryCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            deliveryCombo.Font = new Font("Segoe UI", 9.5F);
            deliveryCombo.Location = new Point(20, 34);
            deliveryCombo.Width = 340;

            deliveryCombo.SelectedIndexChanged += (s, e) =>
            {
                if (!loading)
                    ShowDelivery();
            };

            controls.Controls.Add(deliveryCombo);

            statusLabel.Location = new Point(20, 66);
            statusLabel.Size = new Size(340, 24);
            statusLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            controls.Controls.Add(statusLabel);

            StyleButton(receivedButton, "✔ Поставку отримано", 180, green, Color.White, green);
            StyleButton(notReceivedButton, "✖ Не отримано", 130, Color.White, red, red);

            var addButton = new Button();
            StyleButton(addButton, "+ Накладна", 110, Color.White, accent, accent);

            receivedButton.Click += (s, e) => ConfirmReceived();
            notReceivedButton.Click += (s, e) => MarkNotReceived();
            addButton.Click += (s, e) => AddDelivery();

            controls.Controls.Add(receivedButton);
            controls.Controls.Add(notReceivedButton);
            controls.Controls.Add(addButton);

            controls.Resize += (s, e) =>
            {
                addButton.Location = new Point(controls.Width - 20 - addButton.Width, 30);

                notReceivedButton.Location =
                    new Point(addButton.Left - 10 - notReceivedButton.Width, 30);

                receivedButton.Location =
                    new Point(notReceivedButton.Left - 10 - receivedButton.Width, 30);
            };

            root.Controls.Add(controls, 0, 1);

            // ---------- Карточки + нижняя панель завершения ----------
            var cardsPanel = CreatePanel(Color.White, 12);

            cardsPanel.Dock = DockStyle.Fill;
            cardsPanel.Padding = new Padding(14);

            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White
            };

            cardsPanel.Controls.Add(scroll);

            var finishPanel = CreatePanel(Color.FromArgb(246, 247, 250), 12);

            finishPanel.Dock = DockStyle.Top;
            finishPanel.Height = 170;
            finishPanel.Margin = new Padding(0, 10, 0, 0);

            finishInfo.Location = new Point(20, 14);
            finishInfo.Size = new Size(800, 66);
            finishInfo.Font = new Font("Segoe UI", 9.5F);
            finishInfo.ForeColor = textColor;

            StyleButton(finishButton,
                "✔ Поставку розібрано — усе викладено на вітрину",
                440, green, Color.White, green);

            finishButton.Location = new Point(20, 98);
            finishButton.Height = 48;
            finishButton.Click += (s, e) => FinishDelivery();

            StyleButton(actButton, "⬇ Зберегти акт у PDF", 220, accent, Color.White, accent);

            actButton.Location = new Point(20, 98);
            actButton.Height = 48;
            actButton.Click += (s, e) => ExportAct();

            finishPanel.Controls.Add(finishInfo);
            finishPanel.Controls.Add(finishButton);
            finishPanel.Controls.Add(actButton);

            finishPanel.Resize += (s, e) =>
                finishInfo.Width = Math.Max(300, finishPanel.Width - 40);

            cardsFlow.Dock = DockStyle.Top;
            cardsFlow.AutoSize = true;
            cardsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            cardsFlow.WrapContents = true;
            cardsFlow.FlowDirection = FlowDirection.LeftToRight;
            cardsFlow.BackColor = Color.White;
            cardsFlow.Margin = new Padding(0);

            // Верхним должно оказаться то, что добавлено последним
            scroll.Controls.Add(finishPanel);
            scroll.Controls.Add(cardsFlow);

            root.Controls.Add(cardsPanel, 0, 2);
        }

        private static void StyleButton(
            Button button, string text, int width, Color back, Color fore, Color border)
        {
            button.Text = text;
            button.Size = new Size(width, 40);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = back;
            button.ForeColor = fore;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.BorderColor = border;
            button.FlatAppearance.BorderSize = 1;
        }

        private static void MakeClickable(Control control, Action action)
        {
            control.Cursor = Cursors.Hand;
            control.Click += (s, e) => action();

            foreach (Control child in control.Controls)
                MakeClickable(child, action);
        }

        // =====================================================
        // ДАННЫЕ
        // =====================================================

        private void LoadDeliveries(int? selectId = null)
        {
            loading = true;

            deliveries = DeliveryRepository.GetDeliveries();

            deliveryCombo.Items.Clear();

            foreach (var d in deliveries)
                deliveryCombo.Items.Add(d.Title);

            int index = selectId.HasValue
                ? deliveries.FindIndex(d => d.Id == selectId.Value)
                : 0;

            if (index < 0)
                index = 0;

            if (deliveries.Count > 0)
                deliveryCombo.SelectedIndex = index;

            loading = false;

            ShowDelivery();
        }

        private void ShowDelivery()
        {
            int index = deliveryCombo.SelectedIndex;

            current = index >= 0 && index < deliveries.Count ? deliveries[index] : null;
            lines = current == null ? new List<DeliveryLine>() : DeliveryRepository.GetLines(current.Id);

            // Для поставки в разборе по умолчанию считаем, что пришло столько, сколько указано
            if (current?.Status == DeliveryStatus.Received)
            {
                foreach (var line in lines)
                    line.Received ??= line.Expected;
            }

            UpdateBanner();
            UpdateHeader();
            RenderCards();
            RefreshDeliveryBadge();
        }

        // =====================================================
        // ШАПКА, ПЛАШКА, КАРТОЧКИ
        // =====================================================

        private void UpdateBanner()
        {
            var pending =
                deliveries.FirstOrDefault(d => d.Status == DeliveryStatus.New) ??
                deliveries.FirstOrDefault(d => d.Status == DeliveryStatus.Received);

            if (pending == null)
            {
                banner.Visible = false;
                root.RowStyles[0].Height = 0;
                return;
            }

            bannerLabel.Text = pending.Status == DeliveryStatus.New
                ? $"●  Нова поставка {pending.DocNumber} від {pending.DateText}: підтвердіть, чи її отримано"
                : $"●  Поставку {pending.DocNumber} отримано: розберіть товари та викладіть їх на вітрину";

            banner.Visible = true;
            root.RowStyles[0].Height = 58;
        }

        private void SelectPendingDelivery()
        {
            var pending =
                deliveries.FirstOrDefault(d => d.Status == DeliveryStatus.New) ??
                deliveries.FirstOrDefault(d => d.Status == DeliveryStatus.Received);

            if (pending == null)
                return;

            int index = deliveries.FindIndex(d => d.Id == pending.Id);

            if (index >= 0)
                deliveryCombo.SelectedIndex = index;
        }

        private void UpdateHeader()
        {
            string status = current?.Status ?? "";

            statusLabel.Text = current == null ? "Поставок поки немає" : $"Статус: {status}";

            statusLabel.ForeColor = status switch
            {
                DeliveryStatus.New => orange,
                DeliveryStatus.Received => accent,
                DeliveryStatus.NotReceived => red,
                DeliveryStatus.Completed => green,
                _ => Color.Gray
            };

            receivedButton.Enabled =
                current != null &&
                (status == DeliveryStatus.New || status == DeliveryStatus.NotReceived);

            notReceivedButton.Enabled = current != null && status == DeliveryStatus.New;
        }

        private static bool Matches(JewelryItem item, string query) =>
            item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            item.Article.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            item.TypeName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            item.MetalText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            item.Stone.Contains(query, StringComparison.OrdinalIgnoreCase);

        private void RenderCards()
        {
            string query = searchBox.Text.Trim();

            var visible = lines
                .Where(l => query.Length == 0 || Matches(l.Item, query))
                .ToList();

            cardsFlow.SuspendLayout();

            var old = cardsFlow.Controls.Cast<Control>().ToList();
            cardsFlow.Controls.Clear();
            old.ForEach(c => c.Dispose());

            if (current == null)
            {
                cardsFlow.Controls.Add(Message(
                    "Поставок поки немає. Натисніть «+ Накладна», щоб додати накладну."));
            }
            else if (visible.Count == 0)
            {
                cardsFlow.Controls.Add(Message("Нічого не знайдено."));
            }
            else
            {
                foreach (var line in visible)
                    cardsFlow.Controls.Add(CreateLineCard(line));
            }

            cardsFlow.ResumeLayout();

            UpdateFinishInfo();
        }

        private static Label Message(string text) => new()
        {
            Text = text,
            Size = new Size(700, 60),
            Font = new Font("Segoe UI", 10F),
            ForeColor = Color.Gray,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private Panel CreateLineCard(DeliveryLine line)
        {
            var item = line.Item;

            string status = current?.Status ?? "";
            bool editable = status == DeliveryStatus.Received;
            bool completed = status == DeliveryStatus.Completed;

            var card = CreatePanel(Color.FromArgb(249, 250, 252), 14);

            card.Size = new Size(290, 490);
            card.Margin = new Padding(0, 0, 14, 14);

            card.Controls.Add(new PictureBox
            {
                Location = new Point(0, 0),
                Size = new Size(290, 200),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Image = ImageProvider.Get(item, 290, 200, false)
            });

            // Плашка состояния поверх фото
            string? badgeText = null;
            Color badgeColor = accent;

            if (completed)
            {
                badgeText = line.Placed ? "ВИКЛАДЕНО НА ВІТРИНУ" : "НЕ ВИКЛАДЕНО";
                badgeColor = line.Placed ? green : orange;
            }
            else if (status == DeliveryStatus.NotReceived)
            {
                badgeText = "НЕ ОТРИМАНО";
                badgeColor = red;
            }
            else if (status == DeliveryStatus.New)
            {
                badgeText = "ОЧІКУЄТЬСЯ";
                badgeColor = orange;
            }

            if (badgeText != null)
            {
                var badge = new Label
                {
                    Text = badgeText,
                    Location = new Point(0, 174),
                    Size = new Size(290, 26),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = badgeColor,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
                };

                card.Controls.Add(badge);
                badge.BringToFront();
            }

            card.Controls.Add(new Label
            {
                Text = item.Name,
                Location = new Point(12, 208),
                Size = new Size(266, 24),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = textColor
            });

            card.Controls.Add(new Label
            {
                Text = $"{item.TypeName} · {item.MetalText} · {item.Article}",
                Location = new Point(12, 234),
                Size = new Size(266, 18),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.Gray
            });

            string description = item.Description.Length > 110
                ? item.Description.Substring(0, 107) + "…"
                : item.Description;

            card.Controls.Add(new Label
            {
                Text = description,
                Location = new Point(12, 256),
                Size = new Size(266, 54),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(110, 113, 122)
            });

            card.Controls.Add(new Panel
            {
                Location = new Point(12, 316),
                Size = new Size(266, 1),
                BackColor = Color.FromArgb(225, 228, 234)
            });

            card.Controls.Add(new Label
            {
                Text = "Очікувалось за накладною:",
                Location = new Point(12, 328),
                Size = new Size(170, 22),
                Font = new Font("Segoe UI", 9F),
                ForeColor = textColor
            });

            card.Controls.Add(new Label
            {
                Text = $"{line.Expected} шт.",
                Location = new Point(180, 324),
                Size = new Size(98, 26),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = textColor
            });

            card.Controls.Add(new Label
            {
                Text = "Фактично прийшло:",
                Location = new Point(12, 364),
                Size = new Size(150, 22),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = textColor
            });

            var input = new NumericUpDown
            {
                Location = new Point(170, 360),
                Width = 108,
                Minimum = 0,
                Maximum = 999,
                Value = Math.Min(999, Math.Max(0, line.Received ?? line.Expected)),
                Enabled = editable,
                Font = new Font("Segoe UI", 10F)
            };

            var placed = new CheckBox
            {
                Text = "Викладено на вітрину",
                Location = new Point(12, 398),
                AutoSize = true,
                Checked = line.Placed,
                Enabled = editable,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            var diff = new Label
            {
                Location = new Point(12, 428),
                Size = new Size(266, 22),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };

            void RefreshDiff()
            {
                int difference = (int)input.Value - line.Expected;

                if (status == DeliveryStatus.New)
                {
                    diff.Text = "Очікує підтвердження отримання";
                    diff.ForeColor = Color.Gray;
                }
                else if (status == DeliveryStatus.NotReceived)
                {
                    diff.Text = "Поставку не отримано";
                    diff.ForeColor = red;
                }
                else if (difference == 0)
                {
                    diff.Text = "✔ Збігається з накладною";
                    diff.ForeColor = green;
                }
                else if (difference < 0)
                {
                    diff.Text = $"▼ Менше за накладну на {-difference} шт.";
                    diff.ForeColor = orange;
                }
                else
                {
                    diff.Text = $"▲ Більше за накладну на {difference} шт.";
                    diff.ForeColor = orange;
                }
            }

            RefreshDiff();

            input.ValueChanged += (s, e) =>
            {
                line.Received = (int)input.Value;
                RefreshDiff();
                UpdateFinishInfo();
            };

            placed.CheckedChanged += (s, e) =>
            {
                line.Placed = placed.Checked;
                UpdateFinishInfo();
            };

            card.Controls.Add(input);
            card.Controls.Add(placed);
            card.Controls.Add(diff);

            card.Controls.Add(new Label
            {
                Text = $"В магазині зараз: {item.Stock} шт.",
                Location = new Point(12, 456),
                Size = new Size(266, 20),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.Gray
            });

            return card;
        }

        // =====================================================
        // НИЖНЯЯ ПАНЕЛЬ (завершение разбора)
        // =====================================================

        private void UpdateFinishInfo()
        {
            string status = current?.Status ?? "";

            int expected = lines.Sum(l => l.Expected);
            int received = lines.Sum(l => l.Received ?? 0);
            int notPlaced = lines.Count(l => (l.Received ?? 0) > 0 && !l.Placed);
            int mismatches = lines.Count(l => (l.Received ?? l.Expected) != l.Expected);

            finishButton.Visible = status != DeliveryStatus.Completed;
            actButton.Visible = status == DeliveryStatus.Completed;

            finishButton.Enabled =
                status == DeliveryStatus.Received && lines.Count > 0 && notPlaced == 0;

            if (current == null)
            {
                finishInfo.Text = "Додайте накладну кнопкою «+ Накладна».";
                finishButton.Visible = false;
                actButton.Visible = false;
                return;
            }

            switch (status)
            {
                case DeliveryStatus.New:
                    finishInfo.Text =
                        $"Поставка очікує підтвердження. Натисніть «✔ Поставку отримано» вгорі, " +
                        $"щоб почати розбір. За накладною очікується {expected} шт.";
                    break;

                case DeliveryStatus.NotReceived:
                    finishInfo.Text =
                        "Поставку позначено як «не отримано». Якщо вона все ж надійшла — " +
                        "натисніть «✔ Поставку отримано» вгорі.";
                    break;

                case DeliveryStatus.Received:
                    finishInfo.Text =
                        $"Позицій: {lines.Count}   •   За накладною: {expected} шт.   •   " +
                        $"Прийшло: {received} шт.   •   Розбіжностей: {mismatches}   •   " +
                        $"Не викладено: {notPlaced}\n" +
                        (notPlaced > 0
                            ? "Позначте «Викладено на вітрину» біля кожного виробу — " +
                              "тоді стане доступною кнопка завершення."
                            : "Усе викладено. Натисніть кнопку нижче, щоб завершити розбір " +
                              "і сформувати звіт.");
                    break;

                case DeliveryStatus.Completed:
                    finishInfo.Text =
                        $"Поставку розібрано {current.CompletedText}. Прийшло {received} шт. " +
                        $"із {expected} шт. за накладною. Акт можна завантажити у PDF, " +
                        "він також є у «Звіти → Поставки».";
                    break;
            }
        }

        // =====================================================
        // ДЕЙСТВИЯ
        // =====================================================

        private void ConfirmReceived()
        {
            if (current == null)
                return;

            ChangeDeliveryStatus(DeliveryStatus.Received);
        }

        private void MarkNotReceived()
        {
            if (current == null)
                return;

            var answer = MessageBox.Show(
                $"Позначити поставку {current.DocNumber} як «не отримано»?\n\n" +
                "Це буде видно у звіті «Поставки».",
                "JewelryStore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            ChangeDeliveryStatus(DeliveryStatus.NotReceived);
        }

        private void ChangeDeliveryStatus(string status)
        {
            if (current == null)
                return;

            int id = current.Id;
            try
            {
                DeliveryRepository.SetStatus(id, status);
                LoadDeliveries(id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "JewelryStore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void AddDelivery()
        {
            using var dialog = new DeliveryAddForm();

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            LoadDeliveries(dialog.CreatedId);
        }

        private void FinishDelivery()
        {
            if (current == null || current.Status != DeliveryStatus.Received)
                return;

            int mismatches = lines.Count(l => (l.Received ?? l.Expected) != l.Expected);

            string message = mismatches > 0
                ? $"У {mismatches} поз. кількість відрізняється від накладної.\n\n" +
                  $"Завершити розбір поставки {current.DocNumber}? Залишки на складі буде " +
                  "збільшено на фактично отриману кількість."
                : $"Завершити розбір поставки {current.DocNumber}? Залишки на складі буде " +
                  "збільшено, а звіт збережеться у «Звіти → Поставки».";

            var answer = MessageBox.Show(
                message,
                "JewelryStore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            int id = current.Id;

            try
            {
                DeliveryRepository.Complete(id, lines);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося завершити розбір:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            LoadDeliveries(id);

            var save = MessageBox.Show(
                "Поставку розібрано. Зберегти акт у PDF?",
                "JewelryStore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (save == DialogResult.Yes)
                ExportAct();
        }

        private void ExportAct()
        {
            if (current == null)
                return;

            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти акт поставки",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"akt_{current.DocNumber}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                ReportPdf.Create(dialog.FileName, DeliveryRepository.BuildAct(current, lines));

                Process.Start(new ProcessStartInfo(dialog.FileName)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося створити PDF:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
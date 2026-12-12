using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    // Добавление накладной (имитирует бумагу от генерального менеджера)
    public class DeliveryAddForm : Form
    {
        public int CreatedId { get; private set; }

        private readonly TextBox docBox = new();
        private readonly DateTimePicker datePicker = new();
        private readonly ComboBox itemCombo = new();
        private readonly NumericUpDown qtyBox = new();
        private readonly DataGridView grid = new();

        private readonly List<JewelryItem> catalog;
        private readonly List<(int JewelryId, string Article, string Name, int Qty)> lines = new();

        public DeliveryAddForm()
        {
            catalog = JewelryRepository.GetJewelry(null, null, null);

            Text = "Нова накладна";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(640, 560);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new Label
            {
                Text = "Накладна від генерального менеджера",
                Location = new Point(20, 16),
                Size = new Size(600, 28),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 112, 225)
            });

            Controls.Add(Caption("№ накладної", 20, 60));

            docBox.Location = new Point(20, 82);
            docBox.Size = new Size(200, 27);
            docBox.Text = DeliveryRepository.NextDocNumber();
            Controls.Add(docBox);

            Controls.Add(Caption("Дата", 240, 60));

            datePicker.Location = new Point(240, 82);
            datePicker.Size = new Size(160, 27);
            datePicker.Format = DateTimePickerFormat.Short;
            datePicker.Value = DateTime.Today;
            Controls.Add(datePicker);

            Controls.Add(Caption("Виріб", 20, 126));

            itemCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            itemCombo.Location = new Point(20, 148);
            itemCombo.Size = new Size(400, 27);
            itemCombo.Items.AddRange(
                catalog.Select(j => (object)$"{j.Article} — {j.Name}").ToArray());

            if (itemCombo.Items.Count > 0)
                itemCombo.SelectedIndex = 0;

            Controls.Add(itemCombo);

            Controls.Add(Caption("К-сть", 440, 126));

            qtyBox.Location = new Point(440, 148);
            qtyBox.Size = new Size(70, 27);
            qtyBox.Minimum = 1;
            qtyBox.Maximum = 999;
            qtyBox.Value = 1;
            Controls.Add(qtyBox);

            var add = new Button
            {
                Text = "Додати",
                Location = new Point(524, 146),
                Size = new Size(96, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(48, 112, 225),
                Cursor = Cursors.Hand
            };

            add.FlatAppearance.BorderColor = Color.FromArgb(48, 112, 225);
            add.Click += (s, e) => AddLine();
            Controls.Add(add);

            ConfigureGrid();
            Controls.Add(grid);

            var remove = new Button
            {
                Text = "Видалити позицію",
                Location = new Point(20, 442),
                Size = new Size(150, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };

            remove.Click += (s, e) => RemoveLine();
            Controls.Add(remove);

            var save = new Button
            {
                Text = "Зберегти накладну",
                Location = new Point(360, 500),
                Size = new Size(160, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(48, 112, 225),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            save.FlatAppearance.BorderSize = 0;
            save.Click += (s, e) => Save();
            Controls.Add(save);

            var cancel = new Button
            {
                Text = "Скасувати",
                Location = new Point(530, 500),
                Size = new Size(90, 38),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };

            Controls.Add(cancel);

            CancelButton = cancel;
        }

        private void ConfigureGrid()
        {
            grid.Location = new Point(20, 190);
            grid.Size = new Size(600, 244);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;

            grid.Columns.Add("Article", "Артикул");
            grid.Columns.Add("Name", "Виріб");
            grid.Columns.Add("Qty", "К-сть");

            grid.Columns[0].FillWeight = 20;
            grid.Columns[1].FillWeight = 60;
            grid.Columns[2].FillWeight = 20;
        }

        private static Label Caption(string text, int x, int y) => new()
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(45, 47, 53)
        };

        private void AddLine()
        {
            int index = itemCombo.SelectedIndex;

            if (index < 0 || index >= catalog.Count)
                return;

            var item = catalog[index];
            int qty = (int)qtyBox.Value;

            int existing = lines.FindIndex(l => l.JewelryId == item.Id);

            if (existing >= 0)
            {
                var line = lines[existing];
                lines[existing] = (line.JewelryId, line.Article, line.Name, line.Qty + qty);
            }
            else
            {
                lines.Add((item.Id, item.Article, item.Name, qty));
            }

            RefreshGrid();
        }

        private void RemoveLine()
        {
            int index = grid.CurrentRow?.Index ?? -1;

            if (index < 0 || index >= lines.Count)
                return;

            lines.RemoveAt(index);

            RefreshGrid();
        }

        private void RefreshGrid()
        {
            grid.Rows.Clear();

            foreach (var line in lines)
                grid.Rows.Add(line.Article, line.Name, line.Qty);
        }

        private void Save()
        {
            string doc = docBox.Text.Trim();

            if (doc.Length == 0)
            {
                MessageBox.Show("Вкажіть номер накладної.", "JewelryStore",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (DeliveryRepository.DocExists(doc))
            {
                MessageBox.Show($"Накладна {doc} вже існує. Вкажіть інший номер.", "JewelryStore",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (lines.Count == 0)
            {
                MessageBox.Show("Додайте хоча б одну позицію.", "JewelryStore",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                CreatedId = DeliveryRepository.CreateDelivery(
                    doc,
                    datePicker.Value.Date,
                    lines.Select(l => (l.JewelryId, l.Qty)));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося зберегти накладну:\n" + ex.Message, "Помилка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var offerPdf = MessageBox.Show(
                $"Накладну {doc} збережено. Зберегти її у PDF?",
                "JewelryStore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (offerPdf == DialogResult.Yes)
                ExportInvoicePdf(doc);

            DialogResult = DialogResult.OK;
            Close();
        }

        // Печатна форма щойно створеної накладної (до підтвердження отримання) —
        // той самий формат акта, що й після розбору, лише з очікуваною кількістю.
        private void ExportInvoicePdf(string docNumber)
        {
            var delivery = DeliveryRepository.GetDeliveries()
                .FirstOrDefault(d => d.Id == CreatedId);

            if (delivery == null)
                return;

            var invoiceLines = DeliveryRepository.GetLines(CreatedId);

            using var dialog = new SaveFileDialog
            {
                Title = "Зберегти накладну",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = $"nakladna_{docNumber}.pdf",
                DefaultExt = "pdf",
                AddExtension = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                ReportPdf.Create(dialog.FileName, DeliveryRepository.BuildAct(delivery, invoiceLines));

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
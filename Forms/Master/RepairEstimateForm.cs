using JewelryStore.Models;
using JewelryStore.Printing;
using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
namespace JewelryStore.Forms.Master
{
    public sealed class RepairEstimateForm : MasterBaseForm
    {
        private readonly AdminRepository clients = new();
        private readonly RepairEstimateRepository estimates = new();
        private readonly TextBox search = new(), name = new(), phone = new(), item = new(), type = new(), material = new(), fine = new(), weight = new(), condition = new(), problem = new(), work = new(), notes = new(), amount = new();
        private readonly ComboBox customer = new(), purchase = new(), history = new();
        private readonly DateTimePicker ready = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(7) };
        private readonly CheckBox agreed = new() { Text = "Клієнт погодив умови; виріб залишено у майстра", AutoSize = true };
        private readonly Button save = new() { Text = "Зберегти оцінку та PDF" }, reset = new() { Text = "Нова оцінка" }, pdf = new() { Text = "Повторно зберегти PDF" };
        private readonly FlowLayoutPanel fields = new();
        private bool updating;
        private RepairEstimate? saved;
        public RepairEstimateForm() : base("Оцінка виробу")
        {
            ContentPanel.BackColor = Color.FromArgb(244, 245, 247);
            fields.Dock = DockStyle.Fill; fields.FlowDirection = FlowDirection.TopDown; fields.WrapContents = false; fields.AutoScroll = true; fields.Padding = new Padding(16);
            ContentPanel.Controls.Add(fields);
            fields.Controls.Add(new Label { Text = "Оцінка виробу", Font = new Font("Segoe UI", 18, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 12) });
            foreach (var combo in new[] { customer, purchase, history }) combo.DropDownStyle = ComboBoxStyle.DropDownList;
            var c = Section("Клієнт та історія покупок", 5);
            Add(c, 0, "Пошук за ПІБ або телефоном", search); Add(c, 1, "Клієнт (або ручне введення)", customer); Add(c, 2, "ПІБ *", name); Add(c, 3, "Телефон", phone); Add(c, 4, "Виріб з історії покупок", purchase);
            var i = Section("Характеристики виробу", 6);
            Add(i, 0, "Назва виробу *", item); Add(i, 1, "Тип виробу *", type); Add(i, 2, "Матеріал *", material); Add(i, 3, "Проба", fine); Add(i, 4, "Вага, г", weight); Add(i, 5, "Зовнішній стан", condition);
            var r = Section("Результати огляду", 5);
            Add(r, 0, "Несправність *", problem); Add(r, 1, "Необхідні роботи *", work); Add(r, 2, "Примітки", notes); Add(r, 3, "Вартість, грн *", amount); Add(r, 4, "Орієнтовна дата готовності", ready);
            fields.Controls.Add(agreed);
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false }; fields.Controls.Add(buttons);
            foreach (var b in new[] { save, reset, pdf }) { b.AutoSize = true; b.Height = 36; b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(48, 112, 225); b.ForeColor = Color.White; buttons.Controls.Add(b); }
            var h = Section("Збережені оцінки — повторний PDF", 1); Add(h, 0, "Оберіть оцінку", history);
            search.TextChanged += (s, e) => LoadCustomers(); customer.SelectedIndexChanged += (s, e) => SelectCustomer(); purchase.SelectedIndexChanged += (s, e) => SelectPurchase();
            save.Click += (s, e) => SaveEstimate(); reset.Click += (s, e) => ResetEstimate(); pdf.Click += (s, e) => Run(() => { if (history.SelectedItem is RepairEstimate x) RepairEstimatePdf.Save(x, this); else MessageBox.Show(this, "Оберіть збережену оцінку."); });
            fields.Resize += (s, e) => ResizeCards(); LoadCustomers(); LoadHistory(); ResizeCards();
        }
        private TableLayoutPanel Section(string title, int rows)
        {
            var wrapper = UiHelper.CreatePanel(Color.White, 12); wrapper.Height = 48 + rows * 36; wrapper.Width = 780; wrapper.Margin = new Padding(0, 0, 0, 12); wrapper.Padding = new Padding(12);
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = rows + 1 }; table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int j = 0; j <= rows; j++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, j == 0 ? 24 : 36));
            var label = new Label { Text = title, Font = new Font("Segoe UI", 11, FontStyle.Bold), Dock = DockStyle.Fill }; table.Controls.Add(label, 0, 0); table.SetColumnSpan(label, 2); wrapper.Controls.Add(table); fields.Controls.Add(wrapper); return table;
        }
        private static void Add(TableLayoutPanel t, int row, string caption, Control input)
        { t.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row + 1); input.Dock = DockStyle.Fill; t.Controls.Add(input, 1, row + 1); }
        private void ResizeCards() { foreach (Control c in fields.Controls) if (c is Panel && c is not FlowLayoutPanel) c.Width = Math.Max(420, fields.ClientSize.Width - 55); }
        protected override void OnSearch(string query) { if (saved == null) search.Text = query; }
        private void LoadCustomers()
        {
            if (updating) return; updating = true;
            try { var q = search.Text.Trim(); var digits = AdminRepository.NormalizePhone(q); customer.Items.Clear(); customer.Items.Add("Ввести клієнта вручну"); foreach (var x in clients.GetCustomers().Where(x => q.Length == 0 || x.FullName.Contains(q, StringComparison.CurrentCultureIgnoreCase) || (digits.Length > 0 && AdminRepository.NormalizePhone(x.Phone).Contains(digits)))) customer.Items.Add(x); customer.SelectedIndex = 0; }
            finally { updating = false; }
            SelectCustomer();
        }
        private void SelectCustomer()
        {
            if (updating) return; updating = true;
            try { var c = customer.SelectedItem as DemoCustomer; name.Text = c?.FullName ?? ""; phone.Text = c?.Phone ?? ""; name.ReadOnly = c != null; purchase.Items.Clear(); purchase.Items.Add("Ввести виріб вручну"); if (c != null) foreach (var p in clients.GetPurchases(c.Id)) purchase.Items.Add(p); purchase.SelectedIndex = 0; }
            finally { updating = false; }
            SelectPurchase();
        }
        private void SelectPurchase()
        {
            if (updating) return; var p = purchase.SelectedItem as DemoPurchase; item.Text = p == null ? "" : string.IsNullOrWhiteSpace(p.JewelryName) ? p.ItemType : p.JewelryName; type.Text = p?.ItemType ?? ""; material.Text = p?.Material ?? ""; fine.Text = p?.Fineness ?? "";
            item.ReadOnly = type.ReadOnly = material.ReadOnly = p != null; fine.ReadOnly = p != null && !string.IsNullOrWhiteSpace(p.Fineness);
        }
        private void LoadHistory() { history.Items.Clear(); foreach (var x in estimates.GetMine()) history.Items.Add(x); if (history.Items.Count > 0) history.SelectedIndex = 0; }
        private void Run(Action action) { try { action(); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "JewelryStore", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
        private void SaveEstimate() => Run(() => {
            if (saved != null) return;
            if (!decimal.TryParse(amount.Text.Trim().Replace(" ", "").Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)) throw new ArgumentException("Перевірте вартість.");
            var p = purchase.SelectedItem as DemoPurchase; var c = customer.SelectedItem as DemoCustomer;
            saved = estimates.Save(new RepairEstimate { ClientId = c?.Id, ClientName = name.Text.Trim(), Phone = phone.Text.Trim(), PurchaseId = p?.Id, PurchaseSource = p?.Source ?? "", ItemName = item.Text.Trim(), ItemType = type.Text.Trim(), Material = material.Text.Trim(), Fineness = fine.Text.Trim(), Weight = weight.Text.Trim(), Condition = condition.Text.Trim(), Problem = problem.Text.Trim(), Work = work.Text.Trim(), Notes = notes.Text.Trim(), Amount = price, ReadyAt = ready.Value.Date }, agreed.Checked);
            Lock(true); LoadHistory(); RepairEstimatePdf.Save(saved, this);
        });
        private void Lock(bool locked) { foreach (Control x in new Control[] { search, customer, purchase, name, phone, item, type, material, fine, weight, condition, problem, work, notes, amount, ready, agreed, save }) x.Enabled = !locked; }
        private void ResetEstimate() { saved = null; Lock(false); search.Clear(); LoadCustomers(); foreach (var x in new[] { weight, condition, problem, work, notes, amount }) x.Clear(); ready.Value = DateTime.Today.AddDays(7); agreed.Checked = false; }
    }
}

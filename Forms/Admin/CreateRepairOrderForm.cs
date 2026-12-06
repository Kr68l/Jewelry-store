using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Admin
{
    public class CreateRepairOrderForm : BaseShellForm
    {
        private readonly AdminRepository clients = new();
        private readonly AdminRepairRepository workflow = new();
        private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
        private readonly TextBox estimateSearch = new() { PlaceholderText = "Номер оцінки ОЦ-000001, ПІБ або телефон", Dock = DockStyle.Fill };
        private readonly ListBox estimates = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
        private readonly TextBox details = ReadOnlyDetails();
        private readonly ComboBox customer = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button addCustomer = new(), updatePhone = new(), pay = new();
        private readonly CheckBox paid = new() { Text = "Підтверджую отримання повної погодженої суми", AutoSize = true };
        private readonly DataGridView orders = Grid();
        private readonly TextBox orderDetails = ReadOnlyDetails();
        private readonly Button next = new(), pickup = new(), payment = new();
        private readonly DataGridView notices = Grid();
        private readonly TextBox noticeDetails = ReadOnlyDetails();
        private readonly Button markRead = new();
        private bool updating;
        public CreateRepairOrderForm() : base(selectedMenuIndex: 4)
        {
            Text = "JewelryStore — Ремонт виробів";
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(16), BackColor = background };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 }; top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            top.Controls.Add(new Label { Text = "Ремонт виробів", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = textColor, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            top.Controls.Add(MakeButton(new Button(), "Оновити", () => Run(ReloadAll)), 1, 0); root.Controls.Add(top, 0, 0); root.Controls.Add(tabs, 0, 1); contentHost.Controls.Add(root);
            BuildEstimates(); BuildOrders(); BuildNotices();
            estimateSearch.TextChanged += (s, e) => Run(ReloadEstimates);
            estimates.SelectedIndexChanged += (s, e) => { if (!updating) Run(ShowEstimate); };
            customer.SelectedIndexChanged += (s, e) => { paid.Checked = false; UpdatePay(); }; paid.CheckedChanged += (s, e) => UpdatePay();
            orders.SelectionChanged += (s, e) => { if (!updating) ShowOrder(); }; notices.SelectionChanged += (s, e) => { if (!updating) ShowNotice(); };
            VisibleChanged += (s, e) => { if (Visible) Run(ReloadAll); }; ReloadAll();
        }
        private static TextBox ReadOnlyDetails() => new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        private static DataGridView Grid() => new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowTemplate = { Height = 32 } };
        private Button MakeButton(Button b, string caption, Action action, bool primary = false)
        {
            b.Text = caption; b.AutoSize = true; b.Height = 36; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = primary ? 0 : 1; b.BackColor = primary ? accent : Color.White; b.ForeColor = primary ? Color.White : textColor; b.Cursor = Cursors.Hand; b.Margin = new Padding(3); b.Click += (s, e) => Run(action); return b;
        }
        private static FlowLayoutPanel Buttons() => new() { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true, BackColor = Color.White };
        private TableLayoutPanel Page(string caption, params RowStyle[] rows)
        {
            var tab = new TabPage(caption) { BackColor = background, Padding = new Padding(8) }; tabs.TabPages.Add(tab);
            var panel = CreatePanel(Color.White, 12); panel.Dock = DockStyle.Fill; panel.Padding = new Padding(14); tab.Controls.Add(panel);
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length, BackColor = Color.White }; foreach (var r in rows) t.RowStyles.Add(r); panel.Controls.Add(t); return t;
        }
        private void BuildEstimates()
        {
            var t = Page("Оформлення за оцінкою", new RowStyle(SizeType.Absolute, 40), new RowStyle(SizeType.Percent, 100), new RowStyle(SizeType.Absolute, 38), new RowStyle(SizeType.Absolute, 75), new RowStyle(SizeType.Absolute, 40), new RowStyle(SizeType.Absolute, 45));
            t.Controls.Add(estimateSearch, 0, 0);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 }; split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60)); split.Controls.Add(estimates, 0, 0); split.Controls.Add(details, 1, 0); t.Controls.Add(split, 0, 1);
            t.Controls.Add(new Label { Text = "Клієнт для оформлення (перевірте особу та контактні дані)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
            var clientRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 }; clientRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); clientRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); clientRow.Controls.Add(customer, 0, 0);
            var buttons = Buttons(); buttons.Controls.Add(MakeButton(addCustomer, "+ Зареєструвати клієнта", RegisterClient)); buttons.Controls.Add(MakeButton(updatePhone, "Змінити телефон", EditPhone)); clientRow.Controls.Add(buttons, 0, 1); t.Controls.Add(clientRow, 0, 3);
            t.Controls.Add(paid, 0, 4); var bottom = Buttons(); bottom.Controls.Add(MakeButton(pay, "Підтвердити оплату та оформити заявку", AcceptPayment, true)); t.Controls.Add(bottom, 0, 5);
        }
        private void BuildOrders()
        {
            var t = Page("Заявки та видача", new RowStyle(SizeType.Percent, 60), new RowStyle(SizeType.Percent, 40), new RowStyle(SizeType.Absolute, 82));
            foreach (var x in new[] { "№ заявки", "Клієнт", "Виріб", "Сума, грн", "Робота майстра", "Статус видачі" }) orders.Columns.Add("c" + orders.Columns.Count, x);
            t.Controls.Add(orders, 0, 0); t.Controls.Add(orderDetails, 0, 1);
            var b = Buttons(); b.Controls.Add(MakeButton(next, "Наступна дія", Advance, true)); b.Controls.Add(MakeButton(pickup, "Квитанція PDF", () => Export(false))); b.Controls.Add(MakeButton(payment, "Оплата PDF", () => Export(true))); t.Controls.Add(b, 0, 2);
        }
        private void BuildNotices()
        {
            var t = Page("Сповіщення", new RowStyle(SizeType.Percent, 65), new RowStyle(SizeType.Percent, 35), new RowStyle(SizeType.Absolute, 45));
            foreach (var x in new[] { "Стан", "№ заявки", "Від кого", "Роль", "Дата (UTC)", "Повідомлення" }) notices.Columns.Add("c" + notices.Columns.Count, x);
            t.Controls.Add(notices, 0, 0); t.Controls.Add(noticeDetails, 0, 1); var b = Buttons(); b.Controls.Add(MakeButton(markRead, "Позначити прочитаним", () => { if (notices.CurrentRow?.Tag is AdminRepairNotice n) { workflow.MarkRead(n.Id); ReloadNotices(); } }, true)); t.Controls.Add(b, 0, 2);
        }
        protected override void OnSearchChanged() { if (tabs != null && estimateSearch != null && tabs.SelectedIndex == 0) estimateSearch.Text = searchBox.Text; }
        private void Run(Action a) { try { a(); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "JewelryStore", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
        private void ReloadAll() { ReloadEstimates(); ReloadOrders(); ReloadNotices(); }
        private void ReloadEstimates()
        {
            int? id = (estimates.SelectedItem as RepairEstimate)?.Id; var q = estimateSearch.Text.Trim(); var digit = AdminRepository.NormalizePhone(q); var oldClient = (customer.SelectedItem as DemoCustomer)?.Id;
            updating = true; try { estimates.Items.Clear(); foreach (var e in workflow.Pending().Where(e => q.Length == 0 || e.Number.Contains(q, StringComparison.OrdinalIgnoreCase) || e.ClientName.Contains(q, StringComparison.CurrentCultureIgnoreCase) || (digit.Length > 0 && AdminRepository.NormalizePhone(e.Phone).Contains(digit)))) { int i = estimates.Items.Add(e); if (e.Id == id) estimates.SelectedIndex = i; } } finally { updating = false; }
            ShowEstimate(); if (id.HasValue && (estimates.SelectedItem as RepairEstimate)?.Id == id) { SelectCustomerId(oldClient); }
        }
        private void ShowEstimate()
        {
            paid.Checked = false; customer.Items.Clear(); var e = estimates.SelectedItem as RepairEstimate;
            if (e == null) { details.Text = "Оберіть збережену оцінку майстра. Якщо список порожній, немає оцінок, що очікують оформлення."; UpdatePay(); return; }
            details.Text = $"{e.Number} | {e.CreatedAt:dd.MM.yyyy HH:mm}\r\nМайстер: {e.MasterName}\r\nКлієнт: {e.ClientName} | {e.Phone}\r\n\r\nВиріб: {e.ItemName}\r\nТип: {e.ItemType}\r\nМатеріал: {e.Material} | Проба: {e.Fineness}\r\nВага, г: {e.Weight}\r\nСтан: {e.Condition}\r\nНесправність: {e.Problem}\r\nРоботи: {e.Work}\r\nПримітки: {e.Notes}\r\nГотовність: {e.ReadyAt:dd.MM.yyyy}\r\n\r\nПОГОДЖЕНА ВАРТІСТЬ: {e.Amount:N2} грн\r\nЦіна завантажена з бази та не редагується.";
            LoadCustomers(e); UpdatePay();
        }
        private void LoadCustomers(RepairEstimate e)
        {
            customer.Items.Clear(); foreach (var c in clients.GetCustomers().Where(c => e.ClientId.HasValue ? c.Id == e.ClientId.Value : string.Equals(c.FullName.Trim(), e.ClientName.Trim(), StringComparison.CurrentCultureIgnoreCase))) customer.Items.Add(c);
            if (e.ClientId.HasValue) SelectCustomerId(e.ClientId); // For manual estimates, an administrator must explicitly select the person.
        }
        private void SelectCustomerId(int? id) { if (id.HasValue) for (int i = 0; i < customer.Items.Count; i++) if (customer.Items[i] is DemoCustomer c && c.Id == id.Value) { customer.SelectedIndex = i; return; } }
        private void UpdatePay()
        {
            var e = estimates.SelectedItem as RepairEstimate; var c = customer.SelectedItem as DemoCustomer; addCustomer.Enabled = e != null && !e.ClientId.HasValue; updatePhone.Enabled = e != null && c != null;
            pay.Enabled = e != null && c != null && paid.Checked;
        }
        private void RegisterClient()
        {
            if (estimates.SelectedItem is not RepairEstimate e || e.ClientId.HasValue) return;
            using var form = new AddCustomerForm(); if (form.ShowDialog(this) != DialogResult.OK) return;
            if (!string.Equals(form.FullNameValue.Trim(), e.ClientName.Trim(), StringComparison.CurrentCultureIgnoreCase)) throw new ArgumentException("ПІБ має збігатися з оцінкою майстра.");
            if (!string.IsNullOrWhiteSpace(e.Phone) && AdminRepository.NormalizePhone(form.PhoneValue) != AdminRepository.NormalizePhone(e.Phone)) throw new ArgumentException("Телефон має збігатися з оцінкою майстра.");
            var c = clients.AddCustomer(form.FullNameValue, form.PhoneValue, form.EmailValue); LoadCustomers(e); SelectCustomerId(c.Id); paid.Checked = false;
        }
        private void EditPhone()
        {
            if (customer.SelectedItem is not DemoCustomer c || estimates.SelectedItem is not RepairEstimate e) return;
            using var d = new Form { Text = "Телефон клієнта", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, ClientSize = new Size(420, 135), MaximizeBox = false, MinimizeBox = false };
            var input = new TextBox { Left = 15, Top = 15, Width = 390, Text = string.IsNullOrWhiteSpace(c.Phone) ? e.Phone : c.Phone }; var ok = new Button { Text = "Зберегти", Left = 210, Top = 65, Width = 95, DialogResult = DialogResult.OK }; var cancel = new Button { Text = "Скасувати", Left = 310, Top = 65, Width = 95, DialogResult = DialogResult.Cancel }; d.Controls.AddRange(new Control[] { input, ok, cancel }); d.AcceptButton = ok; d.CancelButton = cancel;
            if (d.ShowDialog(this) != DialogResult.OK) return; clients.UpdateCustomerPhone(c.Id, input.Text); LoadCustomers(e); SelectCustomerId(c.Id); paid.Checked = false;
        }
        private void AcceptPayment()
        {
            if (estimates.SelectedItem is not RepairEstimate e || customer.SelectedItem is not DemoCustomer c || !paid.Checked) return;
            if (MessageBox.Show(this, $"{e.Number}\nКлієнт: {c.FullName}\nПідтверджуєте отримання {e.Amount:N2} грн?", "Підтвердження оплати", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int id = workflow.AcceptPayment(e.Id, c.Id, true); paid.Checked = false; ReloadAll(); tabs.SelectedIndex = 1; SelectOrder(id); MessageBox.Show(this, $"Заявку РМ-{id:000000} оформлено. Майстер може розпочати ремонт.");
        }
        private void ReloadOrders()
        {
            int? id = SelectedOrder()?.Order.Id; var states = workflow.States().ToDictionary(x => x.Id); updating = true; try { orders.Rows.Clear(); foreach (var r in clients.GetRepairOrders()) { if (!states.TryGetValue(r.Id, out var s)) continue; int i = orders.Rows.Add(r.OrderNumber, r.ClientName, r.JewelryName, r.Amount.ToString("N2"), s.MasterStatus, s.Status); orders.Rows[i].Tag = new OrderRow(r, s); } orders.ClearSelection(); orders.CurrentCell = null; if (id.HasValue) SelectOrder(id.Value); } finally { updating = false; }
            ShowOrder();
        }
        private sealed record OrderRow(RepairOrderRecord Order, AdminRepairState State);
        private OrderRow? SelectedOrder() => orders.CurrentRow?.Tag as OrderRow;
        private void SelectOrder(int id) { foreach (DataGridViewRow row in orders.Rows) if (row.Tag is OrderRow r && r.Order.Id == id) { orders.CurrentCell = row.Cells[0]; row.Selected = true; return; } }
        private void ShowOrder()
        {
            var row = SelectedOrder(); var r = row?.Order; var s = row?.State; orderDetails.Text = r == null ? "Оберіть заявку." : $"{r.OrderNumber} | {r.ClientName}\r\nТелефон: {r.ClientPhone}\r\n{r.JewelryName} | {r.Material} | Проба: {r.Fineness}\r\nРоботи: {r.WorkType}\r\nОплата: {r.PaymentStatus} | {r.Amount:N2} грн\r\n{r.Notes}";
            string action = s?.Status switch { "Прийнято" => "Отримано від майстра", "Отримано від майстра" => "Клієнта повідомлено", "Клієнта повідомлено" => "Видано клієнту", _ => "Наступна дія" }; next.Text = action; next.Enabled = s != null && s.MasterStatus == "Готово" && s.PaymentStatus == "Оплачено" && action != "Наступна дія"; pickup.Enabled = r != null && r.EstimatedReadyAt != DateTime.MinValue; payment.Enabled = r != null && r.PaymentStatus == "Оплачено" && r.PaidAt != DateTime.MinValue;
        }
        private void Advance() { var row = SelectedOrder(); if (row == null || !next.Enabled) return; if (MessageBox.Show(this, $"{row.Order.OrderNumber}: {next.Text}?", "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; workflow.Advance(row.Order.Id, row.State.Status); ReloadOrders(); }
        private void Export(bool isPayment) { var r = SelectedOrder()?.Order; if (r == null) return; if (isPayment && payment.Enabled) RepairDocumentPrinter.PrintPayment(r); if (!isPayment && pickup.Enabled) RepairDocumentPrinter.PrintPickup(r); }
        private void ReloadNotices()
        {
            var list = workflow.Notices(); int? id = (notices.CurrentRow?.Tag as AdminRepairNotice)?.Id; updating = true; try { notices.Rows.Clear(); foreach (var n in list) { int i = notices.Rows.Add(n.Read ? "Прочитано" : "Нове", $"РМ-{n.RepairId:000000}", n.SenderName, n.SenderRole == "Master" ? "Майстер" : n.SenderRole, n.CreatedAt, n.Message); notices.Rows[i].Tag = n; if (!n.Read) notices.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(230, 239, 255); } notices.ClearSelection(); notices.CurrentCell = null; foreach (DataGridViewRow row in notices.Rows) if (row.Tag is AdminRepairNotice n && n.Id == id) { notices.CurrentCell = row.Cells[0]; break; } } finally { updating = false; }
            tabs.TabPages[2].Text = $"Сповіщення ({list.Count(n => !n.Read)})"; ShowNotice();
        }
        private void ShowNotice() { var n = notices.CurrentRow?.Tag as AdminRepairNotice; noticeDetails.Text = n == null ? "Оберіть повідомлення." : $"Від: {n.SenderName} ({(n.SenderRole == "Master" ? "Майстер" : n.SenderRole)})\r\nРМ-{n.RepairId:000000}\r\n{n.CreatedAt} UTC\r\n\r\n{n.Message}"; markRead.Enabled = n != null && !n.Read; }
    }
}

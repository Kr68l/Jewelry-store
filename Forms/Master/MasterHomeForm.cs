using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    // Dashboard: overview and navigation only. No duplicate repair workspace.
    public class MasterHomeForm : MasterBaseForm
    {
        private readonly MasterRepository repository = new();
        private readonly RepairEstimateRepository estimates = new();
        private readonly Label[] counts = new Label[4];
        private readonly Label[] todayCounts = new Label[3];
        private readonly FlowLayoutPanel attention = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = new Padding(12) };
        private readonly Color blue = Color.FromArgb(37, 99, 235);
        public MasterHomeForm() : base("Головна")
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(18), BackColor = Color.FromArgb(244, 245, 247) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            ContentPanel.Controls.Add(root);
            var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 }; head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140)); head.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); head.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            head.Controls.Add(new Label { Text = "Робочий кабінет майстра", Font = new Font("Segoe UI", 22, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);
            head.Controls.Add(new Label { Text = DateTime.Today.ToString("dddd, d MMMM yyyy", new System.Globalization.CultureInfo("uk-UA")), ForeColor = Color.DimGray, Dock = DockStyle.Fill }, 0, 1);
            var refresh = ActionButton("Оновити", ReloadSafe); head.Controls.Add(refresh, 1, 0); head.SetRowSpan(refresh, 2); root.Controls.Add(head, 0, 0);
            var cards = Columns(4); string[] titles = { "Нові заявки", "В роботі", "Готові до передачі", "Потребують уваги" };
            Action[] links = { () => Navigator.Open<ItemStatusForm>(this), () => Navigator.Open<ItemStatusForm>(this), () => Navigator.Open<GiveItemForm>(this), () => Navigator.Open<ItemStatusForm>(this) };
            for (int i = 0; i < 4; i++) { int j = i; var card = UiHelper.CreatePanel(Color.White, 12); card.Dock = DockStyle.Fill; card.Padding = new Padding(10); card.Margin = new Padding(4); card.Cursor = Cursors.Hand; var stack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 }; stack.RowStyles.Add(new RowStyle(SizeType.Percent, 55)); stack.RowStyles.Add(new RowStyle(SizeType.Percent, 45)); counts[i] = new Label { Text = "—", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = i == 2 ? Color.SeaGreen : i == 3 ? Color.DarkGoldenrod : blue }; var caption = new Label { Text = titles[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 12, FontStyle.Bold) }; stack.Controls.Add(counts[i], 0, 0); stack.Controls.Add(caption, 0, 1); card.Controls.Add(stack); foreach (Control c in new Control[] { card, stack, counts[i], caption }) c.Click += (s, e) => links[j](); cards.Controls.Add(card, i, 0); }
            root.Controls.Add(cards, 0, 1);
            var quick = Columns(4); quick.Controls.Add(ActionButton("Оцінити виріб", () => Navigator.Open<RepairEstimateForm>(this)), 0, 0); quick.Controls.Add(ActionButton("Перейти до ремонтів", links[0]), 1, 0); quick.Controls.Add(ActionButton("Передача виробів", links[2]), 2, 0); quick.Controls.Add(ActionButton("Сформувати звіт", () => Navigator.Open<MasterReportsForm>(this)), 3, 0); root.Controls.Add(Section("Швидкі дії", quick), 0, 2);
            root.Controls.Add(Section("Потребують уваги", attention), 0, 3);
            var daily = Columns(3); string[] dailyNames = { "Оцінено", "Виконано", "Передано" }; for (int i = 0; i < 3; i++) { var cell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 }; cell.RowStyles.Add(new RowStyle(SizeType.Percent, 60)); cell.RowStyles.Add(new RowStyle(SizeType.Percent, 40)); todayCounts[i] = new Label { Text = "—", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = blue, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }; cell.Controls.Add(todayCounts[i], 0, 0); cell.Controls.Add(new Label { Text = dailyNames[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 0, 1); daily.Controls.Add(cell, i, 0); }
            root.Controls.Add(Section("Результати за сьогодні", daily), 0, 4);
            VisibleChanged += (s, e) => { if (Visible) ReloadSafe(); }; ReloadSafe();
        }
        private static TableLayoutPanel Columns(int n) { var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = n, RowCount = 1, Margin = new Padding(0) }; for (int i = 0; i < n; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / n)); return t; }
        private Panel Section(string title, Control content) { var p = UiHelper.CreatePanel(Color.White, 12); p.Dock = DockStyle.Fill; p.Margin = new Padding(4, 5, 4, 5); p.Padding = new Padding(10); var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 }; t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); t.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); t.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 14, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0); content.Dock = DockStyle.Fill; t.Controls.Add(content, 0, 1); p.Controls.Add(t); return p; }
        private Button ActionButton(string text, Action action) { var b = new Button { Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = blue, Font = new Font("Segoe UI", 12, FontStyle.Bold), Margin = new Padding(4), Cursor = Cursors.Hand }; b.FlatAppearance.BorderColor = Color.FromArgb(211, 222, 238); b.Click += (s, e) => action(); return b; }
        private void ReloadSafe() { try { var rows = repository.GetRepairs(true); var urgent = rows.Where(r => r.Overdue || r.DueToday).OrderBy(r => r.Due).ToList(); counts[0].Text = rows.Count(r => r.Active && r.Status == "Не почато").ToString(); counts[1].Text = rows.Count(r => r.Active && r.Status != "Не почато").ToString(); counts[2].Text = rows.Count(r => r.Waiting).ToString(); counts[3].Text = urgent.Count.ToString(); todayCounts[0].Text = estimates.GetMine().Count(e => e.CreatedAt.Date == DateTime.Today).ToString(); todayCounts[1].Text = rows.Count(r => MasterRepair.Parse(r.CompletedAt)?.Date == DateTime.Today).ToString(); todayCounts[2].Text = rows.Count(r => MasterRepair.Parse(r.HandoverAt)?.Date == DateTime.Today).ToString(); while (attention.Controls.Count > 0) attention.Controls[0].Dispose(); if (urgent.Count == 0) attention.Controls.Add(new Label { Text = "Термінових ремонтів немає.", AutoSize = true, ForeColor = Color.DimGray }); foreach (var r in urgent.Take(5)) { var b = ActionButton($"{r.Number} · {r.Name} — {(r.Overdue ? "Прострочено" : "Термін сьогодні")}", () => { Navigator.Open<ItemStatusForm>(this); var page = Application.OpenForms.OfType<ItemStatusForm>().FirstOrDefault(f => f.Visible); page?.OpenRepair(r.Number); }); b.Dock = DockStyle.None; b.Width = Math.Max(450, attention.ClientSize.Width - 35); b.Height = 42; b.TextAlign = ContentAlignment.MiddleLeft; b.ForeColor = r.Overdue ? Color.Firebrick : Color.DarkGoldenrod; attention.Controls.Add(b); } } catch (Exception ex) { MessageBox.Show(this, ex.Message, "JewelryStore", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
    }
}

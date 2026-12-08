using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class ItemStatusForm : MasterBaseForm
    {
        private readonly MasterRepository repository = new();
        private readonly ListBox repairs = new() { Dock = DockStyle.Fill };
        private readonly Label details = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
        private readonly Button advance = new() { AutoSize = true, Enabled = false };
        private readonly ComboBox recipient = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        private readonly TextBox message = new() { Multiline = true, Dock = DockStyle.Fill, MaxLength = 1000, PlaceholderText = "Повідомлення щодо обраної заявки" };
        private readonly Button send = new() { Text = "Надіслати повідомлення", AutoSize = true, Enabled = false };
        private string query = "";

        public ItemStatusForm() : base("Статус прикраси")
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 8 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.Controls.Add(new Label { Text = "Статус ремонту — оберіть заявку", AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold) }, 0, 0);
            layout.Controls.Add(repairs, 0, 1);
            layout.Controls.Add(details, 0, 2);
            layout.Controls.Add(advance, 0, 3);
            layout.Controls.Add(new Label { Text = "Зв’язок з адміністрацією", AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) }, 0, 4);
            recipient.Items.AddRange(new[] { "Адміністратор", "Генеральний менеджер" });
            recipient.SelectedIndex = 0;
            layout.Controls.Add(recipient, 0, 5);
            layout.Controls.Add(message, 0, 6);
            layout.Controls.Add(send, 0, 7);
            ContentPanel.Controls.Add(layout);
            repairs.SelectedIndexChanged += (s, e) => UpdateSelection();
            advance.Click += (s, e) => Run(() => {
                if (repairs.SelectedItem is not MasterRepair r) return;
                int next = Array.IndexOf(MasterRepository.Statuses, r.Status) + 1;
                if (next <= 0 || next >= MasterRepository.Statuses.Length) return;
                string status = MasterRepository.Statuses[next];
                if (MessageBox.Show($"Змінити статус {r.Number} на «{status}»?", "Статус ремонту", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                repository.Advance(r, status);
                Reload();
                if (status == "Готово") MessageBox.Show("Готовність збережено. Сповіщення для адміністратора записано в базу.");
            });
            send.Click += (s, e) => Run(() => {
                if (repairs.SelectedItem is not MasterRepair r) return;
                repository.SendMessage(r.Id, recipient.SelectedIndex == 0 ? "Admin" : "GeneralManager", message.Text);
                message.Clear();
                MessageBox.Show("Повідомлення збережено в базі.");
            });
            Activated += (s, e) => Run(Reload);
            Reload();
        }
        private void Run(Action action)
        {
            try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        protected override void OnSearch(string value) { query = value; Run(Reload); }
        private void Reload()
        {
            int? id = (repairs.SelectedItem as MasterRepair)?.Id;
            var rows = repository.GetRepairs().Where(r => r.ToString().Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
            repairs.Items.Clear();
            foreach (var r in rows) repairs.Items.Add(r);
            if (id.HasValue) repairs.SelectedIndex = rows.FindIndex(r => r.Id == id.Value);
            UpdateSelection();
        }
        private void UpdateSelection()
        {
            var r = repairs.SelectedItem as MasterRepair;
            send.Enabled = r != null;
            int next = r == null ? -1 : Array.IndexOf(MasterRepository.Statuses, r.Status) + 1;
            advance.Enabled = next > 0 && next < MasterRepository.Statuses.Length;
            advance.Text = advance.Enabled ? "Наступний статус: " + MasterRepository.Statuses[next] : "Змінити статус";
            details.Text = r == null ? "Оберіть заявку зі списку." : $"{r.Number} | {r.Name}\nМатеріал: {r.Material}   Проба: {r.Fineness}\nРобота: {r.WorkType}\nНесправність: {r.Problem}\nТермін: {r.ReadyDate}\nСтатус адміністратора: {r.AdminStatus}";
        }
    }
}

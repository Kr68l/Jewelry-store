using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    // Read-only view: only the administrator handles customer pickup.
    public class GiveItemForm : MasterBaseForm
    {
        private readonly MasterRepository repository = new();
        private readonly ListBox items = new() { Dock = DockStyle.Fill };
        private string query = "";
        public GiveItemForm() : base("Готові прикраси")
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 2 };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.Controls.Add(new Label { Text = "Готові прикраси — для передачі адміністратору\nВидачу клієнту здійснює адміністратор.", AutoSize = true, Font = new Font("Segoe UI", 12) }, 0, 0);
            panel.Controls.Add(items, 0, 1);
            ContentPanel.Controls.Add(panel);
            Activated += (s, e) => Reload();
            Reload();
        }
        protected override void OnSearch(string value) { query = value; Reload(); }
        private void Reload()
        {
            items.Items.Clear();
            foreach (var r in repository.GetRepairs().Where(r => r.Status == "Готово" && r.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))) items.Items.Add(r);
        }
    }
}

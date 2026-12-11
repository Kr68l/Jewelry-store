using JewelryStore.Printing;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace JewelryStore.Forms.Master
{
    public class GiveItemForm : MasterRepairWorkspace
    {
        private readonly Label summary = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Blue,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly TextBox details = DetailsBox(), history = DetailsBox();
        private readonly Button remind, label;

        public GiveItemForm() : base("Готові прикраси")
        {
            AddHeader("Готові прикраси", "Контроль передачі • виріб отримує та видає клієнту тільки адміністратор");
            Grid.Columns[5].HeaderText = "Передача / завершення";
            AddHandoverFilters();
            AddRow(summary, SizeType.Absolute, 40);
            AddRow(CountLabel, SizeType.Absolute, 32);
            AddRow(Grid, SizeType.Percent, 54);
            var tabs = new TabControl();
            var d = new TabPage("Деталі виробу");
            d.Controls.Add(details);
            tabs.TabPages.Add(d);
            var h = new TabPage("Історія та прочитання сповіщень");
            h.Controls.Add(history);
            tabs.TabPages.Add(h);
            AddRow(tabs, SizeType.Percent, 46);
            var bottom = Actions();
            remind = Button("Нагадати адміністратору", () => Run(() =>
            {
                if (Selected is MasterRepair r)
                {
                    Repository.Remind(r.Id);
                    Reload();
                    MessageBox.Show(this, "Нагадування записано.");
                }
            }), true);
            label = Button("Етикетка PDF", () => Run(() =>
            {
                if (Selected is MasterRepair r)
                    RepairLabelPdf.Save(r, this);
            }));
            bottom.Controls.AddRange(new Control[]
            {
                remind,
                label
            });
            AddRow(bottom, SizeType.Absolute, 54);
            Start();
        }

        public void OpenWaiting()
        {
            Reset();
            SelectQuickFilter("Готово");
        }

        protected override IEnumerable<MasterRepair> Scope(IEnumerable<MasterRepair> rows) => rows.Where(r => r.Ready);

        protected override void AfterFilter(IReadOnlyList<MasterRepair> rows)
        {
            summary.Text = $"Очікують: {AllRows.Count(r => r.Waiting)}  •  Передано: {AllRows.Count(r => r.Handed)}  •  Передано сьогодні: {AllRows.Count(r => MasterRepair.Parse(r.HandoverAt)?.Date == DateTime.Today)}";
        }

        protected override void SelectionChanged()
        {
            var r = Selected;
            details.Text = r == null ? "Оберіть виріб." : ($"{r.Number} — {r.Name}\r\nРобота: {r.WorkType}\r\nМатеріал: {r.Material} {r.Fineness}\r\nЗавершено: {MasterRepair.DateLabel(r.CompletedAt, true)}\r\nПередано: {MasterRepair.DateLabel(r.HandoverAt, true)}\r\nСповіщення: {r.NoticeState}\r\nСтан: {(r.Handed ? "Передано адміністратору" : "Очікує отримання")}");
            Run(() => ShowHistory(history, r));
            remind.Enabled = r != null && r.Waiting && r.Paid;
            label.Enabled = r != null && r.Paid;
        }
    }
}

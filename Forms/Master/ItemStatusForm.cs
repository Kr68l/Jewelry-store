using JewelryStore.Printing;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
namespace JewelryStore.Forms.Master
{
    public class ItemStatusForm : MasterRepairWorkspace
    {
        private readonly TextBox details = DetailsBox(), history = DetailsBox();
        private readonly Button advance, note, send, label;

        public ItemStatusForm() : base("Статус прикраси")
        {
            AddHeader("Статус прикраси", "Активні ремонти • послідовна зміна статусів • історія роботи");
            AddFilters(statuses: new[]
            {
                "Не почато",
                "Прийнято в роботу",
                "В процесі",
                "В роботі"
            });
            AddRow(CountLabel, SizeType.Absolute, 32);
            AddRow(Grid, SizeType.Percent, 49);
            var tabs = new TabControl();
            var d = new TabPage("Деталі заявки");
            d.Controls.Add(details);
            tabs.TabPages.Add(d);
            var h = new TabPage("Історія дій та сповіщень");
            h.Controls.Add(history);
            tabs.TabPages.Add(h);
            AddRow(tabs, SizeType.Percent, 51);
            var b = Actions();
            advance = Button("Наступний статус", () => Run(Advance), true);
            note = Button("Додати примітку", () => Run(() =>
            {
                if (Selected is MasterRepair r)
                {
                    var text = AskText("Робоча примітка");
                    if (text != null)
                    {
                        Repository.AddNote(r.Id, text);
                        Reload();
                    }
                }
            }));
            send = Button("Написати адміну", () => Run(() =>
            {
                if (Selected is MasterRepair r)
                {
                    var text = AskText("Повідомлення адміністратору");
                    if (text != null)
                    {
                        Repository.SendMessage(r.Id, "Admin", text);
                        Reload();
                    }
                }
            }));
            label = Button("Етикетка PDF", () => Run(() =>
            {
                if (Selected is MasterRepair r)
                    RepairLabelPdf.Save(r, this);
            }));
            b.Controls.AddRange(new Control[]
            {
                advance,
                note,
                send,
                label
            });
            AddRow(b, SizeType.Absolute, 90);
            Start();
        }

        protected override IEnumerable<MasterRepair> Scope(IEnumerable<MasterRepair> rows) => System.Linq.Enumerable.Where(rows, r => r.Active);

        protected override void SelectionChanged()
        {
            var r = Selected;
            details.Text = r == null ? "Оберіть заявку." : Describe(r);
            Run(() => ShowHistory(history, r));
            int i = r == null ? -1 : Array.IndexOf(MasterRepository.Statuses, r.Status);
            advance.Enabled = r != null && r.Active && r.Paid && i >= 0 && i < MasterRepository.Statuses.Length - 1;
            advance.Text = advance.Enabled ? (r!.Status switch
            {
                "Не почато" => "Прийняти виріб у роботу",
                "Прийнято в роботу" => "Розпочати ремонт",
                _ => "Завершити ремонт"
            }) : "Зміна статусу недоступна";
            note.Enabled = r != null && r.Active && r.Paid && r.MasterId.HasValue;
            send.Enabled = r != null;
            label.Enabled = r != null && r.Paid;
        }

        private string? AskText(string title)
        {
            using var dialog = new Form
            {
                Text = title,
                Font = Font,
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(540, 250),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12)
            };
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            var input = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                MaxLength = 1000,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Введіть текст..."
            };
            t.Controls.Add(input, 0, 0);
            var buttons = Actions();
            var ok = Button("Зберегти", () => { }, true);
            ok.DialogResult = DialogResult.OK;
            var cancel = Button("Скасувати", () => { });
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.AddRange(new Control[]
            {
                ok,
                cancel
            });
            t.Controls.Add(buttons, 0, 1);
            dialog.Controls.Add(t);
            dialog.CancelButton = cancel;
            return dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(input.Text) ? input.Text.Trim() : null;
        }

        public void OpenRepair(string number)
        {
            Reset();
            OnSearch(number);
        }

        public void OpenCategory(string? status = null, string? urgency = null)
        {
            Reset();
            SelectQuickFilter(status, urgency);
        }

        private void Advance()
        {
            if (!advance.Enabled || Selected is not MasterRepair r)
                return;

            int index = Array.IndexOf(MasterRepository.Statuses, r.Status);
            if (index < 0 || index >= MasterRepository.Statuses.Length - 1)
                return;

            string next = MasterRepository.Statuses[index + 1];
            string question = next == "Прийнято в роботу"
                ? $"Підтверджуєте, що фізично отримали промаркований виріб {r.Number} від адміністратора?"
                : $"{r.Number}: {next}?";
            if (MessageBox.Show(this, question, "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            Repository.Advance(r, next);
            Reload();
            if (next == "Готово")
                MessageBox.Show(this, "Ремонт завершено. Сповіщення записано; виріб доступний у «Готові прикраси».");
        }
    }
}

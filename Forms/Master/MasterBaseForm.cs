using System;
using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    // ВРЕМЕННЫЙ каркас окна мастера (шапка + боковое меню + ContentPanel).
    // Когда пришлёшь UI/BaseShellForm.cs и UI/Navigator.cs — заменим наследование
    // этого класса на твой реальный BaseShellForm.
    public class MasterBaseForm : Form
    {
        protected Panel ContentPanel { get; }
        private readonly FlowLayoutPanel _menuPanel;

        protected MasterBaseForm(string activeMenuItem)
        {
            Text = "JewelryStore — Майстер";
            Width = 1200;
            Height = 800;
            StartPosition = FormStartPosition.CenterScreen;

            var headerLabel = new Label
            {
                Text = "Майстер з ремонту ▾",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Location = new Point(20, 15)
            };

            var sideMenu = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Color.FromArgb(245, 247, 250)
            };

            _menuPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Top = 70
            };

            AddMenuButton("Головна", activeMenuItem, () => OpenForm(new MasterHomeForm()));
            AddMenuButton("Віддати прикрасу", activeMenuItem, () => OpenForm(new GiveItemForm()));
            AddMenuButton("Статус прикраси", activeMenuItem, () => OpenForm(new ItemStatusForm()));
            AddMenuButton("Звіти", activeMenuItem, () => OpenForm(new MasterReportsForm()));

            sideMenu.Controls.Add(_menuPanel);

            ContentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(0, 70, 0, 0)
            };

            Controls.Add(ContentPanel);
            Controls.Add(sideMenu);
            Controls.Add(headerLabel);
            headerLabel.BringToFront();
        }

        private void AddMenuButton(string text, string activeMenuItem, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                Width = 200,
                Height = 40,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = text == activeMenuItem ? Color.FromArgb(219, 234, 254) : Color.Transparent
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => onClick();
            _menuPanel.Controls.Add(button);
        }

        private void OpenForm(Form form)
        {
            if (form.GetType() == GetType())
            {
                form.Dispose();
                return;
            }

            form.Show();
            Hide();
            form.FormClosed += (s, e) => Close();
        }
    }
}
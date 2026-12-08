using System;
using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterBaseForm : Form
    {
        private static bool exiting;
        protected Panel ContentPanel { get; }
        private readonly FlowLayoutPanel _menuPanel;
        private readonly TextBox _searchBox;
        private readonly Label _shiftTimeLabel;
        private readonly Label _shiftDetailsLabel;
        private readonly System.Windows.Forms.Timer _shiftRefreshTimer;

        protected MasterBaseForm(string activeMenuItem)
        {
            Text = "JewelryStore — Майстер";
            Width = 1200;
            Height = 800;
            StartPosition = FormStartPosition.CenterScreen;

            // --- Шапка: заголовок + пошук (доступний на кожній сторінці) ---
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.White
            };

            var headerLabel = new Label
            {
                Text = "Майстер з ремонту ▾",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Location = new Point(20, 15)
            };

            _searchBox = new TextBox
            {
                PlaceholderText = "Пошук за назвою, № заявки, статусом...",
                Location = new Point(300, 20),
                Width = 400
            };
            _searchBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    OnSearch(_searchBox.Text.Trim());
                    e.SuppressKeyPress = true;
                }
            };

            var searchButton = new Button { Text = "Пошук", Location = new Point(710, 19), Width = 90, Height = 27 };
            searchButton.Click += (s, e) => OnSearch(_searchBox.Text.Trim());

            headerPanel.Controls.Add(headerLabel);
            headerPanel.Controls.Add(_searchBox);
            headerPanel.Controls.Add(searchButton);

            // --- Бокове меню ---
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
                Padding = new Padding(0, 10, 0, 0)
            };

            AddMenuButton("Головна", activeMenuItem, () => Navigator.Open<MasterHomeForm>(this));
            AddMenuButton("Оцінка виробу", activeMenuItem, () => Navigator.Open<RepairEstimateForm>(this));
            AddMenuButton("Готові прикраси", activeMenuItem, () => Navigator.Open<GiveItemForm>(this));
            AddMenuButton("Статус прикраси", activeMenuItem, () => Navigator.Open<ItemStatusForm>(this));
            AddMenuButton("Звіти", activeMenuItem, () => Navigator.Open<MasterReportsForm>(this));

            // --- Виджет зміни (внизу лівої панелі, як у адміна) ---
            var shiftPanel = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(12, 8, 8, 8) };

            var dot = new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(34, 197, 94),
                Font = new Font("Segoe UI", 8),
                AutoSize = true,
                Location = new Point(0, 2)
            };

            _shiftTimeLabel = new Label
            {
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(34, 197, 94),
                AutoSize = true,
                Location = new Point(16, 0)
            };

            _shiftDetailsLabel = new Label
            {
                Font = new Font("Segoe UI", 8),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(0, 22)
            };

            shiftPanel.Controls.Add(dot);
            shiftPanel.Controls.Add(_shiftTimeLabel);
            shiftPanel.Controls.Add(_shiftDetailsLabel);

            sideMenu.Controls.Add(_menuPanel);
            sideMenu.Controls.Add(shiftPanel);

            ContentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true };

            Controls.Add(ContentPanel);
            Controls.Add(sideMenu);
            Controls.Add(headerPanel);

            // Обновляем виджет раз в секунду, как у админа
            _shiftRefreshTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _shiftRefreshTimer.Tick += (s, e) => RefreshShiftWidget();
            _shiftRefreshTimer.Start();
            RefreshShiftWidget();

            Navigator.Register(this);
            VisibleChanged += (s, e) => { if (Visible) _shiftRefreshTimer.Start(); else _shiftRefreshTimer.Stop(); };
            FormClosed += (s, e) => { _shiftRefreshTimer.Dispose(); if (!exiting) { exiting = true; Application.Exit(); } };
        }

        private void RefreshShiftWidget()
        {
            _shiftTimeLabel.Text = $"Зміна: {ShiftTracker.Format(ShiftTracker.Elapsed)}";
            _shiftDetailsLabel.Text =
                $"з {ShiftTracker.StartedAt:HH:mm} • сьогодні: {ShiftTracker.FormatShort(ShiftTracker.TodayTotal)}";

        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UiHelper.ScaleFonts(this, 1.05f);
        }
        protected virtual void OnSearch(string query) { }

        private void AddMenuButton(string text, string activeMenuItem, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                Width = 200,
                Height = 40,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = text == activeMenuItem ? Color.FromArgb(219, 234, 254) : Color.Transparent,
                Margin = new Padding(10, 2, 10, 2)
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => onClick();
            _menuPanel.Controls.Add(button);
        }

    }
}

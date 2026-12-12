using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterBaseForm : Form
    {
        protected Panel ContentPanel { get; }
        private readonly FlowLayoutPanel _menuPanel;
        private readonly TextBox _searchBox;
        private readonly Label _shiftTimeLabel;
        private readonly Label _shiftDetailsLabel;
        private readonly System.Windows.Forms.Timer _shiftRefreshTimer;

        private readonly List<Button> _reportSubButtons = new();
        private Button? _reportsToggleButton;
        private bool _reportsExpanded;

        protected MasterBaseForm(string activeMenuItem)
        {
            Text = "JewelryStore — Майстер";
            Font = new Font("Segoe UI", 12);
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(1100, 760);
            Width = 1280;
            Height = 860;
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
                Text = "Майстер з ремонту",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Location = new Point(20, 15)
            };

            _searchBox = new TextBox
            {
                PlaceholderText = "Пошук за назвою, № заявки, статусом...",
                Location = new Point(335, 20),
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

            var searchButton = new Button { Text = "Пошук", Location = new Point(745, 19), Width = 105, Height = 36 };
            searchButton.Click += (s, e) => OnSearch(_searchBox.Text.Trim());

            headerPanel.Controls.Add(headerLabel);
            headerPanel.Controls.Add(_searchBox);
            headerPanel.Controls.Add(searchButton);

            var logoutButton = new Button
            {
                Text = "Вийти",
                Dock = DockStyle.Right,
                Width = 120,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            logoutButton.FlatAppearance.BorderSize = 0;
            logoutButton.Click += (_, _) => Navigator.Logout(this);
            headerPanel.Controls.Add(logoutButton);
            bool useHeaderSearch = activeMenuItem == "Звіти";
            _searchBox.Visible = searchButton.Visible = useHeaderSearch;

            // --- Бокове меню ---
            var sideMenu = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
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
            AddMenuButton("Статус прикраси", activeMenuItem, () => Navigator.Open<ItemStatusForm>(this));
            AddMenuButton("Готові прикраси", activeMenuItem, () => Navigator.Open<GiveItemForm>(this));
            AddReportsMenu(activeMenuItem);

            // --- Виджет зміни (внизу лівої панелі, як у адміна) ---
            var shiftPanel = new Panel { Dock = DockStyle.Bottom, Height = 80, Padding = new Padding(12, 8, 8, 8) };

            var dot = new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(34, 197, 94),
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(0, 2)
            };

            _shiftTimeLabel = new Label
            {
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(34, 197, 94),
                AutoSize = true,
                Location = new Point(16, 0)
            };

            _shiftDetailsLabel = new Label
            {
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(0, 30)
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
            Disposed += (_, _) => _shiftRefreshTimer.Dispose();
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
            UiHelper.ScaleFonts(this, 1f);
        }
        protected virtual void OnSearch(string query) { }

        private void AddMenuButton(string text, string activeMenuItem, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                Width = 220,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = text == activeMenuItem ? Color.FromArgb(219, 234, 254) : Color.Transparent,
                Margin = new Padding(10, 2, 10, 2)
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => onClick();
            _menuPanel.Controls.Add(button);
        }

        private void AddReportsMenu(string activeMenuItem)
        {
            _reportsExpanded = activeMenuItem == "Звіти";

            _reportsToggleButton = new Button
            {
                Text = "Звіти  " + (_reportsExpanded ? "▴" : "▾"),
                Width = 220,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = _reportsExpanded ? Color.FromArgb(219, 234, 254) : Color.Transparent,
                Margin = new Padding(10, 2, 10, 2)
            };
            _reportsToggleButton.FlatAppearance.BorderSize = 0;
            _reportsToggleButton.Click += (s, e) => ToggleReportsMenu();
            _menuPanel.Controls.Add(_reportsToggleButton);

            foreach (var (id, title) in MasterReportsForm.MasterReportMenuItems)
            {
                var sub = new Button
                {
                    Text = "    " + title,
                    Width = 220,
                    Height = 40,
                    TextAlign = ContentAlignment.MiddleLeft,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(90, 90, 90),
                    Font = new Font("Segoe UI", 10.5f),
                    Margin = new Padding(10, 1, 10, 1),
                    Visible = _reportsExpanded
                };
                sub.FlatAppearance.BorderSize = 0;
                sub.Click += (s, e) =>
                {
                    // Якщо ми ВЖЕ у вікні звітів — перемикаємо звіт напряму в ньому,
                    // без повторного відкриття через Navigator (інакше, якщо вікно вже
                    // активне, нічого не відбувається — фокус і так на ньому).
                    if (this is MasterReportsForm reportsForm)
                    {
                        reportsForm.ShowReport(id);
                    }
                    else
                    {
                        Navigator.Open<MasterReportsForm>(this, page => page.ShowReport(id));
                    }
                };
                _menuPanel.Controls.Add(sub);
                _reportSubButtons.Add(sub);
            }
        }

        private void ToggleReportsMenu()
        {
            _reportsExpanded = !_reportsExpanded;

            foreach (var button in _reportSubButtons)
                button.Visible = _reportsExpanded;

            _reportsToggleButton!.Text = "Звіти  " + (_reportsExpanded ? "▴" : "▾");
        }
    }
}
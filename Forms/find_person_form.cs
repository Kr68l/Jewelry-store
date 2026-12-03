using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore
{
    public class CreateRepairOrderForm : BaseShellForm
    {
        private readonly AdminRepository repository = new();


        private readonly Label orderLabel = new();

        private readonly TextBox clientSearch = new();
        private readonly ListBox clientList = new();
        private readonly Label chosenClientLabel = new();

        private readonly ComboBox purchaseBox = new();
        private readonly ComboBox itemTypeBox = new();
        private readonly ComboBox materialBox = new();
        private readonly TextBox finenessBox = new();

        private readonly ComboBox workTypeBox = new();
        private readonly TextBox amountBox = new();
        private readonly TextBox problemBox = new();
        private readonly TextBox notesBox = new();

        private readonly DateTimePicker receivedDate = new();
        private readonly DateTimePicker readyDate = new();

        private readonly CheckBox agreedCheck = new();
        private readonly CheckBox paidCheck = new();

        private readonly Button addClientButton = new();
        private readonly Button saveButton = new();
        private readonly Button newButton = new();
        private readonly Button printPickupButton = new();
        private readonly Button printPaymentButton = new();

        private readonly DataGridView ordersGrid = new();

        private DemoCustomer? chosenClient;
        private RepairOrderRecord? savedOrder;
        private RepairOrderRecord? printOrder;

        private bool resetting;

        public CreateRepairOrderForm() : base(selectedMenuIndex: 4)
        {
            Text = "JewelryStore - Оформлення ремонту";
            StartPosition = FormStartPosition.CenterScreen;

            Size = new Size(1380, 850);
            MinimumSize = new Size(1150, 720);

            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
            LoadClients();
            LoadOrders();
            VisibleChanged += (s, e) => { if (Visible) { if (savedOrder == null) LoadClients(chosenClient?.Id); LoadOrders(); } };
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = background
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 70));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 75));

            contentHost.Controls.Add(root);

            var header = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = background
            };

            root.Controls.Add(header, 0, 0);

            header.Controls.Add(new Label
            {
                Text = "Оформлення заявки на ремонт",
                Dock = DockStyle.Top,
                Height = 38,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = textColor
            });

            orderLabel.Text =
                "Нова заявка | Вартість ремонту вже погоджена з майстром";

            orderLabel.Dock = DockStyle.Bottom;
            orderLabel.Height = 25;
            orderLabel.ForeColor = Color.Gray;

            header.Controls.Add(orderLabel);

            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = background
            };

            root.Controls.Add(scroll, 0, 1);

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 995,
                ColumnCount = 1,
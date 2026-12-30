using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PadelArena
{
    class MainForm : Form
    {
        readonly Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Ui.CanvasColor, Padding = new Padding(24) };
        readonly Dictionary<string, Button> links = new Dictionary<string, Button>();
        Form current;

        public MainForm()
        {
            Text = "Court Manager | " + Session.Name;
            Ui.Style(this);
            ClientSize = new Size(1200, 760);
            StartPosition = FormStartPosition.CenterScreen;
            var sidebar = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Ui.Navy, Padding = new Padding(12, 20, 12, 12) };
            var brand = new Label { Text = "Court Manager", Dock = DockStyle.Top, Height = 52, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 17), Padding = new Padding(8, 0, 0, 0) };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            sidebar.Controls.Add(nav);
            sidebar.Controls.Add(brand);
            Link(nav, "Dashboard", null);
            Link(nav, "Bookings", () => new BookingForm());
            Link(nav, "Checkout", () => new CheckoutForm());
            Link(nav, "Customers", () => Screens.Customers());
            if (Session.Role == "Admin")
            {
                Link(nav, "Courts", () => Screens.Courts());
                Link(nav, "Sports", () => Screens.Sports());
                Link(nav, "Equipment", () => Screens.Equipment());
                Link(nav, "Staff", () => Screens.Staff());
            }
            Link(nav, "Reports", () => new ReportForm());
            Controls.Add(host);
            Controls.Add(sidebar);
            Load += (s, e) => Navigate("Dashboard", null);
        }

        void Link(FlowLayoutPanel nav, string name, Func<Form> create)
        {
            var button = new Button { Text = name, Width = 176, Height = 44, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Ui.Navy, Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Click += (s, e) => Navigate(name, create);
            links.Add(name, button);
            nav.Controls.Add(button);
        }

        void Navigate(string name, Func<Form> create)
        {
            Db.Try(() =>
            {
                Form next = create == null ? null : create();
                if (current != null) { host.Controls.Remove(current); current.Dispose(); current = null; }
                host.Controls.Clear();
                foreach (var link in links) link.Value.BackColor = link.Key == name ? Ui.Blue : Ui.Navy;
                if (next == null) ShowDashboard();
                else
                {
                    current = next;
                    current.TopLevel = false;
                    current.FormBorderStyle = FormBorderStyle.None;
                    current.Dock = DockStyle.Fill;
                    current.MinimumSize = Size.Empty;
                    var page = new Panel { Dock = DockStyle.Fill, BackColor = Ui.CanvasColor };
                    page.Controls.Add(current);
                    if (name != "Checkout")
                        page.Controls.Add(new Label { Text = name, Dock = DockStyle.Top, Height = 58,
                            Font = new Font("Segoe UI Semibold", 25), ForeColor = Ui.Navy });
                    host.Controls.Add(page);
                    current.Show();
                }
            }, null);
        }

        void ShowDashboard()
        {
            var data = Db.Query("SELECT (SELECT COUNT(*) FROM Bookings WHERE BookingDate=CAST(GETDATE() AS date) AND Status <> 'Cancelled') AS Today, " +
                "(SELECT COUNT(DISTINCT CourtId) FROM Bookings WHERE BookingDate=CAST(GETDATE() AS date) AND Status <> 'Cancelled' AND CAST(GETDATE() AS time)>=StartTime AND CAST(GETDATE() AS time)<EndTime) AS Active, " +
                "(SELECT COUNT(*) FROM Courts) AS Courts, (SELECT ISNULL(SUM(Amount),0) FROM Payments WHERE CAST(PaidOn AS date)=CAST(GETDATE() AS date)) AS Revenue, " +
                "(SELECT COUNT(*) FROM vw_BookingBill WHERE Balance>0 AND Status <> 'Cancelled') AS Unpaid").Rows[0];
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Ui.CanvasColor };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var header = new Panel { Dock = DockStyle.Fill };
            header.Controls.Add(new Label { Text = "Dashboard", Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 25), ForeColor = Ui.Navy });
            var add = Ui.Button("+ New booking", (s, e) => Navigate("Bookings", () => new BookingForm()));
            add.Dock = DockStyle.Right;
            header.Controls.Add(add);
            var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
            for (int i = 0; i < 4; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            string[] labels = { "Today's bookings", "Courts in use", "Revenue today", "Unpaid" };
            string[] values = { data["Today"].ToString(), data["Active"] + " / " + data["Courts"], "Rs " + Convert.ToDecimal(data["Revenue"]).ToString("N0"), data["Unpaid"].ToString() };
            for (int i = 0; i < 4; i++)
            {
                var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16), Margin = new Padding(0, 0, 12, 12) };
                card.Paint += Ui.CardBorder;
                card.Controls.Add(new Label { Text = values[i], Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 21), ForeColor = Ui.Navy });
                card.Controls.Add(new Label { Text = labels[i], Dock = DockStyle.Top, Height = 24, ForeColor = Ui.Muted });
                cards.Controls.Add(card, i, 0);
            }
            var table = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16) };
            table.Paint += Ui.CardBorder;
            var grid = Ui.Grid();
            grid.DataSource = Db.Query("SELECT StartTime AS [Time], Customer, CourtName AS Court, Status, Total, Balance FROM vw_BookingBill WHERE BookingDate=CAST(GETDATE() AS date) ORDER BY StartTime");
            table.Controls.Add(grid);
            table.Controls.Add(new Label { Text = "Today's bookings", Dock = DockStyle.Top, Height = 36, Font = new Font("Segoe UI Semibold", 13), ForeColor = Ui.Navy });
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(cards, 0, 1);
            layout.Controls.Add(table, 0, 2);
            host.Controls.Add(layout);
        }
    }

    class CheckoutForm : Form
    {
        readonly DataGridView bookings = Ui.Grid();
        public CheckoutForm()
        {
            Text = "Checkout";
            Ui.Style(this);
            var heading = new Label { Text = "Checkout", Dock = DockStyle.Top, Height = 62,
                Font = new Font("Segoe UI Semibold", 25), ForeColor = Ui.Navy };
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16) };
            card.Paint += Ui.CardBorder;
            card.Controls.Add(bookings);
            card.Controls.Add(new Label { Text = "Select a booking to review bill items and record payment", Dock = DockStyle.Top,
                Height = 38, Font = new Font("Segoe UI Semibold", 12), ForeColor = Ui.Navy });
            card.Controls.Add(Ui.Bar(Ui.Button("Open checkout", (s, e) => Open())));
            Controls.Add(card);
            Controls.Add(heading);
            bookings.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Open(); };
            Load += (s, e) => Reload();
        }
        void Reload()
        {
            Db.Try(() => bookings.DataSource = Db.Query("SELECT BookingId, Customer, CourtName AS Court, BookingDate AS [Date], Total, Paid, Balance FROM vw_BookingBill WHERE Status <> 'Cancelled' ORDER BY BookingDate DESC, StartTime"), null);
            bookings.ClearSelection();
        }
        void Open()
        {
            if (bookings.SelectedRows.Count == 0) { Ui.Error("Select a booking first."); return; }
            int id = (int)bookings.SelectedRows[0].Cells["BookingId"].Value;
            using (var bill = new BillForm(id)) bill.ShowDialog(this);
            Reload();
        }
    }
}

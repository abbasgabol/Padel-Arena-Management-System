using System.Drawing;
using System.Windows.Forms;

namespace PadelArena
{
    // Equipment rentals and payments for one booking
    class BillForm : Form
    {
        readonly int bookingId;
        readonly Label total = new Label
        {
            Dock = DockStyle.Top, Height = 40, Font = new Font("Segoe UI", 11), Padding = new Padding(8)
        };
        readonly ComboBox item = Ui.Lookup(
            "SELECT EquipmentId AS Id, ItemName AS Name FROM Equipment ORDER BY ItemName");
        readonly NumericUpDown quantity = new NumericUpDown { Minimum = 1, Maximum = 100 };
        readonly TextBox amount = new TextBox();
        readonly ComboBox method = Ui.Choice("Cash", "Card", "Online");
        readonly DataGridView rentals = Ui.Grid();
        readonly DataGridView payments = Ui.Grid();

        public BillForm(int bookingId)
        {
            this.bookingId = bookingId;
            Text = "Equipment and payment - booking " + bookingId;
            Ui.Style(this);
            ClientSize = new Size(760, 600);
            StartPosition = FormStartPosition.CenterParent;

            ClientSize = new Size(1000, 620);
            var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(16) };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            var itemsCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0) };
            itemsCard.Paint += Ui.CardBorder;
            var tabs = new TabControl { Dock = DockStyle.Fill };
            var rentalTab = new TabPage("Bill items");
            rentalTab.Controls.Add(rentals);
            rentalTab.Controls.Add(Ui.Bar(Ui.Field("Item", item), Ui.Field("Quantity", quantity),
                Ui.Button("Rent", (s, e) => Rent()),
                Ui.Button("Mark returned", (s, e) => ChangeRental("UPDATE Rentals SET Returned = 1 WHERE RentalId = @id", "Item returned.")),
                Ui.Button("Remove", (s, e) => ChangeRental("DELETE FROM Rentals WHERE RentalId = @id", "Rental removed."))));
            var paymentTab = new TabPage("Payment history");
            paymentTab.Controls.Add(payments);
            tabs.TabPages.Add(rentalTab);
            tabs.TabPages.Add(paymentTab);
            itemsCard.Controls.Add(tabs);
            var paymentCard = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = new Padding(16) };
            paymentCard.Paint += Ui.CardBorder;
            paymentCard.Controls.Add(new Label { Text = "Payment", AutoSize = true, Font = new Font("Segoe UI Semibold", 15), ForeColor = Ui.Navy });
            total.Dock = DockStyle.None;
            total.Size = new Size(280, 125);
            total.Font = new Font("Segoe UI Semibold", 11);
            total.ForeColor = Ui.Navy;
            paymentCard.Controls.Add(total);
            paymentCard.Controls.Add(Ui.Field("Amount (Rs.)", amount));
            paymentCard.Controls.Add(Ui.Field("Method", method));
            paymentCard.Controls.Add(Ui.Button("Add payment", (s, e) => Pay()));
            columns.Controls.Add(itemsCard, 0, 0);
            columns.Controls.Add(paymentCard, 1, 0);
            Controls.Add(columns);
            Load += (s, e) => Reload();
        }

        void Reload()
        {
            Db.Try(() =>
            {
                var bill = Db.Query("SELECT * FROM vw_BookingBill WHERE BookingId = @id", "@id", bookingId).Rows[0];
                total.Text = string.Format("{0}:  Court {1} + Equipment {2} = Total {3}   Paid {4}   Balance {5}",
                    bill["Customer"], bill["CourtCharge"], bill["EquipmentCharge"],
                    bill["Total"], bill["Paid"], bill["Balance"]);
                rentals.DataSource = Db.Query(
                    "SELECT r.RentalId, e.ItemName, r.Quantity, r.UnitPrice, r.Returned " +
                    "FROM Rentals r JOIN Equipment e ON e.EquipmentId = r.EquipmentId " +
                    "WHERE r.BookingId = @id", "@id", bookingId);
                payments.DataSource = Db.Query(
                    "SELECT PaymentId, Amount, Method, PaidOn FROM Payments WHERE BookingId = @id",
                    "@id", bookingId);
            }, null);
        }

        void Rent()
        {
            if (item.SelectedValue == null) { Ui.Error("Add equipment first."); return; }
            if (Db.Try(() => Db.Execute("EXEC usp_AddRental @b, @e, @q",
                    "@b", bookingId, "@e", item.SelectedValue, "@q", (int)quantity.Value), "Equipment added."))
                Reload();
        }

        void ChangeRental(string sql, string message)
        {
            if (rentals.CurrentRow == null) { Ui.Error("Select a rental first."); return; }
            int id = (int)rentals.CurrentRow.Cells["RentalId"].Value;
            if (Db.Try(() => Db.Execute(sql, "@id", id), message)) Reload();
        }

        void Pay()
        {
            decimal value;
            if (!decimal.TryParse(amount.Text.Trim(), out value) || value <= 0)
            {
                Ui.Error("Enter an amount greater than zero.");
                return;
            }
            if (Db.Try(() => Db.Execute("EXEC usp_AddPayment @b, @a, @m",
                    "@b", bookingId, "@a", value, "@m", method.Text), "Payment saved."))
            {
                amount.Clear();
                Reload();
            }
        }
    }
}

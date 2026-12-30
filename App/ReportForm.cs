using System.Drawing;
using System.Windows.Forms;

namespace PadelArena
{
    class ReportForm : Form
    {
        static readonly string[,] Reports =
        {
            { "Daily revenue",
              "SELECT CAST(PaidOn AS DATE) AS Day, COUNT(*) AS Payments, SUM(Amount) AS Revenue " +
              "FROM Payments GROUP BY CAST(PaidOn AS DATE) ORDER BY Day DESC" },
            { "Monthly revenue",
              "SELECT YEAR(PaidOn) AS [Year], MONTH(PaidOn) AS [Month], SUM(Amount) AS Revenue " +
              "FROM Payments GROUP BY YEAR(PaidOn), MONTH(PaidOn) ORDER BY [Year] DESC, [Month] DESC" },
            { "Most booked courts",
              "SELECT c.CourtName, COUNT(b.BookingId) AS Bookings FROM Courts c " +
              "LEFT JOIN Bookings b ON b.CourtId = c.CourtId AND b.Status <> 'Cancelled' " +
              "GROUP BY c.CourtName ORDER BY Bookings DESC" },
            { "Busiest hours",
              "SELECT DATEPART(HOUR, StartTime) AS StartHour, COUNT(*) AS Bookings FROM Bookings " +
              "WHERE Status <> 'Cancelled' GROUP BY DATEPART(HOUR, StartTime) ORDER BY Bookings DESC" },
            { "Repeat customers (2 or more bookings)",
              "SELECT c.FullName, c.Phone, COUNT(*) AS Bookings FROM Customers c " +
              "JOIN Bookings b ON b.CustomerId = c.CustomerId WHERE b.Status <> 'Cancelled' " +
              "GROUP BY c.FullName, c.Phone HAVING COUNT(*) >= 2 ORDER BY Bookings DESC" },
            { "Unpaid balances",
              "SELECT BookingId, Customer, Phone, BookingDate, Total, Paid, Balance " +
              "FROM vw_BookingBill WHERE Balance > 0 ORDER BY BookingDate" }
        };

        readonly ComboBox choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly DataGridView grid = Ui.Grid();

        public ReportForm()
        {
            Text = "Reports";
            Ui.Style(this);
            ClientSize = new Size(800, 480);
            StartPosition = FormStartPosition.CenterParent;

            for (int i = 0; i < Reports.GetLength(0); i++) choice.Items.Add(Reports[i, 0]);
            choice.SelectedIndexChanged += (s, e) =>
                Db.Try(() => grid.DataSource = Db.Query(Reports[choice.SelectedIndex, 1]), null);

            var field = Ui.Field("Report", choice);
            choice.Width = 280;
            Controls.Add(grid);
            Controls.Add(Ui.Bar(field));
            Load += (s, e) => choice.SelectedIndex = 0;
        }
    }
}

using System;
using System.Drawing;
using System.Data;
using System.Windows.Forms;

namespace PadelArena
{
    class BookingForm : Form
    {
        readonly ComboBox customer = Ui.Lookup(
            "SELECT CustomerId AS Id, FullName + ' (' + Phone + ')' AS Name FROM Customers ORDER BY FullName");
        readonly ComboBox court = Ui.Lookup(
            "SELECT CourtId AS Id, CourtName AS Name FROM Courts ORDER BY CourtName");
        readonly DateTimePicker date = new DateTimePicker { Format = DateTimePickerFormat.Short };
        readonly DateTimePicker start = TimeBox(18);
        readonly DateTimePicker end = TimeBox(19);
        readonly ComboBox status = Ui.Choice("Booked", "Completed", "Cancelled");
        readonly DataGridView grid = Ui.Grid();
        readonly DataGridView schedule = Ui.Grid();
        readonly Panel scheduleCard = new Panel { Dock = DockStyle.Top, Height = 225, BackColor = Color.White, Padding = new Padding(12) };
        int selectedId;

        static DateTimePicker TimeBox(int hour)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm",
                ShowUpDown = true, Value = DateTime.Today.AddHours(hour)
            };
        }

        public BookingForm()
        {
            Text = "Bookings";
            Ui.Style(this);
            ClientSize = new Size(1080, 560);
            StartPosition = FormStartPosition.CenterParent;

            Controls.Add(grid);
            Controls.Add(Ui.Bar(
                Ui.Button("New booking", (s, e) => Save(0)),
                Ui.Button("Update", (s, e) => { if (HasSelection()) Save(selectedId); }),
                Ui.Button("Delete", (s, e) => Remove()),
                Ui.Button("Equipment and payment", (s, e) => OpenBill()),
                Ui.Button("Clear", (s, e) => ClearInputs())));
            Controls.Add(Ui.Bar(
                Ui.Field("Customer", customer), Ui.Field("Court", court), Ui.Field("Date", date),
                Ui.Field("Start", start), Ui.Field("End", end), Ui.Field("Status", status)));
            scheduleCard.Paint += Ui.CardBorder;
            scheduleCard.Controls.Add(schedule);
            scheduleCard.Controls.Add(new Label { Text = "Court schedule", Dock = DockStyle.Top, Height = 30,
                Font = new Font("Segoe UI Semibold", 12), ForeColor = Ui.Navy });
            Controls.Add(scheduleCard);
            date.ValueChanged += (s, e) => LoadSchedule();
            schedule.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 1) return;
                var courtId = schedule.Columns[e.ColumnIndex].Tag;
                if (courtId == null) return;
                court.SelectedValue = courtId;
                start.Value = DateTime.Today.AddHours(15 + e.RowIndex);
                end.Value = start.Value.AddHours(1);
                string id = Convert.ToString(schedule.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag);
                if (id != "")
                    foreach (DataGridViewRow row in grid.Rows)
                        if (Convert.ToString(row.Cells["BookingId"].Value) == id) { Fill(row); break; }
            };

            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) Fill(grid.Rows[e.RowIndex]); };
            Load += (s, e) => { LoadRows(); ClearInputs(); };
        }

        void LoadRows()
        {
            Db.Try(() =>
            {
                grid.DataSource = Db.Query(
                    "SELECT * FROM vw_BookingBill ORDER BY BookingDate DESC, StartTime");
                Ui.Hide(grid, "CustomerId", "CourtId", "Phone", "SportName");
                grid.ClearSelection();
                LoadSchedule();
            }, null);
        }

        void LoadSchedule()
        {
            Db.Try(() =>
            {
                var courts = Db.Query("SELECT CourtId, CourtName FROM Courts ORDER BY CourtName");
                var slots = Db.Query("SELECT BookingId, CourtId, Customer, StartTime, EndTime, Paid, Balance FROM vw_BookingBill WHERE BookingDate=@d AND Status <> 'Cancelled'", "@d", date.Value.Date);
                schedule.Rows.Clear();
                schedule.Columns.Clear();
                schedule.Columns.Add("Hour", "Time");
                foreach (DataRow c in courts.Rows)
                {
                    int index = schedule.Columns.Add("Court" + c["CourtId"], c["CourtName"].ToString());
                    schedule.Columns[index].Tag = c["CourtId"];
                    schedule.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
                }
                for (int hour = 15; hour <= 23; hour++)
                {
                    int rowIndex = schedule.Rows.Add();
                    var row = schedule.Rows[rowIndex];
                    row.Cells[0].Value = DateTime.Today.AddHours(hour).ToString("h tt");
                    for (int col = 1; col < schedule.Columns.Count; col++)
                    {
                        var cell = row.Cells[col];
                        cell.Value = "Free";
                        foreach (DataRow slot in slots.Rows)
                        {
                            if (!Equals(slot["CourtId"], schedule.Columns[col].Tag)) continue;
                            var startTime = (TimeSpan)slot["StartTime"];
                            var endTime = (TimeSpan)slot["EndTime"];
                            if (startTime.TotalHours < hour + 1 && endTime.TotalHours > hour)
                            {
                                cell.Value = slot["Customer"] + (Convert.ToDecimal(slot["Balance"]) > 0 ? " · Unpaid" : " · Paid");
                                cell.Tag = slot["BookingId"];
                                cell.Style.BackColor = Convert.ToDecimal(slot["Balance"]) > 0 ? Color.FromArgb(255, 237, 213) : Color.FromArgb(219, 234, 254);
                                break;
                            }
                        }
                    }
                }
            }, null);
        }

        void Fill(DataGridViewRow row)
        {
            selectedId = (int)row.Cells["BookingId"].Value;
            customer.SelectedValue = row.Cells["CustomerId"].Value;
            court.SelectedValue = row.Cells["CourtId"].Value;
            date.Value = (DateTime)row.Cells["BookingDate"].Value;
            start.Value = DateTime.Today + (TimeSpan)row.Cells["StartTime"].Value;
            end.Value = DateTime.Today + (TimeSpan)row.Cells["EndTime"].Value;
            status.SelectedItem = row.Cells["Status"].Value.ToString();
        }

        void ClearInputs()
        {
            selectedId = 0;
            date.Value = DateTime.Today;
            start.Value = DateTime.Today.AddHours(18);
            end.Value = DateTime.Today.AddHours(19);
            status.SelectedIndex = 0;
            grid.ClearSelection();
        }

        bool HasSelection()
        {
            if (selectedId != 0) return true;
            Ui.Error("Select a booking first.");
            return false;
        }

        // Keeps hours and minutes only
        static TimeSpan Time(DateTimePicker box)
        {
            return new TimeSpan(box.Value.Hour, box.Value.Minute, 0);
        }

        void Save(int id)
        {
            if (customer.SelectedValue == null || court.SelectedValue == null)
            {
                Ui.Error("Add a customer and a court first.");
                return;
            }
            if (id == 0 && date.Value.Date < DateTime.Today)
            {
                Ui.Error("A new booking cannot be in the past.");
                return;
            }
            if (Time(end) <= Time(start))
            {
                Ui.Error("End time must be after start time.");
                return;
            }

            bool saved = Db.Try(() => Db.Execute(
                "EXEC usp_SaveBooking @id, @customer, @court, @staff, @date, @start, @end, @status",
                "@id", id, "@customer", customer.SelectedValue, "@court", court.SelectedValue,
                "@staff", Session.StaffId, "@date", date.Value.Date,
                "@start", Time(start), "@end", Time(end), "@status", status.Text),
                "Booking saved.");
            if (saved) { LoadRows(); ClearInputs(); }
        }

        void Remove()
        {
            if (!HasSelection() || !Ui.Confirm("Delete this booking?")) return;
            // Bookings with payments are protected by the foreign key: cancel them instead
            if (Db.Try(() => Db.Execute("DELETE FROM Bookings WHERE BookingId = @id", "@id", selectedId),
                       "Booking deleted."))
            {
                LoadRows();
                ClearInputs();
            }
        }

        void OpenBill()
        {
            if (!HasSelection()) return;
            using (var bill = new BillForm(selectedId)) bill.ShowDialog(this);
            LoadRows();
            ClearInputs();
        }
    }
}

using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace PadelArena
{
    // All database access goes through this class (ADO.NET with parameters)
    static class Db
    {
        static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["PadelDb"].ConnectionString; }
        }

        static SqlCommand Build(SqlConnection con, string sql, object[] args)
        {
            var cmd = new SqlCommand(sql, con);
            // args come in pairs: "@Name", value
            for (int i = 0; i < args.Length; i += 2)
                cmd.Parameters.AddWithValue((string)args[i], args[i + 1] ?? DBNull.Value);
            return cmd;
        }

        public static DataTable Query(string sql, params object[] args)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(Build(con, sql, args)))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public static void Execute(string sql, params object[] args)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = Build(con, sql, args))
            {
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Runs an action and shows a clear success or error message
        public static bool Try(Action action, string success)
        {
            try
            {
                action();
                if (success != null) Ui.Info(success);
                return true;
            }
            catch (SqlException ex)
            {
                string message = ex.Message;
                if (ex.Number == 2627 || ex.Number == 2601)
                    message = "A record with this value already exists.";
                else if (ex.Number == 547 && message.Contains("DELETE"))
                    message = "This record is used elsewhere, so it cannot be deleted.";
                else if (ex.Number == 547)
                    message = "A value breaks a database rule. Check phone, price and stock.";
                Ui.Error(message);
                return false;
            }
        }
    }

    // Small helpers for building the screens
    static class Ui
    {
        public static readonly Color Navy = Color.FromArgb(15, 23, 42);
        public static readonly Color Blue = Color.FromArgb(29, 78, 216);
        public static readonly Color Muted = Color.FromArgb(71, 85, 105);
        public static readonly Color CanvasColor = Color.FromArgb(241, 245, 249);
        static readonly Color Ink = Navy;
        static readonly Color Green = Blue;
        static readonly Color Canvas = CanvasColor;
        public static void Style(Form form)
        {
            form.BackColor = Canvas;
            form.ForeColor = Ink;
            form.Font = new System.Drawing.Font("Segoe UI", 9.5f);
            form.MinimumSize = new System.Drawing.Size(720, 440);
        }
        public static void CardBorder(object sender, PaintEventArgs e)
        {
            var control = (Control)sender;
            using (var pen = new Pen(Color.FromArgb(226, 232, 240)))
                e.Graphics.DrawRectangle(pen, 0, 0, control.Width - 1, control.Height - 1);
        }
        public static void Info(string text)
        {
            MessageBox.Show(text, "Padel Arena", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Error(string text)
        {
            MessageBox.Show(text, "Padel Arena", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool Confirm(string text)
        {
            return MessageBox.Show(text, "Please confirm", MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Question) == DialogResult.Yes;
        }

        public static DataGridView Grid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = System.Drawing.Color.White
                , BorderStyle = BorderStyle.None,
                GridColor = Color.FromArgb(226, 232, 240),
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 38,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Blue, ForeColor = Color.White, SelectionBackColor = Blue, SelectionForeColor = Color.White, Font = new System.Drawing.Font("Segoe UI Semibold", 9.5f), Padding = new Padding(8, 0, 8, 0), Alignment = DataGridViewContentAlignment.MiddleLeft, WrapMode = DataGridViewTriState.False },
                DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Ink, SelectionBackColor = Color.FromArgb(219, 234, 254), SelectionForeColor = Ink, Padding = new Padding(4) },
                RowTemplate = { Height = 30 }
            };
        }

        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, AutoSize = true, Height = 34, FlatStyle = FlatStyle.Flat,
                BackColor = Green, ForeColor = Color.White, Padding = new Padding(10, 2, 10, 2), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.MinimumSize = new Size(0, 40);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 64, 175);
            b.Click += click;
            return b;
        }

        public static FlowLayoutPanel Bar(params Control[] controls)
        {
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
            bar.Controls.AddRange(controls);
            return bar;
        }

        // A label above its input box
        public static Control Field(string label, Control input)
        {
            var panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false
            };
            panel.Controls.Add(new Label { Text = label, AutoSize = true });
            input.Width = 160;
            panel.Controls.Add(input);
            return panel;
        }

        public static ComboBox Lookup(string sql)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            // BindingContext lets the list fill before the form is shown
            box.BindingContext = new BindingContext();
            box.DataSource = Db.Query(sql);
            box.ValueMember = "Id";
            box.DisplayMember = "Name";
            return box;
        }

        public static ComboBox Choice(params string[] items)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            box.Items.AddRange(items);
            box.SelectedIndex = 0;
            return box;
        }

        public static void Hide(DataGridView grid, params string[] columns)
        {
            foreach (var name in columns)
                if (grid.Columns.Contains(name)) grid.Columns[name].Visible = false;
        }
    }
}

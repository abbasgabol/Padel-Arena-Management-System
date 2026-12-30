using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PadelArena
{
    enum Kind { Text, OptionalText, Money, Whole, Choice, Lookup, Password }

    class Column
    {
        public string Name;
        public Kind Kind;
        public Control Input;

        public Column(string name, Kind kind, Control input = null)
        {
            Name = name;
            Kind = kind;
            Input = input ?? new TextBox { UseSystemPasswordChar = kind == Kind.Password };
        }
    }

    // One reusable Create / Read / Update / Delete screen for the simple tables
    class CrudForm : Form
    {
        readonly string table, key, listSql, searchColumn;
        readonly Column[] columns;
        readonly DataGridView grid = Ui.Grid();
        readonly TextBox search = new TextBox { Width = 180 };
        int selectedId;

        public CrudForm(string title, string table, string key, string listSql,
                        string searchColumn, params Column[] columns)
        {
            this.table = table;
            this.key = key;
            this.listSql = listSql;
            this.searchColumn = searchColumn;
            this.columns = columns;

            Text = title;
            Ui.Style(this);
            ClientSize = new Size(900, 520);
            StartPosition = FormStartPosition.CenterParent;

            var inputs = Ui.Bar(columns.Select(c => Ui.Field(Label(c), c.Input)).ToArray());
            var buttons = Ui.Bar(
                Ui.Button("Add", (s, e) => Save(true)),
                Ui.Button("Update", (s, e) => Save(false)),
                Ui.Button("Delete", (s, e) => Remove()),
                Ui.Button("Clear", (s, e) => ClearInputs()),
                new Label { Text = "Search:", AutoSize = true, Margin = new Padding(30, 8, 0, 0) },
                search);

            // Controls added last are docked first
            Controls.Add(grid);
            Controls.Add(buttons);
            Controls.Add(inputs);

            search.TextChanged += (s, e) => LoadRows();
            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) Fill(grid.Rows[e.RowIndex]); };
            Load += (s, e) => { LoadRows(); ClearInputs(); };
        }

        static string Label(Column c)
        {
            return c.Kind == Kind.Password ? "Password" : c.Name;
        }

        void LoadRows()
        {
            Db.Try(() =>
            {
                grid.DataSource = Db.Query(
                    "SELECT * FROM (" + listSql + ") q WHERE " + searchColumn +
                    " LIKE @s ORDER BY " + key, "@s", "%" + search.Text.Trim() + "%");
                foreach (var c in columns.Where(c => c.Kind == Kind.Lookup))
                    Ui.Hide(grid, c.Name);
                grid.ClearSelection();
            }, null);
        }

        void Fill(DataGridViewRow row)
        {
            selectedId = (int)row.Cells[key].Value;
            foreach (var c in columns)
            {
                if (c.Kind == Kind.Password) { c.Input.Text = ""; continue; }
                object value = row.Cells[c.Name].Value;
                var box = c.Input as ComboBox;
                if (c.Kind == Kind.Lookup) box.SelectedValue = value;
                else if (c.Kind == Kind.Choice) box.SelectedItem = value.ToString();
                else c.Input.Text = value.ToString();
            }
        }

        void ClearInputs()
        {
            selectedId = 0;
            foreach (var c in columns)
            {
                var box = c.Input as ComboBox;
                if (box != null) box.SelectedIndex = box.Items.Count > 0 ? 0 : -1;
                else c.Input.Text = "";
            }
            grid.ClearSelection();
        }

        // Validates the inputs and returns the value to store, or null with an error shown
        bool TryRead(Column c, out object value)
        {
            value = null;
            var box = c.Input as ComboBox;
            string text = c.Input.Text.Trim();

            if (c.Kind == Kind.Lookup) value = box.SelectedValue;
            else if (c.Kind == Kind.OptionalText) value = text == "" ? (object)DBNull.Value : text;
            else if (c.Kind == Kind.Money)
            {
                decimal money;
                if (decimal.TryParse(text, out money) && money >= 0) value = money;
            }
            else if (c.Kind == Kind.Whole)
            {
                int number;
                if (int.TryParse(text, out number) && number >= 0) value = number;
            }
            else if (text != "") value = text;

            if (value != null) return true;
            Ui.Error("Please enter a valid value for " + Label(c) + ".");
            return false;
        }

        void Save(bool isNew)
        {
            if (!isNew && selectedId == 0) { Ui.Error("Select a row to update."); return; }

            var names = new List<string>();
            var values = new List<string>();
            var args = new List<object>();

            foreach (var c in columns)
            {
                // Leaving the password empty on update keeps the old one
                if (c.Kind == Kind.Password && !isNew && c.Input.Text == "") continue;

                object value;
                if (!TryRead(c, out value)) return;

                if (table == "Staff" && !isNew && selectedId == Session.StaffId &&
                    c.Name == "Role" && (string)value != Session.Role)
                {
                    Ui.Error("You cannot change your own role.");
                    return;
                }

                string p = "@" + c.Name;
                names.Add(c.Name);
                values.Add(c.Kind == Kind.Password ? "HASHBYTES('SHA2_256', " + p + ")" : p);
                args.Add(p);
                args.Add(value);
            }

            string sql;
            if (isNew)
                sql = "INSERT INTO " + table + " (" + string.Join(", ", names) +
                      ") VALUES (" + string.Join(", ", values) + ")";
            else
            {
                sql = "UPDATE " + table + " SET " +
                      string.Join(", ", names.Select((n, i) => n + " = " + values[i])) +
                      " WHERE " + key + " = @id";
                args.Add("@id");
                args.Add(selectedId);
            }

            if (Db.Try(() => Db.Execute(sql, args.ToArray()), isNew ? "Record added." : "Record updated."))
            {
                LoadRows();
                ClearInputs();
            }
        }

        void Remove()
        {
            if (selectedId == 0) { Ui.Error("Select a row to delete."); return; }
            if (table == "Staff" && selectedId == Session.StaffId)
            {
                Ui.Error("You cannot delete your own account.");
                return;
            }
            if (!Ui.Confirm("Delete the selected record?")) return;

            if (Db.Try(() => Db.Execute("DELETE FROM " + table + " WHERE " + key + " = @id",
                                        "@id", selectedId), "Record deleted."))
            {
                LoadRows();
                ClearInputs();
            }
        }
    }

    // Each simple screen is just a description of its table
    static class Screens
    {
        public static Form Sports()
        {
            return new CrudForm("Sports", "Sports", "SportId",
                "SELECT SportId, SportName FROM Sports", "SportName",
                new Column("SportName", Kind.Text));
        }

        public static Form Courts()
        {
            return new CrudForm("Courts", "Courts", "CourtId",
                "SELECT c.CourtId, c.CourtName, c.SportId, s.SportName, c.HourlyRate, c.Status " +
                "FROM Courts c JOIN Sports s ON s.SportId = c.SportId", "CourtName",
                new Column("CourtName", Kind.Text),
                new Column("SportId", Kind.Lookup,
                    Ui.Lookup("SELECT SportId AS Id, SportName AS Name FROM Sports")),
                new Column("HourlyRate", Kind.Money),
                new Column("Status", Kind.Choice, Ui.Choice("Available", "Maintenance")));
        }

        public static Form Customers()
        {
            return new CrudForm("Customers", "Customers", "CustomerId",
                "SELECT CustomerId, FullName, Phone, Email FROM Customers", "FullName",
                new Column("FullName", Kind.Text),
                new Column("Phone", Kind.Text),
                new Column("Email", Kind.OptionalText));
        }

        public static Form Equipment()
        {
            return new CrudForm("Equipment", "Equipment", "EquipmentId",
                "SELECT EquipmentId, ItemName, RentalPrice, Stock FROM Equipment", "ItemName",
                new Column("ItemName", Kind.Text),
                new Column("RentalPrice", Kind.Money),
                new Column("Stock", Kind.Whole));
        }

        public static Form Staff()
        {
            return new CrudForm("Staff", "Staff", "StaffId",
                "SELECT StaffId, FullName, Username, Role FROM Staff", "FullName",
                new Column("FullName", Kind.Text),
                new Column("Username", Kind.Text),
                new Column("PasswordHash", Kind.Password),
                new Column("Role", Kind.Choice, Ui.Choice("Staff", "Admin")));
        }
    }
}

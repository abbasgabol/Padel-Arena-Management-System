using System.Drawing;
using System.Windows.Forms;

namespace PadelArena
{
    class LoginForm : Form
    {
        readonly TextBox user = new TextBox();
        readonly TextBox pass = new TextBox { UseSystemPasswordChar = true };

        public LoginForm()
        {
            Text = "Padel and Sports Arena - Login";
            Ui.Style(this);
            ClientSize = new Size(380, 280);
            BackColor = Color.FromArgb(18, 42, 52);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, Padding = new Padding(65, 28, 0, 0)
            };
            panel.Controls.Add(new Label { Text = "PADEL ARENA", AutoSize = true, ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 18), Margin = new Padding(0, 0, 0, 14) });
            var login = Ui.Button("Log in", (s, e) => TryLogin());
            panel.Controls.Add(Ui.Field("Username", user));
            panel.Controls.Add(Ui.Field("Password", pass));
            panel.Controls.Add(login);
            Controls.Add(panel);
            AcceptButton = login;
        }

        void TryLogin()
        {
            if (user.Text.Trim() == "" || pass.Text == "")
            {
                Ui.Error("Enter your username and password.");
                return;
            }
            Db.Try(() =>
            {
                var t = Db.Query("SELECT StaffId, FullName, Role FROM Staff " +
                                 "WHERE Username = @u AND PasswordHash = HASHBYTES('SHA2_256', @p)",
                                 "@u", user.Text.Trim(), "@p", pass.Text);
                if (t.Rows.Count == 0) { Ui.Error("Wrong username or password."); return; }
                Session.StaffId = (int)t.Rows[0]["StaffId"];
                Session.Name = (string)t.Rows[0]["FullName"];
                Session.Role = (string)t.Rows[0]["Role"];
                DialogResult = DialogResult.OK;
            }, null);
        }
    }
}

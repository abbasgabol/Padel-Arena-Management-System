using System;
using System.Windows.Forms;

namespace PadelArena
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }
            Application.Run(new MainForm());
        }
    }

    // The staff member who is logged in
    static class Session
    {
        public static int StaffId;
        public static string Name;
        public static string Role;
    }
}

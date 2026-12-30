from pathlib import Path
import shutil

root = Path(__file__).resolve().parent
work = root / '.reportwork'
app = work / 'PreviewApp'
app.mkdir(parents=True, exist_ok=True)
for f in (root / 'App').iterdir():
    if f.is_file() and f.suffix in ('.cs', '.csproj', '.config'):
        shutil.copy2(f, app / f.name)
db = app / 'Db.cs'
s = db.read_text()
a = s.index('        public static DataTable Query(')
b = s.index('        public static void Execute(', a)
s = s[:a] + '''        public static DataTable Query(string sql, params object[] args)
        {
            return PreviewData.Query(sql);
        }

''' + s[b:]
db.write_text(s)
(app / 'Program.cs').write_text('''using System;
using System.Drawing;
using System.Data;
using System.Windows.Forms;
using System.IO;
namespace PadelArena {
static class Session { public static int StaffId = 1; public static string Name = "Arena Admin"; public static string Role = "Admin"; }
static class Program {
 [STAThread] static void Main(string[] args) {
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  string output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "captures"); Directory.CreateDirectory(output);
  string which = args.Length == 0 ? "all" : args[0];
  if (which == "dashboard") Capture(new MainForm(), "02-dashboard", output);
  else {
   Capture(new LoginForm(), "01-login", output);
   Capture(new BookingForm(), "03-bookings", output);
   Capture(new CheckoutForm(), "04-checkout", output);
   Capture(Screens.Customers(), "05-customers", output);
   Capture(new BillForm(1), "06-payment", output);
   Capture(new ReportForm(), "07-reports", output);
  }
 }
 static void Capture(Form form, string name, string folder) {
  using(form) {
   form.StartPosition = FormStartPosition.Manual; form.Location = new Point(20,20);
   if (!(form is LoginForm)) form.ClientSize = new Size(1200,760);
   form.Show(); Application.DoEvents(); Application.DoEvents();
   using(var bmp = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size)); bmp.Save(Path.Combine(folder,name+".png")); }
   form.Close(); Application.DoEvents();
  }
 }
}
static class PreviewData {
 static DataTable Table(string names, params object[][] rows) {
  var t = new DataTable(); foreach(string n in names.Split('|')) t.Columns.Add(n, typeof(object));
  foreach(var row in rows) t.Rows.Add(row); return t;
 }
 public static DataTable Query(string sql) {
  var today=DateTime.Today; var t17=TimeSpan.FromHours(17); var t18=TimeSpan.FromHours(18);
  if(sql.Contains("AS Today")) return Table("Today|Active|Courts|Revenue|Unpaid",new object[]{3,1,4,2000m,2});
  if(sql.Contains("AS [Time]")) return Table("Time|Customer|Court|Status|Total|Balance",new object[]{t17,"Bilal Raza","Padel Court 2","Booked",4000m,4000m},new object[]{t18,"Ali Khan","Padel Court 1","Booked",6000m,4000m});
  if(sql.Contains("SELECT BookingId, CourtId, Customer")) return Table("BookingId|CourtId|Customer|StartTime|EndTime|Paid|Balance",new object[]{1,1,"Ali Khan",t18,TimeSpan.FromHours(19),2000m,4000m},new object[]{2,2,"Bilal Raza",t17,t18,0m,4000m});
  if(sql.Contains("SELECT CourtId, CourtName FROM Courts")) return Table("CourtId|CourtName",new object[]{1,"Padel Court 1"},new object[]{2,"Padel Court 2"},new object[]{3,"Futsal Ground"});
  if(sql.Contains("AS Id")) {
   if(sql.Contains("CustomerId")) return Table("Id|Name",new object[]{1,"Ali Khan (03001234567)"},new object[]{2,"Sara Ahmed (03111234567)"});
   if(sql.Contains("EquipmentId")) return Table("Id|Name",new object[]{1,"Padel Racket"},new object[]{2,"Football"});
   return Table("Id|Name",new object[]{1,"Padel Court 1"},new object[]{2,"Padel Court 2"});
  }
  if(sql.Contains("SELECT * FROM vw_BookingBill WHERE BookingId")) return Table("Customer|CourtCharge|EquipmentCharge|Total|Paid|Balance",new object[]{"Ali Khan",4000m,2000m,6000m,2000m,4000m});
  if(sql.Contains("SELECT * FROM vw_BookingBill ORDER BY")) return Table("BookingId|Customer|CourtName|BookingDate|StartTime|EndTime|Status|Total|Paid|Balance|CustomerId|CourtId|Phone|SportName",new object[]{1,"Ali Khan","Padel Court 1",today,t18,TimeSpan.FromHours(19),"Booked",6000m,2000m,4000m,1,1,"03001234567","Padel"},new object[]{2,"Bilal Raza","Padel Court 2",today,t17,t18,"Booked",4000m,0m,4000m,2,2,"03211234567","Padel"});
  if(sql.Contains("FROM Rentals r")) return Table("RentalId|ItemName|Quantity|UnitPrice|Returned",new object[]{1,"Padel Racket",4,500m,false});
  if(sql.Contains("FROM Payments WHERE BookingId")) return Table("PaymentId|Amount|Method|PaidOn",new object[]{1,2000m,"Cash",today});
  if(sql.Contains("FROM vw_BookingBill")) return Table("BookingId|Customer|Court|Date|Total|Paid|Balance",new object[]{1,"Ali Khan","Padel Court 1",today,6000m,2000m,4000m},new object[]{2,"Bilal Raza","Padel Court 2",today,4000m,0m,4000m});
  if(sql.Contains("FROM (SELECT CustomerId")) return Table("CustomerId|FullName|Phone|Email",new object[]{1,"Ali Khan","03001234567","ali@example.com"},new object[]{2,"Sara Ahmed","03111234567",""});
  return Table("Day|Payments|Revenue",new object[]{today,2,9000m});
 }
}
}
''', encoding='utf-8')

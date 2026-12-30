from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import shutil, html

root = Path(__file__).resolve().parent
work = root / '.reportwork'
assets = work / 'assets'
assets.mkdir(parents=True, exist_ok=True)
for f in (work / 'PreviewApp/bin/Debug/captures').glob('*.png'):
    shutil.copy2(f, assets / f.name)

im = Image.new('RGB', (1600, 1000), '#f1f5f9')
d = ImageDraw.Draw(im)
fontdir = Path('C:/Windows/Fonts')
def font(size, bold=False):
    return ImageFont.truetype(str(fontdir / ('segoeui b.ttf' if bold else 'segoeui.ttf')), size) if (fontdir / 'segoeui b.ttf').exists() else ImageFont.truetype(str(fontdir / ('segoeuib.ttf' if bold else 'segoeui.ttf')), size)
def line(points):
    d.line(points, fill='#64748b', width=4, joint='curve')
line([(340,150),(410,150)])
line([(555,240),(555,300),(700,300),(700,380)])
line([(930,240),(930,330),(800,330),(800,380)])
line([(1370,240),(1370,350),(940,350),(940,380)])
line([(700,590),(700,665),(410,665),(410,740)])
line([(940,590),(940,685),(1250,685),(1250,740)])
line([(185,630),(185,790),(220,790)])
def box(x,y,w,h,title,fields):
    d.rounded_rectangle((x,y,x+w,y+h), radius=14, fill='white', outline='#cbd5e1', width=3)
    d.rounded_rectangle((x,y,x+w,y+48), radius=12, fill='#0f172a')
    d.text((x+16,y+7),title,font=font(25,True),fill='white')
    for i,t in enumerate(fields): d.text((x+16,y+58+i*29),t,font=font(21),fill='#0f172a')
box(40,70,300,150,'Sports',['PK SportId','SportName (unique)'])
box(410,70,290,170,'Courts',['PK CourtId','FK SportId','CourtName, HourlyRate','Status'])
box(780,70,300,170,'Staff',['PK StaffId','FullName, Username','PasswordHash, Role'])
box(1190,70,360,170,'Customers',['PK CustomerId','FullName, Phone, Email'])
box(600,380,400,210,'Bookings',['PK BookingId','FK CustomerId, CourtId, StaffId','BookingDate, StartTime, EndTime','HourlyRate, Status'])
box(20,460,330,170,'Equipment',['PK EquipmentId','ItemName, RentalPrice','Stock'])
box(220,740,380,200,'Rentals',['PK RentalId','FK BookingId, EquipmentId','Quantity, UnitPrice, Returned'])
box(1060,740,390,170,'Payments',['PK PaymentId','FK BookingId','Amount, Method, PaidOn'])
for x,y in [(360,120),(570,250),(945,250),(1380,250),(420,685),(1260,695),(195,650)]:
    d.text((x,y),'1:N',font=font(19,True),fill='#1d4ed8',stroke_width=2,stroke_fill='#f1f5f9')
im.save(assets / 'ERD.png')

def pic(name, caption, cls=''):
    return f'<figure class="{cls}"><img src="assets/{name}"><figcaption>{caption}</figcaption></figure>'
def section(k,title,body):
    return f'<section class="page"><div class="eyebrow">PADel ARENA / DBMS PROJECT</div><h1><span>{k}</span> {title}</h1>{body}</section>'
def table(headers,rows):
    return '<table><thead><tr>'+''.join('<th>'+html.escape(v)+'</th>' for v in headers)+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+html.escape(v)+'</td>' for v in row)+'</tr>' for row in rows)+'</tbody></table>'
pages=[]
pages.append('''<section class="page cover"><div class="eyebrow">DATABASE MANAGEMENT SYSTEMS</div><div class="coverline"></div><h1>Padel and Sports Arena<br>Management System</h1><p class="lead">Project Report</p><div class="meta"><p><b>Student</b><br>Muhammad Abbas Gabol</p><p><b>Roll number</b><br>SP25 BSCS 0007</p><p><b>Platform</b><br>C# Windows Forms and Microsoft SQL Server</p></div><div class="court"><i></i></div></section>''')
pages.append(section('01','Project overview','''<p class="lead">A desktop system for managing sports courts, reservations and payments.</p><p>The application helps arena staff maintain customer records, reserve courts, track equipment rentals and record payments. A dashboard summarizes daily activity and reports support operational review.</p><h2>Users and requirements</h2>'''+table(['Area','Expected behavior'],[
('Access','Admin and Staff sign in with role specific navigation.'),('Records','Manage customers, courts, sports, equipment and staff. Administrative records are restricted in the interface.'),('Bookings','Create and update reservations, cancel bookings and prevent overlapping time slots.'),('Checkout','Review charges, rent or return equipment and record payments against the balance.'),('Reports','Review revenue, court usage, busy hours, repeat customers and unpaid balances.')])+'''<h2>Architecture</h2><p>The Windows Forms client uses ADO.NET and the configured SQL Server instance. Forms call parameterized queries and stored procedures. SQL constraints and triggers enforce data rules.</p>'''))
pages.append(section('02','Database relationships',pic('ERD.png','Figure 1. Entity relationships. 1:N denotes one parent to many child records.')+'''<p>Bookings reference a customer, court and staff member. Courts reference sports. Rentals connect bookings to equipment, and payments reference bookings.</p>'''))
pages.append(section('03','Relational schema',table(['Table','Primary key and references','Other attributes'],[
('Staff','StaffId','FullName, Username, PasswordHash, Role'),('Sports','SportId','SportName'),('Courts','CourtId, SportId → Sports','CourtName, HourlyRate, Status'),('Customers','CustomerId','FullName, Phone, Email'),('Bookings','BookingId, CustomerId → Customers, CourtId → Courts, StaffId → Staff','BookingDate, StartTime, EndTime, HourlyRate, Status'),('Equipment','EquipmentId','ItemName, RentalPrice, Stock'),('Rentals','RentalId, BookingId → Bookings, EquipmentId → Equipment','Quantity, UnitPrice, Returned'),('Payments','PaymentId, BookingId → Bookings','Amount, Method, PaidOn')])+'''<h2>Normalization</h2><p>Each row has a primary key and each field holds a single value. Descriptions such as sport names and customer contact details are stored in their own tables. Foreign keys connect records without repeating those descriptions. Booking and rental prices are retained as transaction values so later rate changes do not alter past charges. This design supports third normal form for the operational entities.</p>'''))
pages.append(section('04','SQL and application logic','''<h2>Database objects</h2>'''+table(['Object','Purpose'],[('vw_BookingBill','Joins booking details and calculates charges, payments and balance.'),('usp_SaveBooking','Saves a booking in a transaction and checks court availability and overlapping times.'),('usp_AddRental','Adds equipment at its current rental price after checking availability.'),('usp_AddPayment','Records a payment and rejects amounts above the remaining balance.'),('Booking and rental triggers','Check overlapping bookings and adjust stock when rentals change.'),('Court and date index','Supports booking lookups by court and date.')])+'''<h2>Queries and integrity</h2><p>The setup script uses CREATE, ALTER and DROP. The application uses INSERT, UPDATE and DELETE for record management. Reports use SELECT, WHERE, ORDER BY, JOIN, GROUP BY, HAVING and aggregates such as COUNT and SUM.</p><p>Primary keys identify rows. Foreign keys protect relationships. UNIQUE, NOT NULL and CHECK constraints enforce rules such as unique phone numbers, valid statuses and positive payment amounts.</p>'''))
pages.append(section('05','Interface previews',pic('02-dashboard.png','Figure 2. Dashboard with sample booking and revenue data.')+pic('03-bookings.png','Figure 3. Court schedule and booking controls.','small')+'''<p class="note">These images were rendered from the WinForms interface using a separate sample data preview. They illustrate the layout and do not establish a live SQL connection.</p>'''))
pages.append(section('06','Checkout and records',pic('06-payment.png','Figure 4. Bill items and payment entry.','small')+pic('05-customers.png','Figure 5. Customer record management.','small')+pic('07-reports.png','Figure 6. Report selection and results.','small')+'''<p class="note">Figures use sample preview data. The application uses SQL Server when launched from the supplied project.</p>'''))
pages.append(section('07','Setup and demonstration','''<ol><li>Open SQL Server Management Studio and connect to the intended SQL Server instance.</li><li>Run <b>Database/PadelArenaDB.sql</b> for initial setup. The script drops and recreates PadelArenaDB, removing existing data in that database.</li><li>Check the connection string in <b>App/App.config</b>. The supplied server is localhost and uses Windows authentication.</li><li>Open <b>App/PadelArena.csproj</b> in Visual Studio with Windows Forms and the .NET Framework 4.7.2 targeting pack installed. Build and run.</li><li>Use the demo accounts <b>admin / admin123</b> or <b>desk / desk123</b>.</li></ol><h2>Demonstration checks</h2>'''+table(['Scenario','Expected result'],[('Create a valid booking','Booking appears in the schedule and list.'),('Reserve an overlapping slot','The database rejects the booking.'),('Enter a duplicate phone','The unique constraint rejects the record.'),('Rent and return equipment','Available stock changes with the rental state.'),('Pay more than the balance','The payment procedure rejects the amount.'),('Delete a referenced record','Foreign key rules prevent invalid references.')])+'''<p class="note">These are expected results for a local demonstration. Live SQL execution was unavailable during report preparation.</p>'''))
pages.append(section('08','Project files and scope','''<p>The submission contains the C# project and configuration, SQL setup script, entity relationship diagram and setup instructions. The report describes the application’s design and expected behavior.</p><h2>Implementation scope</h2><p>Bookings use a start and end time on the same day. The schedule displays hourly rows from 3 PM through 11 PM. The booking list remains available for other times. The classroom login uses SHA-256 password hashes. A production deployment would require a dedicated password hashing scheme and managed access controls.</p><h2>Additional interface view</h2>'''+pic('04-checkout.png','Figure 7. Select a booking to open checkout.','small')+pic('01-login.png','Figure 8. Staff sign in.','tiny')))

css='''@page{size:A4;margin:15mm 16mm}*{box-sizing:border-box}body{font-family:Segoe UI,Arial,sans-serif;color:#0f172a;margin:0;font-size:11pt;line-height:1.42}.page{break-after:page;min-height:255mm}.page:last-child{break-after:auto}.eyebrow{font-size:9pt;letter-spacing:2px;color:#1d4ed8;font-weight:700;border-bottom:1px solid #cbd5e1;padding-bottom:8px;margin-bottom:18px}h1{font-size:25pt;line-height:1.16;margin:0 0 16px;color:#0f172a}h1 span{color:#1d4ed8;font-size:15pt}h2{font-size:15pt;color:#1d4ed8;margin:18px 0 7px}p{margin:0 0 10px}.lead{font-size:15pt;color:#475569}.cover{padding-top:20mm}.cover h1{font-size:36pt;line-height:1.12}.coverline{width:60px;height:5px;background:#1d4ed8;margin:28px 0 18px}.meta{margin-top:24px;color:#475569}.meta b{color:#0f172a}.court{margin-top:30px;border:3px solid #1d4ed8;background:#eff6ff;width:100%;height:55mm;position:relative}.court:before{content:"";position:absolute;left:50%;height:100%;border-left:2px solid #1d4ed8}.court:after{content:"";position:absolute;left:20%;width:60%;top:20%;height:60%;border:2px solid #1d4ed8}table{border-collapse:collapse;width:100%;font-size:10pt;margin:10px 0 14px}th,td{border:1px solid #cbd5e1;text-align:left;vertical-align:top;padding:8px}th{background:#0f172a;color:white}tr:nth-child(even){background:#f1f5f9}figure{margin:10px 0 15px;break-inside:avoid}img{display:block;width:100%;max-height:160mm;object-fit:contain;border:1px solid #cbd5e1}.small img{max-height:70mm}.tiny img{max-height:45mm}figcaption,.note{color:#475569;font-size:9pt;margin-top:5px}li{margin-bottom:8px}'''
document='<!doctype html><html><head><meta charset="utf-8"><style>'+css+'</style></head><body>'+''.join(pages)+'</body></html>'
(work / 'report.html').write_text(document,encoding='utf-8')
print(work / 'report.html')

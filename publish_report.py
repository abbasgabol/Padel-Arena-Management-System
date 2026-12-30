from pathlib import Path
from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A4
from reportlab.lib.colors import HexColor, white
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import Paragraph
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.utils import ImageReader
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from xml.sax.saxutils import escape

root=Path(__file__).resolve().parent
assets=root/'.reportwork/assets'
for name,file in [('Segoe','segoeui.ttf'),('SegoeBold','segoeuib.ttf')]:
    pdfmetrics.registerFont(TTFont(name,'C:/Windows/Fonts/'+file))
navy='#0f172a'; blue='#1d4ed8'; muted='#475569'; line='#cbd5e1'; pale='#f1f5f9'
pages=[
('Project overview', [('lead','A desktop application for managing sports courts, reservations, equipment and payments.'),('p','The system supports arena staff in maintaining customer records, reserving courts and collecting payments. The dashboard summarizes daily bookings, active courts, revenue and unpaid balances.'),('h','Functional requirements'),('table', [['Area','Behavior'],['Access','Admin and Staff sign in with role based navigation.'],['Records','Manage customers, courts, sports, equipment and staff. Administrative screens are available to Admin.'],['Bookings','Create, update and cancel reservations. Reject overlapping court slots.'],['Checkout','Track equipment rentals and returns. Record payments against booking balances.'],['Reports','Review revenue, court usage, busy hours, repeat customers and unpaid balances.']]),('h','Architecture'),('p','C# Windows Forms provides the desktop interface. ADO.NET sends parameterized SQL to Microsoft SQL Server. Stored procedures, constraints and triggers implement database rules.')]),
('Entity relationships', [('p','Figure 1 shows the eight operational tables. Each line represents a foreign key relationship. 1:N indicates one parent may have many child records.'),('img','ERD.png|Figure 1. Database entity relationship diagram.'),('p','Courts belong to sports. Each booking references a customer, court and staff member. Rentals link bookings to equipment. Payments reference bookings.')]),
('Relational schema', [('table',[['Table','Keys and references','Attributes'],['Staff','PK StaffId','FullName, Username, PasswordHash, Role'],['Sports','PK SportId','SportName'],['Courts','PK CourtId, FK SportId','CourtName, HourlyRate, Status'],['Customers','PK CustomerId','FullName, Phone, Email'],['Bookings','PK BookingId, FK CustomerId, CourtId, StaffId','BookingDate, StartTime, EndTime, HourlyRate, Status'],['Equipment','PK EquipmentId','ItemName, RentalPrice, Stock'],['Rentals','PK RentalId, FK BookingId, EquipmentId','Quantity, UnitPrice, Returned'],['Payments','PK PaymentId, FK BookingId','Amount, Method, PaidOn']]),('h','Normalization'),('p','Each field holds a single value and each row has a primary key. Descriptive details are stored in their owning tables. Foreign keys connect records without repeating those details. This design supports third normal form for the operational entities.'),('p','HourlyRate and UnitPrice preserve the agreed transaction prices. Later changes to catalog prices do not change historical charges.')]),
('SQL and application logic', [('h','Database objects'),('table',[['Object','Purpose'],['vw_BookingBill','Joins booking details and calculates charges, payments and balance.'],['usp_SaveBooking','Saves a booking in a transaction and checks availability and overlapping times.'],['usp_AddRental','Adds equipment at its current rental price after checking stock.'],['usp_AddPayment','Records a payment and rejects amounts above the remaining balance.'],['Booking and rental triggers','Check booking overlaps and adjust available equipment stock.'],['Court and date index','Supports booking lookups by court and date.']]),('h','Queries and integrity'),('p','The setup script demonstrates CREATE, ALTER and DROP. Application operations use INSERT, UPDATE and DELETE. Reports use SELECT, WHERE, ORDER BY, JOIN, GROUP BY, HAVING, COUNT and SUM.'),('p','Primary keys identify rows. Foreign keys protect references. UNIQUE, NOT NULL and CHECK constraints enforce rules such as unique phone numbers, valid statuses and positive payment amounts.')]),
('Dashboard', [('p','The dashboard summarizes today’s bookings, courts currently in use, revenue received today and unpaid bookings. The table lists today’s reservations.'),('img','02-dashboard.png|Figure 2. Dashboard interface preview.'),('note','Interface previews in this report use sample data rendered from a separate copy of the WinForms screens. Live SQL connectivity was unavailable in the report preparation environment.')]),
('Court schedule and bookings', [('p','The schedule displays hourly court availability for the selected date. Selecting an occupied slot loads the booking. The booking list and controls support creating, updating and deleting records.'),('img','03-bookings.png|Figure 3. Booking schedule and editing controls.'),('note','The schedule shows hours from 3 PM through 11 PM. The booking list remains available for reservations outside that range.')]),
('Checkout and payment', [('p','Checkout starts with a booking selection. The billing window shows rental items, payment history and the current balance. Staff can rent equipment, mark it returned and add a payment.'),('img','04-checkout.png|Figure 4. Checkout booking selection.'),('img','06-payment.png|Figure 5. Bill items and payment entry.')]),
('Records and reports', [('p','Customer records can be searched and maintained through the same interface pattern used for courts, sports, equipment and staff. Reports present grouped operational data.'),('img','05-customers.png|Figure 6. Customer record management.'),('img','07-reports.png|Figure 7. Report selection and results.')]),
('Setup and demonstration', [('h','Run the application'),('p','1. Open SQL Server Management Studio and connect to the intended instance. Run Database/PadelArenaDB.sql for initial setup. The script drops and recreates PadelArenaDB, removing existing data in that database.'),('p','2. Set the Server value in App/App.config to the instance used in SSMS. The supplied value is localhost with Windows authentication.'),('p','3. Open App/PadelArena.csproj in Visual Studio with Windows Forms and the .NET Framework 4.7.2 targeting pack installed. Build and run. Demo accounts are admin / admin123 and desk / desk123.'),('h','Demonstration checks'),('table',[['Scenario','Expected result'],['Create a valid booking','The booking appears in the list and schedule.'],['Reserve an overlapping slot','The database rejects the reservation.'],['Enter a duplicate phone','The unique constraint rejects the record.'],['Rent and return equipment','Available stock changes with the rental state.'],['Pay above the balance','The payment procedure rejects the amount.'],['Delete a referenced record','Foreign key rules protect existing references.']]),('note','These are expected results for a local demonstration. Live SQL execution was unavailable during report preparation.'),('h','Scope'),('p','Bookings must start and end on the same day. The classroom login uses SHA-256 password hashes. Production use would require a dedicated password hashing scheme and managed access controls.')]),
]

pdf=canvas.Canvas(str(root/'DBMS Project Report.pdf'),pagesize=A4)
pdf.setTitle('Padel and Sports Arena Management System - DBMS Project Report')
pdf.setAuthor('Muhammad Abbas Gabol')
W,H=A4; margin=48; width=W-2*margin
doc=Document(); sec=doc.sections[0]; sec.left_margin=sec.right_margin=Inches(0.9)
normal=doc.styles['Normal']; normal.font.name='Segoe UI'; normal.font.size=Pt(11)
doc.add_heading('Padel and Sports Arena Management System',0)
doc.add_paragraph('DBMS Project Report')
doc.add_paragraph('Muhammad Abbas Gabol\nSP25 BSCS 0007\nDatabase Management Systems')
pdf.setFillColor(HexColor(navy));pdf.rect(0,0,W,H,fill=1,stroke=0)
pdf.setFillColor(HexColor('#60a5fa'));pdf.setFont('SegoeBold',11);pdf.drawString(margin,H-75,'DATABASE MANAGEMENT SYSTEMS')
pdf.setFillColor(white);pdf.setFont('SegoeBold',32)
for i,t in enumerate(['Padel and Sports Arena','Management System']): pdf.drawString(margin,H-160-i*43,t)
pdf.setFont('Segoe',18);pdf.drawString(margin,H-260,'Project Report')
pdf.setFont('Segoe',13)
for i,t in enumerate(['Muhammad Abbas Gabol','SP25 BSCS 0007','C# Windows Forms and Microsoft SQL Server']):pdf.drawString(margin,H-325-i*25,t)
pdf.setStrokeColor(HexColor('#60a5fa'));pdf.setLineWidth(2);pdf.rect(margin,105,width,150);pdf.line(W/2,105,W/2,255);pdf.rect(margin+70,130,width-140,100)
pdf.showPage()

def para(text,x,y,w,size=11,color=navy,font='Segoe'):
    style=ParagraphStyle('p',fontName=font,fontSize=size,leading=size*1.4,textColor=HexColor(color))
    p=Paragraph(escape(text),style); _,h=p.wrap(w,800);p.drawOn(pdf,x,y-h);return y-h
def frame(title,n):
    pdf.setFillColor(HexColor(blue));pdf.setFont('SegoeBold',9);pdf.drawString(margin,H-35,'COURT MANAGER  /  DBMS PROJECT')
    pdf.setStrokeColor(HexColor(line));pdf.line(margin,H-45,W-margin,H-45)
    pdf.setFillColor(HexColor(navy));pdf.setFont('SegoeBold',23);pdf.drawString(margin,H-79,title)
    pdf.line(margin,36,W-margin,36);pdf.setFont('Segoe',9);pdf.setFillColor(HexColor(muted));pdf.drawString(margin,22,'Muhammad Abbas Gabol  |  SP25 BSCS 0007');pdf.drawRightString(W-margin,22,str(n))
for n,(title,blocks) in enumerate(pages,2):
    frame(title,n); y=H-100
    doc.add_page_break();doc.add_heading(title,level=1)
    for kind,value in blocks:
        if kind in ('p','lead','h','note'):
            size={'p':11,'lead':15,'h':15,'note':9}[kind]
            y=para(value,margin,y,width,size,blue if kind=='h' else muted if kind=='note' else navy,'SegoeBold' if kind=='h' else 'Segoe')-10
            if kind=='h':doc.add_heading(value,level=2)
            else:doc.add_paragraph(value)
        elif kind=='table':
            cols=len(value[0]); fractions=[.28,.72] if cols==2 else [.19,.39,.42]
            tab=doc.add_table(rows=0,cols=cols);tab.style='Light Shading Accent 1'
            for r,row in enumerate(value):
                widths=[width*f for f in fractions]; heights=[]
                for text,cw in zip(row,widths):
                    st=ParagraphStyle('t',fontName='SegoeBold' if r==0 else 'Segoe',fontSize=9,leading=12)
                    _,ph=Paragraph(escape(text),st).wrap(cw-12,700);heights.append(ph+12)
                rh=max(heights);x=margin
                pdf.setFillColor(HexColor(navy if r==0 else pale if r%2 else '#ffffff'));pdf.rect(margin,y-rh,width,rh,fill=1,stroke=0)
                for text,cw in zip(row,widths):
                    para(text,x+6,y-5,cw-12,9,'#ffffff' if r==0 else navy,'SegoeBold' if r==0 else 'Segoe');x+=cw
                y-=rh
                cells=tab.add_row().cells
                for cell,text in zip(cells,row):cell.text=text
            y-=14
        elif kind=='img':
            filename,caption=value.split('|');path=assets/filename;im=ImageReader(str(path));iw,ih=im.getSize()
            maxh=235 if title in ('Checkout and payment','Records and reports') else 310 if title=='Entity relationships' else 340
            scale=min(width/iw,maxh/ih); dw,dh=iw*scale,ih*scale
            pdf.drawImage(im,margin+(width-dw)/2,y-dh,dw,dh,mask='auto');y-=dh+5
            y=para(caption,margin,y,width,9,muted)-12
            doc.add_picture(str(path),width=Inches(6.2 if maxh>250 else 5.1));doc.add_paragraph(caption,style='Caption')
    if y<40:raise RuntimeError(f'Page overflow {title}: {y}')
    pdf.showPage()
pdf.save();doc.save(root/'DBMS Project Report.docx')

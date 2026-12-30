# Padel and Sports Arena Management System

**Court Manager** is a C# Windows Forms desktop application for managing sports courts, bookings, equipment rentals, payments, and operational reports. It connects to Microsoft SQL Server through ADO.NET.

![Court Manager dashboard preview](Interface%20Previews/02-dashboard.png)

*Dashboard preview rendered with sample data.*

## Features

- **Dashboard** — daily bookings, courts in use, revenue, and unpaid balances.
- **Court schedule** — view hourly availability and select booking slots.
- **Bookings** — create, update, cancel, and manage reservations with overlap checks.
- **Checkout** — review charges, rent and return equipment, and record payments.
- **Record management** — maintain customers, courts, sports, equipment, and staff.
- **Reports** — review revenue, court usage, busy hours, repeat customers, and unpaid balances.
- **Role based navigation** — separate Admin and Staff access to management screens.

## Product gallery

The following previews show the Windows Forms interface with sample data.

### Sign in

![Staff login screen](Interface%20Previews/01-login.png)

### Court schedule and bookings

![Court schedule and booking controls](Interface%20Previews/03-bookings.png)

### Checkout

![Checkout booking selection](Interface%20Previews/04-checkout.png)

### Customer management

![Customer management screen](Interface%20Previews/05-customers.png)

### Billing and payments

![Rental items and payment entry](Interface%20Previews/06-payment.png)

### Reports

![Operational reports screen](Interface%20Previews/07-reports.png)

## Database design

The schema contains Staff, Sports, Courts, Customers, Bookings, Equipment, Rentals, and Payments. SQL Server enforces keys and constraints and uses stored procedures, triggers, a view, and an index for the application workflows.

![Entity relationship diagram](Database/ERD.png)

## Getting started

### Requirements

- Windows with Visual Studio and Windows Forms desktop development tools
- .NET Framework 4.7.2 targeting pack
- Microsoft SQL Server and SQL Server Management Studio (SSMS)

### Database setup

1. Open [Database/PadelArenaDB.sql](Database/PadelArenaDB.sql) in SSMS.
2. Connect to your SQL Server instance and run the script for initial setup.
3. Set `Server` in [App/App.config](App/App.config) to the instance used in SSMS. The default is `localhost` with Windows authentication.

**Database reset warning:** The setup script drops and recreates `PadelArenaDB`, removing existing data in that database. Back up any data you need before running it.

### Run the application

1. Open [App/PadelArena.csproj](App/PadelArena.csproj) in Visual Studio.
2. Build and start the application with **F5**.
3. Sign in with a demo account.

| Role | Username | Password |
| --- | --- | --- |
| Admin | `admin` | `admin123` |
| Staff | `desk` | `desk123` |

## Project files

| Location | Contents |
| --- | --- |
| [App](App) | C# Windows Forms source, project file, and configuration |
| [Database](Database) | SQL setup script and entity relationship diagram |
| [Interface Previews](Interface%20Previews) | Sample data interface previews |
| [PDF report](DBMS%20Project%20Report.pdf) | Project overview, schema, SQL features, and demonstration guide |
| [Word report](DBMS%20Project%20Report.docx) | Editable project report |

## Student

**Muhammad Abbas Gabol**  
**Roll number** — SP25 BSCS 0007  
**Course** — Database Management Systems

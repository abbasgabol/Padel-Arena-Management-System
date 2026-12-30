PADEL AND SPORTS ARENA MANAGEMENT SYSTEM
Muhammad Abbas Gabol
SP25 BSCS 0007

SETUP
1. Open SQL Server Management Studio and connect to your SQL Server instance.
2. Run Database\PadelArenaDB.sql for initial setup. This script drops and recreates PadelArenaDB and removes existing data in that database.
3. Set Server in App\App.config to the instance used in SSMS. The supplied value is localhost with Windows authentication.
4. Open App\PadelArena.csproj in Visual Studio with Windows Forms and the .NET Framework 4.7.2 targeting pack installed. Build and run.
5. Sign in with admin / admin123 or desk / desk123.

CONTENTS
App: C# Windows Forms source and project configuration
Database: SQL setup script and entity relationship diagram
Reports: PDF and editable Word project report
Interface Previews: sample data images rendered from a separate preview build of the Windows Forms interface

The report previews use sample data. Capture live screenshots after connecting to your SQL Server if your instructor requires live evidence.

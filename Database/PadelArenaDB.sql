/* Padel and Sports Arena Management System
   Run the whole script in SSMS (F5).
   WARNING: it deletes and recreates PadelArenaDB, so any data in it is lost. */

USE master;
GO
IF DB_ID('PadelArenaDB') IS NOT NULL
BEGIN
    ALTER DATABASE PadelArenaDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE PadelArenaDB;
END
GO
CREATE DATABASE PadelArenaDB;
GO
USE PadelArenaDB;
GO

/* ---------- Tables ---------- */
CREATE TABLE Staff (
    StaffId      INT IDENTITY PRIMARY KEY,
    FullName     NVARCHAR(60)  NOT NULL,
    Username     NVARCHAR(30)  NOT NULL UNIQUE,
    PasswordHash VARBINARY(32) NOT NULL,
    Role         NVARCHAR(10)  NOT NULL CHECK (Role IN ('Admin','Staff'))
);

CREATE TABLE Sports (
    SportId   INT IDENTITY PRIMARY KEY,
    SportName NVARCHAR(40) NOT NULL UNIQUE
);

CREATE TABLE Courts (
    CourtId    INT IDENTITY PRIMARY KEY,
    CourtName  NVARCHAR(40)  NOT NULL UNIQUE,
    SportId    INT           NOT NULL REFERENCES Sports(SportId),
    HourlyRate DECIMAL(10,2) NOT NULL CHECK (HourlyRate > 0),
    Status     NVARCHAR(15)  NOT NULL DEFAULT 'Available'
               CHECK (Status IN ('Available','Maintenance'))
);

CREATE TABLE Customers (
    CustomerId INT IDENTITY PRIMARY KEY,
    FullName   NVARCHAR(60) NOT NULL,
    Phone      VARCHAR(15)  NOT NULL UNIQUE
               CHECK (LEN(Phone) >= 10 AND Phone NOT LIKE '%[^0-9]%')
);
ALTER TABLE Customers ADD Email NVARCHAR(80) NULL;

CREATE TABLE Bookings (
    BookingId   INT IDENTITY PRIMARY KEY,
    CustomerId  INT           NOT NULL REFERENCES Customers(CustomerId),
    CourtId     INT           NOT NULL REFERENCES Courts(CourtId),
    StaffId     INT           NOT NULL REFERENCES Staff(StaffId),
    BookingDate DATE          NOT NULL,
    StartTime   TIME(0)       NOT NULL,
    EndTime     TIME(0)       NOT NULL,
    HourlyRate  DECIMAL(10,2) NOT NULL,   -- rate agreed when booked
    Status      NVARCHAR(10)  NOT NULL DEFAULT 'Booked'
                CHECK (Status IN ('Booked','Completed','Cancelled')),
    CHECK (EndTime > StartTime)
);

CREATE TABLE Equipment (
    EquipmentId INT IDENTITY PRIMARY KEY,
    ItemName    NVARCHAR(40)  NOT NULL UNIQUE,
    RentalPrice DECIMAL(10,2) NOT NULL CHECK (RentalPrice >= 0),
    Stock       INT           NOT NULL CHECK (Stock >= 0)   -- units available now
);

CREATE TABLE Rentals (
    RentalId    INT IDENTITY PRIMARY KEY,
    BookingId   INT           NOT NULL REFERENCES Bookings(BookingId) ON DELETE CASCADE,
    EquipmentId INT           NOT NULL REFERENCES Equipment(EquipmentId),
    Quantity    INT           NOT NULL CHECK (Quantity > 0),
    UnitPrice   DECIMAL(10,2) NOT NULL,   -- price at the time of rental
    Returned    BIT           NOT NULL DEFAULT 0
);

CREATE TABLE Payments (
    PaymentId INT IDENTITY PRIMARY KEY,
    BookingId INT           NOT NULL REFERENCES Bookings(BookingId),
    Amount    DECIMAL(10,2) NOT NULL CHECK (Amount > 0),
    Method    NVARCHAR(15)  NOT NULL CHECK (Method IN ('Cash','Card','Online')),
    PaidOn    DATETIME      NOT NULL DEFAULT GETDATE()
);

CREATE INDEX IX_Bookings_CourtDate ON Bookings (CourtId, BookingDate);
GO

/* ---------- Triggers ---------- */
CREATE TRIGGER trg_Bookings_Check ON Bookings AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN Bookings b ON b.CourtId = i.CourtId AND b.BookingDate = i.BookingDate
                              AND b.BookingId <> i.BookingId
               WHERE i.Status <> 'Cancelled' AND b.Status <> 'Cancelled'
                 AND i.StartTime < b.EndTime AND b.StartTime < i.EndTime)
    BEGIN
        RAISERROR('This court is already booked for that time.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- A cancelled booking releases its equipment
    UPDATE r SET Returned = 1
    FROM Rentals r JOIN inserted i ON i.BookingId = r.BookingId
    WHERE i.Status = 'Cancelled' AND r.Returned = 0;
END
GO

CREATE TRIGGER trg_Rentals_Stock ON Rentals AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE e SET Stock = e.Stock + c.Change
    FROM Equipment e
    JOIN (SELECT EquipmentId, SUM(Qty) AS Change
          FROM (SELECT EquipmentId, Quantity AS Qty  FROM deleted  WHERE Returned = 0
                UNION ALL
                SELECT EquipmentId, -Quantity        FROM inserted WHERE Returned = 0) x
          GROUP BY EquipmentId) c ON c.EquipmentId = e.EquipmentId;
END
GO

/* ---------- View ---------- */
CREATE VIEW vw_BookingBill AS
SELECT b.BookingId, cu.FullName AS Customer, cu.Phone, co.CourtName, s.SportName,
       b.BookingDate, b.StartTime, b.EndTime, b.Status,
       t.CourtCharge, t.EquipmentCharge,
       t.CourtCharge + t.EquipmentCharge AS Total,
       p.Paid,
       t.CourtCharge + t.EquipmentCharge - p.Paid AS Balance,
       b.CustomerId, b.CourtId
FROM Bookings b
JOIN Customers cu ON cu.CustomerId = b.CustomerId
JOIN Courts    co ON co.CourtId    = b.CourtId
JOIN Sports    s  ON s.SportId     = co.SportId
CROSS APPLY (SELECT
    CAST(CASE WHEN b.Status = 'Cancelled' THEN 0
              ELSE b.HourlyRate * DATEDIFF(MINUTE, b.StartTime, b.EndTime) / 60.0
         END AS DECIMAL(10,2)) AS CourtCharge,
    CAST(CASE WHEN b.Status = 'Cancelled' THEN 0
              ELSE ISNULL((SELECT SUM(r.Quantity * r.UnitPrice) FROM Rentals r
                           WHERE r.BookingId = b.BookingId), 0)
         END AS DECIMAL(10,2)) AS EquipmentCharge) t
CROSS APPLY (SELECT ISNULL(SUM(Amount), 0) AS Paid FROM Payments
             WHERE BookingId = b.BookingId) p;
GO

/* ---------- Stored procedures ---------- */
CREATE PROCEDURE usp_SaveBooking
    @BookingId INT,            -- 0 for a new booking
    @CustomerId INT, @CourtId INT, @StaffId INT,
    @BookingDate DATE, @StartTime TIME(0), @EndTime TIME(0),
    @Status NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @EndTime <= @StartTime
    BEGIN RAISERROR('End time must be after start time.', 16, 1); RETURN; END

    BEGIN TRANSACTION;

    IF @Status <> 'Cancelled' AND EXISTS (SELECT 1 FROM Courts
        WHERE CourtId = @CourtId AND Status = 'Maintenance')
    BEGIN ROLLBACK; RAISERROR('This court is under maintenance.', 16, 1); RETURN; END

    -- Lock matching rows so two users cannot take the same slot together
    IF @Status <> 'Cancelled' AND EXISTS (SELECT 1 FROM Bookings WITH (UPDLOCK, HOLDLOCK)
        WHERE CourtId = @CourtId AND BookingDate = @BookingDate
          AND BookingId <> @BookingId AND Status <> 'Cancelled'
          AND @StartTime < EndTime AND StartTime < @EndTime)
    BEGIN ROLLBACK; RAISERROR('This court is already booked for that time.', 16, 1); RETURN; END

    IF @BookingId = 0
        INSERT INTO Bookings (CustomerId, CourtId, StaffId, BookingDate, StartTime, EndTime, HourlyRate, Status)
        SELECT @CustomerId, CourtId, @StaffId, @BookingDate, @StartTime, @EndTime, HourlyRate, @Status
        FROM Courts WHERE CourtId = @CourtId;
    ELSE
        UPDATE b SET CustomerId = @CustomerId,
               HourlyRate = CASE WHEN b.CourtId = @CourtId THEN b.HourlyRate ELSE c.HourlyRate END,
               CourtId = @CourtId, BookingDate = @BookingDate,
               StartTime = @StartTime, EndTime = @EndTime, Status = @Status
        FROM Bookings b JOIN Courts c ON c.CourtId = @CourtId
        WHERE b.BookingId = @BookingId;

    COMMIT;
END
GO

CREATE PROCEDURE usp_AddRental @BookingId INT, @EquipmentId INT, @Quantity INT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Bookings WHERE BookingId = @BookingId AND Status <> 'Booked')
    BEGIN RAISERROR('Equipment can only be added to an active booking.', 16, 1); RETURN; END

    IF @Quantity > (SELECT Stock FROM Equipment WHERE EquipmentId = @EquipmentId)
    BEGIN RAISERROR('Not enough equipment in stock.', 16, 1); RETURN; END

    INSERT INTO Rentals (BookingId, EquipmentId, Quantity, UnitPrice)
    SELECT @BookingId, EquipmentId, @Quantity, RentalPrice
    FROM Equipment WHERE EquipmentId = @EquipmentId;
END
GO

CREATE PROCEDURE usp_AddPayment @BookingId INT, @Amount DECIMAL(10,2), @Method NVARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Amount > (SELECT Balance FROM vw_BookingBill WHERE BookingId = @BookingId)
    BEGIN RAISERROR('Payment is more than the remaining balance.', 16, 1); RETURN; END

    INSERT INTO Payments (BookingId, Amount, Method) VALUES (@BookingId, @Amount, @Method);
END
GO

/* ---------- Sample data ---------- */
INSERT INTO Staff (FullName, Username, PasswordHash, Role) VALUES
 (N'Arena Admin', N'admin', HASHBYTES('SHA2_256', N'admin123'), N'Admin'),
 (N'Front Desk',  N'desk',  HASHBYTES('SHA2_256', N'desk123'),  N'Staff');

INSERT INTO Sports (SportName) VALUES ('Padel'), ('Futsal'), ('Indoor Cricket');

INSERT INTO Courts (CourtName, SportId, HourlyRate) VALUES
 ('Padel Court 1', 1, 4000), ('Padel Court 2', 1, 4000),
 ('Futsal Ground', 2, 6000), ('Cricket Net Arena', 3, 5000);

INSERT INTO Customers (FullName, Phone, Email) VALUES
 ('Ali Khan',   '03001234567', 'ali@example.com'),
 ('Sara Ahmed', '03111234567', NULL),
 ('Bilal Raza', '03211234567', NULL);

INSERT INTO Equipment (ItemName, RentalPrice, Stock) VALUES
 ('Padel Racket', 500, 12), ('Padel Balls (can)', 300, 20),
 ('Football', 200, 5), ('Cricket Kit', 800, 4);

DECLARE @today DATE = CAST(GETDATE() AS DATE);
EXEC usp_SaveBooking 0, 1, 1, 1, @today, '18:00', '19:00', 'Booked';
EXEC usp_SaveBooking 0, 2, 3, 2, @today, '20:00', '21:30', 'Booked';
EXEC usp_SaveBooking 0, 3, 2, 2, @today, '17:00', '18:00', 'Booked';
EXEC usp_AddRental 1, 1, 4;
EXEC usp_AddPayment 1, 2000, 'Cash';
EXEC usp_AddPayment 2, 9000, 'Online';
GO

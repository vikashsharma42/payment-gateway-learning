/*
  DineBook: party bookings upgrade (run once on an existing DineBook database).

  Adds: per-location table sizes, private dining rooms, table capacity up to 40, booking kinds
  (Standard, LargeParty, FamilyParty), the AwaitingManagerConfirmation status and ReservationTable
  (the tables a booking holds). Existing bookings get one ReservationTable row for their table.

  New databases get the same schema from ddd-domain-migration.sql. Do not run both on the same database.
  Safe to run again: each step checks whether it is already done.
*/

SET XACT_ABORT ON;

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.Location', N'TableCapacities') IS NULL
        ALTER TABLE dbo.Location ADD TableCapacities NVARCHAR(100) NOT NULL
            CONSTRAINT DF_Location_TableCapacities DEFAULT (N'1,2,4,6,8,10');

    IF COL_LENGTH(N'dbo.[Table]', N'IsPrivateDining') IS NULL
        ALTER TABLE dbo.[Table] ADD IsPrivateDining BIT NOT NULL
            CONSTRAINT DF_Table_IsPrivateDining DEFAULT (0);

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Table_Capacity')
        ALTER TABLE dbo.[Table] DROP CONSTRAINT CK_Table_Capacity;
    ALTER TABLE dbo.[Table] ADD CONSTRAINT CK_Table_Capacity CHECK (Capacity BETWEEN 1 AND 40);

    IF COL_LENGTH(N'dbo.Reservation', N'Kind') IS NULL
        ALTER TABLE dbo.Reservation ADD Kind NVARCHAR(20) NOT NULL
            CONSTRAINT DF_Reservation_Kind DEFAULT (N'Standard');

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Reservation_Status')
        ALTER TABLE dbo.Reservation DROP CONSTRAINT CK_Reservation_Status;

    -- 'AwaitingManagerConfirmation' is 27 characters
    ALTER TABLE dbo.Reservation ALTER COLUMN Status NVARCHAR(40) NOT NULL;
    ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Status CHECK (Status IN
        (N'Confirmed', N'Seated', N'Completed', N'Cancelled', N'NoShow', N'PendingPayment', N'AwaitingManagerConfirmation'));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Reservation_Kind')
        ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Kind CHECK (Kind IN (N'Standard', N'LargeParty', N'FamilyParty'));

    IF OBJECT_ID(N'dbo.ReservationTable', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ReservationTable
        (
            Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReservationTable PRIMARY KEY,
            ReservationId   BIGINT NOT NULL,
            TableId         BIGINT NOT NULL,
            CONSTRAINT FK_ReservationTable_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id) ON DELETE CASCADE,
            CONSTRAINT FK_ReservationTable_Table FOREIGN KEY (TableId) REFERENCES dbo.[Table] (Id)
        );
        CREATE UNIQUE INDEX IX_ReservationTable_Reservation_Table ON dbo.ReservationTable (ReservationId, TableId);
        CREATE INDEX IX_ReservationTable_TableId ON dbo.ReservationTable (TableId);

        -- Every existing booking holds its current table
        INSERT INTO dbo.ReservationTable (ReservationId, TableId)
        SELECT r.Id, r.TableId FROM dbo.Reservation r;
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

SELECT TABLE_NAME, COLUMN_NAME
FROM INFORMATION_SCHEMA.COLUMNS
WHERE (TABLE_NAME = N'Location' AND COLUMN_NAME = N'TableCapacities')
   OR (TABLE_NAME = N'Table' AND COLUMN_NAME = N'IsPrivateDining')
   OR (TABLE_NAME = N'Reservation' AND COLUMN_NAME = N'Kind');

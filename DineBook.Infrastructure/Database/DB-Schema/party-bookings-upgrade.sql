/*
  DineBook: party bookings upgrade with per-location booking settings (run once on an existing DineBook database).

  Adds: LocationSetting (booking limits and table sizes per location), booking kinds (Standard, LargeParty,
  FamilyParty), the AwaitingManagerConfirmation status, private dining rooms and ReservationTable (the tables a booking holds).

  Moves the table sizes from Location.TableCapacities into LocationSetting, then drops that column.
  Each existing location gets the limits that were in force before (online 10, family from 20, largest 40,
  private rooms 20 to 40, up to 4 combined tables) so it keeps working. The manager changes them on the Tables page.

  Database rules after this script (the Domain checks the per-location limits):
    Table:           Capacity >= 1
    Reservation:     Guests >= 1; Kind is Standard, LargeParty or FamilyParty
    LocationSetting: SettingValue >= 1; known names only; one row per name, except TableSize (one row per size)

  Preflight: if an existing row breaks a rule, the script stops, nothing is changed, and it prints the reason.
  Needs SQL Server 2016 or later (STRING_SPLIT).
  New databases get the same schema from ddd-domain-migration.sql. Do not run both on the same database.
*/

SET XACT_ABORT ON;

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Columns the rules below need. Each step is skipped when it already exists.
    IF COL_LENGTH(N'dbo.[Table]', N'IsPrivateDining') IS NULL
        ALTER TABLE dbo.[Table] ADD IsPrivateDining BIT NOT NULL
            CONSTRAINT DF_Table_IsPrivateDining DEFAULT (0);

    IF COL_LENGTH(N'dbo.Reservation', N'Kind') IS NULL
        ALTER TABLE dbo.Reservation ADD Kind NVARCHAR(20) NOT NULL
            CONSTRAINT DF_Reservation_Kind DEFAULT (N'Standard');

    -- LocationSetting: created once
    IF OBJECT_ID(N'dbo.LocationSetting', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE TABLE dbo.LocationSetting
            (
                Id           BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationSetting PRIMARY KEY,
                LocationId   BIGINT         NOT NULL,
                Name         NVARCHAR(50)   NOT NULL,
                SettingValue INT            NOT NULL,
                CONSTRAINT FK_LocationSetting_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id) ON DELETE CASCADE,
                CONSTRAINT CK_LocationSetting_Value CHECK (SettingValue >= 1),
                CONSTRAINT CK_LocationSetting_Name CHECK (Name IN (N''MaxGuestsPerBooking'', N''FamilyPartyMinGuests'', N''MaxPartyGuests'', N''PrivateDiningMinSeats'', N''PrivateDiningMaxSeats'', N''MaxCombinedTables'', N''TableSize''))
            );
            CREATE UNIQUE INDEX UX_LocationSetting_Single ON dbo.LocationSetting (LocationId, Name) WHERE Name <> N''TableSize'';
            CREATE INDEX IX_LocationSetting_LocationId ON dbo.LocationSetting (LocationId);';
    END

    -- Name rule: a LocationSetting table made by an earlier run of this script lacks MaxCombinedTables, so refresh it
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_LocationSetting_Name')
        ALTER TABLE dbo.LocationSetting DROP CONSTRAINT CK_LocationSetting_Name;

    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.LocationSetting ADD CONSTRAINT CK_LocationSetting_Name CHECK (Name IN (N''MaxGuestsPerBooking'', N''FamilyPartyMinGuests'', N''MaxPartyGuests'', N''PrivateDiningMinSeats'', N''PrivateDiningMaxSeats'', N''MaxCombinedTables'', N''TableSize''));';

    -- Preflight. Dynamic SQL, so the columns added above resolve at run time. Stops before any rule changes.
    EXEC sys.sp_executesql N'
        IF EXISTS (SELECT 1 FROM dbo.[Table] WHERE Capacity < 1)
            THROW 51010, N''A table has fewer than 1 seat. Fix it, then run again. Nothing was changed.'', 1;

        IF EXISTS (SELECT 1 FROM dbo.Reservation
                   WHERE Guests < 1 OR Kind NOT IN (N''Standard'', N''LargeParty'', N''FamilyParty''))
            THROW 51011, N''A booking has fewer than 1 guest or an unknown kind. Fix it, then run again. Nothing was changed.'', 1;';

    IF COL_LENGTH(N'dbo.Location', N'TableCapacities') IS NOT NULL
        EXEC sys.sp_executesql N'
            IF EXISTS (SELECT 1 FROM dbo.Location l
                       CROSS APPLY STRING_SPLIT(l.TableCapacities, N'','') s
                       WHERE TRY_CAST(LTRIM(RTRIM(s.value)) AS INT) IS NULL
                          OR TRY_CAST(LTRIM(RTRIM(s.value)) AS INT) < 1)
                THROW 51012, N''A location has a table size that is not a whole number of 1 or more. Fix it, then run again. Nothing was changed.'', 1;';

    -- Copy the table sizes of each location (only once per location)
    IF COL_LENGTH(N'dbo.Location', N'TableCapacities') IS NOT NULL
        EXEC sys.sp_executesql N'
            INSERT INTO dbo.LocationSetting (LocationId, Name, SettingValue)
            SELECT DISTINCT l.Id, N''TableSize'', CAST(LTRIM(RTRIM(s.value)) AS INT)
            FROM dbo.Location l
            CROSS APPLY STRING_SPLIT(l.TableCapacities, N'','') s
            WHERE NOT EXISTS (SELECT 1 FROM dbo.LocationSetting x WHERE x.LocationId = l.Id AND x.Name = N''TableSize'');';

    -- Booking limits of each location, set to the values that were in force before (only where not yet set)
    EXEC sys.sp_executesql N'
        INSERT INTO dbo.LocationSetting (LocationId, Name, SettingValue)
        SELECT l.Id, v.Name, v.SettingValue
        FROM dbo.Location l
        CROSS JOIN (VALUES
            (N''MaxGuestsPerBooking'', 10),
            (N''FamilyPartyMinGuests'', 20),
            (N''MaxPartyGuests'', 40),
            (N''PrivateDiningMinSeats'', 20),
            (N''PrivateDiningMaxSeats'', 40),
            (N''MaxCombinedTables'', 4)) AS v (Name, SettingValue)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.LocationSetting x WHERE x.LocationId = l.Id AND x.Name = v.Name);';

    -- Table seats: at least 1. The seat range per location is in LocationSetting.
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Table_Capacity')
        ALTER TABLE dbo.[Table] DROP CONSTRAINT CK_Table_Capacity;

    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.[Table] ADD CONSTRAINT CK_Table_Capacity CHECK (Capacity >= 1);';

    -- Reservation status: 'AwaitingManagerConfirmation' is 27 characters
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Reservation_Status')
        ALTER TABLE dbo.Reservation DROP CONSTRAINT CK_Reservation_Status;

    ALTER TABLE dbo.Reservation ALTER COLUMN Status NVARCHAR(40) NOT NULL;

    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Status CHECK (Status IN
            (N''Confirmed'', N''Seated'', N''Completed'', N''Cancelled'', N''NoShow'', N''PendingPayment'', N''AwaitingManagerConfirmation''));';

    -- Reservation kind: the party-size range per location is in LocationSetting
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Reservation_Kind')
        ALTER TABLE dbo.Reservation DROP CONSTRAINT CK_Reservation_Kind;

    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Kind CHECK (Kind IN (N''Standard'', N''LargeParty'', N''FamilyParty''));';

    -- The old per-location text column. Its values were copied above, so it is no longer read.
    IF COL_LENGTH(N'dbo.Location', N'TableCapacities') IS NOT NULL
        EXEC sys.sp_executesql N'
            IF OBJECT_ID(N''DF_Location_TableCapacities'', N''D'') IS NOT NULL
                ALTER TABLE dbo.Location DROP CONSTRAINT DF_Location_TableCapacities;
            ALTER TABLE dbo.Location DROP COLUMN TableCapacities;';

    -- ReservationTable: created once, then every existing booking gets its table
    IF OBJECT_ID(N'dbo.ReservationTable', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE TABLE dbo.ReservationTable
            (
                Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReservationTable PRIMARY KEY,
                ReservationId   BIGINT NOT NULL,
                TableId         BIGINT NOT NULL,
                CONSTRAINT FK_ReservationTable_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id) ON DELETE CASCADE,
                CONSTRAINT FK_ReservationTable_Table FOREIGN KEY (TableId) REFERENCES dbo.[Table] (Id)
            );
            CREATE UNIQUE INDEX IX_ReservationTable_Reservation_Table ON dbo.ReservationTable (ReservationId, TableId);
            CREATE INDEX IX_ReservationTable_TableId ON dbo.ReservationTable (TableId);';

        EXEC sys.sp_executesql N'
            INSERT INTO dbo.ReservationTable (ReservationId, TableId)
            SELECT r.Id, r.TableId FROM dbo.Reservation r;';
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
WHERE (TABLE_NAME = N'Table' AND COLUMN_NAME = N'IsPrivateDining')
   OR (TABLE_NAME = N'Reservation' AND COLUMN_NAME = N'Kind');

SELECT Name, COUNT(*) AS Rows FROM dbo.LocationSetting GROUP BY Name;

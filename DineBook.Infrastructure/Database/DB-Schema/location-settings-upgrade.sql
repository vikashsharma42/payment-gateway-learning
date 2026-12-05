/*
  DineBook: typed booking settings per location (run once, after party-bookings-upgrade.sql, on an existing DineBook database).

  Changes:
    LocationSetting      one row per location (one-to-one with Location). Typed columns:
                         MaxGuestsPerBooking, FamilyPartyMinGuests, MaxPartyGuests, PrivateDiningMinSeats,
                         PrivateDiningMaxSeats, MaxCombinedTables, AdvanceAmount (booking deposit), CancellationCharge.
    LocationTableSize    child rows of LocationSetting, one row per standard table size (Seats).

  Data:
    The name/value rows of the old LocationSetting are copied into the new columns and table sizes. Nothing is deleted:
    the old table is renamed to LocationSetting_Legacy. Check the new rows, then drop it yourself (the last query shows the check).
    Bookings: each booking keeps the deposit, cancellation charge and minimum food order it was made with (Reservation).
    Minimum food orders: each standard table size and the private dining rooms have a minimum per food order (default 0 = none).
    Before this script, the deposit and cancellation charge lived in configuration, not in the database. Every location
    that has booking limits gets the values below. They are the Dining:BookingAdvance and Dining:CancellationFee values
    in force. Change them at the top of this script if your appsettings.json differed.

  Preflight: if an existing location breaks a rule, the script stops, nothing is changed, and it prints the reason.
  Needs SQL Server 2016 or later. Run it once; a second run prints that it is already applied and changes nothing.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;

DECLARE @DefaultAdvance DECIMAL(18,2) = 600.00;
DECLARE @DefaultCancellationCharge DECIMAL(18,2) = 100.00;

IF @DefaultCancellationCharge > @DefaultAdvance
    THROW 51001, 'The default cancellation charge cannot be more than the default deposit. Nothing was changed.', 1;

IF COL_LENGTH(N'dbo.LocationSetting', N'AdvanceAmount') IS NULL
BEGIN
IF OBJECT_ID(N'dbo.LocationSetting', N'U') IS NULL
    THROW 51002, 'dbo.LocationSetting is missing. Run party-bookings-upgrade.sql first. Nothing was changed.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- One row per location: its old limits, and how many table sizes it has
    CREATE TABLE #Pivot
    (
        LocationId           BIGINT NOT NULL PRIMARY KEY,
        MaxGuestsPerBooking  INT NULL,
        FamilyPartyMinGuests INT NULL,
        MaxPartyGuests       INT NULL,
        PrivateDiningMinSeats INT NULL,
        PrivateDiningMaxSeats INT NULL,
        MaxCombinedTables    INT NULL,
        TableSizeCount       INT NOT NULL
    );

    INSERT INTO #Pivot (LocationId, MaxGuestsPerBooking, FamilyPartyMinGuests, MaxPartyGuests,
                        PrivateDiningMinSeats, PrivateDiningMaxSeats, MaxCombinedTables, TableSizeCount)
    SELECT s.LocationId,
           MAX(CASE WHEN s.Name = N'MaxGuestsPerBooking' THEN s.SettingValue END),
           MAX(CASE WHEN s.Name = N'FamilyPartyMinGuests' THEN s.SettingValue END),
           MAX(CASE WHEN s.Name = N'MaxPartyGuests' THEN s.SettingValue END),
           MAX(CASE WHEN s.Name = N'PrivateDiningMinSeats' THEN s.SettingValue END),
           MAX(CASE WHEN s.Name = N'PrivateDiningMaxSeats' THEN s.SettingValue END),
           MAX(CASE WHEN s.Name = N'MaxCombinedTables' THEN s.SettingValue END),
           SUM(CASE WHEN s.Name = N'TableSize' THEN 1 ELSE 0 END)
    FROM dbo.LocationSetting s
    GROUP BY s.LocationId;

    -- Preflight. Nothing has changed yet, so a failure here leaves the database as it was.
    IF EXISTS (SELECT 1 FROM #Pivot
               WHERE MaxGuestsPerBooking IS NULL OR FamilyPartyMinGuests IS NULL OR MaxPartyGuests IS NULL
                  OR PrivateDiningMinSeats IS NULL OR PrivateDiningMaxSeats IS NULL OR MaxCombinedTables IS NULL)
        THROW 51010, 'A location has some but not all of its booking limits. Fix it, then run again. Nothing was changed.', 1;

    IF EXISTS (SELECT 1 FROM #Pivot WHERE TableSizeCount = 0)
        THROW 51011, 'A location has booking limits but no table sizes. Fix it, then run again. Nothing was changed.', 1;

    IF EXISTS (SELECT 1 FROM #Pivot
               WHERE MaxGuestsPerBooking < 1 OR FamilyPartyMinGuests <= MaxGuestsPerBooking
                  OR MaxPartyGuests < FamilyPartyMinGuests OR PrivateDiningMinSeats < 1
                  OR PrivateDiningMaxSeats < PrivateDiningMinSeats OR MaxCombinedTables < 1)
        THROW 51012, 'A location has booking limits that do not fit together (see the Domain rules). Fix it, then run again. Nothing was changed.', 1;

    IF EXISTS (SELECT 1 FROM dbo.LocationSetting WHERE Name = N'TableSize'
               GROUP BY LocationId, SettingValue HAVING COUNT(*) > 1)
        THROW 51013, 'A location lists the same table size twice. Fix it, then run again. Nothing was changed.', 1;

    -- Step 1: keep the old table as LocationSetting_Legacy (its rows are kept), and rename its constraints out of the way
    EXEC sp_rename N'dbo.LocationSetting', N'LocationSetting_Legacy';
    EXEC sp_rename N'dbo.PK_LocationSetting', N'PK_LocationSettingLegacy', N'OBJECT';
    EXEC sp_rename N'dbo.FK_LocationSetting_Location', N'FK_LocationSettingLegacy_Location', N'OBJECT';
    EXEC sp_rename N'dbo.CK_LocationSetting_Value', N'CK_LocationSettingLegacy_Value', N'OBJECT';
    EXEC sp_rename N'dbo.CK_LocationSetting_Name', N'CK_LocationSettingLegacy_Name', N'OBJECT';
    EXEC sp_rename N'dbo.LocationSetting_Legacy.UX_LocationSetting_Single', N'UX_LocationSettingLegacy_Single', N'INDEX';
    EXEC sp_rename N'dbo.LocationSetting_Legacy.IX_LocationSetting_LocationId', N'IX_LocationSettingLegacy_LocationId', N'INDEX';

    -- Step 2: the new shape
    CREATE TABLE dbo.LocationSetting
    (
        Id                    BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationSetting PRIMARY KEY,
        LocationId            BIGINT        NOT NULL,
        MaxGuestsPerBooking   INT           NOT NULL,
        FamilyPartyMinGuests  INT           NOT NULL,
        MaxPartyGuests        INT           NOT NULL,
        PrivateDiningMinSeats INT           NOT NULL,
        PrivateDiningMaxSeats INT           NOT NULL,
        MaxCombinedTables     INT           NOT NULL,
        AdvanceAmount         DECIMAL(18,2) NOT NULL,
        CancellationCharge    DECIMAL(18,2) NOT NULL,
        PrivateDiningMinimumFoodOrder DECIMAL(18,2) NOT NULL CONSTRAINT DF_LocationSetting_PrivateDiningMinimumFoodOrder DEFAULT (0),
        CONSTRAINT FK_LocationSetting_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationSetting_MaxGuests CHECK (MaxGuestsPerBooking >= 1),
        CONSTRAINT CK_LocationSetting_FamilyMin CHECK (FamilyPartyMinGuests >= 1),
        CONSTRAINT CK_LocationSetting_MaxParty CHECK (MaxPartyGuests >= 1),
        CONSTRAINT CK_LocationSetting_PrivateMin CHECK (PrivateDiningMinSeats >= 1),
        CONSTRAINT CK_LocationSetting_PrivateMax CHECK (PrivateDiningMaxSeats >= 1),
        CONSTRAINT CK_LocationSetting_Combined CHECK (MaxCombinedTables >= 1),
        CONSTRAINT CK_LocationSetting_Advance CHECK (AdvanceAmount >= 0),
        CONSTRAINT CK_LocationSetting_Cancellation CHECK (CancellationCharge >= 0 AND CancellationCharge <= AdvanceAmount)
    );
    CREATE UNIQUE INDEX UX_LocationSetting_Location ON dbo.LocationSetting (LocationId);

    CREATE TABLE dbo.LocationTableSize
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationTableSize PRIMARY KEY,
        LocationSettingId BIGINT NOT NULL,
        Seats             INT    NOT NULL,
        MinimumFoodOrder  DECIMAL(18,2) NOT NULL CONSTRAINT DF_LocationTableSize_MinimumFoodOrder DEFAULT (0),
        CONSTRAINT FK_LocationTableSize_LocationSetting FOREIGN KEY (LocationSettingId) REFERENCES dbo.LocationSetting (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationTableSize_Seats CHECK (Seats >= 1),
        CONSTRAINT CK_LocationTableSize_Minimum CHECK (MinimumFoodOrder >= 0)
    );
    CREATE UNIQUE INDEX UX_LocationTableSize_Seats ON dbo.LocationTableSize (LocationSettingId, Seats);

    -- Step 3: copy the old values. Only locations that had booking limits get a row.
    EXEC sys.sp_executesql N'
        INSERT INTO dbo.LocationSetting (LocationId, MaxGuestsPerBooking, FamilyPartyMinGuests, MaxPartyGuests,
                                         PrivateDiningMinSeats, PrivateDiningMaxSeats, MaxCombinedTables,
                                         AdvanceAmount, CancellationCharge)
        SELECT p.LocationId, p.MaxGuestsPerBooking, p.FamilyPartyMinGuests, p.MaxPartyGuests,
               p.PrivateDiningMinSeats, p.PrivateDiningMaxSeats, p.MaxCombinedTables,
               @Advance, @Cancellation
        FROM #Pivot p;

        INSERT INTO dbo.LocationTableSize (LocationSettingId, Seats)
        SELECT s.Id, t.SettingValue
        FROM dbo.LocationSetting s
        INNER JOIN dbo.LocationSetting_Legacy t ON t.LocationId = s.LocationId AND t.Name = N''TableSize'';',
        N'@Advance DECIMAL(18,2), @Cancellation DECIMAL(18,2)',
        @Advance = @DefaultAdvance,
        @Cancellation = @DefaultCancellationCharge;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
END
GO

/*
  Booking terms (part 2). Each booking keeps the deposit and cancellation charge it was made with,
  so a later change to the location's settings never changes what a customer owes or gets back.
  Existing bookings: a paid deposit gives the amount; otherwise the location's current values (the values in force).
*/
IF COL_LENGTH(N'dbo.Reservation', N'DepositAmount') IS NULL
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        ALTER TABLE dbo.Reservation ADD DepositAmount DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_Reservation_DepositAmount DEFAULT (0);
        ALTER TABLE dbo.Reservation ADD CancellationCharge DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_Reservation_CancellationCharge DEFAULT (0);
        ALTER TABLE dbo.Reservation ADD MinimumFoodOrder DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_Reservation_MinimumFoodOrder DEFAULT (0);

        EXEC sys.sp_executesql N'
            UPDATE r
            SET DepositAmount = COALESCE(
                    (SELECT MAX(p.Amount_Amount) FROM dbo.Payment p
                     WHERE p.ReservationId = r.Id AND p.OrderId IS NULL AND p.Status = N''Paid''),
                    CASE WHEN r.Kind = N''Standard'' THEN ls.AdvanceAmount ELSE 0 END,
                    0)
            FROM dbo.Reservation r
            INNER JOIN dbo.[Table] t ON t.Id = r.TableId
            LEFT JOIN dbo.LocationSetting ls ON ls.LocationId = t.LocationId;

            UPDATE r
            SET CancellationCharge = CASE WHEN r.DepositAmount = 0 THEN 0
                                          WHEN ls.CancellationCharge < r.DepositAmount THEN ls.CancellationCharge
                                          ELSE r.DepositAmount END
            FROM dbo.Reservation r
            INNER JOIN dbo.[Table] t ON t.Id = r.TableId
            LEFT JOIN dbo.LocationSetting ls ON ls.LocationId = t.LocationId;

            ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Deposit
                CHECK (DepositAmount >= 0 AND (Kind = N''Standard'' OR DepositAmount = 0));
            ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_CancellationCharge
                CHECK (CancellationCharge >= 0 AND CancellationCharge <= DepositAmount);
            ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_MinimumFoodOrder
                CHECK (MinimumFoodOrder >= 0);';

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

/*
  Payments (part 3). A payment may have a zero gateway amount only when a booking deposit covers the order
  (the advance is recorded in AdvanceApplied). Existing rows all have amounts above zero, so this is safe.
*/
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Payment_Amount' AND definition NOT LIKE N'%AdvanceApplied%')
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;
        ALTER TABLE dbo.Payment DROP CONSTRAINT CK_Payment_Amount;
        ALTER TABLE dbo.Payment ADD CONSTRAINT CK_Payment_Amount
            CHECK (Amount_Amount >= 0 AND (Amount_Amount > 0 OR AdvanceApplied > 0));
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

-- Check: bookings and their terms
SELECT r.Id, r.Code, r.Kind, r.DepositAmount, r.CancellationCharge FROM dbo.Reservation r ORDER BY r.Id;

-- Check: every location with booking limits has one settings row and its table sizes
SELECT l.Id AS LocationId, l.Name, s.MaxGuestsPerBooking, s.FamilyPartyMinGuests, s.MaxPartyGuests,
       s.PrivateDiningMinSeats, s.PrivateDiningMaxSeats, s.MaxCombinedTables, s.AdvanceAmount, s.CancellationCharge,
       (SELECT COUNT(*) FROM dbo.LocationTableSize t WHERE t.LocationSettingId = s.Id) AS TableSizes
FROM dbo.Location l
LEFT JOIN dbo.LocationSetting s ON s.LocationId = l.Id
ORDER BY l.Id;

-- After checking the rows above, the old table can be dropped by hand. This script does not drop it:
-- DROP TABLE dbo.LocationSetting_Legacy;

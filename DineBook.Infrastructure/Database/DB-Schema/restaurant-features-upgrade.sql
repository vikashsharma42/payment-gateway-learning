/*
    UPGRADE script for an existing DineBook database: adds the three NOT NULL feature columns to dbo.Restaurant.
    Run once, after a backup. Idempotent: a column that already exists is skipped.
    Existing restaurants get an empty value (no cuisines, amenities or payment methods chosen yet);
    the owner or admin sets them later. The default is only used while the column is added, then removed,
    so the column matches the CREATE script (NOT NULL, no default).
    The whole script runs in one transaction.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'Cuisines')
BEGIN
    ALTER TABLE dbo.Restaurant ADD Cuisines NVARCHAR(300) NOT NULL CONSTRAINT DF_Restaurant_Cuisines_Upgrade DEFAULT (N'');
    ALTER TABLE dbo.Restaurant DROP CONSTRAINT DF_Restaurant_Cuisines_Upgrade;
END;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'Amenities')
BEGIN
    ALTER TABLE dbo.Restaurant ADD Amenities NVARCHAR(500) NOT NULL CONSTRAINT DF_Restaurant_Amenities_Upgrade DEFAULT (N'');
    ALTER TABLE dbo.Restaurant DROP CONSTRAINT DF_Restaurant_Amenities_Upgrade;
END;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'PaymentMethods')
BEGIN
    ALTER TABLE dbo.Restaurant ADD PaymentMethods NVARCHAR(200) NOT NULL CONSTRAINT DF_Restaurant_PaymentMethods_Upgrade DEFAULT (N'');
    ALTER TABLE dbo.Restaurant DROP CONSTRAINT DF_Restaurant_PaymentMethods_Upgrade;
END;

COMMIT TRANSACTION;

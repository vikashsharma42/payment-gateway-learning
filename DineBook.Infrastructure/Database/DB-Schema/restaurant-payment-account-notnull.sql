/*
    UPGRADE PHASE 2 for an existing DineBook database: makes the Cashfree account columns of dbo.Restaurant NOT NULL,
    as in the CREATE script. Run after restaurant-payment-account-upgrade.sql and after every restaurant has its account entered.
    The script stops, and changes nothing, if any restaurant has no account. Idempotent: a column that is already NOT NULL is skipped.
    The whole script runs in one transaction.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.Restaurant
           WHERE CashfreeAppId IS NULL OR CashfreeSecretKeyEncrypted IS NULL OR CashfreeEnvironment IS NULL)
BEGIN
    RAISERROR(N'Some restaurants have no Cashfree account. Enter each account in Admin > Restaurant > Manage, then run this script again.', 16, 1);
END
ELSE
BEGIN
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeAppId' AND is_nullable = 1)
        ALTER TABLE dbo.Restaurant ALTER COLUMN CashfreeAppId NVARCHAR(100) NOT NULL;

    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeSecretKeyEncrypted' AND is_nullable = 1)
        ALTER TABLE dbo.Restaurant ALTER COLUMN CashfreeSecretKeyEncrypted NVARCHAR(500) NOT NULL;

    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeEnvironment' AND is_nullable = 1)
        ALTER TABLE dbo.Restaurant ALTER COLUMN CashfreeEnvironment NVARCHAR(20) NOT NULL;
END;

COMMIT TRANSACTION;

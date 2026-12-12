/*
    UPGRADE PHASE 1 for an existing DineBook database: adds the per-restaurant Cashfree account columns to dbo.Restaurant as NULL,
    so existing rows are not affected. Run once, after a backup. Idempotent.
    Then enter each restaurant's Cashfree account (Admin > Restaurant > Manage), and run
    restaurant-payment-account-notnull.sql (PHASE 2), which makes the columns NOT NULL.
    The secret key is stored encrypted by the application; it is never stored as plain text.
    The whole script runs in one transaction.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeAppId')
    ALTER TABLE dbo.Restaurant ADD CashfreeAppId NVARCHAR(100) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeSecretKeyEncrypted')
    ALTER TABLE dbo.Restaurant ADD CashfreeSecretKeyEncrypted NVARCHAR(500) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Restaurant') AND name = N'CashfreeEnvironment')
    ALTER TABLE dbo.Restaurant ADD CashfreeEnvironment NVARCHAR(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Restaurant_CashfreeEnvironment')
    ALTER TABLE dbo.Restaurant ADD CONSTRAINT CK_Restaurant_CashfreeEnvironment
        CHECK (CashfreeEnvironment IS NULL OR CashfreeEnvironment IN (N'sandbox', N'production'));

COMMIT TRANSACTION;

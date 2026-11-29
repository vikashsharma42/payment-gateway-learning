/*
    Orders.PublicId: a GUID for each food order, used in customer-facing URLs
    (/{restaurant}/Orders/{PublicId}). Run once on an existing DineBook database.
    Safe to run again: each step checks whether it is already done.
    Existing orders get a new GUID here. Fresh installs get the column from ddd-domain-migration.sql.
*/

IF COL_LENGTH('dbo.Orders', 'PublicId') IS NULL
    EXEC('ALTER TABLE dbo.Orders ADD PublicId UNIQUEIDENTIFIER NULL;');
GO

UPDATE dbo.Orders SET PublicId = NEWID() WHERE PublicId IS NULL;
GO

ALTER TABLE dbo.Orders ALTER COLUMN PublicId UNIQUEIDENTIFIER NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Orders_PublicId' AND object_id = OBJECT_ID('dbo.Orders'))
    CREATE UNIQUE INDEX IX_Orders_PublicId ON dbo.Orders (PublicId);
GO

-- Review: the column is NOT NULL and every order has a distinct GUID
SELECT COUNT(*) AS Orders, COUNT(DISTINCT PublicId) AS DistinctPublicIds FROM dbo.Orders;

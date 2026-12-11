-- The restaurant's email, printed on the bill. Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Restaurant') AND name = 'Email')
    ALTER TABLE dbo.Restaurant ADD Email NVARCHAR(254) NULL;
GO

-- The restaurant owner's name. Existing restaurants start blank: the admin fills it in on their Manage page.
-- Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Restaurant') AND name = 'OwnerName')
    ALTER TABLE dbo.Restaurant ADD OwnerName NVARCHAR(150) NULL;
GO

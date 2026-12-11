-- The location's email, printed on its bills. Required for every location.
-- Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Location') AND name = 'Email')
    ALTER TABLE dbo.Location ADD Email NVARCHAR(254) NULL;
GO

-- Existing locations get their restaurant's email. A placeholder is used only when the restaurant has none:
-- the manager must replace it.
UPDATE l
SET l.Email = COALESCE(NULLIF(LTRIM(RTRIM(r.Email)), ''), 'update-me@dinebook.invalid')
FROM dbo.Location l
INNER JOIN dbo.Restaurant r ON r.Id = l.RestaurantId
WHERE l.Email IS NULL OR LTRIM(RTRIM(l.Email)) = '';
GO

ALTER TABLE dbo.Location ALTER COLUMN Email NVARCHAR(254) NOT NULL;
GO

-- Dishes without a category, and a category copy on each order line.
-- Run once on existing databases. Each step checks first, so running the script again does nothing.
-- GO separates the batches: a column added in one batch cannot be used in the same batch.

-- 1. A dish may have no category (listed under "Other")
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.MenuItem') AND name = N'MenuCategoryId' AND is_nullable = 0)
    ALTER TABLE dbo.MenuItem ALTER COLUMN MenuCategoryId BIGINT NULL;
GO

-- 2. Each order line keeps the category it was ordered under
IF COL_LENGTH('dbo.OrderItem', 'CategoryName') IS NULL
    ALTER TABLE dbo.OrderItem ADD CategoryName NVARCHAR(50) NULL;
GO

-- 3. Existing order lines take the category name of their dish
UPDATE oi
SET oi.CategoryName = NULLIF(LTRIM(RTRIM(mi.Category)), N'')
FROM dbo.OrderItem oi
JOIN dbo.MenuItem mi ON mi.Id = oi.MenuItemId
WHERE oi.CategoryName IS NULL;
GO

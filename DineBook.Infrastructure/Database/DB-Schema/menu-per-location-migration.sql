/*
    Menus per location: MenuCategory and MenuItem get a LocationId. Each location has its own menu.
    Run once on an EXISTING DineBook database that was created before this change. A new database made with
    ddd-domain-migration.sql already has these columns. Safe to run again.

    What it does to the old restaurant-wide menu:
      - The restaurant's default location (or its lowest-numbered location) keeps the existing categories and dishes.
      - Every other location of the restaurant gets its own COPY of the categories and of the dishes that are not removed.
      - Past orders still point at the original dishes. Nothing in an order changes.
    After this, managers edit each location's menu separately.

    Back up the database before running it.
*/
USE [DineBook];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('dbo.MenuCategory', 'LocationId') IS NULL
    ALTER TABLE dbo.MenuCategory ADD LocationId BIGINT NULL;
GO
IF COL_LENGTH('dbo.MenuItem', 'LocationId') IS NULL
    ALTER TABLE dbo.MenuItem ADD LocationId BIGINT NULL;
GO

IF EXISTS (SELECT 1 FROM dbo.MenuCategory WHERE LocationId IS NULL)
   OR EXISTS (SELECT 1 FROM dbo.MenuItem WHERE LocationId IS NULL)
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        -- The location that keeps each restaurant's existing menu: the default, otherwise the lowest id
        DECLARE @Keeper TABLE (RestaurantId BIGINT PRIMARY KEY, LocationId BIGINT NOT NULL);
        INSERT INTO @Keeper (RestaurantId, LocationId)
        SELECT RestaurantId, Id
        FROM (
            SELECT l.RestaurantId, l.Id,
                   ROW_NUMBER() OVER (PARTITION BY l.RestaurantId ORDER BY l.IsDefault DESC, l.Id) AS rn
            FROM dbo.Location l
        ) x
        WHERE rn = 1;

        -- A restaurant with a menu but no location cannot be migrated
        IF EXISTS (
            SELECT 1 FROM dbo.MenuItem i WHERE i.LocationId IS NULL AND NOT EXISTS (SELECT 1 FROM @Keeper k WHERE k.RestaurantId = i.RestaurantId))
           OR EXISTS (
            SELECT 1 FROM dbo.MenuCategory c WHERE c.LocationId IS NULL AND NOT EXISTS (SELECT 1 FROM @Keeper k WHERE k.RestaurantId = c.RestaurantId))
            THROW 51010, 'A restaurant has menu rows but no location. Add a location to it first.', 1;

        -- Copies for the other locations. Done BEFORE the originals are assigned, while they can still be told apart.
        INSERT INTO dbo.MenuCategory (RestaurantId, LocationId, Name, CreatedDateTime, CreatedBy, UpdatedDateTime, UpdatedBy)
        SELECT c.RestaurantId, l.Id, c.Name, SYSDATETIMEOFFSET(), N'menu-per-location-migration', SYSDATETIMEOFFSET(), N'menu-per-location-migration'
        FROM dbo.MenuCategory c
        JOIN @Keeper k ON k.RestaurantId = c.RestaurantId
        JOIN dbo.Location l ON l.RestaurantId = c.RestaurantId AND l.Id <> k.LocationId
        WHERE c.LocationId IS NULL;

        INSERT INTO dbo.MenuItem
            (RestaurantId, LocationId, MenuCategoryId, Name, Description, Category, Price_Amount, Price_Currency,
             ImageUrl, IsAvailable, DeletedAt, CreatedDateTime, CreatedBy, UpdatedDateTime, UpdatedBy)
        SELECT i.RestaurantId, l.Id, nc.Id, i.Name, i.Description, i.Category, i.Price_Amount, i.Price_Currency,
               i.ImageUrl, i.IsAvailable, NULL, SYSDATETIMEOFFSET(), N'menu-per-location-migration', SYSDATETIMEOFFSET(), N'menu-per-location-migration'
        FROM dbo.MenuItem i
        JOIN @Keeper k ON k.RestaurantId = i.RestaurantId
        JOIN dbo.Location l ON l.RestaurantId = i.RestaurantId AND l.Id <> k.LocationId
        LEFT JOIN dbo.MenuCategory oc ON oc.Id = i.MenuCategoryId
        LEFT JOIN dbo.MenuCategory nc ON nc.LocationId = l.Id AND nc.Name = oc.Name
        WHERE i.LocationId IS NULL AND i.DeletedAt IS NULL;

        -- The originals stay with the keeper location
        UPDATE c SET LocationId = k.LocationId
        FROM dbo.MenuCategory c JOIN @Keeper k ON k.RestaurantId = c.RestaurantId
        WHERE c.LocationId IS NULL;

        UPDATE i SET LocationId = k.LocationId
        FROM dbo.MenuItem i JOIN @Keeper k ON k.RestaurantId = i.RestaurantId
        WHERE i.LocationId IS NULL;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- Constraints and indexes
ALTER TABLE dbo.MenuCategory ALTER COLUMN LocationId BIGINT NOT NULL;
ALTER TABLE dbo.MenuItem ALTER COLUMN LocationId BIGINT NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenuCategory_Location')
    ALTER TABLE dbo.MenuCategory ADD CONSTRAINT FK_MenuCategory_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenuItem_Location')
    ALTER TABLE dbo.MenuItem ADD CONSTRAINT FK_MenuItem_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id);
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MenuCategory_Restaurant_Name' AND object_id = OBJECT_ID(N'dbo.MenuCategory'))
    DROP INDEX IX_MenuCategory_Restaurant_Name ON dbo.MenuCategory;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MenuItem_Restaurant_Available' AND object_id = OBJECT_ID(N'dbo.MenuItem'))
    DROP INDEX IX_MenuItem_Restaurant_Available ON dbo.MenuItem;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MenuCategory_Location_Name' AND object_id = OBJECT_ID(N'dbo.MenuCategory'))
    CREATE UNIQUE INDEX IX_MenuCategory_Location_Name ON dbo.MenuCategory (LocationId, Name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MenuItem_Location_Available' AND object_id = OBJECT_ID(N'dbo.MenuItem'))
    CREATE INDEX IX_MenuItem_Location_Available ON dbo.MenuItem (LocationId, IsAvailable);
GO

-- Review: dishes and categories per location
SELECT l.RestaurantId, l.Id AS LocationId, l.Name AS Location,
       (SELECT COUNT(*) FROM dbo.MenuCategory c WHERE c.LocationId = l.Id) AS Categories,
       (SELECT COUNT(*) FROM dbo.MenuItem i WHERE i.LocationId = l.Id AND i.DeletedAt IS NULL) AS Dishes
FROM dbo.Location l
ORDER BY l.RestaurantId, l.Id;
GO

/*
    DineBook ALTER script for EXISTING databases (run once).
    Adds the RestaurantMembership table and backfills it from ApplicationUser. It changes no existing table or row.

      RestaurantMembership  one row per customer, staff or manager per restaurant (backfilled from ApplicationUser)

    Dietary flags (MenuItem.IsVegetarian, IsVegan, IsGlutenFree) are existing columns and are not changed here.

    Safe to rerun: the table is created only if missing, and the backfill inserts only missing rows.
    Stops with an error (and writes nothing) if a customer, staff or manager has no restaurant.
    Fresh databases use ddd-domain-migration.sql instead.
    Authoritative data is unchanged: ApplicationUser.RestaurantId, LocationId and Role are still what the app reads.
*/
SET XACT_ABORT ON;
GO

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;
GO

/* Preflight: every non-admin user needs a restaurant before a membership can be created for them. */
IF EXISTS (SELECT 1 FROM dbo.ApplicationUser WHERE Role IN (N'Customer', N'Staff', N'Manager') AND RestaurantId IS NULL)
    THROW 51010, 'Some customers, staff or managers have no RestaurantId. Fix those rows first; nothing was changed.', 1;
GO

/* Create the table if it is missing (its own batch, so the backfill below can see it). */
IF OBJECT_ID(N'dbo.RestaurantMembership', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RestaurantMembership
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        ApplicationUserId BIGINT         NOT NULL,
        RestaurantId      BIGINT         NOT NULL,
        Role              NVARCHAR(20)   NOT NULL,
        CreatedDateTime   DATETIMEOFFSET NOT NULL,
        CreatedBy         NVARCHAR(256)  NOT NULL,
        UpdatedDateTime   DATETIMEOFFSET NOT NULL,
        UpdatedBy         NVARCHAR(256)  NOT NULL,
        RowVersion        ROWVERSION     NOT NULL,
        CONSTRAINT PK_RestaurantMembership PRIMARY KEY (Id),
        CONSTRAINT FK_RestaurantMembership_ApplicationUser FOREIGN KEY (ApplicationUserId) REFERENCES dbo.ApplicationUser (Id),
        CONSTRAINT FK_RestaurantMembership_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT CK_RestaurantMembership_Role CHECK (Role IN (N'Customer', N'Staff', N'Manager'))
    );
    CREATE UNIQUE INDEX IX_RestaurantMembership_User_Restaurant ON dbo.RestaurantMembership (ApplicationUserId, RestaurantId);
    CREATE INDEX IX_RestaurantMembership_Restaurant ON dbo.RestaurantMembership (RestaurantId);
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* Backfill memberships from the user's current restaurant and role. Admins have none. */
    INSERT INTO dbo.RestaurantMembership (ApplicationUserId, RestaurantId, Role, CreatedDateTime, CreatedBy, UpdatedDateTime, UpdatedBy)
    SELECT u.Id, u.RestaurantId, u.Role, SYSDATETIMEOFFSET(), N'system', SYSDATETIMEOFFSET(), N'system'
    FROM dbo.ApplicationUser AS u
    WHERE u.RestaurantId IS NOT NULL
      AND u.Role IN (N'Customer', N'Staff', N'Manager')
      AND NOT EXISTS (SELECT 1 FROM dbo.RestaurantMembership AS m WHERE m.ApplicationUserId = u.Id AND m.RestaurantId = u.RestaurantId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* Verify: the two counts should match. */
SELECT
    (SELECT COUNT(*) FROM dbo.RestaurantMembership) AS Memberships,
    (SELECT COUNT(*) FROM dbo.ApplicationUser WHERE RestaurantId IS NOT NULL AND Role IN (N'Customer', N'Staff', N'Manager')) AS ExpectedMemberships;
GO

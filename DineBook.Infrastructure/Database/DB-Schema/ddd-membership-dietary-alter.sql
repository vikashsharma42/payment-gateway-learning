/*
    DineBook ALTER script for EXISTING databases (old schema: ApplicationUser.Role, LocationId, IsActive).
    Moves role and location to ApplicationUserRole, and IsActive to Status.

    Stage 1 (safe, run first): creates ApplicationUserRole and copies each login's role and location into it.
                               Changes no existing column and no existing row.
    Stage 2 (DESTRUCTIVE, separate approval): drops ApplicationUser.Role, LocationId and IsActive,
                               and the unused RestaurantMembership table. Runs only if @ApproveDrop = 1
                               and both preflight checks pass.

    Fresh databases use ddd-domain-migration.sql instead.
*/
SET XACT_ABORT ON;
GO

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;
GO

/* ---------- Stage 1 ---------- */

/* Preflight: an admin has no restaurant; every other login needs one. Stop before writing anything. */
IF EXISTS (SELECT 1 FROM dbo.ApplicationUser WHERE Role <> N'Admin' AND RestaurantId IS NULL)
    THROW 51010, 'Some non-admin logins have no RestaurantId. Fix those rows first; nothing was changed.', 1;

/* Preflight: staff and managers need a location. */
IF EXISTS (SELECT 1 FROM dbo.ApplicationUser WHERE Role IN (N'Staff', N'Manager') AND LocationId IS NULL)
    THROW 51011, 'Some staff or managers have no LocationId. Fix those rows first; nothing was changed.', 1;
GO

IF OBJECT_ID(N'dbo.ApplicationUserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApplicationUserRole
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        ApplicationUserId BIGINT         NOT NULL,
        Role              NVARCHAR(20)   NOT NULL,
        LocationId        BIGINT         NULL,
        CreatedDateTime   DATETIMEOFFSET NOT NULL,
        CreatedBy         NVARCHAR(256)  NOT NULL,
        UpdatedDateTime   DATETIMEOFFSET NOT NULL,
        UpdatedBy         NVARCHAR(256)  NOT NULL,
        RowVersion        ROWVERSION     NOT NULL,
        CONSTRAINT PK_ApplicationUserRole PRIMARY KEY (Id),
        CONSTRAINT FK_ApplicationUserRole_ApplicationUser FOREIGN KEY (ApplicationUserId) REFERENCES dbo.ApplicationUser (Id),
        CONSTRAINT FK_ApplicationUserRole_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT CK_ApplicationUserRole_Role CHECK (Role IN (N'Customer', N'Staff', N'Manager', N'Admin')),
        CONSTRAINT CK_ApplicationUserRole_Location CHECK
        (
            (Role IN (N'Staff', N'Manager') AND LocationId IS NOT NULL)
            OR (Role IN (N'Customer', N'Admin') AND LocationId IS NULL)
        )
    );
    CREATE UNIQUE INDEX UX_ApplicationUserRole_ApplicationUserId ON dbo.ApplicationUserRole (ApplicationUserId);
    CREATE INDEX IX_ApplicationUserRole_LocationId ON dbo.ApplicationUserRole (LocationId);
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* Copy each login's role and location. Rerunnable: only logins without a role row are copied. */
    INSERT INTO dbo.ApplicationUserRole (ApplicationUserId, Role, LocationId, CreatedDateTime, CreatedBy, UpdatedDateTime, UpdatedBy)
    SELECT u.Id, u.Role, u.LocationId, SYSDATETIMEOFFSET(), N'system', SYSDATETIMEOFFSET(), N'system'
    FROM dbo.ApplicationUser AS u
    WHERE NOT EXISTS (SELECT 1 FROM dbo.ApplicationUserRole AS r WHERE r.ApplicationUserId = u.Id);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* Verify: both counts should match. */
SELECT
    (SELECT COUNT(*) FROM dbo.ApplicationUserRole) AS RoleRows,
    (SELECT COUNT(*) FROM dbo.ApplicationUser) AS Logins;
GO

/* ---------- Stage 2: DESTRUCTIVE. Read the note above before changing @ApproveDrop. ---------- */
DECLARE @ApproveDrop bit = 0;   -- set to 1 only after approval and after Stage 1 verified

IF @ApproveDrop = 0
    THROW 51020, 'Stage 2 is not approved. Set @ApproveDrop = 1 only after approval; nothing was dropped.', 1;
GO

/* Preflight: every login has exactly one role row, and RestaurantMembership is empty (it was never read). */
IF EXISTS (SELECT 1 FROM dbo.ApplicationUser u WHERE NOT EXISTS (SELECT 1 FROM dbo.ApplicationUserRole r WHERE r.ApplicationUserId = u.Id))
    THROW 51021, 'Some logins have no role row. Run Stage 1 first; nothing was dropped.', 1;
IF OBJECT_ID(N'dbo.RestaurantMembership', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM dbo.RestaurantMembership)
    THROW 51022, 'RestaurantMembership has rows. Review them first; nothing was dropped.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationUser_Location')
        ALTER TABLE dbo.ApplicationUser DROP CONSTRAINT FK_ApplicationUser_Location;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ApplicationUser_LocationId')
        DROP INDEX IX_ApplicationUser_LocationId ON dbo.ApplicationUser;
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ApplicationUser_Role')
        ALTER TABLE dbo.ApplicationUser DROP CONSTRAINT CK_ApplicationUser_Role;
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ApplicationUser_Restaurant')
        ALTER TABLE dbo.ApplicationUser DROP CONSTRAINT CK_ApplicationUser_Restaurant;
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ApplicationUser_Location')
        ALTER TABLE dbo.ApplicationUser DROP CONSTRAINT CK_ApplicationUser_Location;

    /* IsActive (bit) becomes Status (text). */
    IF COL_LENGTH(N'dbo.ApplicationUser', N'Status') IS NULL
        ALTER TABLE dbo.ApplicationUser ADD Status NVARCHAR(20) NULL;
    UPDATE dbo.ApplicationUser SET Status = CASE WHEN IsActive = 1 THEN N'Active' ELSE N'Inactive' END WHERE Status IS NULL;
    ALTER TABLE dbo.ApplicationUser ALTER COLUMN Status NVARCHAR(20) NOT NULL;
    ALTER TABLE dbo.ApplicationUser ADD CONSTRAINT CK_ApplicationUser_Status CHECK (Status IN (N'Active', N'Inactive'));
    ALTER TABLE dbo.ApplicationUser DROP COLUMN IsActive;

    ALTER TABLE dbo.ApplicationUser DROP COLUMN LocationId;
    ALTER TABLE dbo.ApplicationUser DROP COLUMN Role;

    IF OBJECT_ID(N'dbo.RestaurantMembership', N'U') IS NOT NULL
        DROP TABLE dbo.RestaurantMembership;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
    DineBook CREATE-ONLY schema script, matching the current Domain (DineBook.Domain)
    and the EF Core mapping (DineBook.Infrastructure/Database/Configurations).

    Tables (26):
      ApplicationUser, RestaurantMembership, Restaurant, Location, LocationSetting, LocationTableSize, LocationDepositRule,
      Table, Menu, MenuCategory, MenuItem, MenuItemVariant, MenuModifierGroup, MenuModifierOption, MenuItemAvailability,
      Reservation, ReservationTable, Orders, OrderStatusHistory, OrderItem, OrderItemSelectedOption, Payment,
      SecurityEvent, PageViewMetric, ApiCallMetric, ClientScriptError

    Mapping notes:
    - Address (Location) and Money (MenuItem.Price, OrderItem.UnitPrice, Payment.Amount)
      are owned value objects stored as columns in the owning table.
      Money columns are <Property>_Amount and <Property>_Currency.
    - Enums are stored as text and protected by CHECK constraints.
    - Table.Location is not stored: the table reaches its location through LocationId.
    - Orders.OrderNo is unique (for example ORD-20261126-K7Q2MX).
    - Each location has its own menu: MenuCategory and MenuItem carry LocationId (a dish at two locations is two rows).
    - Table labels are unique per location (no soft delete in the Domain).
    - Customer details for a booking come from ApplicationUser (Reservation.ApplicationUserId).
    - Each staff member and manager works at exactly one location (ApplicationUser.LocationId, required for those roles).
      Customers and admins have no location.
    - A Payment belongs to exactly one of: a reservation (deposit, ReservationId) or an order (food, OrderId).
      A food payment also has an order (OrderId, optional).
      AdvanceApplied is the deposit used on a food payment; RefundedAmount is the amount refunded so far.
    - Restaurant payment settings are per environment: SandboxAppId, SandboxSecretKeyEncrypted, ProductionAppId and
      ProductionSecretKeyEncrypted, with SandboxEnvironment and ProductionEnvironment naming the environment.
    - OutboxMessage is not mapped by any Domain entity or EF configuration. It is kept until the email outbox is decided.
    - RestaurantMembership: one row per user per restaurant (Customer, Staff or Manager). Admins have none.
      It is new and is not yet read by sign-in; ApplicationUser.RestaurantId, LocationId and Role are still authoritative.
    - Dietary flags (MenuItem.IsVegetarian, IsVegan, IsGlutenFree) are MenuItem columns. No separate table.
    - Party kinds: Standard is 1 to MaxGuestsPerBooking (9 by default), FamilyParty is FamilyPartyMinGuests (10 by default)
      and up. Both limits are per location in LocationSetting. LargeParty is kept only so existing rows stay valid.
    - Deposits: LocationDepositRule holds the percentages per reservation kind and guest band.
      Advance = BaseAmount x AdvancePercent / 100; cancellation charge = Advance x CancellationPercent / 100.
      Reservation.DepositAmount and CancellationCharge are the amounts saved when the booking is made.
    - Payment.FailureReason (Declined, Abandoned, GatewayError, Cancelled) and FailedDateTime are set when a payment fails.
    - NOT NULL rules: a text field the domain always fills is NOT NULL and holds an empty string when there is no value
      (restaurant phone, email, description and owner name; location phone and email; menu and order text; special requests;
      CreatedBy and UpdatedBy, which the context fills with 'system' when there is no user). Columns stay NULL only when
      the domain can leave them unset: ApplicationUser.Phone (staff and admins), the Payment gateway fields, the metrics
      values, and the optional ClientScriptError.Source and ApiCallMetric.Handler.
    - The 2026-12 upgrade scripts were folded into this file and removed. Run this on a new database only.

    IMPORTANT:
    - Run this only against the DineBook database, on a database with none of these tables.
    - It creates tables only. It does not migrate old data.
    - Back up the database before running it.
*/
USE [DineBook];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'DineBook'
    THROW 51000, 'Run this script only in the DineBook database.', 1;

-- Preflight in the same batch as the DDL, so a partly created schema is never extended
IF EXISTS
(
    SELECT 1 FROM sys.tables
    WHERE schema_id = SCHEMA_ID(N'dbo')
      AND name IN (N'ApplicationUser', N'Restaurant', N'Location', N'Table', N'MenuCategory',
                   N'LocationSetting', N'LocationTableSize', N'LocationDepositRule', N'MenuItem', N'Reservation', N'ReservationTable', N'Orders', N'OrderItem', N'Payment', N'SecurityEvent',
                   N'RestaurantMembership')
)
    THROW 51002, 'One or more DineBook tables already exist. Do not rerun this script on a partly created schema.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    /* Restaurant (Organization). Slug is the unique web address, for example spice-garden.
       Cuisine and Amenity are enum lists stored as comma-separated text (EF value conversion). */
    CREATE TABLE dbo.Restaurant
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        Name            NVARCHAR(100)  NOT NULL,
        Slug            NVARCHAR(60)   NOT NULL,
        OpensAt         TIME(7)        NOT NULL,
        ClosesAt        TIME(7)        NOT NULL,
        Status          NVARCHAR(20)   NOT NULL,
        Phone           NVARCHAR(15)   NOT NULL,
        Description     NVARCHAR(500)  NOT NULL,
        Email           NVARCHAR(254)  NOT NULL,
        OwnerName       NVARCHAR(150)  NOT NULL,
        TaxPercent      DECIMAL(5,2)   NOT NULL,
        SystemAccessFee DECIMAL(18,2)  NOT NULL,
        TaxType         NVARCHAR(20)   NOT NULL,
        Cuisine         NVARCHAR(255)  NOT NULL,
        Amenity         NVARCHAR(255)  NOT NULL,
        SandboxEnvironment           NVARCHAR(100)  NOT NULL,
        SandboxAppId                 NVARCHAR(100)  NOT NULL,
        SandboxSecretKeyEncrypted    NVARCHAR(500)  NOT NULL,
        ProductionEnvironment        NVARCHAR(100)  NOT NULL,
        ProductionAppId              NVARCHAR(100)  NOT NULL,
        ProductionSecretKeyEncrypted NVARCHAR(500)  NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Restaurant PRIMARY KEY (Id),
        CONSTRAINT CK_Restaurant_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_Restaurant_TaxPercent CHECK (TaxPercent BETWEEN 0 AND 28),
        CONSTRAINT CK_Restaurant_SystemAccessFee CHECK (SystemAccessFee BETWEEN 0 AND 500)
    );
    CREATE UNIQUE INDEX IX_Restaurant_Slug ON dbo.Restaurant (Slug);

    /* ApplicationUser (Identity). Customers and staff belong to a restaurant; admins do not. */
    CREATE TABLE dbo.ApplicationUser
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        Email           NVARCHAR(254) NOT NULL,
        PasswordHash    NVARCHAR(500) NOT NULL,
        FirstName       NVARCHAR(100) NOT NULL,
        LastName        NVARCHAR(100) NOT NULL,
        Role            NVARCHAR(20)  NOT NULL,
        CountryCode     NVARCHAR(2)   NOT NULL,
        Phone           NVARCHAR(15)  NULL,
        RestaurantId    BIGINT        NULL,
        LocationId      BIGINT        NULL,
        IsActive        BIT           NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256) NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256) NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_ApplicationUser PRIMARY KEY (Id),
        CONSTRAINT FK_ApplicationUser_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT CK_ApplicationUser_Role CHECK (Role IN (N'Customer', N'Staff', N'Manager', N'Admin')),
        CONSTRAINT CK_ApplicationUser_Restaurant CHECK
        (
            (Role = N'Admin' AND RestaurantId IS NULL)
            OR (Role <> N'Admin' AND RestaurantId IS NOT NULL)
        ),
        CONSTRAINT CK_ApplicationUser_Location CHECK
        (
            (Role IN (N'Staff', N'Manager') AND LocationId IS NOT NULL)
            OR (Role IN (N'Customer', N'Admin') AND LocationId IS NULL)
        )
    );
    /* One account per email and per phone within a restaurant, so one address can book at two restaurants.
       Admins (RestaurantId IS NULL) stay unique platform-wide, because NULLs are equal in a unique index. */
    CREATE UNIQUE INDEX IX_ApplicationUser_Restaurant_Email ON dbo.ApplicationUser (RestaurantId, Email);
    CREATE UNIQUE INDEX IX_ApplicationUser_Restaurant_Phone ON dbo.ApplicationUser (RestaurantId, Phone) WHERE Phone IS NOT NULL;

    /* Location (branch of a restaurant). Address is owned: columns Street, City, State, Country, ZipCode. */
    CREATE TABLE dbo.Location
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        RestaurantId    BIGINT         NOT NULL,
        Name            NVARCHAR(100)  NOT NULL,
        Slug            NVARCHAR(60)   NOT NULL,
        IsDefault       BIT            NOT NULL CONSTRAINT DF_Location_IsDefault DEFAULT (0),
        Phone           NVARCHAR(15)   NOT NULL,
        Email           NVARCHAR(254) NOT NULL,
        IsActive        BIT            NOT NULL,
        Street          NVARCHAR(200)  NOT NULL,
        City            NVARCHAR(100)  NOT NULL,
        State           NVARCHAR(100)  NOT NULL,
        Country         NVARCHAR(100)  NOT NULL,
        ZipCode         NVARCHAR(20)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Location PRIMARY KEY (Id),
        CONSTRAINT FK_Location_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT UQ_Location_Restaurant_Slug UNIQUE (RestaurantId, Slug)
    );

    /* The one location of a staff member or manager (added here because Location is created after ApplicationUser). */
    ALTER TABLE dbo.ApplicationUser ADD CONSTRAINT FK_ApplicationUser_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id);
    CREATE INDEX IX_ApplicationUser_LocationId ON dbo.ApplicationUser (LocationId);

    /* LocationSetting: booking settings of one location (one row per location, one-to-one with Location).
       The Domain checks that the limits fit together. The deposit rules are in LocationDepositRule. */
    CREATE TABLE dbo.LocationSetting
    (
        Id                    BIGINT IDENTITY(1,1) NOT NULL,
        LocationId            BIGINT        NOT NULL,
        MaxGuestsPerBooking   INT           NOT NULL,
        FamilyPartyMinGuests  INT           NOT NULL,
        MaxPartyGuests        INT           NOT NULL,
        PrivateDiningMinSeats INT           NOT NULL,
        PrivateDiningMaxSeats INT           NOT NULL,
        MaxCombinedTables     INT           NOT NULL,
        PrivateDiningMinimumFoodOrder DECIMAL(18,2) NOT NULL DEFAULT (0),
        ChangeCutoffHours     INT           NOT NULL DEFAULT 2,
        DepositWindowMinutes  INT           NOT NULL DEFAULT 30,
        MaxDepositRetries     INT           NOT NULL DEFAULT 2,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_LocationSetting PRIMARY KEY (Id),
        CONSTRAINT FK_LocationSetting_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationSetting_MaxGuests CHECK (MaxGuestsPerBooking >= 1),
        CONSTRAINT CK_LocationSetting_FamilyMin CHECK (FamilyPartyMinGuests >= 1),
        CONSTRAINT CK_LocationSetting_MaxParty CHECK (MaxPartyGuests >= 1),
        CONSTRAINT CK_LocationSetting_PrivateMin CHECK (PrivateDiningMinSeats >= 1),
        CONSTRAINT CK_LocationSetting_PrivateMax CHECK (PrivateDiningMaxSeats >= 1),
        CONSTRAINT CK_LocationSetting_Combined CHECK (MaxCombinedTables >= 1)
    );
    CREATE UNIQUE INDEX UX_LocationSetting_Location ON dbo.LocationSetting (LocationId);

    /* LocationDepositRule: the deposit of one reservation kind and guest band at a location, one row per band.
       Advance = BaseAmount x AdvancePercent / 100. Cancellation charge = Advance x CancellationPercent / 100.
       The Domain checks that bands of one kind do not overlap and lie inside that kind's party range. */
    CREATE TABLE dbo.LocationDepositRule
    (
        Id                    BIGINT IDENTITY(1,1) NOT NULL,
        LocationSettingId     BIGINT        NOT NULL,
        Kind                  NVARCHAR(20)  NOT NULL,
        MinGuests             INT           NOT NULL,
        MaxGuests             INT           NOT NULL,
        BaseAmount            DECIMAL(18,2) NOT NULL,
        AdvancePercent        DECIMAL(5,2)  NOT NULL,
        CancellationPercent   DECIMAL(5,2)  NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_LocationDepositRule PRIMARY KEY (Id),
        CONSTRAINT FK_LocationDepositRule_LocationSetting FOREIGN KEY (LocationSettingId) REFERENCES dbo.LocationSetting (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationDepositRule_Kind CHECK (Kind IN (N'Standard', N'LargeParty', N'FamilyParty')),
        CONSTRAINT CK_LocationDepositRule_Guests CHECK (MinGuests >= 1 AND MaxGuests >= MinGuests),
        CONSTRAINT CK_LocationDepositRule_Base CHECK (BaseAmount >= 0),
        CONSTRAINT CK_LocationDepositRule_Percents CHECK (AdvancePercent BETWEEN 0 AND 100 AND CancellationPercent BETWEEN 0 AND 100)
    );
    CREATE UNIQUE INDEX UX_LocationDepositRule_Setting_Kind_Min ON dbo.LocationDepositRule (LocationSettingId, Kind, MinGuests);

    /* LocationTableSize: the standard table sizes of a location's settings, one row per size. */
    CREATE TABLE dbo.LocationTableSize
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        LocationSettingId BIGINT NOT NULL,
        Seats             INT    NOT NULL,
        MinimumFoodOrder  DECIMAL(18,2) NOT NULL DEFAULT (0),
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_LocationTableSize PRIMARY KEY (Id),
        CONSTRAINT FK_LocationTableSize_LocationSetting FOREIGN KEY (LocationSettingId) REFERENCES dbo.LocationSetting (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationTableSize_Seats CHECK (Seats >= 1),
        CONSTRAINT CK_LocationTableSize_Minimum CHECK (MinimumFoodOrder >= 0)
    );
    CREATE UNIQUE INDEX UX_LocationTableSize_Seats ON dbo.LocationTableSize (LocationSettingId, Seats);

    /* Table (seats at one location). Labels are unique per location. The seat range is per location (LocationSetting). */
    CREATE TABLE dbo.[Table]
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        RestaurantId    BIGINT         NOT NULL,
        LocationId      BIGINT         NOT NULL,
        Label           NVARCHAR(20)   NOT NULL,
        Capacity        INT            NOT NULL,
        IsPrivateDining BIT            NOT NULL DEFAULT (0),
        Status          NVARCHAR(20)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Table PRIMARY KEY (Id),
        CONSTRAINT FK_Table_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT FK_Table_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT CK_Table_Capacity CHECK (Capacity >= 1),
        CONSTRAINT CK_Table_Status CHECK (Status IN (N'Available', N'Occupied', N'OutOfService'))
    );
    CREATE UNIQUE INDEX IX_Table_Location_Label ON dbo.[Table] (LocationId, Label);

    /* MenuCategory (section of a menu, for example Starters). */
    /* Menu (Breakfast, Lunch, Dinner ...). Belongs to one location. */
    CREATE TABLE dbo.Menu
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        LocationId      BIGINT         NOT NULL,
        Name            NVARCHAR(50)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Menu PRIMARY KEY (Id),
        CONSTRAINT UQ_Menu_Id_Location UNIQUE (Id, LocationId),
        CONSTRAINT FK_Menu_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id)
    );
    CREATE UNIQUE INDEX IX_Menu_Location_Name ON dbo.Menu (LocationId, Name);

    CREATE TABLE dbo.MenuCategory
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        LocationId      BIGINT         NOT NULL,
        MenuId          BIGINT         NULL,
        Name            NVARCHAR(50)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuCategory PRIMARY KEY (Id),
        CONSTRAINT UQ_MenuCategory_Id_Location UNIQUE (Id, LocationId),
        CONSTRAINT FK_MenuCategory_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT FK_MenuCategory_Menu FOREIGN KEY (MenuId, LocationId) REFERENCES dbo.Menu (Id, LocationId)
    );
    CREATE UNIQUE INDEX IX_MenuCategory_Menu_Name ON dbo.MenuCategory (MenuId, Name) WHERE MenuId IS NOT NULL;

    /* MenuItem (dish, one row per location). Price is Money: Amount and Currency.
       MenuCategoryId is optional: a dish without a category is listed under Other. */
    CREATE TABLE dbo.MenuItem
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        LocationId      BIGINT         NOT NULL,
        MenuCategoryId  BIGINT         NULL,
        Name            NVARCHAR(100)  NOT NULL,
        Description     NVARCHAR(300)  NOT NULL,
        Amount          DECIMAL(18,2)  NOT NULL,
        Currency        NVARCHAR(3)    NOT NULL,
        ImageUrl        NVARCHAR(100)  NOT NULL,
        IsAvailable     BIT            NOT NULL,
        IsVegetarian    BIT            NOT NULL CONSTRAINT DF_MenuItem_IsVegetarian DEFAULT (0),
        IsVegan         BIT            NOT NULL CONSTRAINT DF_MenuItem_IsVegan DEFAULT (0),
        IsGlutenFree    BIT            NOT NULL CONSTRAINT DF_MenuItem_IsGlutenFree DEFAULT (0),
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuItem PRIMARY KEY (Id),
        CONSTRAINT FK_MenuItem_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT FK_MenuItem_MenuCategory FOREIGN KEY (MenuCategoryId, LocationId) REFERENCES dbo.MenuCategory (Id, LocationId),
        CONSTRAINT CK_MenuItem_Price CHECK (Amount > 0 AND Amount <= 100000),
        CONSTRAINT CK_MenuItem_Dietary CHECK (IsVegan = 0 OR IsVegetarian = 1)
    );
    CREATE INDEX IX_MenuItem_Location_Available ON dbo.MenuItem (LocationId, IsAvailable);

    /* MenuItemVariant: a size of a dish with its own price (Half, Full). */
    CREATE TABLE dbo.MenuItemVariant
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        MenuItemId      BIGINT         NOT NULL,
        Name            NVARCHAR(50)   NOT NULL,
        Price_Amount    DECIMAL(18,2)  NOT NULL,
        Price_Currency  NVARCHAR(3)    NOT NULL,
        IsAvailable     BIT            NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuItemVariant PRIMARY KEY (Id),
        CONSTRAINT FK_MenuItemVariant_MenuItem FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItem (Id),
        CONSTRAINT CK_MenuItemVariant_Price CHECK (Price_Amount > 0)
    );
    CREATE UNIQUE INDEX IX_MenuItemVariant_MenuItem_Name ON dbo.MenuItemVariant (MenuItemId, Name);

    /* MenuModifierGroup: a choice for a dish (toppings). The customer picks between MinSelect and MaxSelect options. */
    CREATE TABLE dbo.MenuModifierGroup
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        MenuItemId      BIGINT         NOT NULL,
        Name            NVARCHAR(50)   NOT NULL,
        MinSelect       INT            NOT NULL,
        MaxSelect       INT            NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuModifierGroup PRIMARY KEY (Id),
        CONSTRAINT FK_MenuModifierGroup_MenuItem FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItem (Id),
        CONSTRAINT CK_MenuModifierGroup_Selection CHECK (MinSelect >= 0 AND MaxSelect >= MinSelect AND MaxSelect >= 1)
    );
    CREATE UNIQUE INDEX IX_MenuModifierGroup_MenuItem_Name ON dbo.MenuModifierGroup (MenuItemId, Name);

    /* MenuModifierOption: one option of a group, with its own price (zero allowed). */
    CREATE TABLE dbo.MenuModifierOption
    (
        Id                     BIGINT IDENTITY(1,1) NOT NULL,
        MenuModifierGroupId    BIGINT         NOT NULL,
        Name                   NVARCHAR(50)   NOT NULL,
        Price_Amount           DECIMAL(18,2)  NOT NULL,
        Price_Currency         NVARCHAR(3)    NOT NULL,
        CreatedDateTime        DATETIMEOFFSET NOT NULL,
        CreatedBy              NVARCHAR(256)  NOT NULL,
        UpdatedDateTime        DATETIMEOFFSET NOT NULL,
        UpdatedBy              NVARCHAR(256)  NOT NULL,
        RowVersion             ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuModifierOption PRIMARY KEY (Id),
        CONSTRAINT FK_MenuModifierOption_Group FOREIGN KEY (MenuModifierGroupId) REFERENCES dbo.MenuModifierGroup (Id),
        CONSTRAINT CK_MenuModifierOption_Price CHECK (Price_Amount >= 0)
    );
    CREATE UNIQUE INDEX IX_MenuModifierOption_Group_Name ON dbo.MenuModifierOption (MenuModifierGroupId, Name);

    /* MenuItemAvailability: a day and a time window in which the dish can be ordered. */
    CREATE TABLE dbo.MenuItemAvailability
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        MenuItemId      BIGINT         NOT NULL,
        Day             NVARCHAR(10)   NOT NULL,
        StartTime       TIME(0)        NOT NULL,
        EndTime         TIME(0)        NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_MenuItemAvailability PRIMARY KEY (Id),
        CONSTRAINT FK_MenuItemAvailability_MenuItem FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItem (Id),
        CONSTRAINT CK_MenuItemAvailability_Times CHECK (StartTime < EndTime),
        CONSTRAINT CK_MenuItemAvailability_Day CHECK (Day IN (N'Sunday', N'Monday', N'Tuesday', N'Wednesday', N'Thursday', N'Friday', N'Saturday'))
    );
    CREATE INDEX IX_MenuItemAvailability_MenuItem_Day ON dbo.MenuItemAvailability (MenuItemId, Day);

    /* RestaurantMembership: a user's role at one restaurant. Admins have no membership (see the check). */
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

    /* Reservation (booking). Guest name, phone and email are read from ApplicationUser. */
    CREATE TABLE dbo.Reservation
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        Code              NVARCHAR(8)    NOT NULL,
        RestaurantId      BIGINT         NOT NULL,
        ApplicationUserId BIGINT         NOT NULL,
        TableId           BIGINT         NOT NULL,
        Guests            INT            NOT NULL,
        StartsAt          DATETIME2(7)   NOT NULL,
        DurationMinutes   INT            NOT NULL,
        SpecialRequests   NVARCHAR(200)  NOT NULL,
        Status            NVARCHAR(40)   NOT NULL,
        Kind              NVARCHAR(20)   NOT NULL DEFAULT (N'Standard'),
        DepositAmount     DECIMAL(18,2)  NOT NULL DEFAULT (0),
        CancellationCharge DECIMAL(18,2) NOT NULL DEFAULT (0),
        MinimumFoodOrder   DECIMAL(18,2) NOT NULL DEFAULT (0),
        ChangeCutoffHours  INT            NOT NULL DEFAULT 2,
        DepositWindowMinutes INT          NOT NULL DEFAULT 30,
        MaxDepositRetries  INT            NOT NULL DEFAULT 2,
        ClientRequestId   NVARCHAR(64)   NULL,
        CreatedDateTime   DATETIMEOFFSET NOT NULL,
        CreatedBy         NVARCHAR(256)  NOT NULL,
        UpdatedDateTime   DATETIMEOFFSET NOT NULL,
        UpdatedBy         NVARCHAR(256)  NOT NULL,
        RowVersion        ROWVERSION     NOT NULL,
        CONSTRAINT PK_Reservation PRIMARY KEY (Id),
        CONSTRAINT FK_Reservation_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT FK_Reservation_ApplicationUser FOREIGN KEY (ApplicationUserId) REFERENCES dbo.ApplicationUser (Id),
        CONSTRAINT FK_Reservation_Table FOREIGN KEY (TableId) REFERENCES dbo.[Table] (Id),
        CONSTRAINT CK_Reservation_Guests CHECK (Guests >= 1),
        CONSTRAINT CK_Reservation_Duration CHECK (DurationMinutes >= 30),
        CONSTRAINT CK_Reservation_Deposit CHECK (DepositAmount >= 0),
        CONSTRAINT CK_Reservation_CancellationCharge CHECK (CancellationCharge >= 0 AND CancellationCharge <= DepositAmount),
        CONSTRAINT CK_Reservation_MinimumFoodOrder CHECK (MinimumFoodOrder >= 0),
        CONSTRAINT CK_Reservation_Status CHECK (Status IN (N'Confirmed', N'Seated', N'Completed', N'Cancelled', N'NoShow', N'PendingPayment', N'AwaitingManagerConfirmation')),
        CONSTRAINT CK_Reservation_Kind CHECK (Kind IN (N'Standard', N'LargeParty', N'FamilyParty'))
    );
    CREATE UNIQUE INDEX IX_Reservation_Code ON dbo.Reservation (Code);
    CREATE INDEX IX_Reservation_Restaurant_StartsAt ON dbo.Reservation (RestaurantId, StartsAt);
    CREATE INDEX IX_Reservation_ApplicationUserId ON dbo.Reservation (ApplicationUserId);
    CREATE UNIQUE INDEX UX_Reservation_User_ClientRequest ON dbo.Reservation (ApplicationUserId, ClientRequestId) WHERE ClientRequestId IS NOT NULL;

    /* ReservationTable: the tables a booking holds. A party can hold combined tables. TableId on Reservation is the main table. */
    CREATE TABLE dbo.ReservationTable
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        ReservationId   BIGINT NOT NULL,
        TableId         BIGINT NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_ReservationTable PRIMARY KEY (Id),
        CONSTRAINT FK_ReservationTable_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ReservationTable_Table FOREIGN KEY (TableId) REFERENCES dbo.[Table] (Id)
    );
    CREATE UNIQUE INDEX IX_ReservationTable_Reservation_Table ON dbo.ReservationTable (ReservationId, TableId);
    CREATE INDEX IX_ReservationTable_TableId ON dbo.ReservationTable (TableId);

    /* Orders (food order for one booking). OrderNo is created by OrderNumberHelper. */
    CREATE TABLE dbo.Orders
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        ReservationId   BIGINT         NOT NULL,
        RestaurantId    BIGINT         NOT NULL,
        OrderNo         NVARCHAR(20)   NOT NULL,
        PublicId        UNIQUEIDENTIFIER NOT NULL,
        Status          NVARCHAR(20)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Orders PRIMARY KEY (Id),
        CONSTRAINT FK_Orders_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id),
        CONSTRAINT FK_Orders_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Pending', N'Placed', N'Served', N'Cancelled'))
    );
    CREATE UNIQUE INDEX IX_Orders_OrderNo ON dbo.Orders (OrderNo);
    CREATE UNIQUE INDEX IX_Orders_PublicId ON dbo.Orders (PublicId);
    CREATE INDEX IX_Orders_ReservationId ON dbo.Orders (ReservationId);
    CREATE INDEX IX_Orders_Restaurant_CreatedDateTime ON dbo.Orders (RestaurantId, CreatedDateTime);

    /* OrderStatusHistory: every status change of an order (Pending, Placed, Served, Cancelled). */
    CREATE TABLE dbo.OrderStatusHistory
    (
        Id          BIGINT IDENTITY(1,1) NOT NULL,
        OrderId     BIGINT         NOT NULL,
        Status      NVARCHAR(20)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT PK_OrderStatusHistory PRIMARY KEY (Id),
        CONSTRAINT FK_OrderStatusHistory_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id) ON DELETE CASCADE,
        CONSTRAINT CK_OrderStatusHistory_Status CHECK (Status IN (N'Pending', N'Placed', N'Served', N'Cancelled'))
    );
    CREATE INDEX IX_OrderStatusHistory_OrderId_ChangedAt ON dbo.OrderStatusHistory (OrderId, ChangedAt);

    /* OrderItem (one dish in an order). The price is copied at ordering time. The item limit is MaxQuantityPerItem in the Domain. */
    CREATE TABLE dbo.OrderItem
    (
        Id                 BIGINT IDENTITY(1,1) NOT NULL,
        OrderId            BIGINT         NOT NULL,
        MenuItemId         BIGINT         NOT NULL,
        Amount             DECIMAL(18,2)  NOT NULL,
        Currency           NVARCHAR(3)    NOT NULL,
        Quantity           INT            NOT NULL,
        ItemNameSnapshot      NVARCHAR(100)  NULL,
        CategoryNameSnapshot  NVARCHAR(50)   NULL,
        ImageUrlSnapshot      NVARCHAR(100)  NULL,
        VariantNameSnapshot   NVARCHAR(50)   NULL,
        SpecialInstructions   NVARCHAR(200)  NULL,
        CreatedDateTime    DATETIMEOFFSET NOT NULL,
        CreatedBy          NVARCHAR(256)  NOT NULL,
        UpdatedDateTime    DATETIMEOFFSET NOT NULL,
        UpdatedBy          NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_OrderItem PRIMARY KEY (Id),
        CONSTRAINT FK_OrderItem_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id),
        CONSTRAINT FK_OrderItem_MenuItem FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItem (Id),
        CONSTRAINT CK_OrderItem_UnitPrice CHECK (Amount > 0),
        CONSTRAINT CK_OrderItem_Quantity CHECK (Quantity >= 1)
    );
    CREATE INDEX IX_OrderItem_OrderId ON dbo.OrderItem (OrderId);

    /* OrderItemSelectedOption: the modifier options chosen for an order line, copied at ordering time. */
    CREATE TABLE dbo.OrderItemSelectedOption
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        OrderItemId       BIGINT         NOT NULL,
        Name              NVARCHAR(50)   NOT NULL,
        Amount      DECIMAL(18,2)  NOT NULL,
        Currency    NVARCHAR(3)    NOT NULL,
        CONSTRAINT PK_OrderItemSelectedOption PRIMARY KEY (Id),
        CONSTRAINT FK_OrderItemSelectedOption_OrderItem FOREIGN KEY (OrderItemId) REFERENCES dbo.OrderItem (Id) ON DELETE CASCADE,
        CONSTRAINT CK_OrderItemSelectedOption_Price CHECK (Amount >= 0)
    );
    CREATE INDEX IX_OrderItemSelectedOption_OrderItemId ON dbo.OrderItemSelectedOption (OrderItemId);

    /* Payment (one Cashfree attempt). Every payment belongs to a booking (ReservationId).
       A food payment also has OrderId. Amount is Money: Amount_Amount and Amount_Currency.
       AdvanceApplied: deposit used on a food payment. RefundedAmount: amount refunded so far. */
    CREATE TABLE dbo.Payment
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        OrderId           BIGINT           NULL,
        Purpose           NVARCHAR(30)     NOT NULL,
        ReservationId     BIGINT NOT NULL,
        PublicId          UNIQUEIDENTIFIER NOT NULL,
        Amount_Amount     DECIMAL(18,2)    NOT NULL,
        Amount_Currency   NVARCHAR(3)      NOT NULL,
        AdvanceApplied    DECIMAL(18,2)    NOT NULL DEFAULT (0),
        RefundedAmount    DECIMAL(18,2)    NOT NULL DEFAULT (0),
        GatewayOrderId    NVARCHAR(100)    NOT NULL,
        PaymentSessionId  NVARCHAR(200)    NOT NULL,
        IdempotencyKey    NVARCHAR(64)     NOT NULL,
        RefundId          NVARCHAR(100)    NULL,
        TransactionId     NVARCHAR(100)    NULL,
        GatewayEnvironment NVARCHAR(20)    NULL,
        PaymentMethod     NVARCHAR(50)     NULL,
        PaidDateTime      DATETIMEOFFSET   NULL,
        FailureReason     NVARCHAR(20)     NULL,
        FailedDateTime    DATETIMEOFFSET   NULL,
        GatewayOrderJson       NVARCHAR(MAX)    NULL,
        GatewayPaymentJson     NVARCHAR(MAX)    NULL,
        GatewayWebhookJson     NVARCHAR(MAX)    NULL,
        GatewayRefundJson      NVARCHAR(MAX)    NULL,
        GatewayUpdatedDateTime DATETIMEOFFSET   NULL,
        Status            NVARCHAR(20)     NOT NULL,
        CreatedDateTime   DATETIMEOFFSET   NOT NULL,
        CreatedBy         NVARCHAR(256)    NOT NULL,
        UpdatedDateTime   DATETIMEOFFSET   NOT NULL,
        UpdatedBy         NVARCHAR(256)    NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        CONSTRAINT PK_Payment PRIMARY KEY (Id),
        CONSTRAINT FK_Payment_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id),
        CONSTRAINT FK_Payment_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id),
        CONSTRAINT CK_Payment_GatewayEnvironment CHECK ((GatewayEnvironment IS NOT NULL AND GatewayEnvironment IN (N'sandbox', N'production'))
            OR (GatewayEnvironment IS NULL AND PaymentSessionId = N'booking-advance')),
        CONSTRAINT CK_Payment_Amount CHECK (Amount_Amount >= 0 AND (Amount_Amount > 0 OR AdvanceApplied > 0)),
        CONSTRAINT CK_Payment_AdvanceApplied CHECK (AdvanceApplied >= 0),
        CONSTRAINT CK_Payment_RefundedAmount CHECK (RefundedAmount >= 0),
        CONSTRAINT CK_Payment_Status CHECK (Status IN (N'Pending', N'Paid', N'Failed', N'Refunded', N'RefundPending')),
        CONSTRAINT CK_Payment_FailureReason CHECK (FailureReason IS NULL OR FailureReason IN (N'Declined', N'Abandoned', N'GatewayError', N'Cancelled')),
        CONSTRAINT CK_Payment_Purpose CHECK (Purpose IN (N'ReservationDeposit', N'FoodOrderPayment')),
        CONSTRAINT CK_Payment_OneOwner CHECK ((Purpose = N'ReservationDeposit' AND ReservationId IS NOT NULL AND OrderId IS NULL) OR (Purpose = N'FoodOrderPayment' AND OrderId IS NOT NULL AND ReservationId IS NULL))
    );
    CREATE UNIQUE INDEX IX_Payment_GatewayOrderId ON dbo.Payment (GatewayOrderId);
    CREATE UNIQUE INDEX IX_Payment_IdempotencyKey ON dbo.Payment (IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
    CREATE INDEX IX_Payment_OrderId ON dbo.Payment (OrderId);
    CREATE INDEX IX_Payment_ReservationId ON dbo.Payment (ReservationId);
    CREATE INDEX IX_Payment_Status_CreatedDateTime ON dbo.Payment (Status, CreatedDateTime);

    /* Security events: suspected attacks, failed sign-ins and refused requests (risk scoring and the admin security log) */
    CREATE TABLE dbo.SecurityEvent
    (
        Id          BIGINT IDENTITY(1, 1) NOT NULL,
        OccurredAt  DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME(),
        Kind        NVARCHAR(40)   NOT NULL,
        Points      INT            NOT NULL,
        IpAddress   NVARCHAR(45)   NOT NULL,
        UserAgent   NVARCHAR(300)  NOT NULL,
        Method      NVARCHAR(10)   NOT NULL,
        Path        NVARCHAR(300)  NOT NULL,
        Subject     NVARCHAR(254)  NOT NULL,
        Detail      NVARCHAR(500)  NOT NULL,
        Blocked     BIT            NOT NULL,
        CONSTRAINT PK_SecurityEvent PRIMARY KEY (Id)
    );
    CREATE NONCLUSTERED INDEX IX_SecurityEvent_IpAddress_OccurredAt ON dbo.SecurityEvent (IpAddress, OccurredAt);
    CREATE NONCLUSTERED INDEX IX_SecurityEvent_Kind_Subject_OccurredAt ON dbo.SecurityEvent (Kind, Subject, OccurredAt);
    CREATE NONCLUSTERED INDEX IX_SecurityEvent_OccurredAt ON dbo.SecurityEvent (OccurredAt);

     CREATE TABLE dbo.PageViewMetric (
        Id              BIGINT         IDENTITY(1,1) NOT NULL,
        Route           NVARCHAR(200)  NOT NULL,
        DeviceClass     NVARCHAR(10)   NOT NULL,
        NavigationType  NVARCHAR(20)   NOT NULL,
        Lcp             FLOAT          NULL,
        Inp             FLOAT          NULL,
        Cls             FLOAT          NULL,
        Fcp             FLOAT          NULL,
        Ttfb            FLOAT          NULL,
        NavigationMs    FLOAT          NULL,
        OccurredAt      DATETIME2(3)   NOT NULL,
        CONSTRAINT PK_PageViewMetric PRIMARY KEY (Id),
        CONSTRAINT CK_PageViewMetric_DeviceClass CHECK (DeviceClass IN (N'mobile', N'desktop', N'other')),
        CONSTRAINT CK_PageViewMetric_NavigationType CHECK (NavigationType IN (N'navigate', N'reload', N'back_forward', N'prerender', N'other'))
     );
     CREATE NONCLUSTERED INDEX IX_PageViewMetric_OccurredAt ON dbo.PageViewMetric (OccurredAt);
    CREATE NONCLUSTERED INDEX IX_PageViewMetric_Route_OccurredAt ON dbo.PageViewMetric (Route, OccurredAt);

     CREATE TABLE dbo.ApiCallMetric (
        Id           BIGINT         IDENTITY(1,1) NOT NULL,
        Endpoint     NVARCHAR(200)  NOT NULL,
        Handler      NVARCHAR(60)   NULL,
        Method       NVARCHAR(10)   NOT NULL,
        StatusCode   INT            NOT NULL,
        DurationMs   FLOAT          NOT NULL,
        Failed       BIT            NOT NULL,
        OccurredAt   DATETIME2(3)   NOT NULL,
        CONSTRAINT PK_ApiCallMetric PRIMARY KEY (Id),
        CONSTRAINT CK_ApiCallMetric_Method CHECK (Method IN (N'GET', N'POST'))
    );
    CREATE NONCLUSTERED INDEX IX_ApiCallMetric_OccurredAt ON dbo.ApiCallMetric (OccurredAt);
    CREATE NONCLUSTERED INDEX IX_ApiCallMetric_Endpoint_OccurredAt ON dbo.ApiCallMetric (Endpoint, OccurredAt);

     CREATE TABLE dbo.ClientScriptError (
        Id          BIGINT         IDENTITY(1,1) NOT NULL,
        Route       NVARCHAR(200)  NOT NULL,
        Message     NVARCHAR(300)  NOT NULL,
        Source      NVARCHAR(200)  NULL,
        OccurredAt  DATETIME2(3)   NOT NULL,
        CONSTRAINT PK_ClientScriptError PRIMARY KEY (Id)
    );
    CREATE NONCLUSTERED INDEX IX_ClientScriptError_OccurredAt ON dbo.ClientScriptError (OccurredAt);
    CREATE NONCLUSTERED INDEX IX_ClientScriptError_Route_OccurredAt ON dbo.ClientScriptError (Route, OccurredAt);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* Verify the created tables. */
SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
  AND TABLE_NAME IN (N'ApplicationUser', N'Restaurant', N'Location', N'Table', N'MenuCategory',
                     N'LocationSetting', N'LocationTableSize', N'LocationDepositRule', N'MenuItem', N'Reservation', N'ReservationTable', N'Orders', N'OrderItem', N'Payment', N'SecurityEvent')
ORDER BY TABLE_NAME;
GO
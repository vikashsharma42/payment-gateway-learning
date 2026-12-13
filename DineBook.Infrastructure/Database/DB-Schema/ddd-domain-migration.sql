/*
    DineBook CREATE-ONLY schema script, matching the current Domain (DineBook.Domain)
    and the EF Core mapping (DineBook.Infrastructure/Database/Configurations).

    Tables (17 with the logs):
      ApplicationUser, Restaurant, Location, LocationSetting, LocationTableSize, LocationDepositRule, Table,
      MenuCategory, MenuItem, Reservation, ReservationTable, Orders, OrderItem, Payment, SecurityEvent,
      PageViewMetric, ApiCallMetric, ClientScriptError, OutboxMessage

    Mapping notes:
    - Address (Location) and Money (MenuItem.Price, OrderItem.UnitPrice, Payment.Amount)
      are owned value objects stored as columns in the owning table.
      Money columns are <Property>_Amount and <Property>_Currency.
    - Enums are stored as text and protected by CHECK constraints.
    - Table.Location is the location name (free text copied from Location).
    - Orders.OrderNo is unique (for example ORD-20261126-K7Q2MX).
    - Each location has its own menu: MenuCategory and MenuItem carry LocationId (a dish at two locations is two rows).
    - Tables are soft-deleted with IsDeleted; a removed label can be reused in the same location.
    - Customer details for a booking come from ApplicationUser (Reservation.ApplicationUserId).
    - A Payment belongs to a food order (OrderId) or to a booking (ReservationId, the booking deposit).
      AdvanceApplied is the deposit used on a food payment; RefundedAmount is the amount refunded so far.
    - Party kinds: Standard is 1 to MaxGuestsPerBooking (9 by default), FamilyParty is FamilyPartyMinGuests (10 by default)
      and up. Both limits are per location in LocationSetting. LargeParty is kept only so existing rows stay valid.
    - Deposits: LocationDepositRule holds the percentages per reservation kind and guest band.
      Advance = BaseAmount x AdvancePercent / 100; cancellation charge = Advance x CancellationPercent / 100.
      Reservation.DepositAmount and CancellationCharge are the amounts saved when the booking is made.
    - Payment.FailureReason (Declined, Abandoned, GatewayError, Cancelled) and FailedDateTime are set when a payment fails.
    - NOT NULL rules: a text field the domain always fills is NOT NULL and holds an empty string when there is no value
      (restaurant phone, email, description and owner name; location phone and email; menu and order text; special requests;
      CreatedBy and UpdatedBy, which the context fills with 'system' when there is no user). Columns stay NULL only when
      the domain can leave them unset: ApplicationUser.Phone (staff and admins), the Cashfree payment fields, the metrics
      values, MenuCategoryId, and the optional ClientScriptError.Source and ApiCallMetric.Handler.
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
                   N'LocationSetting', N'LocationTableSize', N'LocationDepositRule', N'MenuItem', N'Reservation', N'ReservationTable', N'Orders', N'OrderItem', N'Payment', N'SecurityEvent')
)
    THROW 51002, 'One or more DineBook tables already exist. Do not rerun this script on a partly created schema.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    /* Restaurant (Organization). Slug is the unique web address, for example spice-garden. */
    CREATE TABLE dbo.Restaurant
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Restaurant PRIMARY KEY,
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
        Cuisines        NVARCHAR(300)  NOT NULL,
        Amenities       NVARCHAR(500)  NOT NULL,
        CashfreeEnvironment                  NVARCHAR(20)   NOT NULL,
        CashfreeSandboxAppId                 NVARCHAR(100)  NOT NULL,
        CashfreeSandboxSecretKeyEncrypted    NVARCHAR(500)  NOT NULL,
        CashfreeProductionAppId              NVARCHAR(100)  NOT NULL,
        CashfreeProductionSecretKeyEncrypted NVARCHAR(500)  NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT CK_Restaurant_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_Restaurant_TaxPercent CHECK (TaxPercent BETWEEN 0 AND 28),
        CONSTRAINT CK_Restaurant_SystemAccessFee CHECK (SystemAccessFee BETWEEN 0 AND 500),
        CONSTRAINT CK_Restaurant_CashfreeEnvironment CHECK (CashfreeEnvironment IN (N'sandbox', N'production')),
        /* The environment in use must have its app id and secret key */
        CONSTRAINT CK_Restaurant_CashfreeActiveKeys CHECK (
            (CashfreeEnvironment = N'sandbox' AND CashfreeSandboxAppId IS NOT NULL AND CashfreeSandboxSecretKeyEncrypted IS NOT NULL)
            OR (CashfreeEnvironment = N'production' AND CashfreeProductionAppId IS NOT NULL AND CashfreeProductionSecretKeyEncrypted IS NOT NULL))
    );
    CREATE UNIQUE INDEX IX_Restaurant_Slug ON dbo.Restaurant (Slug);

    /* ApplicationUser (Identity). Customers and staff belong to a restaurant; admins do not. */
    CREATE TABLE dbo.ApplicationUser
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ApplicationUser PRIMARY KEY,
        Email           NVARCHAR(254) NOT NULL,
        PasswordHash    NVARCHAR(500) NOT NULL,
        FirstName       NVARCHAR(100) NOT NULL,
        LastName        NVARCHAR(100) NOT NULL,
        Role            NVARCHAR(20)  NOT NULL,
        CountryCode     NVARCHAR(2)   NOT NULL,
        Phone           NVARCHAR(15)  NULL,
        RestaurantId    BIGINT        NULL,
        IsActive        BIT           NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256) NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256) NOT NULL,
        CONSTRAINT FK_ApplicationUser_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT CK_ApplicationUser_Role CHECK (Role IN (N'Customer', N'Staff', N'Manager', N'Admin')),
        CONSTRAINT CK_ApplicationUser_Restaurant CHECK
        (
            (Role = N'Admin' AND RestaurantId IS NULL)
            OR (Role <> N'Admin' AND RestaurantId IS NOT NULL)
        )
    );
    /* One account per email and per phone within a restaurant, so one address can book at two restaurants.
       Admins (RestaurantId IS NULL) stay unique platform-wide, because NULLs are equal in a unique index. */
    CREATE UNIQUE INDEX IX_ApplicationUser_Restaurant_Email ON dbo.ApplicationUser (RestaurantId, Email);
    CREATE UNIQUE INDEX IX_ApplicationUser_Restaurant_Phone ON dbo.ApplicationUser (RestaurantId, Phone) WHERE Phone IS NOT NULL;

    /* Location (branch of a restaurant). Address is owned: columns Street, City, State, Country, ZipCode. */
    CREATE TABLE dbo.Location
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Location PRIMARY KEY,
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
        CONSTRAINT FK_Location_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT UQ_Location_Restaurant_Slug UNIQUE (RestaurantId, Slug)
    );

    /* LocationSetting: booking settings of one location (one row per location, one-to-one with Location).
       The Domain checks that the limits fit together. The deposit rules are in LocationDepositRule. */
    CREATE TABLE dbo.LocationSetting
    (
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        Id                    BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationSetting PRIMARY KEY,
        LocationId            BIGINT        NOT NULL,
        MaxGuestsPerBooking   INT           NOT NULL,
        FamilyPartyMinGuests  INT           NOT NULL,
        MaxPartyGuests        INT           NOT NULL,
        PrivateDiningMinSeats INT           NOT NULL,
        PrivateDiningMaxSeats INT           NOT NULL,
        MaxCombinedTables     INT           NOT NULL,
        PrivateDiningMinimumFoodOrder DECIMAL(18,2) NOT NULL CONSTRAINT DF_LocationSetting_PrivateDiningMinimumFoodOrder DEFAULT (0),
        ChangeCutoffHours     INT           NOT NULL CONSTRAINT DF_LocationSetting_ChangeCutoffHours DEFAULT 2,
        DepositWindowMinutes  INT           NOT NULL CONSTRAINT DF_LocationSetting_DepositWindowMinutes DEFAULT 30,
        MaxDepositRetries     INT           NOT NULL CONSTRAINT DF_LocationSetting_MaxDepositRetries DEFAULT 2,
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
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        Id                    BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationDepositRule PRIMARY KEY,
        LocationSettingId     BIGINT        NOT NULL,
        Kind                  NVARCHAR(20)  NOT NULL,
        MinGuests             INT           NOT NULL,
        MaxGuests             INT           NOT NULL,
        BaseAmount            DECIMAL(18,2) NOT NULL,
        AdvancePercent        DECIMAL(5,2)  NOT NULL,
        CancellationPercent   DECIMAL(5,2)  NOT NULL,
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
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LocationTableSize PRIMARY KEY,
        LocationSettingId BIGINT NOT NULL,
        Seats             INT    NOT NULL,
        MinimumFoodOrder  DECIMAL(18,2) NOT NULL CONSTRAINT DF_LocationTableSize_MinimumFoodOrder DEFAULT (0),
        CONSTRAINT FK_LocationTableSize_LocationSetting FOREIGN KEY (LocationSettingId) REFERENCES dbo.LocationSetting (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LocationTableSize_Seats CHECK (Seats >= 1),
        CONSTRAINT CK_LocationTableSize_Minimum CHECK (MinimumFoodOrder >= 0)
    );
    CREATE UNIQUE INDEX UX_LocationTableSize_Seats ON dbo.LocationTableSize (LocationSettingId, Seats);

    /* Table (seats at one location). Labels are unique per location among active (not removed) tables. The seat range is per location (LocationSetting). */
    CREATE TABLE dbo.[Table]
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Table PRIMARY KEY,
        RestaurantId    BIGINT         NOT NULL,
        LocationId      BIGINT         NOT NULL,
        Label           NVARCHAR(20)   NOT NULL,
        Capacity        INT            NOT NULL,
        IsPrivateDining BIT            NOT NULL CONSTRAINT DF_Table_IsPrivateDining DEFAULT (0),
        Location        NVARCHAR(100)  NOT NULL,
        Status          NVARCHAR(20)   NOT NULL,
        IsDeleted       BIT            NOT NULL,
        DeletedAt       DATETIMEOFFSET NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT FK_Table_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT FK_Table_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT CK_Table_Capacity CHECK (Capacity >= 1),
        CONSTRAINT CK_Table_Status CHECK (Status IN (N'Available', N'Occupied', N'OutOfService'))
    );
    CREATE UNIQUE INDEX IX_Table_Location_Label ON dbo.[Table] (LocationId, Label) WHERE IsDeleted = 0;

    /* MenuCategory (section of a menu, for example Starters). */
    CREATE TABLE dbo.MenuCategory
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MenuCategory PRIMARY KEY,
        RestaurantId    BIGINT         NOT NULL,
        LocationId      BIGINT         NOT NULL,
        Name            NVARCHAR(50)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT FK_MenuCategory_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT FK_MenuCategory_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id)
    );
    CREATE UNIQUE INDEX IX_MenuCategory_Location_Name ON dbo.MenuCategory (LocationId, Name);

    /* MenuItem (dish). Price is Money: Price_Amount and Price_Currency. */
    CREATE TABLE dbo.MenuItem
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MenuItem PRIMARY KEY,
        RestaurantId    BIGINT         NOT NULL,
        LocationId      BIGINT         NOT NULL,
        MenuCategoryId  BIGINT         NULL,
        Name            NVARCHAR(100)  NOT NULL,
        Description     NVARCHAR(300)  NOT NULL,
        Category        NVARCHAR(50)   NOT NULL,
        Price_Amount    DECIMAL(18,2)  NOT NULL,
        Price_Currency  NVARCHAR(3)    NOT NULL,
        ImageUrl        NVARCHAR(100)  NOT NULL,
        IsAvailable     BIT            NOT NULL,
        DeletedAt       DATETIMEOFFSET NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT FK_MenuItem_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT FK_MenuItem_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (Id),
        CONSTRAINT FK_MenuItem_MenuCategory FOREIGN KEY (MenuCategoryId) REFERENCES dbo.MenuCategory (Id),
        CONSTRAINT CK_MenuItem_Price CHECK (Price_Amount > 0 AND Price_Amount <= 100000)
    );
    CREATE INDEX IX_MenuItem_Location_Available ON dbo.MenuItem (LocationId, IsAvailable);

    /* Reservation (booking). Guest name, phone and email are read from ApplicationUser. */
    CREATE TABLE dbo.Reservation
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservation PRIMARY KEY,
        Code              NVARCHAR(8)    NOT NULL,
        RestaurantId      BIGINT         NOT NULL,
        ApplicationUserId BIGINT         NOT NULL,
        TableId           BIGINT         NOT NULL,
        Guests            INT            NOT NULL,
        StartsAt          DATETIME2(7)   NOT NULL,
        DurationMinutes   INT            NOT NULL,
        SpecialRequests   NVARCHAR(200)  NOT NULL,
        Status            NVARCHAR(40)   NOT NULL,
        Kind              NVARCHAR(20)   NOT NULL CONSTRAINT DF_Reservation_Kind DEFAULT (N'Standard'),
        DepositAmount     DECIMAL(18,2)  NOT NULL CONSTRAINT DF_Reservation_DepositAmount DEFAULT (0),
        CancellationCharge DECIMAL(18,2) NOT NULL CONSTRAINT DF_Reservation_CancellationCharge DEFAULT (0),
        MinimumFoodOrder   DECIMAL(18,2) NOT NULL CONSTRAINT DF_Reservation_MinimumFoodOrder DEFAULT (0),
        ChangeCutoffHours  INT            NOT NULL CONSTRAINT DF_Reservation_ChangeCutoffHours DEFAULT 2,
        DepositWindowMinutes INT          NOT NULL CONSTRAINT DF_Reservation_DepositWindowMinutes DEFAULT 30,
        MaxDepositRetries  INT            NOT NULL CONSTRAINT DF_Reservation_MaxDepositRetries DEFAULT 2,
        ClientRequestId   NVARCHAR(64)   NULL,
        CreatedDateTime   DATETIMEOFFSET NOT NULL,
        CreatedBy         NVARCHAR(256)  NOT NULL,
        UpdatedDateTime   DATETIMEOFFSET NOT NULL,
        UpdatedBy         NVARCHAR(256)  NOT NULL,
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
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReservationTable PRIMARY KEY,
        ReservationId   BIGINT NOT NULL,
        TableId         BIGINT NOT NULL,
        CONSTRAINT FK_ReservationTable_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ReservationTable_Table FOREIGN KEY (TableId) REFERENCES dbo.[Table] (Id)
    );
    CREATE UNIQUE INDEX IX_ReservationTable_Reservation_Table ON dbo.ReservationTable (ReservationId, TableId);
    CREATE INDEX IX_ReservationTable_TableId ON dbo.ReservationTable (TableId);

    /* Orders (food order for one booking). OrderNo is created by OrderNumberHelper. */
    CREATE TABLE dbo.Orders
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        ReservationId   BIGINT         NOT NULL,
        RestaurantId    BIGINT         NOT NULL,
        OrderNo         NVARCHAR(20)   NOT NULL,
        PublicId        UNIQUEIDENTIFIER NOT NULL,
        Status          NVARCHAR(20)   NOT NULL,
        CreatedDateTime DATETIMEOFFSET NOT NULL,
        CreatedBy       NVARCHAR(256)  NOT NULL,
        UpdatedDateTime DATETIMEOFFSET NOT NULL,
        UpdatedBy       NVARCHAR(256)  NOT NULL,
        CONSTRAINT FK_Orders_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id),
        CONSTRAINT FK_Orders_Restaurant FOREIGN KEY (RestaurantId) REFERENCES dbo.Restaurant (Id),
        CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Placed', N'Served', N'Cancelled'))
    );
    CREATE UNIQUE INDEX IX_Orders_OrderNo ON dbo.Orders (OrderNo);
    CREATE UNIQUE INDEX IX_Orders_PublicId ON dbo.Orders (PublicId);
    CREATE INDEX IX_Orders_ReservationId ON dbo.Orders (ReservationId);
    CREATE INDEX IX_Orders_Restaurant_CreatedDateTime ON dbo.Orders (RestaurantId, CreatedDateTime);

    /* OrderItem (one dish in an order). Name, price and photo are copied at ordering time. */
    CREATE TABLE dbo.OrderItem
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id                 BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItem PRIMARY KEY,
        OrderId            BIGINT         NOT NULL,
        MenuItemId         BIGINT         NOT NULL,
        ItemName           NVARCHAR(100)  NOT NULL,
        CategoryName       NVARCHAR(50)   NOT NULL,
        UnitPrice_Amount   DECIMAL(18,2)  NOT NULL,
        UnitPrice_Currency NVARCHAR(3)    NOT NULL,
        Quantity           INT            NOT NULL,
        ImageUrl           NVARCHAR(100)  NOT NULL,
        CreatedDateTime    DATETIMEOFFSET NOT NULL,
        CreatedBy          NVARCHAR(256)  NOT NULL,
        UpdatedDateTime    DATETIMEOFFSET NOT NULL,
        UpdatedBy          NVARCHAR(256)  NOT NULL,
        CONSTRAINT FK_OrderItem_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id),
        CONSTRAINT FK_OrderItem_MenuItem FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItem (Id),
        CONSTRAINT CK_OrderItem_UnitPrice CHECK (UnitPrice_Amount > 0),
        CONSTRAINT CK_OrderItem_Quantity CHECK (Quantity BETWEEN 1 AND 20)
    );
    CREATE INDEX IX_OrderItem_OrderId ON dbo.OrderItem (OrderId);

    /* Payment (one Cashfree attempt). A food payment has OrderId; a booking deposit has ReservationId and no order.
       Amount is Money: Amount_Amount and Amount_Currency.
       AdvanceApplied: deposit used on a food payment. RefundedAmount: amount refunded so far. */
    CREATE TABLE dbo.Payment
    (
        RowVersion      ROWVERSION     NOT NULL,
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payment PRIMARY KEY,
        OrderId           BIGINT           NULL,
        ReservationId     BIGINT           NULL,
        PublicId          UNIQUEIDENTIFIER NOT NULL,
        Amount_Amount     DECIMAL(18,2)    NOT NULL,
        Amount_Currency   NVARCHAR(3)      NOT NULL,
        AdvanceApplied    DECIMAL(18,2)    NOT NULL CONSTRAINT DF_Payment_AdvanceApplied DEFAULT (0),
        RefundedAmount    DECIMAL(18,2)    NOT NULL CONSTRAINT DF_Payment_RefundedAmount DEFAULT (0),
        GatewayOrderId    NVARCHAR(100)    NOT NULL,
        PaymentSessionId  NVARCHAR(200)    NOT NULL,
        IdempotencyKey    NVARCHAR(64)     NOT NULL,
        CustomerEmail     NVARCHAR(254)    NOT NULL,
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
        CONSTRAINT FK_Payment_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id),
        CONSTRAINT FK_Payment_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservation (Id),
        CONSTRAINT CK_Payment_Target CHECK (OrderId IS NOT NULL OR ReservationId IS NOT NULL),
        CONSTRAINT CK_Payment_GatewayEnvironment CHECK ((GatewayEnvironment IS NOT NULL AND GatewayEnvironment IN (N'sandbox', N'production'))
            OR (GatewayEnvironment IS NULL AND PaymentSessionId = N'booking-advance')),
        CONSTRAINT CK_Payment_Amount CHECK (Amount_Amount >= 0 AND (Amount_Amount > 0 OR AdvanceApplied > 0)),
        CONSTRAINT CK_Payment_AdvanceApplied CHECK (AdvanceApplied >= 0),
        CONSTRAINT CK_Payment_RefundedAmount CHECK (RefundedAmount >= 0),
        CONSTRAINT CK_Payment_Status CHECK (Status IN (N'Pending', N'Paid', N'Failed', N'Refunded', N'RefundPending')),
        CONSTRAINT CK_Payment_FailureReason CHECK (FailureReason IS NULL OR FailureReason IN (N'Declined', N'Abandoned', N'GatewayError', N'Cancelled'))
    );
    CREATE UNIQUE INDEX IX_Payment_GatewayOrderId ON dbo.Payment (GatewayOrderId);
    CREATE UNIQUE INDEX IX_Payment_IdempotencyKey ON dbo.Payment (IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
    CREATE INDEX IX_Payment_OrderId ON dbo.Payment (OrderId);
    CREATE INDEX IX_Payment_ReservationId ON dbo.Payment (ReservationId);
    CREATE INDEX IX_Payment_Status_CreatedDateTime ON dbo.Payment (Status, CreatedDateTime);

    /* OutboxMessage: emails waiting to be sent by the background job (see Email outbox) */
    CREATE TABLE dbo.OutboxMessage
    (
        Id                  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OutboxMessage PRIMARY KEY,
        ToAddress           NVARCHAR(320)  NOT NULL,
        Subject             NVARCHAR(300)  NOT NULL,
        HtmlBody            NVARCHAR(MAX)  NOT NULL,
        CreatedDateTime     DATETIMEOFFSET NOT NULL,
        NextAttemptDateTime DATETIMEOFFSET NOT NULL,
        SentDateTime        DATETIMEOFFSET NULL,
        Attempts            INT            NOT NULL CONSTRAINT DF_OutboxMessage_Attempts DEFAULT 0,
        LastError           NVARCHAR(1000) NULL
    );
    CREATE INDEX IX_OutboxMessage_SentDateTime_NextAttemptDateTime
        ON dbo.OutboxMessage (SentDateTime, NextAttemptDateTime);

    /* Security events: suspected attacks, failed sign-ins and refused requests (risk scoring and the admin security log) */
    CREATE TABLE dbo.SecurityEvent
    (
        Id          BIGINT IDENTITY(1, 1) NOT NULL,
        OccurredAt  DATETIMEOFFSET NOT NULL CONSTRAINT DF_SecurityEvent_OccurredAt DEFAULT SYSUTCDATETIME(),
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
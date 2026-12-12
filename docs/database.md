# DineBook - Database

SQL Server, EF Core (`Microsoft.EntityFrameworkCore.SqlServer` 10.x). No EF migrations: the schema is `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql` (create-only, 11 tables, refuses to run if any exist). Existing databases: run `DB-Schema/upgrade-party-sizes.sql` once instead, after a backup.
A schema change needs both that script and the EF configuration in `Database/Configurations`. Connection: `ConnectionStrings:DbConnection`; the context retries transient failures (3 tries, 5 s max delay) and uses a 30 s command timeout. Every transaction runs inside an execution strategy, so the retries are safe. Older migration scripts (`menu-per-location-migration.sql` and others) were removed from the repository; changelog entries that mention them are history.

## Common rules
- Keys: `Id BIGINT IDENTITY`.
- Audit columns on every table except `SecurityEvent` and the three performance tables (every entity implements `IAuditableEntity` except those four): `CreatedDateTime`, `CreatedBy`, `UpdatedDateTime`, `UpdatedBy`, filled by `ApplicationDbContext` on save (the user name comes from `ICurrentUserProvider`).
- Enums are stored as text with CHECK constraints.
- `Money` is stored as `<Name>_Amount DECIMAL(18,2)`, `<Name>_Currency NVARCHAR(3)`. `Address` is stored as `Street`, `City`, `State`, `Country`, `ZipCode`.

## Tables and columns

`Id` and audit columns not repeated. `?` = NULL allowed. `str(n)` NVARCHAR, `dec` DECIMAL, `dto` DATETIMEOFFSET. Table names are singular, except `Orders` (and `Table`, which needs brackets in SQL: `dbo.[Table]`). `DbSet` names differ: `Users`, `RestaurantLocations`, `Tables`, `Orders`, `Payments`, `SecurityEvents`.

- **Restaurant**: Name str(100), Slug str(60), OpensAt time, ClosesAt time, Status str(20), Phone str(15), Description str(500), Email str(254), OwnerName str(150), TaxPercent dec(5,2), SystemAccessFee dec(18,2), TaxType str(20), Cuisines str(300), Amenities str(500), PaymentMethods str(200) (the last three NOT NULL: comma-separated choices from `RestaurantFeatures`, checked by `Restaurant.SetFeatures`). CashfreeEnvironment str(20) NOT NULL (`sandbox` or `production`, the one taking payments). CashfreeSandboxAppId str(100), CashfreeSandboxSecretKeyEncrypted str(500), CashfreeProductionAppId str(100), CashfreeProductionSecretKeyEncrypted str(500), all nullable; a check requires the pair of the environment in use. Secrets are encrypted by ASP.NET Data Protection. `Payment.GatewayEnvironment` str(20) records where each gateway order was made (null only for a booking-advance settlement). Defaults for a new restaurant: tax 18, access fee 10. Existing databases: `DB-Schema/restaurant-features-upgrade.sql` adds the three columns (existing rows get an empty value)
- **ApplicationUser**: Email str(254), PasswordHash str(500), FirstName str(100), LastName str(100), Role str(20), CountryCode str(2), Phone str(15)?, RestaurantId long?, IsActive bool
- **Location**: RestaurantId long, Name str(100), Slug str(60), IsDefault bool, Phone str(15)?, IsActive bool, Street str(200), City str(100), State str(100), Country str(100), ZipCode str(20)
- **LocationSetting**: one row per location (LocationId unique, one-to-one with Location). Typed columns: MaxGuestsPerBooking, FamilyPartyMinGuests, MaxPartyGuests, PrivateDiningMinSeats, PrivateDiningMaxSeats, MaxCombinedTables (each int, at least 1), AdvanceAmount (booking deposit, 0 or more), CancellationCharge (0 up to AdvanceAmount). Set on `/Manager/Tables`.
- **Table**: RestaurantId long, LocationId long, Label str(20), Capacity int, IsPrivateDining bool (a private dining room), Location str(100), Status str(20), IsDeleted bool, DeletedAt dto?
- **MenuCategory**: RestaurantId long, LocationId long, Name str(50)
- **MenuItem**: RestaurantId long, LocationId long, MenuCategoryId long?, Name str(100), Description str(300)?, Category str(50)?, Price_Amount dec(18,2), Price_Currency str(3), ImageUrl str(100) NOT NULL (a path such as `/img/dishes/samosa.webp`; WebP from the 2026-12-05 image update, see `DB-Schema/image-update.sql`; a dish without a photo gets `/img/dishes/default.webp` from the domain, `MenuItem.PlaceholderImageUrl`), IsAvailable bool, DeletedAt dto?
- **ReservationTable**: ReservationId long, TableId long. The tables a booking holds (several for a combined party). Reservation.TableId is the main table.
- **Reservation**: Code str(8), RestaurantId long, ApplicationUserId long, TableId long, Guests int, StartsAt datetime2, DurationMinutes int, SpecialRequests str(200)?, Status str(40), Kind str(20) (Standard, FamilyParty; LargeParty kept for existing rows). `StartsAt` is restaurant local time (`Dining:TimeZoneId`), without an offset
- **Orders**: ReservationId long, RestaurantId long, OrderNo str(20), PublicId guid, Status str(20)
- **OrderItem**: OrderId long, MenuItemId long, ItemName str(100), CategoryName str(50)?, UnitPrice_Amount dec(18,2), UnitPrice_Currency str(3), Quantity int, ImageUrl str(100)?
- **Payment**: OrderId long?, ReservationId long?, PublicId guid, Amount_Amount dec(18,2), Amount_Currency str(3), AdvanceApplied dec(18,2), RefundedAmount dec(18,2), GatewayOrderId str(100), PaymentSessionId str(200), IdempotencyKey str(64), CustomerEmail str(254), RefundId str(100)?, TransactionId str(100)?, PaymentMethod str(50)?, PaidDateTime dto?, Status str(20)
- **SecurityEvent**: OccurredAt dto, Kind str(40), Points int, IpAddress str(45), UserAgent str(300), Method str(10), Path str(300), Subject str(254), Detail str(500), Blocked bool
- **PageViewMetric** (`PageViewMetrics`, real user monitoring): Route str(200), DeviceClass str(10), NavigationType str(20), Lcp float?, Inp float?, Cls float?, Fcp float?, Ttfb float?, NavigationMs float?, OccurredAt datetime2 (UTC). Timings in milliseconds; Cls is a score. Checks: DeviceClass and NavigationType lists. Script: `DB-Schema/performance-monitoring.sql`.
- **ApiCallMetric** (`ApiCallMetrics`): Endpoint str(200), Handler str(60)?, Method str(10) (GET or POST), StatusCode int, DurationMs float, Failed bool (true when status is 0 or 400 and above), OccurredAt datetime2 (UTC)
- **ClientScriptError** (`ClientScriptErrors`): Route str(200), Message str(300), Source str(200)?, OccurredAt datetime2 (UTC)

## Unique keys and indexes

| Table | Unique / indexes |
|---|---|
| Restaurant | Slug |
| ApplicationUser | (RestaurantId, Email); (RestaurantId, Phone) when Phone set. Admins have a NULL `RestaurantId`, so their emails are unique platform-wide |
| Location | (RestaurantId, Slug) (unique constraint `UQ_Location_Restaurant_Slug`) |
| Table | (LocationId, Label) when not deleted |
| MenuCategory | (LocationId, Name) |
| MenuItem | index (LocationId, IsAvailable) |
| Reservation | Code; index (RestaurantId, StartsAt); index (ApplicationUserId) |
| Orders | OrderNo; PublicId; index (ReservationId); index (RestaurantId, CreatedDateTime) |
| OrderItem | index (OrderId) |
| Payment | GatewayOrderId; IdempotencyKey (filtered `WHERE IdempotencyKey IS NOT NULL`, though the column is NOT NULL); index (OrderId); index (ReservationId) |
| SecurityEvent | indexes (IpAddress, OccurredAt), (Kind, Subject, OccurredAt), (OccurredAt) |
| PageViewMetric | indexes (OccurredAt), (Route, OccurredAt) |
| ApiCallMetric | indexes (OccurredAt), (Endpoint, OccurredAt) |
| ClientScriptError | indexes (OccurredAt), (Route, OccurredAt) |

## Relationships

```mermaid
erDiagram
    Restaurant ||--o{ Location : has
    Restaurant |o--o{ ApplicationUser : "customers and staff"
    Restaurant ||--o{ Table : owns
    Location ||--o{ Table : seats
    Restaurant ||--o{ MenuCategory : owns
    Location ||--o{ MenuCategory : has
    Location ||--o{ MenuItem : serves
    Restaurant ||--o{ MenuItem : owns
    MenuCategory |o--o{ MenuItem : groups
    Restaurant ||--o{ Reservation : receives
    ApplicationUser ||--o{ Reservation : books
    Table ||--o{ Reservation : holds
    Reservation ||--o{ Orders : has
    Restaurant ||--o{ Orders : receives
    Orders ||--|{ OrderItem : contains
    MenuItem ||--o{ OrderItem : "copied into"
    Orders |o--o{ Payment : "paid by"
    Reservation |o--o{ Payment : deposit
```

## Checks

| Column | Allowed |
|--------|---------|
| ApplicationUser.Role | Customer, Staff, Manager, Admin (Admin has no RestaurantId, others must) |
| Restaurant.Status | Active, Inactive |
| Restaurant.TaxPercent / SystemAccessFee | 0-28 / 0-500 |
| Table.Capacity / Status | Capacity at least 1 (CHECK). The seat range per location is in LocationSetting (Domain) / Available, Occupied, OutOfService |
| LocationSetting values | Each limit at least 1; AdvanceAmount at least 0; CancellationCharge between 0 and AdvanceAmount (CHECK). The limits fit together (Domain: LocationBookingPolicy). |
| LocationTableSize | One row per standard table size (Seats at least 1), unique per location setting (unique index) |
| Reservation.Kind / Guests | Guests at least 1; Kind Standard, LargeParty or FamilyParty (CHECK; LargeParty kept for existing rows only). The party-size ranges per location are checked in the Domain (LocationBookingPolicy.KindFor) |
| MenuItem.Price_Amount | above 0, up to 100000 |
| Reservation.Guests / DurationMinutes / Status | at least 1 / at least 30 / Confirmed, Seated, Completed, Cancelled, NoShow, PendingPayment, AwaitingManagerConfirmation |
| Orders.Status | Placed, Served, Cancelled |
| OrderItem.Quantity | 1-20 |
| Payment.Status | Pending, Paid, Failed, Refunded; OrderId or ReservationId required; Amount_Amount above 0; AdvanceApplied and RefundedAmount at least 0 |

## Delete behaviour
The SQL script declares no `ON DELETE CASCADE`, so every foreign key restricts deletes in SQL Server. Several EF configurations declare `DeleteBehavior.Cascade` (Location, Table, MenuCategory, MenuItem, Orders and OrderItem relationships), which only matters for tracked entities loaded in EF; do not rely on either to delete child rows. Only two kinds of row are soft-deleted: `Table` (`IsDeleted`, `DeletedAt`) and `MenuItem` (`DeletedAt`). `SecurityEvent` rows are hard-deleted after 30 days. Performance rows (`PageViewMetric`, `ApiCallMetric`, `ClientScriptError`) are hard-deleted after `Monitoring:RetentionDays` (default 30) by the same clean-up service.

## Tax and fee limits
Tax type is GST. A new restaurant defaults to 18% (`Restaurant.DefaultTaxPercent`); the domain and database allow 0-28%.
`RestaurantChargesDto` accepts a wider range (tax 0-100, fee 0-10000), so the form limits differ from the stored limits (database: fee 0-500). `Restaurant.UpdateCharges` rejects anything above 28% or 500 with a message, so invalid values are not saved.

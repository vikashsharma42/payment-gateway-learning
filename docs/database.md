# DineBook - Database

SQL Server, EF Core (`Microsoft.EntityFrameworkCore.SqlServer`). No EF migrations: the schema is `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql`. It is create-only and refuses to run if any of its tables already exist, so it is for a new database. Run `drop-schema.sql` only on a development database.

A schema change needs three things kept in step: the Domain entity, its EF configuration in `Database/Configurations`, and the SQL script. Existing databases use `DB-Schema/ddd-membership-dietary-alter.sql` (creates `RestaurantMembership` if missing and backfills it; changes no existing row). Other schema changes still need their own ALTER script.

Connection: `ConnectionStrings:DbConnection`. The context retries transient failures and uses a 30 s command timeout. Every transaction runs inside an execution strategy, so the retries are safe.

## Common rules

- Keys: `Id BIGINT IDENTITY`.
- Audit columns on every table that implements `IAuditableEntity`: `CreatedDateTime`, `CreatedBy`, `UpdatedDateTime`, `UpdatedBy`. `ApplicationDbContext` fills them on save.
- `RowVersion` (`ROWVERSION`) on the domain tables for optimistic concurrency.
- Enums are stored as text with CHECK constraints.
- `Money` is stored as `<Name>_Amount DECIMAL(18,2)` and `<Name>_Currency NVARCHAR(3)`. `Address` is owned by `Location` and stored as `Street`, `City`, `State`, `Country`, `ZipCode`.
- `Restaurant.Cuisine` and `Restaurant.Amenity` are enum lists stored as comma-separated text.

## Tables and columns

`?` means NULL is allowed. `str(n)` is NVARCHAR, `dec` is DECIMAL. Table names are singular, except `Orders`. `Table` needs brackets in SQL: `dbo.[Table]`. The EF `DbSet` names are in `ApplicationDbContext`: `ApplicationUsers`, `RestaurantMemberships`, `Restaurants`, `Locations`, `Tables`, `Reservations`, `ReservationTables`, `MenuCategories`, `MenuItems`, `Orders`, `OrderItems`, `Payments`, `SecurityEvents`, `PageViewMetrics`, `ApiCallMetrics`, `ClientScriptErrors`.

- **Restaurant**: Name str(100), Slug str(60), OpensAt time, ClosesAt time, Status str(20) (Active, Inactive), Phone str(15), Email str(254), Description str(500), OwnerName str(150), TaxPercent dec(5,2), SystemAccessFee dec(18,2), TaxType str(20), Cuisine str(255), Amenity str(255), SandboxEnvironment str(100), SandboxAppId str(100), SandboxSecretKeyEncrypted str(500), ProductionEnvironment str(100), ProductionAppId str(100), ProductionSecretKeyEncrypted str(500). All NOT NULL. Secrets are encrypted by ASP.NET Data Protection before they are stored.
- **ApplicationUser**: Email str(254), PasswordHash str(500), FirstName str(100), LastName str(100), Role str(20) (Customer, Staff, Manager, Admin), CountryCode str(2), Phone str(15)?, RestaurantId long?, LocationId long?, IsActive bit. Staff and managers have one `LocationId`. Customers and admins have none.
- **Location**: RestaurantId long, Name str(100), Slug str(60), IsDefault bit, Phone str(15), Email str(254), IsActive bit, Street str(200), City str(100), State str(100), Country str(100), ZipCode str(20).
- **LocationSetting**: one row per location (`LocationId` unique, one-to-one with Location). MaxGuestsPerBooking, FamilyPartyMinGuests, MaxPartyGuests, PrivateDiningMinSeats, PrivateDiningMaxSeats, MaxCombinedTables (int), PrivateDiningMinimumFoodOrder dec(18,2), ChangeCutoffHours, DepositWindowMinutes, MaxDepositRetries (int). Set on `/Manager/Tables`.
- **LocationTableSize**: LocationSettingId long, Seats int, MinimumFoodOrder dec(18,2). One row per standard table size.
- **LocationDepositRule**: LocationSettingId long, Kind str(20) (Standard, LargeParty, FamilyParty), MinGuests int, MaxGuests int, BaseAmount dec(18,2), AdvancePercent dec(5,2), CancellationPercent dec(5,2). One row per deposit band.
- **RestaurantMembership**: ApplicationUserId long, RestaurantId long, Role str(20) (Customer, Staff, Manager). One row per user per restaurant; admins have none. New, not yet read by sign-in: `ApplicationUser.RestaurantId`, `LocationId` and `Role` are still authoritative.
- **Table**: RestaurantId long, LocationId long, Label str(20), Capacity int, IsPrivateDining bit, Status str(20) (Available, Occupied, OutOfService).
- **MenuCategory**: LocationId long, Name str(50). Each location has its own categories.
- **MenuItem**: LocationId long, MenuCategoryId long? (a dish can have no category), Name str(100), Description str(300), Amount dec(18,2), Currency str(3), ImageUrl str(100), IsAvailable bit, IsVegetarian bit, IsVegan bit, IsGlutenFree bit (dietary flags, stored on the dish; no separate table). A dish is one row per location, so the same dish at two locations is two rows.
- **Reservation**: Code str(8), RestaurantId long, ApplicationUserId long, TableId long (the main table), Guests int, StartsAt datetime2 (restaurant local time, no offset), DurationMinutes int, SpecialRequests str(200), Status str(40), Kind str(20), DepositAmount dec(18,2), CancellationCharge dec(18,2), MinimumFoodOrder dec(18,2), ChangeCutoffHours, DepositWindowMinutes, MaxDepositRetries (int), ClientRequestId str(64)?. Customer details come from `ApplicationUser`.
- **ReservationTable**: ReservationId long, TableId long. The tables a booking holds. A combined party holds more than one.
- **Orders**: ReservationId long, RestaurantId long, OrderNo str(20), PublicId guid, Status str(20) (Pending, Placed, Served, Cancelled).
- **OrderItem**: OrderId long, MenuItemId long, Amount dec(18,2), Currency str(3), Quantity int. The name and category come from `MenuItem` and `MenuCategory` (loaded with the order), not copied to this row. The item limit is `OrderItem.MaxQuantityPerItem` (30).
- **Payment**: ReservationId long (required: every payment belongs to a booking), OrderId long? (set for food payments), PublicId guid, Amount_Amount dec(18,2), Amount_Currency str(3), AdvanceApplied dec(18,2), RefundedAmount dec(18,2), GatewayOrderId str(100), PaymentSessionId str(200), IdempotencyKey str(64), RefundId str(100)?, TransactionId str(100)?, GatewayEnvironment str(20)?, PaymentMethod str(50)?, PaidDateTime?, FailureReason str(20)? (Declined, Abandoned, GatewayError, Cancelled), FailedDateTime?, Gateway JSON columns (nullable), GatewayUpdatedDateTime?, Status str(20) (Pending, Paid, Failed, Refunded, RefundPending). The customer is the booking's customer; the payment has no customer column.
- **SecurityEvent**: OccurredAt, Kind str(40), Points int, IpAddress str(45), UserAgent str(300), Method str(10), Path str(300), Subject str(254), Detail str(500), Blocked bit.
- **OutboxMessage**: in the SQL script for the email outbox. No Domain entity or EF configuration maps it yet.
- **PageViewMetric**: Route str(200), DeviceClass str(10), NavigationType str(20), Lcp, Inp, Cls, Fcp, Ttfb, NavigationMs (float, nullable), OccurredAt datetime2 (UTC). Script: `DB-Schema/performance-monitoring.sql`.
- **ApiCallMetric**: Endpoint str(200), Handler str(60)?, Method str(10), StatusCode int, DurationMs float, Failed bit, OccurredAt datetime2 (UTC).
- **ClientScriptError**: Route str(200), Message str(300), Source str(200)?, OccurredAt datetime2 (UTC).

## Unique keys and indexes

| Table | Unique / indexes |
|---|---|
| RestaurantMembership | (ApplicationUserId, RestaurantId); index (RestaurantId) |
| Restaurant | Slug |
| ApplicationUser | (RestaurantId, Email); (RestaurantId, Phone) when Phone is set; index (LocationId). Admins have a NULL `RestaurantId`, so their emails are unique platform-wide |
| Location | (RestaurantId, Slug) |
| LocationSetting | (LocationId) |
| LocationDepositRule | (LocationSettingId, Kind, MinGuests) |
| LocationTableSize | (LocationSettingId, Seats) |
| Table | (LocationId, Label) |
| MenuCategory | (LocationId, Name) |
| MenuItem | index (LocationId, IsAvailable) |
| Reservation | Code; index (RestaurantId, StartsAt); index (ApplicationUserId); (ApplicationUserId, ClientRequestId) when set |
| ReservationTable | (ReservationId, TableId); index (TableId) |
| Orders | OrderNo; PublicId; index (ReservationId); index (RestaurantId, CreatedDateTime) |
| OrderItem | index (OrderId) |
| Payment | GatewayOrderId; IdempotencyKey; index (OrderId); index (ReservationId) |
| SecurityEvent | indexes (IpAddress, OccurredAt), (Kind, Subject, OccurredAt), (OccurredAt) |
| PageViewMetric | indexes (OccurredAt), (Route, OccurredAt) |
| ApiCallMetric | indexes (OccurredAt), (Endpoint, OccurredAt) |
| ClientScriptError | indexes (OccurredAt), (Route, OccurredAt) |

## Relationships

The full relationship diagram is `docs/DineBook_Updated_Relationship_Diagram.svg`. The older `docs/DineBook_Complete_ER_Diagram.svg` is kept for reference. The diagram is marked as proposed: the Mermaid map below shows what the code has today.

```mermaid
erDiagram
    ApplicationUser ||--o{ RestaurantMembership : "has memberships"
    Restaurant ||--o{ RestaurantMembership : "has members"
    Restaurant ||--o{ Location : has
    Restaurant |o--o{ ApplicationUser : "customers, staff, managers"
    Location |o--o{ ApplicationUser : "works at (staff and managers)"
    Restaurant ||--o{ Table : owns
    Location ||--o{ Table : seats
    Location ||--o| LocationSetting : "booking settings"
    LocationSetting ||--o{ LocationDepositRule : "deposit bands"
    LocationSetting ||--o{ LocationTableSize : "table sizes"
    Location ||--o{ MenuCategory : has
    Location ||--o{ MenuItem : serves
    MenuCategory |o--o{ MenuItem : groups
    Restaurant ||--o{ Reservation : receives
    ApplicationUser ||--o{ Reservation : books
    Table ||--o{ Reservation : holds
    Reservation ||--o{ ReservationTable : "holds tables"
    Reservation ||--o{ Orders : has
    Orders ||--|{ OrderItem : contains
    MenuItem ||--o{ OrderItem : "ordered as"
    Orders |o--o{ Payment : "paid by"
    Reservation ||--o{ Payment : "deposit and bill"
```

## Checks

| Column | Allowed |
|--------|---------|
| ApplicationUser.Role | Customer, Staff, Manager, Admin. Admin has no RestaurantId, the others must. Staff and Manager must have a LocationId; Customer and Admin must not |
| Restaurant.Status | Active, Inactive |
| Restaurant.TaxPercent / SystemAccessFee | 0 to 28 / 0 to 500 |
| Table.Capacity / Status | Capacity at least 1. Status Available, Occupied, OutOfService |
| LocationSetting values | Each guest limit and seat limit at least 1. Cutoff, window and retries as set in the Domain |
| LocationTableSize | Seats at least 1, MinimumFoodOrder at least 0 |
| LocationDepositRule | Kind Standard, LargeParty or FamilyParty. MinGuests at least 1, MaxGuests at least MinGuests. Percentages 0 to 100 |
| MenuItem.Amount | above 0, up to 100000 |
| Reservation.Guests / DurationMinutes | at least 1 / at least 30 |
| Reservation.Status | Confirmed, Seated, Completed, Cancelled, NoShow, PendingPayment, AwaitingManagerConfirmation |
| Reservation.Kind | Standard, LargeParty, FamilyParty. LargeParty is kept for older rows only |
| Orders.Status | Pending, Placed, Served, Cancelled |
| OrderItem.Quantity | 1 to `MaxQuantityPerItem` (30) |
| Payment.Status | Pending, Paid, Failed, Refunded, RefundPending |
| Payment.FailureReason | Declined, Abandoned, GatewayError, Cancelled |

Party-size ranges, deposit amounts and table fit are checked in the Domain (`LocationBookingPolicy`), not in SQL. SQL checks only invariants that never change.

## Delete behaviour

The Domain has no soft delete. No table has an `IsDeleted` or `DeletedAt` column, and there are no query filters. The app has no delete for menu items: a manager makes a dish unavailable (`IsAvailable`), so past orders keep it. A table is taken out of service with `Status` (`Table.Deactivate`).

Foreign keys in the SQL script restrict deletes. Some EF configurations declare `DeleteBehavior.Cascade` (for example LocationSetting's children and Location). That only matters for tracked entities loaded in EF. Do not rely on either to delete child rows.

Retention: `SecurityEvent` rows are removed after their retention period by `SecurityLogCleanupService`. The performance rows (`PageViewMetric`, `ApiCallMetric`, `ClientScriptError`) are removed after `Monitoring:RetentionDays` (default 30) by `PerformanceService`.

## Tax and fee limits

Tax type is GST. A new restaurant defaults to 18% (`Restaurant.DefaultTaxPercent`) and an access fee of 10 (`Restaurant.DefaultSystemAccessFee`). The Domain and the database allow tax 0 to 28% and fee 0 to 500. `Restaurant.Update` rejects anything above those limits with a message, so invalid values are not saved.

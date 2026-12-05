# DineBook - Database

SQL Server, EF Core. No EF migrations: the schema is `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql`.
A schema change needs both that script and the EF configuration in `Database/Configurations`.

## Common rules
- Keys: `Id BIGINT IDENTITY`.
- Audit columns on every table except `SecurityEvent` (per the script): `CreatedDateTime`, `CreatedBy`, `UpdatedDateTime`, `UpdatedBy`, filled by `ApplicationDbContext`.
- Enums are stored as text with CHECK constraints.
- `Money` is stored as `<Name>_Amount DECIMAL(18,2)`, `<Name>_Currency NVARCHAR(3)`. `Address` is stored as `Street`, `City`, `State`, `Country`, `ZipCode`.

## Tables and columns

`Id` and audit columns not repeated. `?` = NULL allowed. `str(n)` NVARCHAR, `dec` DECIMAL, `dto` DATETIMEOFFSET.

- **Restaurant**: Name str(100), Slug str(60), OpensAt time, ClosesAt time, Status str(20), Phone str(15)?, Description str(500)?, TaxPercent dec(5,2), SystemAccessFee dec(18,2), TaxType str(20)
- **ApplicationUser**: Email str(254), PasswordHash str(500), FirstName str(100), LastName str(100), Role str(20), CountryCode str(2), Phone str(15)?, RestaurantId long?, IsActive bool
- **Location**: RestaurantId long, Name str(100), Slug str(60), IsDefault bool, Phone str(15)?, IsActive bool, Street str(200), City str(100), State str(100), Country str(100), ZipCode str(20)
- **Table**: RestaurantId long, LocationId long, Label str(20), Capacity int, Location str(100), Status str(20), IsDeleted bool, DeletedAt dto?
- **MenuCategory**: RestaurantId long, LocationId long, Name str(50)
- **MenuItem**: RestaurantId long, LocationId long, MenuCategoryId long?, Name str(100), Description str(300)?, Category str(50)?, Price_Amount dec(18,2), Price_Currency str(3), ImageUrl str(100)?, IsAvailable bool, DeletedAt dto?
- **Reservation**: Code str(8), RestaurantId long, ApplicationUserId long, TableId long, Guests int, StartsAt datetime, DurationMinutes int, SpecialRequests str(200)?, Status str(20)
- **Orders**: ReservationId long, RestaurantId long, OrderNo str(20), PublicId guid, Status str(20)
- **OrderItem**: OrderId long, MenuItemId long, ItemName str(100), CategoryName str(50)?, UnitPrice_Amount dec(18,2), UnitPrice_Currency str(3), Quantity int, ImageUrl str(100)?
- **Payment**: OrderId long?, ReservationId long?, PublicId guid, Amount_Amount dec(18,2), Amount_Currency str(3), AdvanceApplied dec(18,2), RefundedAmount dec(18,2), GatewayOrderId str(100), PaymentSessionId str(200), IdempotencyKey str(64), CustomerEmail str(254), RefundId str(100)?, TransactionId str(100)?, PaymentMethod str(50)?, PaidDateTime dto?, Status str(20)
- **SecurityEvent**: OccurredAt dto, Kind str(40), Points int, IpAddress str(45), UserAgent str(300), Method str(10), Path str(300), Subject str(254), Detail str(500), Blocked bool

## Unique keys and indexes

| Table | Unique / indexes |
|---|---|
| Restaurant | Slug |
| ApplicationUser | (RestaurantId, Email); (RestaurantId, Phone) when Phone set |
| Location | (RestaurantId, Slug) |
| Table | (LocationId, Label) when not deleted |
| MenuCategory | (LocationId, Name) |
| MenuItem | index (LocationId, IsAvailable) |
| Reservation | Code; index (RestaurantId, StartsAt) |
| Orders | OrderNo; PublicId |
| Payment | GatewayOrderId; IdempotencyKey |
| SecurityEvent | indexes (IpAddress, OccurredAt), (Kind, Subject, OccurredAt), (OccurredAt) |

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
| Table.Capacity / Status | 1-20 / Available, Occupied, OutOfService |
| MenuItem.Price_Amount | above 0, up to 100000 |
| Reservation.Guests / DurationMinutes / Status | at least 1 / at least 30 / Confirmed, Seated, Completed, Cancelled, NoShow |
| Orders.Status | Placed, Served, Cancelled |
| OrderItem.Quantity | 1-20 |
| Payment.Status | Pending, Paid, Failed, Refunded; OrderId or ReservationId required |

## Delete behaviour
The SQL script declares no `ON DELETE CASCADE`. Some EF configurations declare cascade (for example Restaurant to Location), so do not rely on the database to delete child rows. Tables are soft-deleted.

## Tax and fee limits
Tax type is GST. A new restaurant defaults to 18% (`Restaurant.DefaultTaxPercent`); the domain and database allow 0-28%.
`RestaurantChargesDto` accepts a wider range (tax 0-100, fee 0-10000), so the form limits differ from the stored limits (database: fee 0-500). `Restaurant.UpdateCharges` rejects anything above 28% or 500 with a message, so invalid values are not saved.

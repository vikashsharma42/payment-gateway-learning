# DineBook - Database

SQL Server, EF Core. No EF migrations: the schema is `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql`.
A schema change needs both that script and the EF configuration in `Database/Configurations`.

## Common rules
- Keys: `Id BIGINT IDENTITY`.
- Audit columns on every table except `SecurityEvent` (per the script): `CreatedDateTime`, `CreatedBy`, `UpdatedDateTime`, `UpdatedBy`, filled by `ApplicationDbContext`.
- Enums are stored as text with CHECK constraints.
- `Money` is stored as `<Name>_Amount DECIMAL(18,2)`, `<Name>_Currency NVARCHAR(3)`. `Address` is stored as `Street`, `City`, `State`, `Country`, `ZipCode`.

## Tables and columns (audit columns not repeated)

| Table | Columns | Unique / indexes |
|-------|---------|------------------|
| Restaurant | Name, Slug, OpensAt, ClosesAt, Status, Phone?, Description?, TaxPercent, SystemAccessFee, TaxType | Slug |
| ApplicationUser | Email, PasswordHash, FirstName, LastName, Role, CountryCode, Phone?, RestaurantId?, IsActive | (RestaurantId, Email); (RestaurantId, Phone) when Phone set |
| Location | RestaurantId, Name, Slug, IsDefault, Phone?, IsActive, Street, City, State, Country, ZipCode | (RestaurantId, Slug) |
| Table | RestaurantId, LocationId, Label, Capacity, Location, Status, IsDeleted, DeletedAt? | (LocationId, Label) when not deleted |
| MenuCategory | RestaurantId, LocationId, Name | (LocationId, Name) |
| MenuItem | RestaurantId, LocationId, MenuCategoryId?, Name, Description?, Category?, Price_*, ImageUrl?, IsAvailable, DeletedAt? | index (LocationId, IsAvailable) |
| Reservation | Code, RestaurantId, ApplicationUserId, TableId, Guests, StartsAt, DurationMinutes, SpecialRequests?, Status | Code; index (RestaurantId, StartsAt) |
| Orders | ReservationId, RestaurantId, OrderNo, PublicId, Status | OrderNo; PublicId |
| OrderItem | OrderId, MenuItemId, ItemName, CategoryName?, UnitPrice_*, Quantity, ImageUrl? | |
| Payment | OrderId?, ReservationId?, PublicId, Amount_*, AdvanceApplied, RefundedAmount, GatewayOrderId, PaymentSessionId, IdempotencyKey, CustomerEmail, RefundId?, TransactionId?, PaymentMethod?, PaidDateTime?, Status | GatewayOrderId; IdempotencyKey |
| SecurityEvent | OccurredAt, Kind, Points, IpAddress, UserAgent, Method, Path, Subject, Detail, Blocked | indexes (IpAddress, OccurredAt), (Kind, Subject, OccurredAt), (OccurredAt) |

`?` means the column allows NULL.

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

# DineBook

A .NET 10 Razor Pages app for restaurant table booking, food orders, bill payment (Cashfree) and staff work.
Design details are in [architecture.md](architecture.md). Release history is in [CHANGES.md](CHANGES.md).

## 1. Solution structure

```
DineBook.slnx
├── DineBook.Domain/              Entities, value objects (Money, Address, RestaurantSlug), rules, security scoring. No dependencies.
├── DineBook.Common/              ValueObject base, IDomainEvent
├── DineBook.Infrastructure/      EF Core context, configurations, seeders, DB-Schema scripts
├── DineBook.Application/         Use cases (ReservationService, MenuService, PaymentService, StaffWorkService, SecurityService, ...)
├── DineBook.Payments/            Cashfree gateway behind IPaymentGateway
├── DineBook.Email/               Brevo sender and Razor email templates
└── DineBook.Web/                 Razor Pages site (the only front end)
```

## 2. Pages and addresses

Restaurants are reached by their **slug** (for example `spice-garden`). Each restaurant has one or more **locations**, and each location has its own tables.

| URL | Who can open it | What it does |
|-----|-----------------|--------------|
| `/` | Everyone | Not found. There is no restaurant list. |
| `/{slug}` | Everyone | The restaurant page and its locations. |
| `/{slug}/{locationSlug}` | Everyone | One location. |
| `/{slug}/{locationSlug}/menu` | Everyone | That location's menu, grouped by category. Each location has its own menu. |
| `/{slug}/{locationSlug}/book` | Everyone to view; signed-in customers to book | Pick a day, party size and time, then confirm. Signed-out visitors see a sign-in prompt. |
| `/{slug}/{locationSlug}/Reservations/{code}` | Signed-in customer who owns the booking | Booking details, change party size or special requests, cancel, pre-order food, pay. No phone number is asked again. |
| `/{slug}/{locationSlug}/Reservations/{code}/Deposit` | Signed-in customer of that restaurant | Pays the booking deposit that secures the table. The amount comes from the server. |
| `/{slug}/{locationSlug}/Checkout/{id}` | Signed-in customer who owns the booking | Pays one food order through Cashfree. `{id}` is the order's public GUID. Another account's order gives "not found". |
| `/{slug}/{locationSlug}/Login` | Everyone | Sign-in for customers, staff and managers of that restaurant, from one of its locations (for example `/spice-garden/main/login`). A customer lands back on that location. |
| `/{slug}/Login` | Everyone | Old address. Forwards to the restaurant's default location sign-in, keeping `ReturnUrl`. |
| `/{slug}/Registration` | Everyone | Create a customer account at that restaurant. |
| `/{slug}/Profile` | Signed-in customer | Edit name and phone. |
| `/{slug}/Orders` | Signed-in customer | The customer's food orders at that restaurant. |
| `/customer`, `/Customer/Reservations`, `/Customer/Payments` | Signed-in customer | The customer's home, bookings and payments. |
| `/admin/login` | Administrators | Sign-in for administrators only. Administrators cannot sign in at a restaurant address, and customers, staff and managers cannot sign in here. |
| `/Logout` | Signed-in users | Sign-out. Every Sign out button opens a confirmation popup ("Are you sure you want to logout?"). This page is the fallback. `/Admin/Logout` forwards here. |
| `/Staff`, `/Staff/Dashboard`, `/Staff/Reservations`, `/Staff/Orders` | Staff and managers | Choose a location; seat, complete or mark no-show bookings; serve or cancel food orders. |
| `/Manager/...` | Managers | Dashboard, bookings, orders, menu, tables, locations, restaurant details, and tax and access-fee rates. |
| `/Admin`, `/Admin/Restaurants`, `/Admin/Restaurants/New`, `/Admin/Restaurants/{id}` | Administrators | Restaurants, locations, tables, menu and bill charges. |
| `/Admin/Users`, `/Admin/Payments`, `/Admin/Monitoring`, `/Admin/Dashboard` | Administrators | Users (paged), payments (paged) with a **Refund** button on paid payments, the security log and risky addresses, and the dashboard. |
| `/Payment/Result`, `/Payment/Webhook` | Cashfree | Payment return page, and the server-to-server webhook. |

Lists in the staff, manager and admin areas are paged (20 rows by default).

Slug rules (`RestaurantSlug`): lowercase letters, digits and single hyphens, at most 60 characters.
A name gives its slug (`Spice Garden` becomes `spice-garden`). A second similar name gets `-2`, `-3`, and so on.
Names that collide with a page word (`admin`, `login`, `staff`, `restaurants`, `bookings`, ...) get `-restaurant`.

## 3. Requirements

- .NET 10 SDK (`dotnet --version` starts with `10.`)
- SQL Server (LocalDB works for development). The connection string is `ConnectionStrings:DbConnection`.
- Internet access for Bootstrap (CDN), dish photos (picsum.photos) and the Cashfree sandbox.

## 4. First-time setup

### Step 1: Build
```bash
dotnet restore
dotnet build
```

### Step 2: Create the database
Scripts are in `DineBook.Infrastructure/Database/DB-Schema/`. On an empty database run one script:

1. `ddd-domain-migration.sql`: the create-only script for the current domain model. It creates every table, including `SecurityEvents` (used by the security monitor), the customer country and phone columns, `Restaurant.Slug` with a unique index, `Orders.PublicId` and the payment transaction columns.

Scripts for an **existing** database only (each is safe to run again):

- `menu-per-location-migration.sql`: **menus per location.** Adds `LocationId` to `MenuCategory` and `MenuItem`. The default location of each restaurant keeps the existing menu and every other location gets its own copy. Run it before starting this version on an old database.
- `orders-public-id-migration.sql`: adds `Orders.PublicId`.
- `payment-transaction-migration.sql`: adds the Cashfree transaction id, payment method and paid time to `Payment`.

`drop-schema.sql` removes every table and constraint (development only). The project does not use EF migrations. An older database must be rebuilt, or the missing columns and tables added by hand, before the app will run.
In the Development environment, `DiningSeeder` adds sample restaurants at startup, each with a slug from its name.

### Step 3: Admin account and payment settings
`appsettings.json` holds no secrets: its `Admin` section is blank on purpose. Set the values with user-secrets, in `DineBook.Web`:
```bash
cd DineBook.Web
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-password-of-at-least-12-characters"
dotnet user-secrets set "Cashfree:AppId" "your_test_app_id"
dotnet user-secrets set "Cashfree:SecretKey" "your_test_secret_key"
dotnet user-secrets set "Email:ApiKey" "your_brevo_api_key"
cd ..
```
`AdminAccountSeeder` creates the first admin account at startup when no admin exists. It never changes an existing admin's password, so changing `Admin:Password` later does nothing once an admin exists.
User-secrets work only in the Development environment. On a server use environment variables (`Admin__Email`, `Admin__Password`, `Cashfree__SecretKey`, `Email__ApiKey`).

The first admin (and, in Development, the sample restaurants) are seeded in `Program.cs`, awaited before the site starts.

## 5. Run

```bash
dotnet run --project DineBook.Web
```

Open a restaurant by its slug, for example `https://localhost:7080/spice-garden`. The root address `/` is not found on purpose.

## 6. Booking, orders and payment

1. Open `/{slug}`, choose a location, and browse the menu.
2. To book, sign in or create an account. Pick a day, a party size and a time, then confirm. You get a booking code. A guest cannot book a time that overlaps their own booking at that restaurant.
3. On `/{slug}/Reservations/{code}` (signed in as the customer who owns the booking):
   - Change the party size or special requests. Changes and cancellations close **2 hours before the start time**.
   - Cancel the booking in a confirmation popup, subject to the same 2-hour cutoff. The deposit, less the cancellation fee, is refunded. If the refund has not gone through, the page shows a **Retry refund** button. Opening the page never calls Cashfree.
   - Pre-order food. Each order is placed in one action.
   - Pay the bill for the orders. This opens `/{slug}/Checkout/{id}`, which creates a Cashfree session.
4. Cashfree returns to `/Payment/Result`, which confirms the status with Cashfree. A payment is marked paid only when Cashfree says PAID **and** its `order_amount` equals the amount stored for the payment.
5. Cashfree may also call `/Payment/Webhook` (same amount check). Duplicates are safe: only one of the two requests marks the payment paid, so one receipt email is sent.
6. Deposit, food checkout, advance settlement and deposit refunds for one booking run one at a time (a row lock on the booking), so the deposit cannot be created twice or spent while it is being refunded.

Staff at the booking's location seat the guests, mark completion or no-show, and serve or cancel the food orders.

Test card: `4111 1111 1111 1111`, any future expiry, CVV `123`.

For a local Cashfree return or webhook, expose the site with ngrok and use the HTTPS address in `Site:PublicBaseUrl`.

## 7. Configuration

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:DbConnection` | SQL Server connection |
| `Site:PublicBaseUrl` | Base address used for the payment return URL |
| `Admin:Email`, `Admin:Password` | First admin account. Blank in `appsettings.json`. Set both in user-secrets (or `Admin__Email` and `Admin__Password` on a server). |
| `Cashfree:AppId`, `Cashfree:SecretKey`, `Cashfree:Environment`, `Cashfree:ApiVersion` | Payment gateway (`sandbox` or `production`) |
| `Dining` section | `TimeZoneId` (default Asia/Kolkata), `MaxGuestsPerBooking` (10), `MinNoticeMinutes` (60), `MaxAdvanceDays` (30, also the last day the booking date picker allows), `DefaultDurationMinutes` (90), `SlotMinutes` (30) |
| `Email` section | `Enabled`, `SenderEmail`, `SenderName`. `Email:ApiKey` goes in user-secrets. |
| `DataProtection:KeysPath` | Folder that every server can reach, so sign-in cookies work across servers. Keys are saved only when this is set. |
| `Proxy:TrustForwardedHeaders` | Set to `true` only behind a trusted reverse proxy, so client addresses come from `X-Forwarded-For` |

## 8. Known gaps

- The booking page is one page (day, guests, time, confirm). A summary card shows the choice as the guest picks a time, but there is no separate review page yet.
- Menus, bookings and tables are per location. Tax and access-fee rates, and the opening hours, are per restaurant. Payments are per food order.
- There is no "copy menu from another location" button yet. A new location starts with an empty menu.
- An admin password that was ever committed to this repository is in git history. Change it (see `PHASE-0-SECRETS.md`); the app has no change-password page yet.
- An admin refund returns the whole payment through Cashfree. It does not change the food order's status, and it does not cancel a booking. A refunded food payment makes its order unpaid again (an order counts as paid while it has a Paid payment).
- Not built: machine-learning anomaly detection, CAPTCHA (left out on request), alert emails for security events, confirmation emails for food orders, and reminder emails before a booking.
- The Content-Security-Policy is enforced. Check checkout (Cashfree) in a browser after any change to scripts or frames.
- Security counts are kept per server. Behind a load balancer, limits apply slightly differently on each server.

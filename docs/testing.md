# DineBook - Run and Test

## Requirements

- .NET 10 SDK (`dotnet --version` starts with `10.`)
- SQL Server (LocalDB works for development). The connection string is `ConnectionStrings:DbConnection`; `appsettings.json` points at `(localdb)\ProjectModels`, database `DineBook`, so change it if your instance differs.
- Optional: ImageMagick 7 with AVIF and WebP support, only to run `DineBook.Web/tools/optimize-images.sh` (makes the converted photo copies; pages work without them).
- Internet access for the Cashfree sandbox (and Brevo if email is on). Bootstrap and fonts are served locally.

## First-time setup

### Step 1: Build
```bash
dotnet restore
dotnet build
```

### Step 2: Create the database
Scripts are in `DineBook.Infrastructure/Database/DB-Schema/`:

1. Create an empty database named `DineBook` yourself (`CREATE DATABASE DineBook;`). `database-creation.sql` is fully commented out.
2. Run `ddd-domain-migration.sql`. It creates all tables and refuses to run if any of them exist.

The database is created new, so there are no migration scripts for older databases (removed by the owner). `drop-schema.sql` removes every table (development only). The project does not use EF migrations.
In the Development environment, `DiningSeeder` adds sample restaurants at startup.

### Step 3: Admin account and payment settings
`appsettings.json` holds no secrets: its `Admin` section is blank on purpose. Set the values with user-secrets, in `DineBook.Web`:
```bash
cd DineBook.Web
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-password-of-at-least-12-characters"
dotnet user-secrets set "Cashfree:AppId" "your_test_app_id"
dotnet user-secrets set "Cashfree:SecretKey" "your_test_secret_key"
dotnet user-secrets set "Email:ApiKey" "your_brevo_api_key"   # only needed when Email:Enabled is true
cd ..
```
`AdminAccountSeeder` creates the first admin account at startup when no admin exists. It never changes an existing admin's password, so changing `Admin:Password` later does nothing once an admin exists.
User-secrets work only in the Development environment. On a server use environment variables (`Admin__Email`, `Admin__Password`, `Cashfree__SecretKey`, `Email__ApiKey`).

The first admin (and, in Development, the sample restaurants) are seeded in `Program.cs` (`Startup.SeedDataAsync`), awaited before the site starts, so the schema from step 2 must exist first.

Startup fails fast (options are validated on start) when `Cashfree:AppId` or `Cashfree:SecretKey` is blank, when `Site:PublicBaseUrl` is not an absolute http(s) address, when a `Dining` value is out of range, or when `Email:Enabled` is true without `Email:ApiKey` and `Email:SenderEmail`.

## Run

```bash
dotnet run --project DineBook.Web
```

Open a restaurant by its slug, for example `https://localhost:7080/spice-garden` (it redirects to the default location). The root address `/` answers 404 on purpose.

HTTP is also on `http://localhost:5080` (`launchSettings.json`).

## Configuration

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:DbConnection` | SQL Server connection |
| `Site:PublicBaseUrl` | Base address used for the payment return URL |
| `Admin:Email`, `Admin:Password` | First admin account. Blank in `appsettings.json`. Set both in user-secrets (or `Admin__Email` and `Admin__Password` on a server). |
| `Cashfree:AppId`, `Cashfree:SecretKey`, `Cashfree:Environment`, `Cashfree:ApiVersion` | Payment gateway (`sandbox` or `production`) |
| `Dining` section | `TimeZoneId` (default Asia/Kolkata, must exist on the server), `MaxGuestsPerBooking` (10; allowed 1-50), `MinNoticeMinutes` (60; 0-10080), `MaxAdvanceDays` (30; 1-365; also the last day the booking date picker allows), `DefaultDurationMinutes` (90; 30-300), `SlotMinutes` (30; 5-120) |
| `Email` section | `Enabled`, `SenderEmail`, `SenderName`. `Email:ApiKey` goes in user-secrets. |
| `DataProtection:KeysPath` | Folder that every server can reach, so sign-in cookies work across servers. Keys are saved only when this is set. |
| `Proxy:TrustForwardedHeaders` | Set to `true` only behind a trusted reverse proxy, so client addresses come from `X-Forwarded-For` |

`Dining` also has `BookingAdvance` (default 600; allowed 0-10000) and `CancellationFee` (default 100; 0 up to `BookingAdvance`). `DiningOptions.FreshBookingAdvanceMustExceed` (500) is declared but not used anywhere, so the comment saying the advance is validated against it is not true of the code.
`Compression:CompressHtmlOverHttps` (default `false`) turns on HTML compression over HTTPS; leave it off unless a proxy handles it (see [architecture.md](architecture.md)).

## Automated tests

This solution has **no test project**, and none is needed for now (owner decision). Older changelog entries mention `DineBook.Tests` and `DineBook.API`; neither is in this code.
The check available today is `dotnet build`: `DineBook.Application`, `Domain`, `Infrastructure`, `Payments` and `Web` treat warnings as errors and enforce code style (`DineBook.Common` and `DineBook.Email` do not). The documentation audit of 2026-12-05 had no .NET SDK, so the build and every manual test below were **not run** by it.
`DineBook.Email/README.txt` is out of date (it mentions `DineBook.API`, an `Admin:ApiKey` that no code reads, and a manual project reference that already exists); follow this file instead.

## Manual feature tests

Test card (Cashfree sandbox): `4111 1111 1111 1111`, any future expiry, CVV `123`. For a local return or webhook, use ngrok and set `Site:PublicBaseUrl`.

| Feature | Steps | Expected |
|---------|-------|----------|
| Restaurant pages | Open `/{slug}`, a location, its menu | `/{slug}` redirects to a location; pages load; `/` is 404 |
| Register and sign in | `/{slug}/Registration`, then `/{slug}/{locationSlug}/login` | Customer lands on the location |
| Admin sign-in | `/admin/login` | Admin enters; a customer is refused |
| Booking | `/{slug}/{locationSlug}/book`: date, guests, time | Booking code, then deposit page |
| Overlap | Book the same time twice | Second is refused |
| Deposit | Pay with the test card | Result page shows paid |
| Change or cancel | Booking details, more than 2 hours ahead, then less | First allowed, second refused |
| Cancel refund | Cancel a paid booking | Deposit less fee refunded, or Retry refund button |
| Food order and checkout | Pre-order, then pay | Order paid, advance applied |
| Ownership | Open another customer's booking or checkout address | Not found |
| Staff | `/Staff`: choose location, seat, serve, complete | Statuses change |
| Manager | `/Manager/Menu`, `/Manager/Tables`, `/Manager/Locations` | Changes apply to that restaurant only |
| Admin refund | `/Admin/Payments`, Refund | Payment becomes refunded |
| Brute force | 5 wrong passwords for one account | Account paused for 15 minutes |
| Content-Security-Policy | Run checkout after any script or frame change | No blocked scripts in browser console |
| Old sign-in address | Open `/{slug}/login` (and a link that points at it, such as the header "Sign in" or the redirect after opening `/Customer` signed out) | By static analysis this has no page and fails; expected result once fixed: forwards to the location sign-in. Not run |

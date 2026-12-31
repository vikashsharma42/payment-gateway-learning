# DineBook - Run and Test

## Requirements

- .NET 10 SDK (`dotnet --version` starts with `11.`)
- SQL Server (LocalDB works for development). The connection string is `ConnectionStrings:DbConnection`; `appsettings.json` points at `(localdb)\ProjectModels`, database `DineBook`, so change it if your instance differs.
- Optional: ImageMagick 7 with AVIF and WebP support, only to run `DineBook.Web.Admin/tools/optimize-images.sh` (makes the converted photo copies; pages work without them).
- Internet access for the Cashfree sandbox (and Brevo if email is on). Bootstrap and fonts are served locally.

## First-time setup

### Step 1: Build

```bash
dotnet restore
dotnet build
```

**The developer builds this solution on their own localhost Mac.** Changes made by an AI agent are not built in the agent environment; the change record in [changelog.md](changelog.md) says whether a build was run. Until the developer's build passes, treat a change as unbuilt.

### Step 2: Create the database

Scripts are in `DineBook.Infrastructure/Database/DB-Schema/`:

1. Create an empty database named `DineBook` yourself (`CREATE DATABASE DineBook;`). `database-creation.sql` is fully commented out.
2. Run `ddd-domain-migration.sql`. It creates all tables and refuses to run if any of them exist.

There are no ALTER scripts. When the schema changes, drop the development database (`drop-schema.sql`) and run `ddd-domain-migration.sql` again.

The database is created new, so there are no migration scripts for older databases (removed by the owner). `drop-schema.sql` removes every table (development only). The project does not use EF migrations.
In the Development environment, `DiningSeeder` adds sample restaurants at startup.

### Step 3: Admin account and payment settings

`appsettings.json` holds no secrets: its `Admin` section is blank on purpose. Set the values with user-secrets, in `DineBook.Web.Admin`:

```bash
cd DineBook.Web.Admin
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-password-of-at-least-12-characters"
dotnet user-secrets set "Cashfree:Sandbox:AppId" "your_test_app_id"
dotnet user-secrets set "Cashfree:Sandbox:SecretKey" "your_test_secret_key"
# optional: saved on the sample restaurants, which still start in sandbox
dotnet user-secrets set "Cashfree:Production:AppId" "your_live_app_id"
dotnet user-secrets set "Cashfree:Production:SecretKey" "your_live_secret_key"
dotnet user-secrets set "Email:ApiKey" "your_brevo_api_key"   # only needed when Email:Enabled is true
cd ..
```

`AdminAccountSeeder` creates the first admin account at startup when no admin exists. It never changes an existing admin's password, so changing `Admin:Password` later does nothing once an admin exists.
User-secrets work only in the Development environment. On a server use environment variables (`Admin__Email`, `Admin__Password`, `Email__ApiKey`).

The first admin (and, in Development, the sample restaurants) are seeded in `Program.cs` (`Startup.SeedDataAsync`), awaited before the site starts, so the schema from step 2 must exist first.

The seeder reads the `Cashfree:Sandbox` and `Cashfree:Production` keys only in Development and only when the database has no restaurants. Without sandbox keys it saves a placeholder that cannot take payments. Set the keys before the first run, or enter them later on Admin > Restaurants > Edit.

Startup fails fast (options are validated on start) when `Site:PublicBaseUrl` is not an absolute http(s) address, when a `Dining` value is out of range, or when `Email:Enabled` is true without `Email:ApiKey` and `Email:SenderEmail`.

## Run

```bash
dotnet run --project DineBook.Web.Admin
```

Open a restaurant by its slug, for example `https://localhost:7080/spice-garden` (it redirects to the default location). The root address `/` is the platform entry point: it redirects to `/Admin/Login` (signed out) or to the admin dashboard (signed-in administrator); see "Root URL and tenant routes" below.

HTTP is also on `http://localhost:5080` (`launchSettings.json`).

## Configuration

| Key                                                                                   | Purpose                                                                                                                                                                                                                                           |
| ------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ConnectionStrings:DbConnection`                                                      | SQL Server connection                                                                                                                                                                                                                             |
| `Site:PublicBaseUrl`                                                                  | Base address used for the payment return URL                                                                                                                                                                                                      |
| `Admin:Email`, `Admin:Password`                                                       | First admin account. Blank in `appsettings.json`. Set both in user-secrets (or `Admin__Email` and `Admin__Password` on a server).                                                                                                                 |
| `Cashfree:Sandbox:AppId`, `Cashfree:Sandbox:SecretKey`, `Cashfree:Production:AppId`, `Cashfree:Production:SecretKey` | Development seeding only. Payments read the keys from each restaurant row |
| `Dining` section                                                                      | `TimeZoneId` (default Asia/Kolkata, must exist on the server), `MinNoticeMinutes` (60; 0-10080), `MaxAdvanceDays` (30; 1-365; also the last day the booking date picker allows), `DefaultDurationMinutes` (90; 30-300), `SlotMinutes` (30; 5-120) |
| `Email` section                                                                       | `Enabled`, `SenderEmail`, `SenderName`. `Email:ApiKey` goes in user-secrets.                                                                                                                                                                      |
| `DataProtection:KeysPath`                                                             | Folder that every server can reach, so sign-in cookies work across servers. Keys are saved only when this is set.                                                                                                                                 |
| `Proxy:TrustForwardedHeaders`                                                         | Set to `true` only behind a trusted reverse proxy, so client addresses come from `X-Forwarded-For`                                                                                                                                                |

`Dining` holds timing rules only. The booking deposit and cancellation charge are per location in `LocationSetting` (Manager Tables page). Upgrade the database with `DB-Schema/location-settings-upgrade.sql` after `party-bookings-upgrade.sql`.
`Monitoring` section | `Enabled` (default `true`), `SampleRate` (0 to 1, default `1.0`: measure every page view, for development; use a lower value on a busy server, for example `0.2` through the environment variable `Monitoring__SampleRate`), `RetentionDays` (1 to 365, default 30). Invalid values stop the application at startup.
`Compression:CompressHtmlOverHttps` (default `false`) turns on HTML compression over HTTPS; leave it off unless a proxy handles it (see [architecture.md](architecture.md)).

## Automated tests

This solution has **no test project**, and none is needed for now (owner decision). Older changelog entries mention `DineBook.Tests` and `DineBook.API`; neither is in this code.
The check available today is `dotnet build`: `DineBook.Application`, `Domain`, `Infrastructure`, `Payments` and `Web` treat warnings as errors and enforce code style (`DineBook.Common` and `DineBook.Email` do not). The documentation audit of 2026-12-05 had no .NET SDK, so the build and every manual test below were **not run** by it.
`DineBook.Email/README.txt` is out of date (it mentions `DineBook.API`, an `Admin:ApiKey` that no code reads, and a manual project reference that already exists); follow this file instead.

## Network checks (manual)

Run these against the published site (not `localhost` when a proxy sits in front). They need a server, so they were not run by the documentation audit.

- Compression: `curl -sI -H "Accept-Encoding: br, gzip" https://<host>/css/site.css` must show `content-encoding: br`. Run again with `Accept-Encoding: gzip` only and expect `gzip`. Also check an SVG such as `/img/dishes/samosa.svg`. There must be exactly one `content-encoding` line. If one appears twice or a proxy adds its own, turn the proxy's compression off (see [architecture.md](architecture.md)).
- Cache: `curl -sI https://<host>/css/site.css?v=<hash>` must show `max-age=31536000, immutable`. A signed-in page (for example `/Customer/Reservations`, with a cookie) must show `Cache-Control: no-store`. An anonymous page such as a location page (`/{slug}/{locationSlug}`) must show `private, no-cache`. `/Admin/Users` keeps its own `no-store`.

## Real user monitoring (local)

Needs the database scripts first: run `DB-Schema/performance-monitoring.sql` once on an existing DineBook database (it creates `PageViewMetric`, `ApiCallMetric` and `ClientScriptError` and does nothing if they exist). Fresh databases need it too.

**Automated check (no server, no database):** `node DineBook.Web.Admin/tools/test-rum.js` runs the browser script in Node with a stub browser and prints the number of tests passed. It covers sampling, Do Not Track, the payload fields, masking, failed requests, duplicate errors and the Core Web Vitals calculations (LCP, FCP, CLS, INP). It does not run in a real browser.

**Manual check (Chrome or Edge):**

1. Run the site (`Development`). Open the Network tab and filter on `Collect`.
2. Open a restaurant page, then a few other pages. Each page view sends one `POST /Telemetry/Collect` when the tab is hidden or closed: switch to another tab, or close the tab, to see it. The request type is `beacon` (or `fetch`) and the response is `204`.
3. Open the request's Payload. Check that it has `page.route` with no query string, no booking code, no e-mail address and no token. Check that the Cookie and form fields are not in it.
4. Use the page and then hide the tab. Compare `page.lcp` with the LCP entry in the Performance panel (Largest Contentful Paint) and `page.cls` with the Layout Shift total. Expect them to match within a few milliseconds. (Chrome's own numbers may differ slightly, because the page sends its values when hidden.)
5. Turn on Do Not Track (`chrome://settings/cookies`, "Send a Do Not Track request"). Reload: no `Collect` request is sent.
6. Sign in as an administrator, open `/Admin/Performance`, and check that the overview, the page list and the recent views show the page views from steps 1 and 2. The averages should be the mean of the values in the recent views table.
7. Check the database: `SELECT TOP 20 * FROM dbo.PageViewMetric ORDER BY Id DESC;` (also `ApiCallMetric`, `ClientScriptError`). Route values must have no ids.
8. Try bad requests: `curl -i -X POST https://localhost:7080/Telemetry/Collect -H "Content-Type: application/json" -H "Origin: https://evil.test" -d "{}"` must return `403`. The same request with `Origin: https://localhost:7080` and `-d "{not json"` must return `400`. A body above 16 KB must return `413`.

Not yet run by the agent: the .NET build, the SQL script, the browser steps above, the dashboard, and the rate limit. See the changelog entry for the date.

## Pictures (local)

1. **Database (existing databases only):** run `DB-Schema/image-update.sql` once. It changes stored dish paths from `.svg` to `.webp`. It is safe to re-run; the last SELECT must show 0 and 0.
2. **Placeholder pictures:** the WebP files are generated placeholders (a colour, a shape and the dish name), not photographs. To regenerate them, run `python3 tools/make-images.py` from the `DineBook.Web.Admin` folder (needs Pillow: `pip install pillow`).
3. **Real photographs:** save a JPEG or PNG with the same name as the dish or restaurant, for example `wwwroot/img/dishes/samosa.jpg`, `wwwroot/img/restaurant/spice-route.jpg`. Then run `tools/optimize-images.sh` (needs ImageMagick) to create the `-400` and `-800` copies. Then convert the original to WebP if you want one file per name (the site looks for `<name>.webp`). Restaurant pictures are looked up by slug: `spice-route`, `chai-co`, and any new restaurant's slug.
4. **Check the pages:** sign-in (`/{restaurant}/{location}/login`) and register (`/{restaurant}/Registration`) must show different pictures; administrator sign-in (`/admin/login`) shows the dashboard picture; a restaurant's Location page shows its own picture (or the shared hero when it has none); a menu shows a dish picture for each dish, and the default picture when a dish has none.
5. **Flag icons (still SVG):** the phone field uses `img/flags/<code>.svg`. To change them to GIF on a Mac with `librsvg` (`brew install librsvg`): `for f in wwwroot/img/flags/*.svg; do rsvg-convert -w 40 -h 30 "$f" -o "${f%.svg}.gif"; done`, then change `phone-field.js` to `'.gif'`, check the phone field on the registration page, and delete the SVG flags.

## Root URL and tenant routes (manual, not run)

Not run: the agent that wrote this change had no .NET SDK. Run after your build. Use a real restaurant slug and one of its location slugs; `nope` stands for any address that does not exist.

| #   | Steps                                                                                                                                                 | Expected                                                                                                                                          |
| --- | ----------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1   | Signed out, open `https://localhost:7080/`                                                                                                            | 302 to `/Admin/Login`. No "couldn't find a restaurant" page                                                                                       |
| 2   | Sign in at `/Admin/Login`, then open `/`                                                                                                              | 302 to `/Dashboard`                                                                                                                         |
| 3   | Signed out, open `/Dashboard`                                                                                                                   | Still sent to `/Admin/Login` (policy `AdminOnly` unchanged)                                                                                       |
| 4   | Signed in as a customer, open `/`                                                                                                                     | 302 to that customer's own restaurant (`/{slug}`, then its default location)                                                                      |
| 5   | Signed in as staff or a manager, open `/`                                                                                                             | 302 to `/{restaurant}/{location}`                                                                                                                         |
| 6   | Open `/{slug}` and `/{slug}/{locationSlug}`                                                                                                           | Restaurant redirects to a location; the location page loads                                                                                       |
| 7   | Open `/nope`, `/nope/{locationSlug}`, `/nope/{locationSlug}/menu`, `/nope/{locationSlug}/book`, `/nope/{locationSlug}/login`, `/nope/Registration`    | Each: status 404, page "We couldn't find a restaurant at this address", no header links                                                           |
| 8   | Open `/{slug}/nope`, `/{slug}/nope/menu`, `/{slug}/nope/book`, `/{slug}/nope/login`                                                                   | Each: status 404, page "We couldn't find that location at {restaurant name}" with a button to the restaurant. Not the restaurant page from step 7 |
| 9   | Close a location (Manager > Locations), then open its address                                                                                         | Location 404 (step 8). Re-open it afterwards                                                                                                      |
| 10  | After step 7, open any page with the header (for example `/Admin/Login`)                                                                              | The header does not link to `nope`: the unresolved slug was not remembered in the `DineBook.Restaurant` cookie                                    |
| 11  | Two customers A and B of the same restaurant. A makes a booking. Signed in as B, open `/{slug}/{locationSlug}/Reservations/{A's code}` and `/Deposit` | Both 404                                                                                                                                          |
| 12  | Signed in as A, open A's booking with a wrong location slug in the address                                                                            | Redirected to the booking's own location (unchanged)                                                                                              |
| 13  | Booking and food-order flow at one location: book, pay deposit, pre-order, checkout                                                                   | Works as before                                                                                                                                   |

## Admin restaurants and payment environment (manual, not run)

1. Open `/Admin/Restaurants/Add`: the page loads with Sandbox chosen for payments.
2. Leave the keys of the chosen environment empty: the wizard stays on step 1. The other pair may be empty.
3. Save a restaurant with no amenity ticked: it saves. With no cuisine ticked: a toast asks for one.
4. Open `/Admin/Restaurants`: open and closed restaurants are listed. Search, each sortable header, the pager, Add restaurant, Details and Edit work.
5. On Edit, save production keys and switch to Production: the saved sandbox keys remain. Switch back without retyping secrets.
6. Pay in sandbox, switch the restaurant to Production, then open My dining: the sandbox payment is still confirmed (`Payment.GatewayEnvironment` is `sandbox`).
7. Open `/Admin/Restaurants/Details/{id}`: there is no "Payment gateway (Cashfree)" section; the other sections are unchanged.
8. Open `/Admin/Restaurants/Locations/{id}`: no Tables column; Open and Closed show as green and red pills; the "Add location" button is above the table. Add a location: it saves and appears in the list.
9. Open `/Admin/Restaurants/Customers/{id}` (and `/Admin/Customers`): each row shows a power icon (Activate) or power-off icon (Deactivate) with a tooltip. Click one: the toast shows, the status pill changes, and the page stays on the same page number of the list. Repeat on page 2 of a long list.

## New restaurant wizard layout (manual, not run)

1. Open `/Admin/Restaurants/Add` on a wide window: step 1 shows three fields in a row, with the photo and Restaurant Features on the right.
2. Tick cuisines, amenities and payment methods: the panel lists them. Click a panel item: the page scrolls to its choices.
3. Type a description: the counter follows. Save a restaurant through all five steps.
4. Narrow the window to phone width: fields stack and nothing scrolls sideways.
   Phone fields: pick a country, type a short number (the step does not advance), then a full one; the saved number starts with the code. Also reach this page from Restaurants > Add restaurant, not only by address, and check the flag picker shows. Registration and Profile pickers still work.
   There are no slug fields. After saving, the restaurant opens at an address made from its name.
5. Open other Admin pages: text is dark and the sidebar looks as before.

## Errors and validation (manual)

There is no test project (see Automated tests). After your build, check these by hand:

1. **Refused business rule on a form post.** Sign in as a customer, open a booking that is inside the two-hour change window, and try to change its party size. Expected: you stay on the booking page, a red toast shows the rule's message, the address bar has no `handler=` parameter, and there is no error page.
2. **Refused rule on a staff post.** Sign in as a staff member and try an action on an order that another location owns (for example by editing `locationId` in the URL). Expected: a toast, and a redirect to the same staff page.
3. **Form that must stay open.** Submit the registration form with a phone number already used at the restaurant. Expected: the same form with the typed values and the field message, not a redirect.
4. **JSON errors.** `curl -i -H "Accept: application/json" "https://localhost:7080/Admin/Users?handler=IsEmailAvailable"` (no email, signed out) still returns 200 with `{"available":...}`. A JSON request that hits an unhandled error returns the ProblemDetails shape: `Content-Type: application/problem+json`, a `traceId`, and no stack trace. To check the shape without a real fault, use a temporary local change that throws in one handler, and revert it before any commit.
5. **Telemetry errors.** `curl -i -X POST https://localhost:7080/Telemetry/Collect -H "Content-Type: application/json" -H "Origin: https://evil.test" -d "{}"` returns 403 with a ProblemDetails body and a `traceId`. The same request with `Origin: https://localhost:7080` and `-d "{not json"` returns 400.
6. **Logs.** The unhandled error (step 4) is logged once, with the trace id, method and path. The line has no query string and no request body.
7. **Error page.** A missing page (`/Error/404` path or an unknown record) still shows the styled error page, with no exception text.

## Manual feature tests

Test card (Cashfree sandbox): `4111 1111 1111 1111`, any future expiry, CVV `123`. For a local return or webhook, use ngrok and set `Site:PublicBaseUrl`.

| Feature                       | Steps                                                                                                                                                                                                                                                                                                                                                                             | Expected                                                                                                                                                                                                                                                  |
| ----------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Restaurant pages              | Open `/{slug}`, a location, its menu                                                                                                                                                                                                                                                                                                                                              | `/{slug}` redirects to a location; pages load; `/` redirects (see "Root URL and tenant routes")                                                                                                                                                           |
| Register and sign in          | `/{slug}/Registration`, then `/{slug}/{locationSlug}/login`                                                                                                                                                                                                                                                                                                                       | Customer lands on the location                                                                                                                                                                                                                            |
| Admin sign-in                 | `/admin/login`                                                                                                                                                                                                                                                                                                                                                                    | Admin enters; a customer is refused                                                                                                                                                                                                                       |
| Booking                       | `/{slug}/{locationSlug}/book`: date, guests, time                                                                                                                                                                                                                                                                                                                                 | Booking code, then deposit page                                                                                                                                                                                                                           |
| Family party                  | Book 10 guests on a day with a free private room (mark a 20-seat table as a private room on `/{restaurant-slug}/{location-slug}/manage/tables` first) | Booking is Confirmed at once; no manager message; `/{restaurant-slug}/{location-slug}/bookings` shows a "Family party" badge |
| Booking settings per location | `/{restaurant-slug}/{location-slug}/manage/tables` at Location A: online 9, family from 10, largest 40, private rooms 20-40, sizes `2, 3, 4, 6, 8, 10`. At Location B: online 9, family from 12, largest 30, private rooms 20-30, sizes `2, 3, 5, 8`. Save each. Then try 25 guests at B | At A, seats 3 and 8 are accepted. At B, seats 3 is accepted and a 9-guest party is Standard. Saving a size that strands an existing table is refused |
| Upgrade script                | Run `DB-Schema/upgrade-party-sizes.sql` once on a copy of an existing database | Preflight passes or stops with a message and no change. After the run: `LocationSetting` shows 9 and 10 (largest party unchanged), each location has 3, 8 and 10 seat rows, Standard deposit band ends at 9. Re-running changes nothing |
| Overlap                       | Book the same time twice                                                                                                                                                                                                                                                                                                                                                          | Second is refused                                                                                                                                                                                                                                         |
| Deposit                       | Pay with the test card                                                                                                                                                                                                                                                                                                                                                            | Result page shows paid; the booking becomes Confirmed and the confirmation email is sent                                                                                                                                                                  |
| Deposit not paid              | Book a table, then leave the payment screen (or cancel it) and open `/Customer/Reservations`                                                                                                                                                                                                                                                                                      | Booking shows "Awaiting deposit", is not Confirmed, no confirmation email; the table is not taken; Result page warns that the table is not booked                                                                                                         |
| Deposit paid late             | Book, wait more than 30 minutes, then open the deposit page                                                                                                                                                                                                                                                                                                                       | Refused: the booking was not paid in time                                                                                                                                                                                                                 |
| Cancel awaiting deposit       | Book, do not pay, cancel from My dining                                                                                                                                                                                                                                                                                                                                           | Booking becomes Cancelled, no refund (nothing was paid), no cancellation email                                                                                                                                                                            |
| Deposit for a taken table     | Book the same table and time as another guest, both pay the deposit, the second to pay                                                                                                                                                                                                                                                                                            | The second booking is not confirmed, its deposit is refunded in full, and a refund email is sent                                                                                                                                                          |
| Change or cancel              | Booking details, more than 2 hours ahead, then less                                                                                                                                                                                                                                                                                                                               | First allowed, second refused                                                                                                                                                                                                                             |
| Cancel refund                 | Cancel a paid booking                                                                                                                                                                                                                                                                                                                                                             | Deposit less fee refunded, or Retry refund button                                                                                                                                                                                                         |
| Food order and checkout       | Pre-order, then pay                                                                                                                                                                                                                                                                                                                                                               | Order paid, advance applied                                                                                                                                                                                                                               |
| Pre-order cart                | On a booking's details page, add two dishes, then use + / − on a row, Remove, and the card + / −                                                                                                                                                                                                                                                                                  | Only the changed dish's row updates; count, subtotal, tax, fee, total and the mobile bar match; quantity stops at 20; rows stay in the order the dishes were first chosen; a dish at 0 has no row                                                         |
| Admin dashboard               | Sign in as an admin, open `/Dashboard`                                                                                                                                                                                                                                                                                                                                      | Counts (restaurants, active, users, customers, bookings today, placed orders) match the database; each recent list shows up to 10 rows, newest first                                                                                                      |
| Admin user search             | Admin Users page: type two or more letters, then pick a result                                                                                                                                                                                                                                                                                                                    | Three grey placeholder rows show while loading, then the results; with the server failing, the panel shows "Suggestions are unavailable right now." and no rows; a newer search ignores an older reply                                                    |
| Ownership                     | Open another customer's booking or checkout address                                                                                                                                                                                                                                                                                                                               | Not found                                                                                                                                                                                                                                                 |
| Staff                         | `/{restaurant-slug}/{location-slug}/bookings`: seat, serve, complete                                                                                                                                                                                                                                                                                                                                  | Statuses change                                                                                                                                                                                                                                           |
| Manager                       | `/{restaurant-slug}/{location-slug}/manage/menu`, `/{restaurant-slug}/{location-slug}/manage/tables`                                                                                                                                                                                                                                                                                                                          | Changes apply to that restaurant only                                                                                                                                                                                                                     |
| Admin refund                  | `/Admin/Payments`, Refund                                                                                                                                                                                                                                                                                                                                                         | Payment becomes refunded                                                                                                                                                                                                                                  |
| Brute force                   | 5 wrong passwords for one account                                                                                                                                                                                                                                                                                                                                                 | Account paused for 15 minutes                                                                                                                                                                                                                             |
| My dining bills               | Sign in as a customer with two or more bookings (some with food orders, one with a paid deposit), open `/Customer/Reservations`                                                                                                                                                                                                                                                   | Every booking shows the same advance, paid, remaining and due amounts as before the 2026-12-05 change                                                                                                                                                     |
| Security summary              | Sign in as an admin, open `/Admin/Monitoring`                                                                                                                                                                                                                                                                                                                                     | The 24-hour total and blocked counts match the security log for the same day                                                                                                                                                                              |
| Content-Security-Policy       | Run checkout after any script or frame change                                                                                                                                                                                                                                                                                                                                     | No blocked scripts in browser console                                                                                                                                                                                                                     |
| Old sign-in address           | Open `/{slug}/login` (and a link that points at it, such as the header "Sign in" or the redirect after opening `/Customer` signed out)                                                                                                                                                                                                                                            | By static analysis this has no page and fails; expected result once fixed: forwards to the location sign-in. Not run                                                                                                                                      |

## Customer navigation (manual, not run)

Sign in as a customer and open a restaurant. Each step should pass; note any failure.

1. Click Home, My dining, Profile and a restaurant card. Each link loads a full page. The address bar updates, and the Network panel shows a document request for each page.
2. Browser Back and Forward return to the previous pages. Scroll position is restored.
3. The browser console shows no Content-Security-Policy violation.
4. Start a deposit booking. The Deposit page loads as a full page and the Cashfree SDK loads. Pay with the Cashfree test card.
5. Open Checkout from the menu. It loads as a full page.
6. Perform an action that sets a toast (for example, cancel a booking). The toast appears once after navigation.
7. Complete an order or payment. The celebration plays once after navigation.
8. Turn off the network, then click a link. An error toast appears and the page stays usable.
9. Open the sign-out dialog from the header and sign out. The dialog closes and the page changes.
10. Open `/Admin/Login` and sign in as Admin. It loads and behaves as before.
11. Sign in as Staff or Manager from a restaurant's sign-in page. The workspace loads as a full page with the sidebar.
12. With "reduce motion" enabled in the OS, the page changes without fade.

## Booking page: Show times (manual, not run)

1. Sign in as a customer and open a booking page. Change the guests, then select Show times. Only the times change: no skeleton screen, no scroll to the top, and the address bar updates.
2. Change the date, then Show times. The highlighted day chip follows the date.
3. On the new times, choose one, continue to review, go back and confirm a booking.
4. While reviewing, select Show times. The progress returns to step 1.
5. Choose a party size with no free table, then a smaller one. The empty message and the times replace each other.
6. Select Show times twice with different values, then Back. The earlier values load and the buttons work.
7. Sign out in another tab, then select Show times. The sign-in prompt loads as a full page.
8. The console shows no errors or Content-Security-Policy violations.

## Admin navigation (manual, not run)

Sign in as Admin. Each step should pass; note any failure.

1. Click the sidebar links (Dashboard, Restaurants, Users, Payments, Monitoring, Performance). The page and the active sidebar link change, the address bar updates, and each click loads a full page.
2. Back and Forward return to the previous Admin pages, with the right sidebar state.
3. Open a refund on Payments (the confirmation dialog), confirm it. The dialog closes and the result toast appears once after the page changes.
4. Open the Users page and its create-user dialog. Create a user; the page refreshes and the dialog closes.
5. Open the mobile sidebar on a narrow window, then click a link. The sidebar closes.
6. Sign out from the sidebar. The page changes to the public sign-in page as a full load.
7. Manager and Staff sign-in and workspace pages look and behave as before (every link is a full page load).
8. `/Admin/Login` still loads as a full page and signs in correctly.
9. The console shows no Content-Security-Policy violation on Admin pages.

## Manager and Staff navigation (manual, not run)

Sign in as Manager, then as Staff. Each step should pass; note any failure.

1. Click the sidebar links (Dashboard, Reservations, Orders, Menu, Tables, Locations, Restaurant). The page and the active sidebar link change, the address bar updates, and each click loads a full page.
2. Back and Forward return to the previous pages with the right sidebar state.
3. As Staff, open Orders and Reservations, and try a manager-only page by typing its address. The server still refuses it; the refusal loads in full.
4. Change an order or reservation status. The result toast appears once after the page updates.
5. On a narrow window, open the sidebar, then click a link. The sidebar closes.
6. Sign out from the sidebar. The public sign-in page loads in full.
7. The console shows no Content-Security-Policy violation on any workspace page.

## Real user monitoring after navigation (manual, not run)

1. Open the admin Performance page and the venue page with monitoring sampling on (rate 1 in development).
2. Move between pages with links (no full reload). Then leave the tab hidden.
3. In Performance, the "other" navigation type gains rows with a route for each page you moved to.
4. A full page load still records as before ("navigate").

## Bill PDF (manual, not run)

1. Put `arial.ttf` (or another TTF with the rupee sign) in `DineBook.Pdf/Fonts/`, then build.
2. Optional: add `wwwroot/img/restaurant/<slug>-logo.png`.
3. Sign in as a customer with a booking that has food orders. Open My dining and click "Download bill (PDF)".
4. Check: the logo (if added) and restaurant name are at the top; the guest, table, and order sections match My dining; totals equal the bill summary; the payments table lists paid orders; the footer shows page numbers; the rupee sign prints.
5. Sign in as a different customer and open `?handler=Bill&code=<other code>`. Expect 404.
6. A booking with no food orders shows no button.

## Staff location, menu and bill checks (manual, not run)

1. Admin Users: create a Staff user with a restaurant and a location of that restaurant. Check the list shows "Restaurant · Location" and the new user signs in to that location only.
2. Admin Users: create a Staff user with no location. Check the message "Choose the location for this staff member." appears and nothing is saved.
3. Staff sign-in: the workspace shows only the assigned location. Note: the Staff page still offers a location picker, which has no effect on access (open item).
4. Admin, Restaurants Edit: change location contact, restaurant details, owner name, charges and the location web address. Each one saves and shows its message; an invalid web address shows a message and changes nothing.
5. Manager, Menu: mark a dish unavailable, then available. Check there is no "Remove dish" button.
6. Customer, booking with food: the dish names and categories show. A dish with no category shows under "Other".
7. Bill PDF for a booking with food: dish names, categories and the customer's name and email appear.
8. Location pill: the default location is shown when the restaurant has one.
9. Open item: saving a booking policy does not yet check existing tables. Check a policy that would strand a table, and record the result.

## Automated tests required (not added yet)

This tree has no test project, so these are not written or run. Add them with the test project when it exists. Each case uses two locations with different limits and table sizes, for example A (online 10, family from 20, largest 40, private 20-40, sizes 1, 2, 4, 6, 8, 10) and B (online 12, family from 22, largest 30, private 20-30, sizes 2, 3, 5, 8).

- `LocationBookingPolicy.Create` refuses inconsistent limits: online at or above the family minimum, largest party below the family minimum, private minimum above maximum, empty or repeated sizes, and sizes below 1.
- `KindFor` with the default limits (9 and 10): 9 is Standard, 10 is FamilyParty. LargeParty is never returned for a new booking.
- `EnsureGuests` at B refuses 31 and accepts 30. At A it refuses 41.
- `AllowsTable` at B: 3 seats is accepted for a standard table and refused for a private room. At A, 3 seats is refused for a standard table.
- `Location.GetBookingPolicy` throws a clear message for a location with no settings, and for one missing a single limit or all table sizes.
- `Restaurant.AddTable` at B accepts a 3-seat table and refuses it at A. Changing A's settings does not change B's bookings or tables.
- Open item: saving a location's booking policy does not yet check existing tables at that location (`Location.ApplyBookingPolicy` does not check them). Check that a new policy does not strand a table before it is saved.
- `ReservationRules.PickTables` for a family party never returns a shared table, never combines rooms, and returns nothing when no private room seats the party.
- `Location.GetBookingPolicy` throws when `MaxCombinedTables` is missing or below 1, and `LocationBookingPolicy.Create` refuses 0.
- `ReservationService.BookAsync` for a location with no settings is refused and creates no reservation.

## Local dev test checklist for party sizes and deposits (manual, not run)

Run on your local dev machine after running `DB-Schema/upgrade-party-sizes.sql` (or the fresh script). Each case gives the page or service call to reproduce it and the expected result.

| Case | Reproduce | Expected |
| ---- | --------- | -------- |
| Solo, 1 guest: smallest fit | `/{slug}/{locationSlug}/book`, 1 guest, a free time | Label "Solo". Booked on the smallest free shared table (the 2-seat table on a new install) |
| Trio, 3 guests: 3-seat table | Book 3 guests, a free time, with a 3-seat table free | Label "Trio". The 3-seat table is held, not a 4-seat one |
| Quad, 4 guests: 4-seat table | Book 4 guests, a free time | Label "Quad". The 4-seat table is held |
| Group, 5 guests: 6-seat table | Book 5 guests | Label "Group". The 6-seat table is held |
| Group, 7 guests: 8-seat table | Book 7 guests | Label "Group". The 8-seat table is held |
| Group, 9 guests: 10-seat table | Book 9 guests (still Standard) | Label "Group". The 10-seat table is held. `GetAvailableSlotsAsync` for 9 guests lists only times with a 10-seat table free |
| Family, 10 guests, room free: confirmed now | Mark a 20-seat table as a private room on `/{restaurant-slug}/{location-slug}/manage/tables`. Book 10 guests | Label "Family". Booking is Confirmed at once. No "awaiting" message |
| Family, 10 guests, room busy: refused, nothing held | Book 10 guests at a time when the only private room is held. Then book 10 guests again at the same time, or a second family booking after the first | Second booking refused with "no private dining room is free". No new reservation row. The first booking keeps its room |
| Family never uses a shared table | With the private room busy, keep a 12-seat shared table free. Book 10 guests | Refused. The 12-seat table is not held. `GetAvailableSlotsAsync` for 10 guests shows no time for that slot |
| Family slots appear only when a room is free | `GetAvailableSlotsAsync` for 10 guests on a day, with and without a free private room | Times appear only while a private room is free |
| Deposit for Standard and Family, fixed on the booking | Set a deposit rule for Standard and for FamilyParty on `/{restaurant-slug}/{location-slug}/manage/tables`. Book one of each. Then change the rule and check the booking | Each booking shows its deposit on the booking page. After the rule changes, `Reservation.DepositAmount` and `CancellationCharge` on the existing bookings are unchanged. The Family rule must exist first, see the changelog |
| Existing AwaitingManagerConfirmation rows | Use a row that already has status `AwaitingManagerConfirmation` (created before this change, or insert one on a copy). Open `/{restaurant-slug}/{location-slug}/bookings`, then Confirm it. Make another and Cancel it as the customer | The row loads on both pages. Confirm makes it Confirmed. Customer cancel makes it Cancelled. Neither creates a new booking |

The deposit formula is the existing one (base amount x advance %). The booking page also shows the deposit per guest; check it on a Family booking.

## Booking page UI (manual, not run)

Run after changing `Pages/Reservations/Details.cshtml` or `booking-detail.css`. Full notes: `booking-page-ui.md`.

1. Open a confirmed booking as its owner. Check the next-step card, summary row and manage panel. Repeat for a booking that needs a deposit, one that is awaiting the restaurant, and one past the change cutoff.
2. Check widths 390, 768 and 1280 px: no horizontal page scroll, and the two summary cards are equal height on desktop.
3. Add 1 dish and then 16 or more dishes. Check that the cart rows do not overlap, that only the cart list scrolls, and that Place order stays visible while the page scrolls.
4. On a phone, check that the "View cart" bar appears after the first dish and that it links to the cart.
5. Check the browser console for errors.

## Form validation (manual, not run)

1. Registration: click Create account with everything empty. Every required field shows a message, and no browser bubble appears.
2. Enter a bad email, a short password and a different confirmation. Each shows its own message, which clears when corrected.
3. Repeat the empty submit on sign-in, profile, manager menu and tables, and Admin add location, table and dish.
4. New restaurant wizard: press Next with empty fields, then Save with a bad value on an earlier step.
5. New restaurant, location step: the State list loads for the country (India by default), then the City list loads when a state is picked. Change the country and check the state list changes. Turn off the network and check the "Could not load" message appears. Submit with a bad value elsewhere and check the chosen State and City are still selected.
6. New restaurant, restaurant step: save with no cuisine ticked and check the message "Choose at least one cuisine." appears. Tick cuisines, amenities and payment methods, save, and check the review step lists them.
7. Existing database: run `restaurant-features-upgrade.sql` once after a backup, then run it again and check it reports no error (idempotent).
8. New restaurant: leave the Cashfree secret key empty and save; the message is shown and the secret is not in the page. Enter a key, save, and open the restaurant's Manage page: it shows "Configured" with the app id and environment, and no secret.
9. Existing database: run `restaurant-payment-account-upgrade.sql`, then enter each restaurant's account on Manage, then run `restaurant-payment-account-notnull.sql`. Run that script while one restaurant has no account and check it stops with the message and changes nothing.
10. Manager login: Details (sidebar) shows the restaurant and only the assigned location, read only, with no payment key or account id anywhere on the page. No Charges link is shown and the old `/Manager/Restaurant` address is not found.
11. Admin login: Admin > Restaurants > Manage shows the Restaurant details form; saving it changes the phone and description on the restaurant.
12. Sandbox payment for a restaurant: enter its Cashfree sandbox account on Manage, book a table with a deposit, pay in the Cashfree sandbox page, and check the booking is confirmed. Check the Pay button opens the sandbox SDK mode.
13. A second restaurant with a different account: pay a deposit there and check the payment uses that restaurant's account (the order appears under its Cashfree account).
14. Webhook: send a signed webhook with an unknown order id and check it is refused. Send one for a real order signed with the wrong secret and check it is refused.
15. Restaurant with no payment account: try to pay; the sign-in and wizard require an account, so this should only happen for restaurants created before step 1 (run the phase 2 script first).
16. Staff and manager: open Details from the sidebar. Check it shows the restaurant essentials and only the assigned location, with no charges, keys or edit controls. Check a staff member of another restaurant cannot see it.
17. New restaurant wizard, review step: each section has an Edit link that opens its step, the progress list opens finished steps, and values typed earlier are kept.
18. New restaurant: add a menu with dishes and save. Check each dish saves with the placeholder image (`/img/dishes/default.webp`) and no SQL error.
5. Create a user with an email already in use: the popup reopens with the message and the page stays clickable.

## Deposit return (manual, not run)

1. Book a table that needs a deposit and pay from the Book page. The booking page shows no Pay button, the payment is Paid and the address has no `order_id`.
2. Repeat and close the Cashfree page without paying. A message says the payment was not completed or is still being confirmed.

## Pay buttons (manual, not run)

1. Confirm a deposit booking on the Book page: Cashfree opens with no booking page in between, and one deposit payment row is created.
2. Pay deposit on the booking page and on My dining: same.
3. Place order & pay, Pay this order, Pay now and Pay remaining balance: Cashfree opens with no checkout page in between.
4. Order below the food minimum: a message shows and the chosen quantities stay.

## Database calls (manual, not run)

1. Open the Location, Book and Booking details pages and count `Executed DbCommand` lines in the Output window before and after.
2. Change the date, party size and location on the Book page: times and limits are unchanged from before.
3. Book a table, including one for a time that was just taken.

## Deposit in the cart (manual, not run)

1. With a paid deposit, add dishes: Booking deposit and To pay now show, and To pay now equals the amount on Cashfree.
2. Order a second time after the deposit is used up: the note says no unused amount is left.
3. With an order total below the deposit, To pay now is ₹0.00.

## Restaurant details tab bar (manual, not run)

1. Sign in as an administrator and open Admin > Restaurants > Details for a restaurant.
2. At a desktop width, the six tabs (Details, Locations, Tables, Customers, Staff, Menu) sit on one line with the active tab underlined in terracotta.
3. At a phone width (under 576px), the tab bar does not wrap; swipe it sideways to reach Menu. The hero is shorter and the restaurant name is smaller.
4. Open each tab from the bar. Each page still opens with the tab bar as before.

## Admin login hint and message (manual, not run)

1. Open `/admin/login`: under "Administrator sign in" the line about restaurant staff and managers shows.
2. Enter a staff or manager email with the correct password: the toast reads "The email or password is incorrect." and no "administrator account" wording appears.
3. Enter an administrator email with the correct password: sign-in succeeds and opens the admin dashboard.

## Manager location limits (manual, not run)

1. Sign in as a manager assigned to location A, with a second location B in the same restaurant.
2. On Menu and Tables for location A: add a dish or table, rename a table, change seats, and mark a table private. Each succeeds.
3. Using a form for location B (for example a copied `locationId` or `tableId` from location B), try the same changes: a toast says the change is only for the assigned location, and nothing changes.
4. Booking settings for location B are refused the same way.

## Staff and manager sign-out (manual, not run)

1. Sign in as a staff member, then as a manager, at the restaurant's location login.
2. In the sidebar, under Account, click Logout. The confirm dialog appears; choose Log out.
3. Expected: a "You have signed out." toast, then the restaurant's location sign-in page. Opening the staff dashboard address again shows the sign-in page.
4. The icon at the bottom of the sidebar also signs out.


## Dashboard (staff and manager), added 2026-12-23

Not run: no build and no browser check were made for the 2026-12-27 change to the Metronic layout (D8 to D12).

| #   | Step | Expected |
|-----|------|----------|
| D1  | Sign in as a staff member at their restaurant's sign-in page | Lands on `/{restaurant-slug}/{location-slug}` with the restaurant and location name in the header |
| D2  | Sign in as a manager | Same address as D1; the dashboard shows the dish count and the Tables and Menu links |
| D3  | Open `/{restaurant-slug}/{other-slug}` for a location the account is not assigned to | Redirect to the account's own dashboard address; no other location's figures are shown |
| D4  | Open the old `/{restaurant-slug}/{location-slug}/dashboard` address | Same dashboard as D1 |
| D5  | Customer account opens `/{restaurant-slug}/{location-slug}` | Shows the public location page, not the dashboard |
| D6  | Sidebar Dashboard link, staff and manager | Opens the dashboard (through the redirect) |
| D7  | Account with no restaurant | Page shows "You are not assigned to a restaurant yet." |
| D8  | Dashboard on the Metronic staff layout: open it as staff and as a manager | Sidebar and header are the Staff ones (as on Tables and Menu); KPI cards, both charts and the shortcut list render |
| D9  | Charts: the Bookings chart loads; click Week, Month and Year on the Orders chart | Each click redraws the chart for that period and the active button shows the primary colour |
| D10 | Open a location with no web address (set by an admin), signed in as staff | A red toast says "This location has no web address yet. Ask an admin to set one." |
| D11 | Staff page that shows a server message (for example a rule that fails on save and redirects) | The message shows once as a toastr toast; reloading the page does not show it again |
| D12 | Signed in as staff with no restaurant or location | The staff pages show the "not assigned" card (no restaurant, or no location); the side menu is not drawn; the header and sign-out still work |

## Admin dashboard on the Metronic admin layout (manual, not yet run, 2026-12-27)

Not run: no build and no browser check were made.

| #   | Step | Expected |
| --- | ---- | -------- |
| A1  | Sign in as admin, open `/Dashboard` | Metronic admin shell: side menu with Platform links, subheader with the welcome line, four KPI cards |
| A2  | Recent activity table | Rows load from `ActivityData` (up to five, newest first), each with a kind badge, details and a "min ago" or "d ago" value; empty platform shows the empty message |
| A3  | Revenue chart | Line chart of paid money for the last 7 days renders; the caption shows the same total as the Revenue card |
| A4  | Side menu links on the Metronic admin shell (Restaurants, Reservations, Orders, Payments, Reports, Performance, Monitoring, Settings) | Each opens its page; Sign out in the header still works |

## Admin orders on the Metronic admin layout (manual, not yet run, 2026-12-27)

Not run: no build and no browser check were made.

| #   | Step | Expected |
| --- | ---- | -------- |
| O1  | Open `/Admin/Orders` as admin | Metronic admin shell; four summary cards; the orders trend chart; the order table loads from `IndexData` |
| O2  | Choose a status in the dropdown and click Filter | The page reloads with `?status=`; cards, chart and table all show that status only |
| O3  | Click Day, Week, Month and Year on the trend chart | The chart redraws for that period; the active button shows the primary colour |
| O4  | Search box and column sort on the table | Rows filter by order number or restaurant; Placed sorts newest first by default |
| O5  | Payment column for an order with a paid payment | Shows Paid; an unpaid order shows Unpaid |

## Admin reservations, reports, settings, monitoring and payments on the Metronic admin layout (manual, not yet run, 2026-12-27)

| #   | Steps | Expected |
| --- | --- | --- |
| R1  | Open `/Admin/Reservations` as admin, change the status dropdown | Metronic admin shell; four summary cards; the table reloads for the chosen status (`IndexData`) |
| R2  | Open `/Admin/Reservations` with no filter | All reservations are listed; the Customer column shows first and last name |
| R3  | Open `/Admin/Reports` | Four KPI cards; the revenue line chart draws; the bookings table loads (`BookingsData`) |
| S1  | Open `/Admin/Settings` | Metronic card with the monitoring settings; no custom CSS or JS is loaded by the page |
| M1  | Open `/Admin/Monitoring` | Three KPI cards; the risky addresses table and the recent events table load |
| M2  | Click Unblock on a risky address, then Cancel | Nothing happens; the address stays in the table |
| M3  | Click Unblock, then confirm | One success toast; both tables reload; the address is no longer blocked |
| P1  | Open `/Admin/Payments` | Four KPI cards (all payments); the trend chart draws; recent transactions list loads; the table loads (`PaymentsData`) |
| P2  | On a paid payment without a refund, click Refund, then Keep payment | Nothing is refunded; the row is unchanged |
| P3  | Click Refund, then confirm on a payment that can be refunded | A success or warning toast appears (message matches the gateway result); the table and recent list reload |
| P4  | Click Refund on a payment that is already refunded or is a booking advance | No Refund button shows on that row |
| P5  | Simulate a gateway error (for example, a wrong secret) and confirm a refund | An error toast appears with the message; the row keeps its status; the page does not redirect |

## Admin area on Metronic, phase 3 complete (manual, not yet run, 2026-12-28)

| #   | Steps | Expected |
| --- | --- | --- |
| Z1  | Open `/Admin` | Redirects to `/Admin/Restaurants`; the list is a table with search and paging |
| Z2  | Open `/admin/login` with a wrong password | Metronic sign-in card, no side menu; one error toast; the password show/hide button works |
| Z3  | Open `/Admin/Performance`, change the dates and the metric, press Apply | Overview cards and all seven lists reload for the new filters; recent views page on the server |
| Z4  | Open a restaurant's Customers tab and switch one customer off, then on | One toast each time; the table reloads; the customer cannot sign in while off |
| Z5  | Open Locations, close a location, then try to close the last open one | The last one shows the refusal message; the first succeeds |
| Z6  | Open Staff, click Edit on a member, change the name and location, save | Toast; the table shows the new name; the role select is not saved (see the changelog) |
| Z7  | Open Tables, pick another location, switch a table out of service, then edit its seats | Each action shows a toast and the table reloads |
| Z8  | Open Add restaurant, go through all five steps, leave a required field empty on step 1 | Next does not move on; the address dropdowns fill from the country API after a state is chosen; Save creates the restaurant |
| Z9  | Open Edit restaurant, change the hours, save | The four-step wizard works; the Cashfree keys are not asked for |
| Z10 | Open Menu for a restaurant, use each tab and filter, edit a category and a dish, delete a category | Each tab lists its rows; edits and toggles show a toast; delete asks for confirmation |
| Z11 | Open every admin page with the browser's developer tools (Network) | No request for any `/css/admin-*`, `/js/wizard.js`, `/js/auto-submit.js`, `/js/address-select.js` or `/js/admin-refund.js` (all deleted) |
| Z12 | Check the Console on every admin page | No content security policy errors (every inline script has the nonce) |

## Bootstrap 4 theme and popups (manual, not yet run)

| #   | Step | Expected |
| --- | ---- | -------- |
| T1  | Open a staff menu page (Menu, Categories, Dishes) and click Add | The form opens in a popup over the page, with the sidebar behind the backdrop |
| T2  | Save an Add or an Edit with a missing field | The error shows inside the popup; the popup stays open |
| T3  | Save a valid Add and an Edit | A toast shows the success message; the popup closes; the list refreshes |
| T4  | Open the Tables page and add a table | Same popup behaviour as T1 to T3 |
| T5  | Narrow the window below the large breakpoint and click Menu | The navigation opens as a full-height popup; links work and the popup closes after a link is chosen |
| T6  | Look at buttons, badges, switches, form fields and the subheader on each shell, including the Staff pages (Metronic) | Colours and spacing are reviewed; the terracotta brand colour is used for primary buttons, links and the Staff subheader (Metronic theme bundle) |
| T7  | Open the Dishes list from another staff page | The table is filled, with no CSP or console error |
| T8  | Open a page with a confirm dialog (Logout or delete) | The confirm popup opens and closes |

## Customer pages on the Metronic customer layout, phase 4 (manual, not yet run, 2026-12-28)

Run these on the Cashfree sandbox first. The payment code (`.cs`) did not change, but the markup and scripts of the pages it touches did.

- **C1 Cashfree return (sandbox, first):** pay a deposit and a food order with a test card. Result page shows success, the booking or order moves to paid, and the amount matches the bill. Repeat with a failed payment and with a payment left pending. Each shows the right message and no double charge.
- **C2 Webhook (sandbox, first):** send the sandbox webhook for a paid order. The payment is recorded once. Sending it twice changes nothing.
- **C3 Checkout:** the Pay button opens Cashfree once, and a second click does nothing. From the cart's "Place order and pay", checkout opens without another click, and Back does not open the gateway again. The details form disables its submit button while it runs.
- **C4 Deposit buttons:** on My dining, "Pay deposit" and "Try deposit again" open the Cashfree session. After a failure, the retry count matches the server.
- **C5 Bookings (`/{slug}/Bookings`):** the table loads and sorts. "Open" goes to the booking. "Cancel" opens one shared dialog with the right booking's date and guests. Confirming cancels and shows the refund message. A booking inside the cut-off has no Cancel button. A non-customer of the restaurant gets 403 from `?handler=BookingsData`.
- **C6 Order details (`/{slug}/Orders/{id}`):** items show with the dish photo, or a letter tile when the photo is missing. "Print receipt" opens the print dialog, and the print preview has no header, footer or buttons.
- **C7 Profile:** save with a changed name and phone. A bad phone number shows the server error. The country select keeps the chosen country after a failed save.
- **C8 Registration:** the email check shows "already exists" for a used email. The show/hide buttons change the password type and label. The strength meter moves as the password changes. The server still rejects a weak password.
- **C9 Booking (`/{slug}/{locationSlug}/book`):** the steps, guest count, slot choice and summary work. The "stale" notice appears when the time is taken.
- **C10 Menu and cart (`Reservations/Details` and `Menu`):** add, change quantity, remove and place order. The cart count, totals and the phone-only action bar agree with the server totals.
- **C11 Location pill:** the picker lists this restaurant's locations with the open status. Choosing one changes the page.
- **C12 Staff or manager on a customer page:** they see the customer header. Confirm this is wanted (see the open items in the changelog).
- **C13 Error and logout:** `/Error/404` and `/Error/500` show the Metronic message with no broken layout. Sign-out asks to confirm and then signs out.
- **C14 Print and layout:** check the customer pages at phone width (about 375 px). The header collapses and the tables scroll or stack.

## Customer menu shows sizes and choices (2026-12-28)

Manual checks, not yet run. Needs a dish with sizes, a choice group with options and a gluten-free dish.

- M1. Open the venue's Menu tab as a guest. Each dish with sizes shows "From" the lowest size price, and a Sizes list with each price.
- M2. A choice group shows its name, its rule ("Choose 1", "Choose up to 3", "Choose 1 to 2") and each option. Options with a price show "+ ₹…", and free options show the name only.
- M3. A gluten-free dish shows "Gluten free". Vegetarian, Vegan and Eggetarian dishes show their label, and the rest show "Non-vegetarian".
- M4. A dish with no sizes or choices looks as before (name, description, price).
- M5. Ordering still charges the size price and option prices (unchanged logic; check one order end to end in the sandbox).
- M6. A dish with ordering windows lists each one as "Day h:mm AM to h:mm PM", Monday first. A dish with no windows shows "Served all day".

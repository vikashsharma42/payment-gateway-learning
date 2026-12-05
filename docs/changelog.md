# Changelog

> Newest first. Where a later change differs from an earlier one, the later one applies. Current behaviour is described in the other files in this folder. Older entries use old file names (`README.md`, `architecture.md`) and may name files, scripts or projects (`DineBook.API`, `DineBook.Tests`, `menu-per-location-migration.sql`) that no longer exist.

## Documentation audit against the code (2026-12-05)

- **Method:** every documentation file was compared with the source (routes and handlers, `Startup`, security code, services, entities, EF configuration, SQL script, options, project files). No .NET SDK was available, so nothing was built or run.
- **Corrected:**
  - `/Admin/Restaurants/{id}` is `/Admin/Restaurants/Manage/{id}`.
  - `/{slug}` redirects to the default location (it is not a restaurant page); `/` redirects a signed-in customer.
  - `/customer` and `/{slug}/Orders` only redirect.
  - The webhook returns 200 for ignored events and amount mismatches, and has no timestamp window (the old "Webhook timestamp window." line in `prd.md` was an unfinished note).
  - Rate limits apply to specific pages (list in `api.md`), not to all booking and payment pages.
  - Audit, cascade and soft-delete wording in `database.md` (only `Table` and `MenuItem` are soft-deleted; EF cascade settings differ from the SQL script).
  - Project descriptions: `Domain` references `Common`; `Common.IDomainEvent` is unused; project build rules differ per project.
  - The sign-in entry below said `/{slug}/Login` forwards and that both sign-in pages share one `LoginModel`. Neither is true now (see the next list).
- **Added:** startup validation and fail-fast settings, `Compression:CompressHtmlOverHttps`, cookies (`DineBook.Location`, `DineBook.Restaurant`), CSP and header details, honeypot form list, Cashfree URLs and timeout, a status table in `prd.md`, a dependency list, `tools/optimize-images.sh`, the image helper and static-file caching, agents routing improvements.
- **Code and documentation discrepancies found (code was not changed):**
  1. **`/Restaurants/Login` does not exist.** `Restaurants/Login.cshtml(.cs)` was deleted in commit `8c7a349`, but `SignInRedirect` (`/{slug}/login`), `_Layout.cshtml`, `_RoleNav.cshtml`, `Registration.cshtml`, `Restaurants/Bookings`, `Profile`, `OrderDetails` still link or redirect to it. By static analysis a signed-out visit to `/Customer`, `/{slug}/Bookings` and similar will not reach a sign-in page. Not confirmed at runtime.
  2. `DiningOptions.FreshBookingAdvanceMustExceed` (500) is declared with a comment saying it is validated, but nothing uses it.
  3. `SixLabors.ImageSharp` is referenced by `DineBook.Infrastructure` but no code uses it.
  4. `DineBook.Common/Domain/IDomainEvent` is unused; the live interface is `DineBook.Domain/Abstractions/IDomainEvent`.
  5. `DineBook.Email/README.txt` and comments in `EmailServiceCollectionExtensions.cs` and `DineBook.Web.csproj` still mention `DineBook.API`, which does not exist; the README also names an `Admin:ApiKey` no code reads.
  6. `/Admin/Login.OnGet` is synchronous and `Webhook`, `Admin/Logout` and `Error` do not derive from `AppPageModel`, against `codingrules.md` (kept as the rule; exceptions listed there).
  7. A comment in `PaymentService.GetOrderStatusAsync` mentions a "reaper"; no such job exists.
  8. `.githooks` in the repository root is a text file that holds a shell command which would write `.githooks/pre-push`; it is not a hook folder, and `core.hooksPath` is not set by the repository.
  9. `PaymentService` is registered under the comment "Legacy single-product payment flow" although it is the only payment service.
  10. `Payment.IdempotencyKey` is NOT NULL but its unique index is filtered on NOT NULL.
- No source code changed.

## Documentation corrected and tidied

- Fixed: script sources in the security policy, internet requirements, the `/{slug}/Orders` redirect, which entities are audited.
- Added column types, form fields and responses. Removed repeated text. Older entries moved to `changelog-archive.md`.
- No source code changed.

## Documentation updated with owner notes

- Admin password reported changed; the long rotation steps in `security.md` are replaced by a short note.
- Recorded: new database, so no old migration scripts; no automated tests for now; API project planned later.
- No source code changed.

## Documentation moved to `docs/`

- Added `docs/`: prd, architecture, database, projectstructure, api, codingrules, security, testing, changelog, agents. Root `AGENTS.md` points to `docs/agents.md`.
- Moved: `architecture.md` (security and authorization parts to `security.md`), `CHANGES.md` (now this file), `PHASE-0-SECRETS.md` (into `security.md`), and `README.md` details into the files above.
- No source code changed.

## Sticky menu navigation

- **Navbar and chip bar stick together:** the customer header is `position: sticky; top: 0`, and the chip bar (`menu-chips-sticky`) sticks just below it (`--menu-top`, set by `menu-chips.js` from the header's height). Section scroll offsets include both bars (`--menu-nav-h`).
- **Click a chip:** smooth scroll to its section, stopping just below the bar. The URL is never changed: no `#menu-section-N` hash is written, and the page does not scroll on load.
- **Scrolling:** the chip of the section under the bar is highlighted and kept in view in the chip row (only the row scrolls sideways). The highlight pauses while a chip-click scroll runs, so it does not flicker through the chips in between. The last chip is highlighted at the page bottom.
- **Offset:** `menu-chips.js` writes the bar's height to `--menu-nav-h` (also on resize); `.menu-section` uses it for `scroll-margin-top`. The fixed 8rem/1rem margins are removed.
- **Pre-order ids** changed from `cat-N` to `menu-section-N`, same as the menu page. Reduced-motion users get an instant scroll.
- **Not compiled or run in the app.** Checked in a browser on static markup at 1000px and 390px wide. Check on the real pages: chip click, scroll up and down, hash link, the cart still sticky beside the menu.
- Files: `wwwroot/js/menu-chips.js`, `wwwroot/css/site.css`, `Pages/Shared/_MenuGrid.cshtml`, `Pages/Reservations/Details.cshtml`.

## Menu and pre-order card layout

- **Menu page and pre-order section** now share one look: round category chips on top, an accent-coloured heading per category, and a card grid. The pre-order cards have a round **+** on the photo that becomes a − / count / + stepper once a dish is added. The cart is unchanged.
- **No search box.** It is removed from the pre-order section (and its code from `menu-cart.js`); the old pill-style category bar is replaced by the chips, which use `menu-chips.js` (highlights the section on screen). On the pre-order page the chip row stays at the top while scrolling.
- **Default image:** a dish or category with no photo, or whose photo fails to load, shows `wwwroot/img/dishes/default.svg` (menu, pre-order, chips, cart thumbnails, location page). `img-fallback.js` swaps a failed `img[data-fallback]` to that image; the letter tile is only a last resort if the default also fails.
- **Not changed:** services, entities, DineBook.API, DineBook.Tests. No migration.
- **Not compiled or tested here** (no .NET SDK). The card, chip and + button layout was checked in a browser on static markup with `site.css`. Check: menu and pre-order pages with a dish that has no image, one with a broken image URL, adding and removing dishes, the cart totals, chip highlight on scroll, narrow phone width.
- Files: `Pages/Shared/_MenuGrid.cshtml`, `Pages/Restaurants/Menu.cshtml`, `Pages/Restaurants/Location.cshtml`, `Pages/Reservations/Details.cshtml`, `wwwroot/js/menu-cart.js`, `img-fallback.js`, `wwwroot/css/site.css`.

## Booking and payment UI/UX

- **Fixed:** Book page showed the buttons of both steps at once (`d-flex` overrode `hidden`). Changing guests or date now hides the old times until Show times is selected. Booking details showed an empty Name (`FindOwnBookingAsync` now includes the customer). The payment result header uses the payment's restaurant.
- **Redesigned:** Book, Deposit, Payment result (deposit and food wording differ), Booking details, and My dining (upcoming first, then past and cancelled; Pay deposit button).
- **Not compiled or tested here** (no .NET SDK, no database).

## Sign-in addresses

- **Customers, staff and managers sign in at `/{restaurantSlug}/{locationSlug}/login`** (page `Restaurants/LocationLogin`). The restaurant must be active and the location must be one of its open locations, otherwise "not found". A customer returns to that location after signing in (or to `ReturnUrl`).
- **Administrators sign in at `/admin/login`** (page `Admin/Login`, now the real page instead of a redirect). The shared `/Login` page is removed. Both pages use the same `LoginModel`: with no restaurant in the address it signs in administrators only; with one it signs in that restaurant's accounts only.
- **Old `/{slug}/Login`** (superseded: the forwarder page no longer exists, see the 2026-12-05 audit above) was meant to forward to the restaurant's default location sign-in, with `ReturnUrl` and `Denied` kept. Pages that only know the restaurant (profile, bookings, header links) use it; pages that know the location (book, booking details, deposit) link straight to the location sign-in.
- **Not signed in / access denied:** the cookie handler no longer uses one `LoginPath`. `SignInRedirect` sends `/Admin/...` to `/admin/login`, other pages to the account's or last-opened restaurant's sign-in, and a visitor with no known restaurant to `/`. Sign-out sends staff and managers to their restaurant's sign-in and administrators to `/admin/login`.
- **Lowercase addresses:** the three sign-in routes are declared in lowercase (`/admin/login`, `/{slug}/{locationSlug}/login`, `/{slug}/login`), so links and redirects the app generates show the lowercase form. Matching is case-insensitive, so `/Admin/Login` still works.
- **Not changed:** `/{slug}/Registration` stays at the restaurant address. Accounts still belong to a restaurant, not a location.
- **Not compiled or tested here.** Check: `/admin/login` signs in an admin and refuses a customer; `/{slug}/{location}/login` signs in a customer, staff and manager, and refuses an admin; `/{slug}/login` forwards; opening `/Staff` or `/Customer` signed out lands on a sign-in; a wrong location slug gives "not found".
- Files: `Pages/Login.cshtml(.cs)` (view removed, model kept), `Pages/Admin/Login.cshtml` (stub removed), `Pages/Restaurants/LocationLogin.cshtml` (new address), `Pages/Restaurants/Login.cshtml(.cs)` (now the forwarder), `Infrastructure/SignInRedirect.cs` (new), `Infrastructure/AppPageModel.cs`, `Startup.cs`, `Pages/Logout.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml`, `Pages/Reservations/Details.cshtml.cs`, `Deposit.cshtml.cs`, `Pages/Restaurants/Book.cshtml(.cs)`, `README.md`, `architecture.md`.

Older entries: [changelog-archive.md](changelog-archive.md).

# DineBook - Architecture

DineBook lets a customer reserve a table at a restaurant location and, for that booking, order food and pay the bill.
Staff seat, serve and close bookings, managers run their restaurant, and administrators run the platform and its security.

## How the front end connects to the back end

There is no separate front-end app and no REST API. `DineBook.Web` is server-rendered ASP.NET Core Razor Pages.

```
Browser  --HTTP GET / form POST (?handler=Name)-->  Razor PageModel (DineBook.Web)
PageModel  --constructor-injected interface-->  Service (DineBook.Application)
Service  -->  Entities and rules (DineBook.Domain)
Service  -->  ApplicationDbContext (DineBook.Infrastructure)  -->  SQL Server
Service  -->  IPaymentGateway (DineBook.Payments)  -->  Cashfree
Service  -->  IEmailService (DineBook.Email)  -->  Brevo
```

- A few pages return JSON to scripts in `wwwroot/js` (see [api.md](api.md)).
- Client scripts are plain JavaScript with no framework and no inline code (CSP). `menu-cart.js` (pre-order cart) keeps one row per chosen dish: a change updates that row and the totals only, and a dish's row is removed when its quantity reaches 0. `user-search.js` (admin users) shows placeholder rows while the first page loads, and clears the panel when a request fails. Neither script changes state before the server answers: totals, availability and prices are still calculated by the server. `menu-chips.js` (menu and pre-order chips) measures the sections when the layout changes, not on every scroll frame, so scrolling does not force layout.
- Services are registered in `AddDineBookApplication()`, the database in `AddApplicationDatabase()`; payments and email have their own extension methods, all called from `Startup.ConfigureServices`.
- Request pipeline order (`Startup.Configure`): error handling (`GlobalExceptionHandler` runs first and answers JSON requests with ProblemDetails; production then uses `/Error/500` and the status-code pages, cookie policy with a Lax minimum, response caching, HSTS), forwarded headers (only when `Proxy:TrustForwardedHeaders` is true), security headers, `SecurityMiddleware`, HTTPS redirect, response compression, static files, routing, authentication, authorization, rate limiter, Razor Pages.
- Compression: Brotli, else Gzip, for CSS, JavaScript, JSON and plain text. HTML is not compressed over HTTPS unless `Compression:CompressHtmlOverHttps` is true (BREACH risk with antiforgery tokens). Fonts and JPEG/PNG/AVIF/WebP are not compressed, since they are already compressed.
- Real user monitoring: `wwwroot/js/rum.js` (loaded only when `Monitoring:Enabled` is true and `SampleRate` is above 0) collects browser metrics and sends one batch per page view with `sendBeacon`. `POST /Telemetry/Collect` validates and stores it in `PageViewMetric`, `ApiCallMetric` and `ClientScriptError` through `PerformanceService`. The admin dashboard `/Admin/Performance` reads them. The body carries the route from `data-rum-route`, set in `_Layout`. See [security.md](security.md) and [database.md](database.md).
- Static files: a URL with `?v=` is cached for a year, `/img/` and `/fonts/` for a day, anything else for an hour. Photos are rendered by the `ResponsiveImage` helper, which uses AVIF/WebP copies made by `DineBook.Web/tools/optimize-images.sh` when they exist. Pictures are WebP (dishes `img/dishes/<photo name>.webp`, restaurants `img/restaurant/<slug>.webp` with `img/restaurant/hero.webp` as the fallback, sign-in, register and administrator sign-in in `img/auth/`). The flag icons are still SVG (see the changelog).
- Background work: one hosted service, `SecurityLogCleanupService`, deletes security events older than 30 days (see [security.md](security.md)). There is no payment reaper or other job, although a comment in `PaymentService.GetOrderStatusAsync` mentions one.
- Sign-in addresses: `/admin/login` (administrators) and `/{slug}/{locationSlug}/login` (everyone else). See [security.md](security.md). `/{slug}/Login` is referenced by code but has no page (see [changelog.md](changelog.md)).

## Shell navigation (HTMX)

- Customer pages (the customer shell, `body.customer-shell`) and signed-in Admin pages (`body.admin-shell`) are normal Razor Pages. The server still renders the whole page; no new endpoints or JSON were added.
- `_Layout.cshtml` puts the navigation attributes on a wrapper `<div id="shell-root">` inside `<body>` (not on the body tag, which Razor does not allow C# in), with `hx-boost` set to `true` or `false`, with `hx-select="#main"` and `hx-select-oob="#customer-header,#page-scripts"`. A boosted link or form requests the page, and HTMX swaps the new `<main>`, header and page scripts. The header and footer stay in place.
- `wwwroot/js/shell-nav.js` sets the rules: a response that is not in the same shell, or one marked `data-no-boost`, becomes a full load (`window.location.assign`). Toasts (`#toast-host` data) and celebration (`body[data-celebrate]`) are read from the response, because they sit outside `<main>`.
- Real user monitoring (`rum.js`) times soft navigations as well: `shell-nav.js` calls `window.dineRumSoftNavigation`, which sends a sample with `navigation: "soft"` (stored as "other").
- Pages that need a full load set `ViewData["NoBoost"] = true` (Cashfree pages: `Checkout`, `Reservations/Deposit`).
- `_Layout.cshtml` loads htmx and Alpine on three shells (`navShell`): the customer shell, the Admin shell and the operations shell (Manager and Staff). The Admin sign-in page `/Admin/Login` is a full page.
- The sidebar (`#app-sidebar`) is swapped with `<main>` on Admin, Manager and Staff pages, so the active link updates. The customer header (`#customer-header`) is swapped on customer pages.
- Booking page: Show times is a partial update. Its form overrides the shell values (`hx-target="#booking-results"`, `hx-select-oob="#booking-days"`) and carries `data-partial`, so `shell-nav.js` does not scroll, move focus or record a navigation.

## Design patterns used

| Pattern                                              | Where                                                                                                                                                                                                                                                                     |
| ---------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Layered architecture                                 | Web -> Application -> Domain / Infrastructure                                                                                                                                                                                                                             |
| Page Model (Razor Pages), with shared base classes   | `AppPageModel`, `ManagerPageModel`. `WebhookModel`, `Admin/LogoutModel` and `ErrorModel` derive from `PageModel` directly                                                                                                                                                 |
| Service interface + dependency injection             | `Application/Services` and `Services/Interface`                                                                                                                                                                                                                           |
| Rich domain entities, aggregate roots, value objects | `Domain/Entities`, `Domain/ValueObjects`                                                                                                                                                                                                                                  |
| Gateway (adapter) for external systems               | `IPaymentGateway` / `CashfreeGateway`, `IEmailSender`                                                                                                                                                                                                                     |
| Domain events                                        | None. The Domain raises no events. Services send emails directly through `IEmailService` after they save, best effort: `PaymentService` for payment receipts, `ReservationService` for booking emails. |
| Specification                                        | `Domain/Specifications`, `SpecificationExtensions`                                                                                                                                                                                                                        |
| Options                                              | `DiningOptions`, `SiteOptions`, `MonitoringOptions`, `EmailOptions`                                                                                                                                                                                                         |
| Input DTOs, Post/Redirect/Get                        | `Web/Dtos`, page handlers                                                                                                                                                                                                                                                 |

## Bounded contexts

| Context      | Entities (DineBook.Domain/Entities)                                       | Owns                                                                                                                                                                                        |
| ------------ | ------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Identity     | ApplicationUser (`Identity`)                                              | Sign-in account, role (Customer, Staff, Manager, Admin), restaurant link, the one location a staff member or manager works at, active flag                                                                                                       |
| Organization | Restaurant, Location                                                      | Restaurant slug, opening hours, charges (tax, access fee), locations and their open state                                                                                                   |
| Dining       | Table, Reservation, ReservationRules                                      | Tables per location, bookings and the rules that hold a table                                                                                                                               |
| Menu         | MenuItem (with MenuCategory)                                              | Dishes per **location**, price and availability                                                                                                                                             |
| Ordering     | Orders, OrderItem                                                         | Food orders for one booking (aggregate root with its lines)                                                                                                                                 |
| Payments     | Payment                                                                   | One Cashfree attempt to pay one food order, or one booking deposit                                                                                                                          |
| Monitoring   | PageViewMetric, ApiCallMetric, ClientScriptError                          | Browser performance samples (real user monitoring), their validation, dashboard queries and retention                                                                                       |
| Security     | SecurityEvent, RiskScoring                                                | Security log entries, risk weights and sign-in limits                                                                                                                                       |
| Email        | DineBook.Email                                                            | Razor email templates, Brevo sender                                                                                                                                                         |
| Shared       | DineBook.Common, DineBook.Domain (Abstractions, Validation, ValueObjects) | `Entity`, `IAuditableEntity`, value objects (`Money`, `Address`, `RestaurantSlug`, `Bill`, `PhoneNumbers`), `DomainValidation<T>`, `DomainException`; `Common` holds the `ValueObject` base |

Entities follow one style: a constructor that checks its input with `DomainValidation<T>.Ensure(...)`, private setters,
and a virtual navigation property next to each foreign key. Child rows are added through their parent (for example
`restaurant.AddReservation`, `Orders.AddOrderItem`). Every entity except `SecurityEvent` implements `IAuditableEntity`; `ApplicationDbContext`
fills the audit fields on save. Entities never throw their own exceptions; they throw `DomainException` through the validation helper.

Layers, outside in: Web (Razor Pages) -> Application (services) -> Domain (rules) and Infrastructure (EF Core).
Domain references only `DineBook.Common` (no framework or database packages). `RiskScoring` and `SignInPolicy` in `Domain/Security` are pure code.

## Aggregates and key rules

- **Reservation**: one booking, identified by an 8-character code. Statuses: Confirmed, Seated, Completed, Cancelled, NoShow, PendingPayment.
  - Holds a table for `DurationMinutes`. Only Confirmed and Seated bookings block a table. A PendingPayment booking (a restaurant with a booking deposit, waiting for it) holds no table and is not confirmed. See the table booking and payment flows below.
  - Belongs to one location through its table, so bookings are per location.
  - The customer can change the party size and special requests, and cancel, only while the booking is Confirmed and before
    `ChangeDeadline` (start time minus 2 hours, `Reservation.CanCustomerChange`). Staff actions are not limited by it.
  - Changing the party size picks a free table in the same location that seats the new party (in a serializable transaction).
- **Orders** (root): all dishes ordered for one booking at one time.
  - At least one item, at most 30 different items, 1 to 20 units per item, each item at most once (duplicates are merged first),
    every item available and on the menu of the **location the booking is at** (`FoodOrderService` checks this, the domain checks the restaurant).
  - Name and price are copied into each OrderItem, so later menu edits do not change past orders.
  - Food can be ordered while the booking is Confirmed or Seated and before it ends.
  - Statuses: Placed, Served, Cancelled. Only a Placed order can be served or cancelled; a paid order cannot be cancelled.
- **Payment**: one Cashfree attempt to pay one food order (`OrderId` set) or one booking deposit (`OrderId` null, `ReservationId` set). A paid payment marks the order paid. Refunds are recorded on the payment (`RefundId`, `RefundedAmount`).
  - A deposit that is paid and not refunded is the booking's advance. Food orders use it through one rule, `PaymentService.AllocateAdvance`, which checkout, the bill and settlement all call.
- **MenuItem**: one dish on one location's menu, with availability and price. Each location has its own menu: `MenuCategory` and `MenuItem` carry `LocationId`, and the same dish at two locations is two rows (so price and availability can differ). A dish may have no category (`MenuCategoryId` is null) and is listed under Other. Category names are unique within a location. `Location.AddMenuCategory` and `Location.AddMenuItem` add to the location's own menu. `MenuItem.MoveTo` moves a dish only within its location. Tax and access fee stay per restaurant.
- **SecurityEvent**: one security observation (kind, address, path, account, detail, whether it was blocked). Stored in `SecurityEvents`.

## Main flows

**Table booking** (`ReservationService.BookAsync`)

1. Check the rules: party size, notice period, advance window, opening hours, location open.
2. Inside a serializable transaction (SQL Server), load the overlapping blocking bookings of the restaurant.
3. Refuse if the guest already has an overlapping Confirmed or Seated booking at this restaurant.
4. Pick the best-fit table in the chosen location: the smallest active table that seats the party and is free for the whole slot.
5. With a booking deposit (the deposit for the party's size is above 0: `Reservation.DepositAmount`, from `LocationDepositRule`), the booking is saved as PendingPayment: no table is held and no confirmation email is sent. Without a deposit it is saved as Confirmed and the confirmation email is sent. A failed email is logged and does not undo the booking.
6. A PendingPayment booking is confirmed only when its deposit is paid (payment step 6).

**Change or cancel a booking** (`ReservationService.UpdateOwnBookingAsync`, `CancelOwnBookingAsync`)

1. Check that the signed-in account owns the booking. Another account's booking is reported as not found.
2. Refuse after the change deadline (2 hours before the start), with a message to call the restaurant.
3. For a new party size, pick a table again in the same location, in a serializable transaction.
4. Save, then send the cancellation email when cancelling.

**Food order** (`FoodOrderService.PlaceOrderAsync`)

1. Find the booking by code, only when the signed-in account owns it. The booking's table gives its location.
2. Check that the booking still accepts food.
3. Merge duplicate lines, load the items for this restaurant, and build the order.
4. Save the order in one transaction.

**Payment** (`PaymentService`)

1. `/{slug}/{locationSlug}/Reservations/{code}/Deposit` creates a Cashfree session for the booking deposit. `/{slug}/{locationSlug}/Checkout/{id}` creates one for a food order, for the signed-in owner of the booking only. The payer's email and phone come from the signed-in account, never from the form.
2. The return from Cashfree lands on `/Customer/Reservations?order_id=...` (My dining). It confirms the status with Cashfree, then redirects; it shows no page of its own. An unpaid payment ends the Cashfree order and releases an unpaid deposit's booking (see `gateway.md`). `/Payment/Webhook` checks the signature and is exempt from the antiforgery check.
3. **Amount check, both paths.** The webhook and the Result page each compare Cashfree's `order_amount` (and `order_currency` when reported) with the stored amount, in `PaymentService.IsExpectedAmount`. A mismatch is logged and the payment is never marked paid. A status response with no amount counts as a mismatch.
4. **Paid once.** `MarkPaidAsync` first claims the row with `UPDATE Payment SET Status = 'Paid' WHERE Id = @id AND Status NOT IN ('Paid','Refunded')`. Only the request that changes the row continues, so when the Result page and the webhook arrive together, one receipt email is sent. `Payment.MarkAsPaid` stays as the in-memory rule.
5. A paid payment marks the order paid and sends a receipt email. Refunds send a refund email.
6. **A paid deposit confirms its booking.** After a deposit is marked paid (Result page, webhook or status check), `ConfirmPaidDepositAsync` runs under the booking lock. If the table is still free, the PendingPayment booking becomes Confirmed and the confirmation email is sent. If another booking took the table, or the customer cancelled while paying, the booking is released and the deposit is refunded in full. A booking that is already confirmed is left alone, so repeat calls change nothing. A cancellation fee is never refunded by this step.
7. **Unpaid bookings.** A PendingPayment booking stays pending when the customer leaves the payment screen or the payment fails. It can be paid again, or cancelled from My dining, for 30 minutes after it was made (`ReservationRules.IsDepositWindowOpen`, with `Reservation.DepositWindowMinutes`). After that the deposit can no longer be taken, and the booking no longer counts as an overlapping booking for that guest.

**Booking lock** (`PaymentService.RunUnderReservationLockAsync`)

- Deposit creation, food checkout, settlement from the advance, and deposit refunds each run in a transaction that first updates the booking row (a no-op `UPDATE`), which holds a row lock until commit. Other payment decisions for the same booking wait.
- Deposit creation checks its idempotency key under the lock, and the key must belong to the same booking's deposit.
- A cancelled booking's deposit refund has three steps: under the lock, decide the amount and store the refund id; call Cashfree outside the lock; under the lock again, record the result once. Once a refund id is stored, `AdvanceAvailableAsync` stops counting that deposit, so checkout cannot spend money that is being refunded. If food was already paid or is being paid from the deposit, no refund is made.

**Staff work** (`StaffWorkService`, `ReservationService`, `FoodOrderService`)

- A staff member or manager works at one location, set by an admin (`ApplicationUser.LocationId`). The workspace shows only that location. The location in the `DineBook.Location` cookie is not used for access. See the open item in changelog.md (the Staff page still offers a location picker).
- Seat, complete and no-show change a booking's status. Serve and cancel change an order.
- Every action first checks that the booking or order is at that location, so a staff member cannot change another location's records.

## Errors and validation

Errors are handled in four places, from the most specific to the most general:

1. **Services and domain.** Business rules throw `DomainException`. A service catches an exception only where it can recover: a rollback, a retry, a refund that is safe to repeat, a best-effort email, or a translation of a unique-key violation into a domain message. Examples: `PaymentService` (Cashfree retries, refund status reads), `ReservationService` (email after a saved booking).
2. **Razor Pages.** `DomainErrorPageFilter` (an `IPageFilter`, registered with `AddMvcOptions` in `Startup.cs`) handles a `DomainException` that escapes a POST handler. It shows the message as a toast and redirects to the same page without the `handler` parameter. A handler still catches `DomainException` itself when it must show the form again (`Page()`) with typed values or field errors.
3. **Global.** `GlobalExceptionHandler` (an `IExceptionHandler`, registered with `AddExceptionHandler`) logs each unhandled exception once. It answers JSON requests with ProblemDetails (422 for a business rule, 409 for a concurrency conflict, 500 otherwise, always with a `traceId`), and returns false for pages, so `UseExceptionHandler("/Error/500")` shows the error page.
4. **Validation.** Razor Pages use DataAnnotations on the input DTOs, and `ModelState` carries the messages back to the same page. Business validation stays in the domain and the application services, not in the pages.

Telemetry (`/Telemetry/Collect`) answers its own errors as ProblemDetails, because a beacon never reads them.

## Startup and async

- `Program.cs` builds the host, awaits `Startup.SeedDataAsync` (first admin, Development sample data), then `await host.RunAsync()`. Nothing blocks on async code at startup.
- Every Razor Pages handler is `async Task` and takes a `CancellationToken`. A handler that only redirects returns `Task.FromResult`. Handler URLs are unchanged (`?handler=IsEmailAvailable` still maps to `OnGetIsEmailAvailableAsync`).
- `Microsoft.VisualStudio.Threading.Analyzers` is referenced by `DineBook.Web`. `.editorconfig` makes sync-over-async (VSTHRD002) and `async void` (VSTHRD100, VSTHRD101) build errors. A justified exception is suppressed in code with `#pragma warning disable` and a reason.
- Viewing a booking page never calls the gateway. A cancelled booking whose deposit refund is not done shows a Retry refund button (`OnPostRetryRefundAsync`), based on `IsDepositRefundDueAsync`, which reads only the database.
- My dining (`/Customer/Reservations`) loads the bills of all its bookings in one call, `PaymentService.GetReservationBillsAsync`, with a fixed number of queries. `GetReservationBillAsync` (one booking) uses the same code. Both use the same advance rule, `AllocateAdvance`.

## Project dependencies

`Web` -> `Application`, `Infrastructure`, `Common`. `Application` -> `Common`, `Domain`, `Infrastructure`, `Payments`, `Email`. `Infrastructure` -> `Domain`. `Domain` -> `Common`. `Payments` and `Email` reference no other DineBook project. `Web` also uses `Domain` and `Payments`/`Email` types through `Application`.

Related: [security.md](security.md) (sign-in, authorization), [database.md](database.md), [projectstructure.md](projectstructure.md).

## Party bookings

- `Reservation` is the aggregate root: status, duration, party size and kind (`Standard` or `FamilyParty`; `LargeParty` is kept for existing rows only).
- `ReservationTable` links a reservation to every table it holds. `Reservation.TableId` is the main table.
- Tables are `Table` rows. A private dining room is a `Table` with `IsPrivateDining`, not a separate entity.
- Booking limits belong to each location and are stored in `LocationSetting` (one row per location, typed columns; table sizes in `LocationTableSize`). `Location.TryGetBookingPolicy()` builds them as a `LocationBookingPolicy` value object (null when the location has no settings yet). The Domain has no database access; Application loads the location with its settings and passes the policy in.
- `LocationBookingPolicy` decides the kind of a party (`KindFor`), checks the party size (`EnsureGuests`, `EnsureOnlineGuests`) and checks whether a table fits (`AllowsTable`: a private room in its seat range, a standard table in the location's sizes).
- `MaxCombinedTables` is still a stored location setting, but no booking uses it: tables are never combined. `ReservationRules.PickTables` takes the smallest free shared table that seats a standard party, or the smallest free private room that seats a family party. The look-back for overlapping bookings is one booking duration (`ReservationRules.LookBackFor`).
- `ReservationRules.EnsureBookable` and `PickTables` take the location's policy. `Restaurant.AddTable` adds a table to a location, `Table.ChangeCapacity` and `Table.SetPrivateDining` change it, and `Location.ApplyBookingPolicy` saves the policy. `Restaurant.AddReservation` checks the table fits.
- A location with no saved settings refuses bookings with a clear message (`ReservationService.BookingPolicyOf` throws when `TryGetBookingPolicy` returns null). Nothing falls back to a value in code or in `Dining`.
- SQL keeps only general checks (seats at least 1, guests at least 1, known kinds). Per-location ranges are not in SQL, because they change per location.
- New bookings are confirmed on the spot when a table or room is free. `AwaitingManagerConfirmation` is kept so existing rows still load, can be confirmed, and can be cancelled.

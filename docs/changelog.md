# Changelog

> Newest first. Where a later change differs from an earlier one, the later one applies. Current behaviour is described in the other files in this folder. Older entries use old file names (`README.md`, `architecture.md`).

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
- **Old `/{slug}/Login`** still works and forwards to the restaurant's default location sign-in, with `ReturnUrl` and `Denied` kept. Pages that only know the restaurant (profile, bookings, header links) use it; pages that know the location (book, booking details, deposit) link straight to the location sign-in.
- **Not signed in / access denied:** the cookie handler no longer uses one `LoginPath`. `SignInRedirect` sends `/Admin/...` to `/admin/login`, other pages to the account's or last-opened restaurant's sign-in, and a visitor with no known restaurant to `/`. Sign-out sends staff and managers to their restaurant's sign-in and administrators to `/admin/login`.
- **Lowercase addresses:** the three sign-in routes are declared in lowercase (`/admin/login`, `/{slug}/{locationSlug}/login`, `/{slug}/login`), so links and redirects the app generates show the lowercase form. Matching is case-insensitive, so `/Admin/Login` still works.
- **Not changed:** `/{slug}/Registration` stays at the restaurant address. Accounts still belong to a restaurant, not a location.
- **Not compiled or tested here.** Check: `/admin/login` signs in an admin and refuses a customer; `/{slug}/{location}/login` signs in a customer, staff and manager, and refuses an admin; `/{slug}/login` forwards; opening `/Staff` or `/Customer` signed out lands on a sign-in; a wrong location slug gives "not found".
- Files: `Pages/Login.cshtml(.cs)` (view removed, model kept), `Pages/Admin/Login.cshtml` (stub removed), `Pages/Restaurants/LocationLogin.cshtml` (new address), `Pages/Restaurants/Login.cshtml(.cs)` (now the forwarder), `Infrastructure/SignInRedirect.cs` (new), `Infrastructure/AppPageModel.cs`, `Startup.cs`, `Pages/Logout.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml`, `Pages/Reservations/Details.cshtml.cs`, `Deposit.cshtml.cs`, `Pages/Restaurants/Book.cshtml(.cs)`, `README.md`, `architecture.md`.

## Menus per location

- **Each location has its own menu.** `MenuCategory` and `MenuItem` have a `LocationId` (required). Categories are unique by name within a location. The same dish at two locations is two rows, so price and availability can differ. Tax and access fee stay per restaurant.
- **Domain:** `Restaurant.AddMenuCategory(locationId, category)`, `AddMenuItem(locationId, categoryId, item)` and `MoveMenuItem` check that the location belongs to the restaurant and that a dish and its category are on the same location.
- **Customers:** `/{slug}/{locationSlug}/menu`, the location page's featured dishes, and the booking page's order menu all read the menu of the selected (or booked) location (`IMenuService.GetAvailableItemsAsync(restaurantId, locationId)`). `FoodOrderService.PlaceOrderAsync` accepts only dishes on the menu of the booking's own location (another location's dish is "unavailable").
- **Managers:** `/Manager/Menu` has a location picker (same as Tables). Adding, saving, hiding and removing a dish all name the location and stay on it. The dashboard shows the dish count for the current location. **Admins:** the restaurant page's menu section follows its location selector.
- **Seeder:** sample dishes are added to every location of the sample restaurants.
- **Migration (existing databases):** run `DB-Schema/menu-per-location-migration.sql` **before** starting this version. The default location keeps the old menu and every other location gets a copy; past orders are untouched. New databases get the columns from `ddd-domain-migration.sql`.
- **Not built:** a "copy menu from another location" button; a new location starts with an empty menu.
- **Not compiled or tested here** (no .NET SDK, no database). Check: run the migration on a copy of your database and read its final row-count query; open two locations' menus and change a price at one; order food at each location; confirm the dish of one location cannot be ordered from a booking at the other.
- Files: `Domain/Entities/MenuCategory.cs`, `MenuItem.cs`, `Restaurant.cs`; `MenuItemConfiguration.cs`, `MenuCategoryConfiguration.cs`; `DB-Schema/ddd-domain-migration.sql`, `menu-per-location-migration.sql` (new); `MenuService.cs`, `RestaurantAdminService.cs`, `FoodOrderService.cs` and their interfaces; `DiningSeeder.cs`; `Pages/Manager/Menu`, `Manager/Dashboard`, `Admin/Restaurants/Manage`, `Restaurants/Menu`, `Restaurants/Location`, `Reservations/Details`; `README.md`, `architecture.md`.

## Admin refunds, booking page fixes, async startup and handlers

- **Phase 7, admin refunds:** `/Admin/Payments` has a Refund / Retry refund button (confirm popup, `OnPostRefundAsync`) on paid payments with an amount above zero and no refund yet (advance settlements and part-refunded cancellation deposits are excluded). It calls the existing `PaymentService.RefundAsync` and catches `DomainException`, `HttpRequestException` and `InvalidOperationException`. The popup is filled by `wwwroot/js/admin-refund.js` (the CSP blocks inline scripts). The food order's status is **not** changed, as nothing in the code tracks a "refunded" order; because an order counts as paid only while it has a Paid payment, a refunded food order becomes payable again. Decide whether that is wanted.
- **Phase 8:** the booking page no longer calls the gateway on GET. `IPaymentService.IsDepositRefundDueAsync` (database only) drives a Retry refund button (`OnPostRetryRefundAsync`). The booking date input has `max` = today + `MaxAdvanceDays` (`BookModel.LastBookableDay`). The checkout redirect uses the booking's own location slug.
- **A1:** seeding moved out of `Startup.Configure`. `Startup.SeedDataAsync` is now `internal static` and `Program.cs` awaits it, then `await host.RunAsync()`.
- **A2:** all Razor handlers are async with a `CancellationToken` (`Customer/Index`, `Restaurants/Orders`, `Admin/Logout` (OnGet and OnPost), `Admin/Login`, `Admin/Restaurants/New`, `Error`, `Directory`); `OnGetIsEmailAvailable` became `OnGetIsEmailAvailableAsync` on the admin users and registration pages (URL unchanged). `IWebAuthenticationService.LogoutAsync` takes a `CancellationToken`.
- **A3:** `Microsoft.VisualStudio.Threading.Analyzers` 17.14.15 in `DineBook.Web.csproj`; `.editorconfig` sets VSTHRD002, VSTHRD100 and VSTHRD101 to error and switches off the Visual Studio-only rules. The project has `TreatWarningsAsErrors`, so any hit fails the build. The version could not be checked against NuGet here.
- **Not compiled or tested here** (no .NET SDK). Check: refund a sandbox payment as admin (status, email, same list page afterwards); open a cancelled booking (no gateway call) and use Retry refund; the date picker stops at day 30; each page loads and redirects; `?handler=IsEmailAvailable` still answers; the app starts and the admin is seeded.
- **Migration:** none.
- Files: `Pages/Admin/Payments.cshtml(.cs)`, `wwwroot/js/admin-refund.js` (new), `Pages/Reservations/Details.cshtml(.cs)`, `Pages/Restaurants/Book.cshtml(.cs)`, `Pages/Checkout.cshtml.cs`, `Startup.cs`, `Program.cs`, the handler pages listed above, `IPaymentService.cs`, `PaymentService.cs`, `IWebAuthenticationService.cs`, `WebAuthenticationService.cs`, `DineBook.Web.csproj`, `.editorconfig`, `README.md`, `architecture.md`.

## Payment locking, amount check on both paths, docs

- **Phase 3, booking lock:** `PaymentService.RunUnderReservationLockAsync` is the one place that opens the transaction and takes the booking's row lock. Deposit creation (`CreateDepositAsync`), food checkout, settlement from the advance and the deposit refund (`RefundCancelledBookingAsync`) all use it. Before, deposit creation and refunds took no lock, so two parallel requests could create two deposits, or checkout could spend a deposit that was being refunded.
- **Deposit idempotency:** a key already used by another booking or by a food payment is refused (it used to return that payment).
- **Refund steps:** under the lock, decide and store the refund id; call Cashfree outside the lock; under the lock, record the result once (a second overlapping request sends no second email). `AdvanceAvailableAsync` ignores a deposit that has a refund id, so checkout cannot spend it.
- **Paid once:** `MarkPaidAsync` claims the payment with a conditional `ExecuteUpdate` (`Status` not Paid or Refunded). Only the winner saves details, dispatches the event and sends the receipt, so the Result page and the webhook together give one email. No schema change, so `PaymentConfiguration.cs` is unchanged (the plan allowed a row version or a conditional update; this uses the conditional update).
- **Phase 4, amount check:** `PaymentStatusResult` now carries `OrderAmount` and `Currency`; `CashfreeGateway.GetOrderStatusAsync` reads `order_amount` and `order_currency`. The status path and the webhook share `IsExpectedAmount`. The webhook now also checks currency when present. A missing amount counts as a mismatch.
- **Phase 6, docs:** README and architecture.md now match the code: SQL script list (`ddd-domain-migration.sql` creates everything, including `SecurityEvents`), routes with `{locationSlug}`, Deposit page, Checkout needs sign-in and ownership, admin secrets in user-secrets, data protection keys, cookie policy, booking lock, amount check. Known gaps list the missing admin refund and change-password page.
- **Behaviour to know:** the bill and checkout no longer count a deposit that has a refund in progress as available advance. `BookingAdvancePaid` still shows the deposit held.
- **Not compiled or tested here** (no .NET SDK). Before merging: `dotnet build`; then test a double-click deposit, a parallel Result page and webhook (one receipt email), a cancel while checkout is open, and a webhook with the wrong amount (stays pending).
- **Migration:** none.
- Files: `Application/Services/PaymentService.cs`, `Payments/Gateway/PaymentResults.cs`, `Payments/Cashfree/CashfreeGateway.cs`, `Domain/Entities/Payment.cs` (comment only), `README.md`, `architecture.md`, `CHANGES.md`.

## Admin secret out of source control, sign-in cookie after payment

- **Phase 0, admin secret:** the `Admin` section in `DineBook.Web/appsettings.json` is blank. Set `Admin:Email` and `Admin:Password` with user-secrets (or `Admin__Email` and `Admin__Password` environment variables on a server). The old password is in git history and must be treated as public: rotate it. The seeder does not change an existing admin's password, so see [PHASE-0-SECRETS.md](security.md) for rotation and the optional history rewrite.
- **Phase 2, sign-in cookie:** in production, `UseCookiePolicy` used `MinimumSameSitePolicy = Strict`, which upgraded the `DineBook.Auth` cookie from Lax to Strict. Browsers then dropped it on the cross-site return from Cashfree to `/Payment/Result`, so the customer looked signed out after paying. The minimum is now Lax. Cookies that set Strict themselves (antiforgery, staff, restaurant) stay Strict. `HttpOnly` and `Secure` policies are unchanged.
- **Not compiled or tested here** (no .NET SDK). Check: run with `ASPNETCORE_ENVIRONMENT=Production`, sign in, and confirm the `Set-Cookie` header for `DineBook.Auth` says `samesite=lax`; pay a sandbox deposit and confirm you are still signed in on the result page.
- **Migration:** none.
- Files: `DineBook.Web/appsettings.json`, `DineBook.Web/Startup.cs`, `PHASE-0-SECRETS.md` (new), `CHANGES.md`.

## Booking access by account

- **Owner-only booking pages:** `/{slug}/Reservations/{code}` (details, change, cancel, pre-order, pay) needs a signed-in customer who owns the booking. A visitor is sent to sign in. Another account's booking, or an unknown code, gives "not found". No phone number is asked again.
- **Owner-scoped services:** `ReservationService.FindOwnBookingAsync` and `UpdateOwnBookingAsync` (new), with `CancelOwnBookingAsync` already there. The phone-based `CancelAsync(code, phone)` and `UpdateBookingAsync(code, phone, ...)` are removed. `FoodOrderService.PlaceOrderAsync` and `GetOrdersAsync` and `PaymentService.GetPayableOrdersAsync` take the customer id instead of the phone number. Each one checks that the account owns the booking.
- **Pay step:** the "Show my orders" phone step is removed. Unpaid orders are listed on the booking page straight away.
- **Deposit and checkout:** the payer's email and phone come from the account on the server. The typed email and phone fields are removed, and the account details are shown read-only with a link to the profile. `CheckoutDto` now holds only the idempotency key. The booking page never had a phone field.
- **Removed:** `BookingPhoneDto`. `BookingChangeDto` has no phone field.
- **Booking summary:** the booking page shows a summary card (restaurant, location, date, guests, chosen time). It updates as the guest picks a time, using `wwwroot/js/booking-summary.js`. The server still checks the slot on confirm.
- **Bookings list:** cancel uses `CancelOwnBookingAsync`, so it no longer reads the phone number from the profile.
- **Phone stays** on registration, the profile and the manager's restaurant details.
- **Not compiled or tested here.** The environment has no .NET SDK and no NuGet access, so the build and the flows are unverified. Before merging: build the solution, then test change, cancel, pre-order, deposit and checkout as the owner, and as another customer (expect "not found").
- **Migration:** none. No schema change.
- Files: `DineBook.Application/Services/ReservationService.cs`, `FoodOrderService.cs`, `PaymentService.cs` and their interfaces; `DineBook.Web/Pages/Reservations/Details.cshtml(.cs)`, `Deposit.cshtml(.cs)`, `Pages/Checkout.cshtml(.cs)`, `Pages/Restaurants/Bookings.cshtml.cs`; `DineBook.Web/Dtos/CheckoutDto.cs`, `BookingChangeDto.cs`; `BookingPhoneDto.cs` (deleted); `architecture.md`, `README.md`.

## Payment records, receipts, locked payments, ordering page

- **Transaction details:** `Payment` stores the Cashfree transaction id (`cf_payment_id`), the payment method (`payment_group`, for example upi) and the paid time. They are read from Cashfree's `GET /orders/{id}/payments` when a payment is confirmed (webhook or status check). A payment confirmed before this change gets its details on its next status check. Settlements from the advance are recorded as "Booking advance".
- **Receipts:** each paid order's details page shows a receipt (number, restaurant, order, total, advance applied, amount paid online, transaction id) with a Print button.
- **Concurrency:** checkout and "covered by advance" settlement both take a row lock on the booking (an update of the reservation row) inside a transaction, so the advance cannot be allocated twice. The idempotency check now runs under that lock. Both run inside the execution strategy, as the database requires.
- **Ordering page** (booking page, pre-order): two columns on desktop (menu left, sticky cart right), a restaurant banner with the actual location, reservation, table and status, category chips with smooth scrolling, search, food cards with the dish's own photo, and Add / − / + controls. The cart shows the tax percentage and access fee from the restaurant. On phones the cart is a bottom bar. The server still calculates every total and checks availability.
- **Not done:** a vegetarian indicator (the Domain has no such field); "popular" items (no such data); holding a fresh booking until its advance is captured (needs a new booking status and changes to table blocking).
- **Migration:** `DB-Schema/payment-transaction-migration.sql` (adds TransactionId, PaymentMethod, PaidDateTime to Payment; safe to rerun).
- Files: `Domain/Entities/Payment.cs`, `Infrastructure/.../PaymentConfiguration.cs`, `DB-Schema/ddd-domain-migration.sql`, `DB-Schema/payment-transaction-migration.sql` (new), `Payments/Gateway/PaymentResults.cs`, `Payments/Gateway/IPaymentGateway.cs`, `Payments/Cashfree/CashfreeGateway.cs`, `Application/Services/PaymentService.cs`, `Application/Services/Interface/IPaymentService.cs`, `Web/Pages/Restaurants/OrderDetails.cshtml`, `Web/Pages/Reservations/Details.cshtml`, `Web/wwwroot/js/menu-cart.js` (new), `Web/wwwroot/js/print.js` (new), `Web/wwwroot/css/site.css`.

## One advance rule, per-order payments, fresh-booking floor

- **Root cause of the ₹568.40 / ₹499.40 mismatch:** the bill allocated the booking advance across all orders, but checkout gave each order the full held advance on its own. The "Pay remaining balance" button also paid only the first order with a due amount, while the total covered all orders. Now `AllocateAdvance` is the only rule: paid orders keep what they used, orders with a payment in progress keep their hold, and the rest of the deposit goes to unpaid orders in order, never more than each bill. Checkout, the bill, the order page and the Cashfree charge all use it.
- **Per-order payment:** every unpaid order has its own Pay now button. The combined reservation-wide button is removed.
- **Covered by advance:** an order the advance fully covers is settled by "Covered by advance" (`SettleFromAdvanceAsync`), with no Cashfree transaction. It refuses while a payment for that order is in progress.
- **Fresh bookings:** `CreateDepositAsync` refuses any advance not strictly greater than `DiningOptions.FreshBookingAdvanceMustExceed` (₹500). The default `BookingAdvance` is now ₹600. Existing deposits are untouched, because credit is taken from captured payments.
- **Dashboard:** shows Advance credit left on each reservation.
- Files: `Application/Configuration/DiningOptions.cs`, `Application/Services/Interface/IPaymentService.cs`, `Application/Services/PaymentService.cs`, `Web/Pages/Customer/Reservations.cshtml(.cs)`.

## Booking advance in the bill, and My dining

- **Root cause:** the payment calculation was already right (`PaymentService.AdvanceCreditAsync` takes the held deposit once, and checkout charges the net amount). What was wrong was the amounts shown before checkout: the order page and the booking page showed the full bill, "Amount paid ₹0" and a Pay button for the full total, while checkout then deducted the ₹500.
- **One consolidated bill:** `IPaymentService.GetReservationBillAsync(reservationId)` returns the food subtotal, tax, other fees, total bill, booking advance applied, previous payments and remaining balance, plus each order's due amount. It uses the Domain's `Restaurant.CalculateBill` and the existing deposit rules. The order page, the booking page and My dining all read from it.
- **Final payment:** Remaining = Total bill − booking advance applied − previous payments. Captured deposits only. The advance is applied once: each unpaid order takes the held deposit in order, never more than its bill, and paid orders keep what they used.
- **My dining** (`/Customer/Reservations`, title "My Dining | DineBook"): one card per reservation with its details, Cancel (when eligible), food orders as a table with expandable details (item image, quantity, unit price, subtotal), the combined bill summary, and Pay remaining balance. The separate My orders page now forwards to My dining. Navigation has one My dining entry.
- **Booking page:** "Pay this order" shows the amount due after the advance.
- **Limits:** each Cashfree payment settles one order, so "Pay remaining balance" pays the oldest unpaid order; a single payment across several orders needs a domain change. The per-order split follows order sequence; the reservation total is exact whatever order is paid first. A deposit larger than the whole bill is not refunded (existing behaviour, unchanged).
- Files: `Application/Services/Interface/IPaymentService.cs`, `Application/Services/PaymentService.cs`, `Application/Services/CustomerService.cs`, `Web/Pages/Customer/Reservations.cshtml(.cs)`, `Web/Pages/Restaurants/OrderDetails.cshtml(.cs)`, `Web/Pages/Restaurants/Orders.cshtml(.cs)`, `Web/Pages/Reservations/Details.cshtml(.cs)`, `Web/Pages/Shared/_Layout.cshtml`, `Web/Pages/Shared/_RoleNav.cshtml`, `Web/wwwroot/css/site.css`.

## GUID order links, registration design, restaurant main page

- **Order links use a GUID:** `/{restaurant}/Orders/{PublicId}` (list, details, pay, checkout). `Orders.PublicId` is a new GUID set when an order is created. The integer `Id` stays internal. Malformed GUIDs fail the route constraint (404); unknown or other customers' orders return 404.
- **Upgrade (existing databases):** run `DB-Schema/orders-public-id-migration.sql` once. It adds the column, gives existing orders a GUID and adds a unique index. Fresh installs get the column from `ddd-domain-migration.sql`.
- **Create account:** same split layout, illustration, icon fields and show/hide password as sign-in. Sign-in fields got the same icons and toggle.
- **Restaurant main page** (`/{restaurant}/main`): hero with the restaurant's name, description, address, opening hours and phone from the database; Book a table and View menu; featured dishes with photos (live menu items that have a photo, up to six); the location details card now shows the real hours.
- Files: `Domain/Entities/Orders.cs`, `Infrastructure/.../OrdersConfiguration.cs`, `DB-Schema/ddd-domain-migration.sql`, `DB-Schema/orders-public-id-migration.sql` (new), `Application/Services/PaymentService.cs`, `Interface/IPaymentService.cs`, `Web/Pages/Checkout.cshtml(.cs)`, `Web/Pages/Reservations/Details.cshtml(.cs)`, `Web/Pages/Restaurants/Orders.cshtml`, `Web/Pages/Restaurants/OrderDetails.cshtml(.cs)`, `Web/Pages/Restaurants/Registration.cshtml`, `Web/Pages/Restaurants/Location.cshtml(.cs)`, `Web/Pages/Shared/_SignInForm.cshtml`, `Web/Helpers/Icons.cs`, `Web/wwwroot/css/site.css`, `Web/wwwroot/js/password-toggle.js` (new), `Web/wwwroot/js/img-fallback.js` (new), `Web/wwwroot/img/auth/register.svg` (new), `Web/wwwroot/img/restaurant/hero.svg` (new).

## Customer bookings, orders table and sign-in after payment

- **Sign-in after payment:** the sign-in cookie is now `SameSite=Lax` (it was `Strict`). The payment gateway returns the customer to `/Payment/Result` with a cross-site navigation, and browsers did not send a Strict cookie on that request, so the page showed "Sign in" after a successful payment. Antiforgery still protects form posts.
- **My bookings:** a **Cancel** button (with a confirmation dialog) appears only when the booking is Confirmed and before the cutoff. It cancels the signed-in customer's own booking without asking for the phone number again, returns any deposit less the cancellation fee, and shows the cancellation date. Domain rules are unchanged (`Reservation.CanCustomerChange`).
- **My orders:** a data table (order number, restaurant, booking, date, items, total, payment status, order status) with a **View details** link.
- **Order details** (`/{restaurant}/Orders/{id}`): items with their images, description, quantity and unit price; bill summary (subtotal, GST, access fee, grand total, amount paid, remaining balance); payment information. Pay the balance from here when the order is unpaid.
- **Domain (read-only additions, no rule change):** `Orders.AmountSettled` (paid payments plus the booking advance they used) and `Orders.BalanceDueFor(restaurant)`.
- **Fixed:** `/Customer` redirected to a page that does not exist (`/Customer/Dashboard`); it now opens `/Customer/Reservations`.
- **Not stored, shown as "Not recorded":** the Cashfree transaction id and the payment method. Storing them needs a column on `Payment`, which is a domain and database change.
- Files: `Startup.cs`, `Domain/Entities/Orders.cs`, `Application/Services/ReservationService.cs`, `Interface/IReservationService.cs`, `CustomerService.cs`, `Web/Pages/Customer/Reservations.cshtml(.cs)`, `Web/Pages/Customer/Index.cshtml.cs`, `Web/Pages/Restaurants/Orders.cshtml(.cs)`, `Web/Pages/Restaurants/OrderDetails.cshtml(.cs)` (new), `Web/Helpers/OrderPaymentStatus.cs` (new), `Web/Helpers/StatusBadge.cs`.

## Location button, sign-in layout, header

- The restaurant header shows the current location as a highlighted button. Tapping it opens the change-location popup. The separate "Change location" button is removed.
- The restaurant sign-in page uses a split layout: the form on the left, a photo on the right. It has a "Sign up" link and a "Skip to menu" link. Sign-in is still email and password. Phone-code login would need backend changes and is not included.
- The administrator sign-in keeps its card frame.
- The sign-in picture is `DineBook.Web/wwwroot/img/auth/signin.svg`, an original illustration of a booked table and a food order. It replaces a third-party photo, which was removed for copyright reasons.
- "Create account" is removed from the header. The "Sign up" link on the sign-in page still opens registration.
- Files: `Pages/Shared/_RestaurantHeader.cshtml`, `Pages/Shared/_Layout.cshtml`, `Pages/Restaurants/Login.cshtml`, `Pages/Shared/_SignInForm.cshtml`, `Pages/Login.cshtml`, `wwwroot/css/site.css`.

## Menu page and dish categories

- The menu page shows a row of category chips with a photo from each category (the first dish's photo, or a letter). The chip for the section on screen is highlighted as the guest scrolls. Tapping a chip scrolls to its section.
- Each category is a grid of dish cards with photo, name, description and price. Dishes without a category are listed last under "Other".
- Dishes can have no category. `MenuItem.MenuCategoryId` is now optional. The admin and manager add-dish forms no longer require a category.
- Each order line keeps the category it was ordered under (`OrderItem.CategoryName`). Later menu edits do not change past orders. Existing orders are filled in by the upgrade script.
- The sample menus have 22 dishes for Spice Route and 21 for Chai & Co. They include several paneer dishes under different categories and some dishes without a category. The seeder adds dishes by name, so it works on an existing database.
- Upgrade: run `Database/DB-Schema/menu-category-optional-migration.sql` once on existing databases.
- Files: `Pages/Shared/_MenuGrid.cshtml`, `Pages/Restaurants/Menu.cshtml`, `wwwroot/js/menu-chips.js` (new), `wwwroot/css/site.css` (menu section), and the category files listed under the earlier entries.

## One design system in one stylesheet

- `wwwroot/css/site.css` is rebuilt as a single file. Design tokens (colours, radii, shadows, type) sit in `:root`; components follow in order. The earlier layers of override sections are gone, and so are the `!important` rules and the leftover `enhance.css` rules.
- Every class used by the views, helpers and scripts is still defined. Classes for removed pages (`site-header`, `hero`, `product-card`, `location-pills`) are gone.
- Gradients are removed from headers, title blocks, buttons and dish tiles. The accent colour is flat terracotta.
- Tabs, outline buttons and links use the terracotta accent instead of Bootstrap's blue.
- Small buttons have a fixed height, so their labels stay centred.
- Visual changes are intentional. The layout and behaviour are not changed, but the views have not been re-checked page by page in a browser.

## Phone country picker shows flags

- The country picker in every phone field is now a searchable list with flag images. Type a country name or dial code ("uni", "+44") to filter it. The flags are the SVG files in `wwwroot/img/flags`, so they show on Windows too; the old emoji flags appeared as the letters "IN" there.
- The country is still a `<select>` underneath, so the form submits the same values. Without JavaScript the plain select is shown.
- Files: `Pages/Shared/_PhoneField.cshtml`, `wwwroot/js/phone-field.js`, `wwwroot/css/site.css` (end of file).
- Tab links and outline buttons use the terracotta accent instead of Bootstrap's blue.

## Customer accounts belong to one restaurant

- A customer signed in to one restaurant is a guest at every other restaurant. The header shows Orders and Profile only at the restaurant the account belongs to. Elsewhere it shows Create account and Sign in for that restaurant.
- The sign-in cookie now records the account's restaurant address (`restaurant_slug` claim). Accounts signed in before this change must sign in again to get the claim.
- The booking service refuses to create a booking for an account registered with a different restaurant. Before, only the Book page checked this.

## Interface refinements

- Header stays visible while scrolling. Navigation links are pills with a clear hover state. The DineBook name links to the home page.
- Forms: consistent field height, labels and colours. Tables: quiet headers, comfortable rows and hover. Alerts use an accent bar. Modals are rounder.
- The home address (`/`) for an unknown restaurant now explains how to find a restaurant, with three steps. It keeps its 404 status.
- The restaurant list on the home page is still commented out in `Directory.cshtml.cs`. Enabling it makes every open restaurant browsable without sign-in, so it is left as a product decision.

## Location in every booking, deposit and checkout address

- Booking, deposit and checkout addresses now include the location, like the menu and book pages: `/{restaurant}/{location}/Reservations/{code}`, `/{restaurant}/{location}/Reservations/{code}/Deposit` and `/{restaurant}/{location}/Checkout/{id}`. The old addresses without the location no longer exist; bookmarks to them will show "Not Found".
- The booking's own location is the one that counts. If the address has a different location, the page redirects to the correct one.
- Every link and redirect to these pages passes the location: the book page, the booking page and its pay button, the deposit page, checkout, the payment result, my bookings, and the orders page.
- The booking, order and payment lookups now load the booking's table and the restaurant's locations to find the location slug. No database change.

## Theme applied to all customer pages

- Error page rewritten in the site theme: a status-specific explanation and a link back home. The old Metronic markup and its missing background image are removed.
- Restaurant home, menu, administrator sign-in, payment status, my payments and my bookings use the site's `page-hero`, `card` and new `empty-state` / `status-banner` styles.
- Payment status shows a banner for each state (paid, waiting, failed, refunded) with wording that matches the state. Waiting payments still offer Check again.
- New classes are added at the end of `wwwroot/css/enhance.css`. No existing rules changed.

## Customer country and phone format

- **Country on every customer account:** `ApplicationUser.CountryCode` (ISO alpha-2, for example `IN`). Registration asks for the country first. The country sets the flag, the dial code, the number of digits and the grouping.
- **Stored phone:** the dial code plus the national number, digits only (`919876543210`). Lookups use the same form, so a booking phone matches whether it was typed as `98765 43210` or `+91 98765 43210`.
- **Phone field (all customer forms):** a country dropdown with flags, then the national number. `wwwroot/js/phone-field.js` (custom, self-hosted, no CSP change) groups the digits as the country writes them and changes the placeholder when the country changes. A number typed with `+` is left as typed and checked on the server.
- **Countries:** the `Country` enum (`Domain/Enums/Country.cs`, 24 countries) is the country type everywhere. Its name is the ISO code, so the database column holds the same values as before. Phone rules for each country (dial code, digit length, grouping, example) are in `Domain/Enums/CountryRules.cs`. To add a country, add a value to the enum and a rule in `Rules()`. `PhoneNumbers.Resolve` turns what was typed into the stored form and rejects a number of the wrong length for its country.
- **Display:** `Helpers/PhoneDisplay.cs` shows `🇮🇳 +91 98765 43210` (flag from the ISO code). Used on staff and manager booking lists.
- **Replaces** the India-only helper from the entry below (`IndianPhone` is removed).
- **Existing databases:** run `DB-Schema/customer-country-migration.sql`. It adds the column (existing accounts become `IN`) and adds `91` to 10-digit Indian customer phones. Check the review query in the script first.
- **Staff and admin accounts:** the country is set to India by default. Staff phones are not asked for on the admin form, as before.
- **Files:** `Domain/Entities/ApplicationUser.cs`, `Domain/Entities/Reservation.cs`, `Domain/Enums/Country.cs` and `CountryRules.cs` (new), `Domain/ValueObjects/PhoneNumbers.cs` (new), `Infrastructure/.../ApplicationUserConfiguration.cs`, `DB-Schema/ddd-domain-migration.sql`, `DB-Schema/customer-country-migration.sql` (new), `Application/Services/RegistrationService.cs`, `CustomerService.cs`, `AdminAccountSeeder.cs`, `Interface/IRegistrationService.cs`, `Interface/ICustomerService.cs`, `Web/Helpers/PhoneDisplay.cs` (new), `Web/Models/PhoneFieldModel.cs` (new), `Web/wwwroot/js/phone-field.js` (new), `Web/Pages/Shared/_PhoneField.cshtml` (new), `Web/Pages/Shared/_Layout.cshtml`, the customer DTOs, and the registration, profile, checkout, deposit, booking-details and staff and manager pages.
- **Not built here:** no .NET SDK in this environment. Run `dotnet build` and apply the migration before testing.
- **To check:** the phone sent to Cashfree is now the full number with the dial code (for example `919876543210`). Confirm the sandbox accepts it.

## Indian flag on phone numbers

- Customer phone numbers are shown with the Indian flag and +91, for example `🇮🇳 +91 98765 43210`. This applies to the staff and manager booking lists.
- Every customer phone box now has a `🇮🇳 +91` prefix and expects the 10-digit number (placeholder `98765 43210`). This covers registration, profile, checkout, the booking deposit page, and the change, cancel, pre-order and pay forms on the booking page. The browser autofills the national number (`autocomplete="tel-national"`).
- Storage and lookups are unchanged. Phone numbers are still saved as digits only. A number saved with 91 in front is still shown correctly, but to find a booking the phone must be typed the same way it was saved. See the open item below.
- Open item: a number saved as `91XXXXXXXXXX` does not match the same number typed as 10 digits when looking up a booking or paying. Fixing this needs one normalization rule and a one-time data update of existing `Users.Phone` values.
- Files: `Helpers/IndianPhone.cs` (new), `Pages/Restaurants/Registration.cshtml`, `Pages/Restaurants/Profile.cshtml`, `Pages/Checkout.cshtml`, `Pages/Reservations/Deposit.cshtml`, `Pages/Reservations/Details.cshtml`, `Pages/Staff/Reservations.cshtml`, `Pages/Manager/Reservations.cshtml`.
- Not built here: no .NET SDK in this environment. Run `dotnet build` before release.

## Location picker

- The restaurant header has a **Change location** button. It opens a picker that lists every location of the restaurant with its address and an Open or Closed badge, and an arrow on each open location.
- Closed locations are shown but cannot be selected. The location being viewed is marked "Viewing".
- The picker keeps the tab you are on (overview, menu or table booking) when you switch location.
- Files: `Pages/Shared/_RestaurantHeader.cshtml`, `wwwroot/css/site.css` (location picker section).
- Not included: the "Use current location" button and the delivery or pickup badges. Locations do not store coordinates or delivery settings yet.

## Table booking look

- The booking page follows the pickup-schedule design: a row of day chips for the next seven days, a scrollable list of times with a radio on each row, and a Confirm button that stays grey until a time is chosen.
- Form field names are unchanged (`Input.Date`, `Input.Guests`, `Input.StartsAt`), so the server code is unchanged.
- Files: `Pages/Restaurants/Book.cshtml`, `wwwroot/css/site.css` (booking section), `wwwroot/js/ux.js`.

## Animated pages

- Sections of every page appear one after another (a short stagger), so the main content of each page enters in steps.
- A thin progress bar at the top of the window moves while a link or form is loading, and finishes when the next page shows. It is driven by `wwwroot/js/ux.js`.
- Both effects are turned off for people who ask their device for reduced motion.

## Pagination

- **Shared paging:** `DineBook.Application/Paging` has `PagedResult<T>` (items, page, page size, total) and `ToPagedAsync()`. Each page is one count and one `Skip/Take` query in SQL Server, not a load of every row.
- **Query values:** `PageQuery` (`Page`, `PageSize`) is the base of the DTOs for paged lists. `UserSearchQuery` inherits it, so the search and the page number travel together.
- **Pager:** `Pages/Shared/_Pager.cshtml` shows Previous/Next and "Page x of y". It keeps the current search in the link. A page past the end shows the last page.
- **Pages now paged (20 rows each):**
  - Admin users list (`/Admin/Users`). This replaces the old cap of 200 users, and the sort is stable so rows never repeat or skip between pages.
  - Admin home (`/Admin`): every restaurant, open or closed.
  - Admin restaurant grid (`/Admin/Restaurants`): restaurants with an open location, as on the public directory.
  - Admin payments monitor (`/Admin/Payments`): every payment and refund, newest first.
- **Fixed:** `Pages/Admin/Restaurants/Index.cshtml.cs` was in the public `DineBook.Web.Pages` namespace, so the admin route ran the public page model. It now lives in `DineBook.Web.Pages.Admin.Restaurants`. The behaviour is unchanged.
- **Not paged yet:** staff and manager booking and order lists (bounded per location and day), customer booking, order and payment lists, and the booking page's order list. Each is small per person or per day, but a restaurant with many open orders should be paged next.

## Input DTOs and UX

- **Every form and query input has a DTO** in `DineBook.Web/Dtos`. Page models bind to one DTO per form instead of loose properties or nested classes:
  - `CredentialsInput` (sign-in), `CustomerRegistrationDto`, `CustomerProfileDto`, `CheckoutDto`, `BookingDto`, `BookingPhoneDto`, `LocationSwitchDto` (staff), `RestaurantChargesDto`, `RestaurantDetailsDto`, `NewLocationDto`, `NewTableDto`, `NewMenuItemDto`, `RestaurantCreateDto`, `StaffUserCreateDto`, `UserSearchQuery`, `PaymentResultQuery`.
  - Field names in forms changed to `Input.X`, `Rates.X` and so on. Views were updated to match.
  - The payment return page reads `order_id` through `PaymentResultQuery`, so the gateway's link still works.
- **Route values are not DTOs.** `{slug}`, `{code}` and similar values stay as properties, as do button values such as `orderId`.
- **Admin restaurant page** validates only the form that was submitted. Errors from the other forms on the same page no longer block it.
- **UX for every page** (shared layout, stylesheet and `wwwroot/js/ux.js`):
  - Every `data-submit-once` form disables its buttons after the first submit, and re-enables them when a page is restored from history.
  - Server-side field errors outline the field, and focus moves to the first one. The outline clears as the person types.
  - Touch-sized controls on touch screens, 16px inputs on phones (no zoom on iOS), consistent focus rings, and no toast animation when the person prefers reduced motion.

## Sign-in, sign-out and scale

- **One sign-in form model:** `CredentialsInput` (email and password, with the same rules) is used by every sign-in page.
- **One sign-in redirect rule:** `AppPageModel.RedirectAfterSignIn` decides where a user goes after signing in (safe return URL, admin, staff or manager, customer). Sign-in pages call it instead of repeating it.
- **One sign-out page for every role:** `/Logout` shows a confirmation ("Stay signed in" or "Sign out"), then signs out, clears the staff location cookie and shows a toast. The old `/Admin/Logout` address forwards to it, and every sign-out button now posts to `/Logout`.
- **Rate limits no longer block normal use.** The old limit was 5 POSTs per IP every 5 minutes for sign-in, sign-up, booking, cancel and checkout, so a retry after a failed payment, or several people behind one office address, were blocked. Now:
  - `auth` (sign-in and sign-up): 20 POSTs per minute per client address.
  - `checkout` (booking, orders, cancel, payment): 30 POSTs per minute per signed-in account, or per address for anonymous requests.
- **Behind a load balancer:** set `Proxy:TrustForwardedHeaders` to `true` only when the proxy overwrites `X-Forwarded-For` and `X-Forwarded-Proto`. Otherwise every visitor shares the proxy's address, and so one rate-limit bucket.
- **Several servers:** set `DataProtection:KeysPath` to a folder all servers share. Without it, a sign-in made on one server cannot be read by another (the cookie fails to decrypt).
- **Static files** (CSS, JavaScript, images) are cached in the browser for one hour.

Still open for very large traffic (not done here): distributed rate limiting (the counters are per server), a shared cache for restaurant pages, connection-pool sizing, and a database lock per restaurant for bookings. Each needs a load test against the real SQL Server.

## Header, customer links and favicon

- The site header is back in the shared layout, with links for the signed-in role (`_RoleNav.cshtml`). Staff, manager and admin links are as before.
- Customers see **Orders** (`/{slug}/Orders`), **Profile** (`/{slug}/Profile`) and **Sign out**. **My dashboard** links to `/Customer/Dashboard`.
- The restaurant for those links comes from the address. Visiting `/{slug}/...` remembers the restaurant in the `DineBook.Restaurant` cookie (30 days), so the header and "Edit profile" still work on pages without a slug. Not-found pages do not set it.
- Profile moved from `/Customer/Profile` to `/{slug}/Profile`. It needs a signed-in customer, like the orders page.
- Sign out is in the header for every signed-in user. Customers are sent back to their restaurant. Other roles go to `/Login` as before.
- `customer` and `profile` are reserved slugs, so a restaurant or location cannot take them. Existing restaurants with those slugs are not changed.
- A favicon (`wwwroot/favicon.svg` and `wwwroot/favicon.ico`) is linked from the shared layout, so it shows on every page.

## Restaurant dashboard by slug

Restaurants are reached only by their slug. The old restaurant list at `/` is gone.

- `/` is not found. Use `/{slug}`, for example `/spice-garden`.
- `/{slug}` is the restaurant dashboard, open to everyone. It shows:
  - the open locations, with a switcher (`/{slug}?location=ID`). The first open location is shown by default;
  - the menu of available dishes, grouped by category;
  - the booking form, for signed-in accounts only. Signed-out visitors see a "Sign in to book" button that returns them to the dashboard after sign-in.
- Booking (`POST /{slug}`) needs a signed-in account. A signed-out request is challenged and redirected to `/Login?ReturnUrl=/{slug}`.
- `/{slug}/Reservations/{code}` and `/{slug}/Checkout/{id}` open only under the slug of their own restaurant. Any other slug gives "not found".
- Sign-in and registration are under the restaurant's slug: `/{slug}/Login` and `/{slug}/Registration`. The restaurant comes from the address, so there is no restaurant select.
- `/Login` is for administrators only.
- A signed-in user who opens a sign-in page is sent on: customers to the restaurant, staff and managers to their dashboard, administrators to theirs.
- The customer's food orders are at `/{slug}/Orders` (only that restaurant's orders). The old `/Customer/Orders` page is removed.
- The site header (and its navigation and sign-out link) is removed from the shared layout.
- After payment, `/Payment/Result` links back to the booking.
- Reserved slugs now also include `staff` and `restaurants`, so a restaurant named "Staff" gets `staff-restaurant`.

Known gaps are listed in [README.md](../README.md) section 8.

## Restaurant locations

- A restaurant can have several locations (branches). Each location has a name, street, city, state, country, zip code and optional phone. The address is no longer on `Restaurant`.
- Tables belong to a location. Table labels are unique per location.
- Staff and managers belong to one restaurant (`ApplicationUser.RestaurantId`). Admins and customers do not.
- After sign-in, staff go to `/Staff`. They pick one of the restaurant's open locations in the switcher, and see that location's tables. The choice is stored in the `DineBook.Location` cookie and checked against the user's restaurant on every request.
- Admin: `/Admin/Restaurants/New` creates the restaurant and its first location. `/Admin/Restaurants/{id}` has a Locations section (add, close or reopen) and shows tables for the chosen location. The last open location cannot be closed.
- Admin: `/Admin/Users` asks for a restaurant when creating Staff or Manager accounts.
- Not yet location-aware: bookings, the menu and bills are per restaurant. A booking takes any free table across the restaurant's locations.

## Restaurant web addresses

- Each restaurant has a unique slug in `Restaurant.Slug`, created from the name by `RestaurantSlug.FromName` (see README section 2 for the rules).
- The database column is in `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql`. Existing databases need the column added by hand (see README section 4).

## Dish photos and order history

- `MenuItem.ImageUrl` and `OrderItem.ImageUrl`. A new order copies the photo, so past orders keep it when the menu changes.
- The seeder adds placeholder photos (picsum.photos) for sample dishes in Development.
- Dish photos are placeholders. There is no admin screen for photos yet.
- Not in this version: the separate "My bookings" and "Order history" pages described in earlier notes. A booking is reached from the dashboard or its code.

## Error handling

- `DomainException` becomes a toast and a redirect, so the user sees the rule that failed.
- Unhandled errors are logged once and shown on the error page (`/Error/{statusCode}` outside Development).
- Known gaps: on a failed registration or admin form, typed values are not kept.

## Customer booking changes (party size, special requests, 2-hour cutoff)

- Customers can now change the **party size** and **special requests** of a confirmed booking from the booking page ("Change your booking" card). Enter the phone number used for the booking, then save.
- When the party size changes, the booking moves to a free table in the same location that fits the new size. If none is free, the guest sees a friendly message to call the restaurant, and nothing changes.
- Changes and cancellations close **2 hours before the start time** (`ReservationRules.CustomerChangeCutoff`). Until then the page shows "You can change or cancel this booking until <time>". After it, the form and the cancel button are hidden and a note explains to call the restaurant. The domain rule is enforced on the server too, so the cutoff cannot be bypassed.
- The phone number check is the same as for cancelling: an unknown code and a wrong phone give the same message.
- Not changed: the time, date and table cannot be edited by the customer (cancel and book again). No email is sent for a change yet.
- Files: `Domain/Entities/Reservation.cs` (`ChangeDeadline`, `CanCustomerChange`, `CancelByCustomer`, `ChangeParty`, `ChangeSpecialRequests`), `Domain/Entities/ReservationRules.cs`, `Application/Services/ReservationService.cs` (`UpdateBookingAsync`, `CancelAsync` uses the cutoff), `Application/Services/Interface/IReservationService.cs`, `Web/Dtos/BookingChangeDto.cs` (new), `Web/Pages/Reservations/Details.cshtml(.cs)`.

## Friendlier customer wording

- Booking, changes, cancellation, pre-order and bill pages now use plain, warm sentences. Examples: "Choose a day", "Show available times", "Confirm booking", "Show my orders", "Save changes".
- Customer messages were reworded to say what happened and what to do next, for example "Sorry, no table is free at that time for your party size. Please try another time." and "We couldn't find a booking with that code and phone number. Please check them and try again."
- Sign-in, sign-out, registration, profile and checkout text was simplified in the same way. Staff-only pages keep their original wording.

## Staff, manager and admin review

- **Bug fixed:** after adding a user on the admin Users page, the list lost its search text and page number. The search and page now stay the same after a successful add and when the form shows an error.
- **Friendlier text:** empty-state messages now say what to do next (for example "No dishes yet. Add your first dish above." and "No tables yet. Add one so customers can book this location."). Error toasts start with "Please check ...". Bill-charge and location descriptions are clearer.
- Staff and manager pages keep their existing behaviour. Authorisation was re-checked: the Admin, Manager, Staff and Customer folders are protected by folder rules, and manager pages check for a missing restaurant before showing data.
- Not changed: the staff and manager lists are still not paged. Those lists are capped at the most recent rows.

## Security: attack detection, brute-force protection, duplicate-booking check, security log and risk scoring

**Run this first:** `DineBook.Infrastructure/Database/DB-Schema/security-events.sql` creates the `SecurityEvents` table. The app now needs it; it is the only schema change.

- **SQL injection and XSS detection (`ThreatDetector`, `SecurityMiddleware`):** the query string and small form posts are checked for common attack patterns. A match is logged and the request is refused with 400. Only the field name is logged, not the payload. The real protection is still parameterised EF Core queries and Razor's output encoding. The scan found no raw SQL and no `Html.Raw`.
- **Brute-force protection (`Login`, `SignInPolicy`):** (failed sign-ins now add 2 risk points, not 5, see the follow-up entry) 5 failed sign-ins for one account in 15 minutes pause that account. 20 failures from one address in 15 minutes pause that address. Each block is logged. The existing per-address rate limit still applies.
- **Duplicate bookings (`ReservationService.BookAsync`):** a guest cannot book a time that overlaps one of their own confirmed or seated bookings at this restaurant. The check runs inside the serializable transaction.
- **CSRF:** Razor Pages already validates antiforgery tokens on form posts. This release adds a strict `DineBook.Antiforgery` cookie with an `X-CSRF-TOKEN` header name, and logs rejected posts (400 responses). The payment webhook stays exempt.
- **Bot and scanner detection:** requests from known scanner tools (sqlmap, nikto, nmap and others) are refused. Requests to common probe paths (`/wp-admin`, `/.env`, `/.git` and similar) get 404 and are logged. Scripted clients are logged on form posts but not refused.
- **Security event log (`/Admin/Monitoring`, admin only):** 24-hour counts, the highest-risk addresses in the last hour, and a paged list of events with the address, request, account, detail and whether each was blocked.
- **Risk scoring (`RiskScoring`):** each event adds points to its address (SQL injection and XSS 40, scanner 30, honeypot 20, CSRF rejection 10, failed sign-in, lockout or scripted post 5). The score is the total over the last hour. Medium from 30, High from 60, Critical from 80. Requests from a Critical address are refused for as long as the score stays at 80 or more. The score is cached for 30 seconds per server.
- **Failure policy:** if the monitor itself fails, the error is logged and the request continues. Attacks may then get through to the normal defences.
- **Not included:** AI or machine-learning anomaly detection (this is rule-based), CAPTCHA challenges, an unblock button, log retention cleanup, alert emails, and enforcing the Content-Security-Policy (it is still report-only). The risk cache is per server, so a shared load balancer will apply limits slightly differently.
- **Note:** the older `DineBook.Database` project uses plural table names that don't match the EF mappings. The `DB-Schema` scripts are the ones the code uses.
- **Files:** Domain: `SecurityEvent.cs`, `SecurityEventKind.cs`, `Security/RiskScoring.cs`. Infrastructure: `SecurityEventConfiguration.cs`, `ApplicationDbContext.cs`, `DB-Schema/security-events.sql`. Application: `ISecurityService.cs`, `SecurityService.cs`, `ReservationService.cs`, DI registration. Web: `ClientInfo.cs`, `ThreatDetector.cs`, `SecurityMiddleware.cs`, `Startup.cs`, `Pages/Login.cshtml.cs`, `Pages/Admin/Monitoring/`, `_RoleNav.cshtml`.
- **Paging:** the staff and manager bookings and orders lists are now paged, with the current page kept across seat, complete, serve and cancel actions.

## Paged staff and manager lists

- Staff bookings and food orders, and the manager's bookings and food orders, now load one page at a time (20 rows by default, up to 100), with the page controls at the bottom.
- Seat, Complete, No-show, Mark served and Cancel return to the page the user was on. The page number is carried in hidden form fields, so the list no longer jumps back to page 1.
- Page models and views agree on the paged result types, so the pages build.
- Not paged: the menu and table lists. Those are small per restaurant.

## Security follow-up: unblock, lower sign-in weight, log clean-up

- **Unblock (`/Admin/Monitoring`):** each risky address has an Unblock button. It records an `AddressUnblocked` event with the administrator's name. From then on, that address's risk score and sign-in failures count only events after the unblock. Other addresses are not affected. The risk score is cached for up to 30 seconds per server, so a refusal can last that long after unblocking.
- **Sign-in failures weigh less:** each failed or locked sign-in now adds 2 risk points, not 5. Twenty failures from one address in an hour are now Medium, not Critical, so a shared Wi-Fi or mobile address is not refused because of mistyped passwords. The per-account lock (5 failures in 15 minutes) and the per-address sign-in pause (20 in 15 minutes) still apply.
- **Log retention:** `SecurityLogCleanupService` deletes security events older than 30 days, checked every six hours. It only runs in the web app and keeps retrying after an error.
- **Files:** `SecurityEventKind.cs`, `RiskScoring.cs`, `ISecurityService.cs`, `SecurityService.cs`, `Admin/Monitoring/Index.cshtml(.cs)`, `Infrastructure/SecurityLogCleanupService.cs` (new), `Startup.cs`.
- **Still not done, and why:**
  - CAPTCHA needs a provider account and keys.
  - Machine-learning anomaly detection needs labelled traffic data. Detection stays rule-based.
  - Enforcing the Content-Security-Policy needs a browser test of every page, because it could break scripts.
  - Alert emails need an administrator address and an email rule before they can be sent.

## Bot detection, request-rate monitoring and enforced Content-Security-Policy

- **Bot trap (honeypot):** a hidden field named `website_url` is on the sign-in, registration, profile, checkout, booking and booking-details forms. People never see or fill it. A form post with that field filled in is refused with 400, and logged as a honeypot event (20 risk points). Screen readers skip it (`aria-hidden`).
- **Request-rate monitoring:** an address that sends more than 180 requests in one minute is logged once for that minute as an automated client (5 risk points). It is logged, not refused. The limit is a fixed threshold. This is not machine learning.
- **Content-Security-Policy is enforced**, not report-only. The one inline script (admin Users page) moved to `wwwroot/js/create-user-modal.js`. Every external script host in the pages is allowed in the policy.
- **Not added, as requested:** CAPTCHA.
- **Not built:** machine-learning or anomaly detection (it needs labelled traffic data), and alert emails.
- **Check in a browser before release:** enforcing the policy could block something not covered by the test. Check checkout (the Cashfree payment SDK loads its own frames and requests), the booking slot picker, the admin Users popup, and sign-in.
- **Files:** `SecurityMiddleware.cs`, `ThreatDetector.cs`, `SecurityHeaders.cs`, `wwwroot/js/create-user-modal.js` (new), and the trap added to `_SignInForm`, `Registration`, `Profile`, `Checkout`, `Book` and `Details` views. `Admin/Users/Index.cshtml` now loads the script from a file.

## Removed the unused JWT packages

- Sign-in uses cookies, so the JWT packages were no longer used. Removed `System.IdentityModel.Tokens.Jwt` (DineBook.Application) and `Microsoft.AspNetCore.Authentication.JwtBearer` (DineBook.Web).
- No code used either package. Two comments that mentioned JWT were updated.
- Check with `dotnet build` after restoring packages.

## Confirmation popups instead of a page

- **Sign out:** every Sign out button (top bar, admin dashboard and admin home) opens a popup: "Logout", "Are you sure you want to logout?", with Cancel and Log out. The `/Logout` page remains as the fallback for direct links.
- **Cancel booking:** the booking page asks for the phone number in a confirmation popup, instead of a card on the page. The cancel rules are unchanged.
- Other confirmations were already popups (the admin add-user form and the location picker). The other forms on the page stay as they are.
- Files: `Pages/Shared/_LogoutModal.cshtml` (new), `_Layout.cshtml`, `_RoleNav.cshtml`, `Admin/Index.cshtml`, `Admin/Dashboard.cshtml`, `Reservations/Details.cshtml`, `wwwroot/css/site.css`.

## Web review: payment return address and old sign-out form

- **Bug fixed: payment return page.** Checkout sends Cashfree back to `/Payment/Result`, but the page lived in the `Payments` folder, so the return URL returned 404 after payment. The pages now declare `/Payment/Result` and `/Payment/Webhook`, matching the README and the webhook address. The "Check again" link uses the page's file path (`/Payments/Result`).
- **Bug fixed: old sign-out form.** A POST to `/Admin/Logout` redirected with GET, so sign-out never ran. It now uses `RedirectToPagePreserveMethod("/Logout")` (a 307 redirect, which keeps the POST), so the real sign-out runs.
- `/Admin/Logout` is marked `[AllowAnonymous]`, so the redirect works for any caller, including a session the admin folder rule would otherwise block. The real `/Logout` handles the sign-out.
- Checked by script: every `asp-page-handler` has a matching handler in its page model. Field bindings and `Model.` references were not re-checked in this pass.

## Architecture: Web no longer reads the database directly

- The web layer now reaches the database only through Application services. Pages and background jobs no longer take `ApplicationDbContext`.
- **Checkout:** the order lookup moved to `IPaymentService.GetOrderForCustomerAsync`. The rule that an order must belong to this restaurant and this customer is now in the service, not the page. The account pre-fill uses `ICustomerService.FindProfileAsync`.
- **Payment return page:** the booking links come from `IPaymentService.GetBookingLinksAsync`.
- **Security log clean-up:** the retention delete moved to `ISecurityService.DeleteEventsOlderThanAsync`. The background job now uses the service instead of the DbContext.
- **Naming fix:** `Services/WebAuthenticationService .cs` (a stray space before `.cs`) is renamed to `WebAuthenticationService.cs`.
- Still open: Application services still use `ApplicationDbContext` and EF Core types (13 files), and 33 `SaveChangesAsync` calls are not yet grouped into a unit of work. That is the next step (repositories and unit of work).
- Startup still uses the DbContext for database setup and seeding. That is the composition root, so it is expected.
- Not compiled here: no .NET SDK. Each changed file parses cleanly. Run `dotnet build` before use.

## Architecture (Option C, first slice): domain events, specifications

- **Domain events.** `Entity` can hold domain events (`AddDomainEvent`, `DomainEvents`, `ClearDomainEvents`). The events are not stored in the database. `IDomainEvent` has an `OccurredAt` time.
- **First event: `PaymentPaidEvent`.** `Payment.MarkAsPaid` raises it. The receipt email is no longer sent inside `PaymentService`. It is sent by `PaymentPaidEmailHandler`, after the payment is saved.
- **Dispatch after save.** `PaymentService.MarkPaidAsync` saves first, then calls `IDomainEventDispatcher`, then clears the events. A failing handler is logged and skipped, so a failed email cannot undo a payment. Event types are listed explicitly in the dispatcher (no reflection).
- **Specifications.** `ISpecification<T>` lives in the Domain layer. `PaymentByGatewayOrderIdSpecification` replaces the repeated gateway-id lambda in `PaymentService` (four places). `Matching()` applies a specification to an EF query in Infrastructure.
- Not done yet (remaining Option C work): repositories and a unit of work, moving EF out of the other Application services (13 files), specifications for the reservation and order queries, domain events for security logging and reservation changes, and the read model for the staff and manager lists.
- Not compiled. The project was not built, per your instruction. Syntax was checked by parsing only. Run `dotnet build` and fix any compile errors first.

- Booking tables (manager and staff) show the customer phone with its dial code only. The emoji flag was removed because Windows shows it as two letters.

- Sign-in errors (wrong email or password, too many attempts) and the "no access" notice now show as a toast at the top of the page, not as a red card in the form. The toast uses the same system as other messages. Files: `Pages/Login.cshtml.cs`, `Pages/Shared/_SignInForm.cshtml`, `Infrastructure/AppPageModel.cs` (new `ToastWarning`).

- The restaurant location button now sits in the top header, between the DineBook logo and the menu links. The large card with the restaurant name is removed; the name is a plain title above the tabs. The button opens the same change-location popup. Files: `Pages/Shared/_LocationPill.cshtml` (new), `Pages/Shared/_RestaurantHeader.cshtml`, `Pages/Shared/_Layout.cshtml` (`HeaderLocation` section), `Pages/Restaurants/Location.cshtml`, `Menu.cshtml`, `Book.cshtml`, `wwwroot/css/site.css` (`.header-location`).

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
- Services are registered in `AddDineBookApplication()`, the database in `AddApplicationDatabase()`; payments and email have their own extension methods, all called from `Startup.ConfigureServices`.
- Request pipeline order: error handling, forwarded headers (optional), security headers, `SecurityMiddleware`, HTTPS redirect, compression, static files, routing, authentication, authorization, rate limiter, Razor Pages.

## Design patterns used

| Pattern | Where |
|---------|-------|
| Layered architecture | Web -> Application -> Domain / Infrastructure |
| Page Model (Razor Pages), with shared base classes | `AppPageModel`, `ManagerPageModel` |
| Service interface + dependency injection | `Application/Services` and `Services/Interface` |
| Rich domain entities, aggregate roots, value objects | `Domain/Entities`, `Domain/ValueObjects` |
| Gateway (adapter) for external systems | `IPaymentGateway` / `CashfreeGateway`, `IEmailSender` |
| Domain events with dispatcher and subscriber | `PaymentPaidEvent`, `Application/Events` |
| Specification | `Domain/Specifications`, `SpecificationExtensions` |
| Options | `DiningOptions`, `SiteOptions`, `CashfreeOptions`, `EmailOptions` |
| Input DTOs, Post/Redirect/Get | `Web/Dtos`, page handlers |

## Bounded contexts

| Context      | Entities (DineBook.Domain/Entities)                    | Owns                                                              |
|--------------|--------------------------------------------------------|-------------------------------------------------------------------|
| Identity     | ApplicationUser (`Identity`)                           | Sign-in account, role (Customer, Staff, Manager, Admin), restaurant link, active flag |
| Organization | Restaurant, Location                                   | Restaurant slug, opening hours, charges (tax, access fee), locations and their open state |
| Dining       | Table, Reservation, ReservationRules                   | Tables per location, bookings and the rules that hold a table     |
| Menu         | MenuItem (with MenuCategory)                           | Dishes per **location**, price and availability                   |
| Ordering     | Orders, OrderItem                                      | Food orders for one booking (aggregate root with its lines)       |
| Payments     | Payment                                                | One Cashfree attempt to pay one food order, or one booking deposit |
| Security     | SecurityEvent, RiskScoring                             | Security log entries, risk weights and sign-in limits             |
| Email        | DineBook.Email                                         | Razor email templates, Brevo sender                               |
| Shared       | DineBook.Common, DineBook.Domain (Abstractions, Validation, ValueObjects) | Entity base, value objects (Money, Address), `DomainValidation<T>`, `DomainException` |

Entities follow one style: a constructor that checks its input with `DomainValidation<T>.Ensure(...)`, private setters,
and a virtual navigation property next to each foreign key. Child rows are added through their parent (for example
`restaurant.AddReservation`, `Orders.AddOrderItem`). Every entity except `SecurityEvent` implements `IAuditableEntity`; `ApplicationDbContext`
fills the audit fields on save. Entities never throw their own exceptions; they throw `DomainException` through the validation helper.

Layers, outside in: Web (Razor Pages) -> Application (services) -> Domain (rules) and Infrastructure (EF Core).
Domain has no framework or database references, except the security scoring, which is pure code.

## Aggregates and key rules

- **Reservation**: one booking, identified by an 8-character code. Statuses: Confirmed, Seated, Completed, Cancelled, NoShow.
  - Holds a table for `DurationMinutes`. Only Confirmed and Seated bookings block a table.
  - Belongs to one location through its table, so bookings are per location.
  - The customer can change the party size and special requests, and cancel, only while the booking is Confirmed and before
    `ChangeDeadline` (start time minus 2 hours, `ReservationRules.CustomerChangeCutoff`). Staff actions are not limited by it.
  - Changing the party size picks a free table in the same location that seats the new party (in a serializable transaction).
- **Orders** (root): all dishes ordered for one booking at one time.
  - At least one item, at most 30 different items, 1 to 20 units per item, each item at most once (duplicates are merged first),
    every item available and on the menu of the **location the booking is at** (`FoodOrderService` checks this, the domain checks the restaurant).
  - Name and price are copied into each OrderItem, so later menu edits do not change past orders.
  - Food can be ordered while the booking is Confirmed or Seated and before it ends.
- **Payment**: one Cashfree attempt to pay one food order (`OrderId` set) or one booking deposit (`OrderId` null, `ReservationId` set). A paid payment marks the order paid. Refunds are recorded on the payment (`RefundId`, `RefundedAmount`).
  - A deposit that is paid and not refunded is the booking's advance. Food orders use it through one rule, `PaymentService.AllocateAdvance`, which checkout, the bill and settlement all call.
- **MenuItem**: one dish on one location's menu, with availability and price. Each location has its own menu: `MenuCategory` and `MenuItem` carry `RestaurantId` and `LocationId`, and the same dish at two locations is two rows (so price and availability can differ). Category names are unique within a location. `Restaurant.AddMenuCategory(locationId, ...)` and `AddMenuItem(locationId, ...)` check the location belongs to the restaurant and that a dish's category is on the same location. Tax and access fee stay per restaurant.
- **SecurityEvent**: one security observation (kind, address, path, account, detail, whether it was blocked). Stored in `SecurityEvents`.

## Main flows

**Table booking** (`ReservationService.BookAsync`)
1. Check the rules: party size, notice period, advance window, opening hours, location open.
2. Inside a serializable transaction (SQL Server), load the overlapping blocking bookings of the restaurant.
3. Refuse if the guest already has an overlapping Confirmed or Seated booking at this restaurant.
4. Pick the best-fit table in the chosen location: the smallest active table that seats the party and is free for the whole slot.
5. Save, then send the confirmation email. A failed email is logged and does not undo the booking.

**Change or cancel a booking** (`ReservationService.UpdateBookingAsync`, `CancelAsync`)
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
2. `/Payment/Result` confirms the status with Cashfree. `/Payment/Webhook` checks the signature and is exempt from the antiforgery check.
3. **Amount check, both paths.** The webhook and the Result page each compare Cashfree's `order_amount` (and `order_currency` when reported) with the stored amount, in `PaymentService.IsExpectedAmount`. A mismatch is logged and the payment is never marked paid. A status response with no amount counts as a mismatch.
4. **Paid once.** `MarkPaidAsync` first claims the row with `UPDATE Payment SET Status = 'Paid' WHERE Id = @id AND Status NOT IN ('Paid','Refunded')`. Only the request that changes the row continues, so when the Result page and the webhook arrive together, one receipt email is sent. `Payment.MarkAsPaid` stays as the in-memory rule.
5. A paid payment marks the order paid and sends a receipt email. Refunds send a refund email.

**Booking lock** (`PaymentService.RunUnderReservationLockAsync`)
- Deposit creation, food checkout, settlement from the advance, and deposit refunds each run in a transaction that first updates the booking row (a no-op `UPDATE`), which holds a row lock until commit. Other payment decisions for the same booking wait.
- Deposit creation checks its idempotency key under the lock, and the key must belong to the same booking's deposit.
- A cancelled booking's deposit refund has three steps: under the lock, decide the amount and store the refund id; call Cashfree outside the lock; under the lock again, record the result once. Once a refund id is stored, `AdvanceAvailableAsync` stops counting that deposit, so checkout cannot spend money that is being refunded. If food was already paid or is being paid from the deposit, no refund is made.

**Staff work** (`StaffWorkService`, `ReservationService`, `FoodOrderService`)
- Staff choose a location (stored in a cookie that is checked against their restaurant on every request).
- Seat, complete and no-show change a booking's status. Serve and cancel change an order.
- Every action first checks that the booking or order is at that location, so a staff member cannot change another location's records.

## Startup and async

- `Program.cs` builds the host, awaits `Startup.SeedDataAsync` (first admin, Development sample data), then `await host.RunAsync()`. Nothing blocks on async code at startup.
- Every Razor Pages handler is `async Task` and takes a `CancellationToken`. A handler that only redirects returns `Task.FromResult`. Handler URLs are unchanged (`?handler=IsEmailAvailable` still maps to `OnGetIsEmailAvailableAsync`).
- `Microsoft.VisualStudio.Threading.Analyzers` is referenced by `DineBook.Web`. `.editorconfig` makes sync-over-async (VSTHRD002) and `async void` (VSTHRD100, VSTHRD101) build errors. A justified exception is suppressed in code with `#pragma warning disable` and a reason.
- Viewing a booking page never calls the gateway. A cancelled booking whose deposit refund is not done shows a Retry refund button (`OnPostRetryRefundAsync`), based on `IsDepositRefundDueAsync`, which reads only the database.

Related: [security.md](security.md) (sign-in, authorization), [database.md](database.md), [projectstructure.md](projectstructure.md).

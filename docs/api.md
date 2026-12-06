# DineBook - Endpoints

DineBook has **no REST API project** (`DineBook.API` is planned, not built). All endpoints are Razor Pages in `DineBook.Web`. Forms POST to the page address; `?handler=Name` selects `OnPostNameAsync`. Every form POST needs the antiforgery token, except the webhook.

Status key used below: **Implemented** unless marked **Broken** (referenced in code, no page exists) or **Redirect** (only forwards).

## Pages and addresses

Restaurants are reached by their **slug** (for example `spice-garden`). Each restaurant has one or more **locations**, and each location has its own tables.

| URL                                                                                                                                                                              | Who can open it                               | What it does                                                                                                                                                                                                                                                                                                      |
| -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `/`                                                                                                                                                                              | Everyone                                      | The DineBook **platform** entry point. A route mapped in `Startup.cs` with no page. It is not a restaurant or a restaurant list, and it always redirects to `/Admin/Login`.                                                                                                                                       |
| `/{slug}`                                                                                                                                                                        | Everyone                                      | **Redirect** to the restaurant's default location (or its first open location). Unknown or inactive restaurant: **404**, with the toast "We couldn't find a restaurant at this address." With no open location, shows a notice page.                                                                              |
| `/{slug}/{locationSlug}`                                                                                                                                                         | Everyone                                      | One location. Unknown restaurant: the restaurant 404 above. Restaurant found but the location is unknown or closed: **404** with the toast "We couldn't find that location at this restaurant." The same two answers apply to `/menu`, `/book` and `/login`.                                                      |
| `/{slug}/{locationSlug}/menu`                                                                                                                                                    | Everyone                                      | That location's menu, grouped by category. Each location has its own menu.                                                                                                                                                                                                                                        |
| `/{slug}/{locationSlug}/book`                                                                                                                                                    | Everyone to view; signed-in customers to book | Pick a day, a reservation type (Standard, Large party or Family party), the number of guests within that type's range (+/- buttons), and a time, then confirm. Changing the day or guests only marks the times as out of date until **Show times** is pressed. Signed-out visitors see a sign-in prompt.          |
| `/{slug}/{locationSlug}/Reservations/{code}`                                                                                                                                     | Signed-in customer who owns the booking       | Booking details, change party size or special requests, cancel, pre-order food, pay. No phone number is asked again.                                                                                                                                                                                              |
| `/{slug}/{locationSlug}/Reservations/{code}/Deposit`                                                                                                                             | Signed-in customer of that restaurant         | Pays the booking deposit that secures the table. The amount comes from the server.                                                                                                                                                                                                                                |
| `/{slug}/{locationSlug}/Checkout/{id}`                                                                                                                                           | Signed-in customer who owns the booking       | Pays one food order through Cashfree. `{id}` is the order's public GUID. Another account's order gives "not found".                                                                                                                                                                                               |
| `/{slug}/{locationSlug}/Login`                                                                                                                                                   | Everyone                                      | Sign-in for customers, staff and managers of that restaurant, from one of its locations (for example `/spice-garden/main/login`). A customer lands back on that location.                                                                                                                                         |
| `/{slug}/Login`                                                                                                                                                                  | Everyone                                      | **Broken.** No page serves this address (`Restaurants/Login` was deleted in commit `8c7a349`). `SignInRedirect`, `_Layout`, `_RoleNav`, `Registration`, `Bookings`, `Profile` and `OrderDetails` still point at it. See the discrepancy list in [changelog.md](changelog.md). Use `/{slug}/{locationSlug}/login`. |
| `/{slug}/Registration`                                                                                                                                                           | Everyone                                      | Create a customer account at that restaurant.                                                                                                                                                                                                                                                                     |
| `/{slug}/Profile`                                                                                                                                                                | Signed-in customer                            | Edit name and phone.                                                                                                                                                                                                                                                                                              |
| `/{slug}/Orders`                                                                                                                                                                 | Everyone                                      | **Redirect** to `/Customer/Reservations`.                                                                                                                                                                                                                                                                         |
| `/customer`                                                                                                                                                                      | Signed-in customer                            | **Redirect** to `/Customer/Reservations`.                                                                                                                                                                                                                                                                         |
| `/Customer/Reservations`, `/Customer/Payments`                                                                                                                                   | Signed-in customer (`CustomerOnly`)           | The customer's bookings (with cancel and settle-from-advance) and payments.                                                                                                                                                                                                                                       |
| `/admin/login`                                                                                                                                                                   | Administrators                                | Sign-in for administrators only. Administrators cannot sign in at a restaurant address, and customers, staff and managers cannot sign in here.                                                                                                                                                                    |
| `/Logout`                                                                                                                                                                        | Signed-in users                               | Sign-out. Every Sign out button opens a confirmation popup ("Are you sure you want to logout?"). This page is the fallback. `/Admin/Logout` forwards here.                                                                                                                                                        |
| `/Staff`, `/Staff/Dashboard`, `/Staff/Reservations`, `/Staff/Orders`                                                                                                             | Staff and managers (`StaffArea`)              | Choose a location; seat, complete or mark no-show bookings; serve or cancel food orders.                                                                                                                                                                                                                          |
| `/Manager/Dashboard`, `/Manager/Reservations`, `/Manager/Orders`, `/Manager/Menu`, `/Manager/Tables`, `/Manager/Locations`, `/Manager/Restaurant`, `/Manager/Restaurant/Charges` | Managers (`ManagerOnly`)                      | Dashboard, bookings, orders, menu, tables, locations, restaurant details, and tax and access-fee rates.                                                                                                                                                                                                           |
| `/Admin`, `/Admin/Dashboard`, `/Admin/Restaurants`, `/Admin/Restaurants/New`, `/Admin/Restaurants/Manage/{id}`                                                                   | Administrators (`AdminOnly`)                  | Restaurants, locations, tables, menu and bill charges. `Manage` takes `?locationId=` to pick the location tab. The route is `.../Manage/{id}` (the page template `{id:long}` sits under the `Manage` page name), not `/Admin/Restaurants/{id}`.                                                                   |
| `/Admin/Users`, `/Admin/Payments`, `/Admin/Monitoring`                                                                                                                           | Administrators                                | Users (paged), payments (paged) with a **Refund** button on paid payments, and the security log with risky addresses.                                                                                                                                                                                             |
| `/Admin/Performance`                                                                                                                                                             | Administrators                                | Real user monitoring dashboard: Core Web Vitals, page and API timings, script errors, with date, route and metric filters. Files: `Pages/Admin/Performance/Index.cshtml`.                                                                                                                                         |
| `/Telemetry/Collect`                                                                                                                                                             | Anonymous (JSON POST only)                    | Receives browser performance batches from `wwwroot/js/rum.js`. See the Telemetry endpoint section. Files: `Pages/Telemetry/Collect.cshtml`.                                                                                                                                                                       |
| `/Payment/Result`, `/Payment/Webhook`                                                                                                                                            | Cashfree (anonymous)                          | Payment return (redirect only, no page), and the server-to-server webhook. Files: `Pages/Payments/Result.cshtml` (route only), `Webhook.cshtml` (explicit routes `/Payment/...`, folder name is `Payments`).                                                                                                      |

Lists in the staff, manager and admin areas are paged (20 rows by default).

Slug rules (`RestaurantSlug`): lowercase letters, digits and single hyphens, at most 60 characters.
A name gives its slug (`Spice Garden` becomes `spice-garden`). A second similar name gets `-2`, `-3`, and so on.
Names that collide with a page word (`admin`, `login`, `staff`, `restaurants`, `bookings`, ...) get `-restaurant`.

Also: `/{slug}/Bookings` (customer's bookings at that restaurant, with cancel; customers of that restaurant only), `/{slug}/Orders/{id}` (one order by GUID; the signed-in owner only, otherwise 404), `/Error/{statusCode}`.

Folder policies are set in `Startup.ConfigureServices`; `/{slug}/...` pages carry no folder policy and check the user inside the page (see [security.md](security.md)).

## JSON endpoints

| Request                                                                  | Access    | Response                                                                                               |
| ------------------------------------------------------------------------ | --------- | ------------------------------------------------------------------------------------------------------ |
| `GET /{slug}/Registration?handler=IsEmailAvailable&email=a@b.com`        | Anonymous | `{"available": true}`                                                                                  |
| `GET /Admin/Users?handler=IsEmailAvailable&email=a@b.com&restaurantId=1` | Admin     | `{"available": true}`                                                                                  |
| `GET /Admin/Users?handler=Search&term=ra&page=1&pageSize=10`             | Admin     | `{"items":[{"id":1,"name":"..","email":"..","role":"Staff"}],"page":1,"totalPages":1,"hasNext":false}` |

Search needs at least 2 characters; `pageSize` is limited to 1-20.

## Payment endpoints

### `GET /Payment/Result?order_id={gatewayOrderId}`

Cashfree return. Confirms the status with Cashfree, then redirects and shows no page. A paid payment goes to the booking (deposit) or My dining (food order). A payment that is not paid ends the Cashfree order, marks the payment failed, and releases an unpaid deposit's booking; the customer then goes back to the booking page (deposit) or My dining (food order). Missing or unknown id: 404.

### `POST /Payment/Webhook`

Headers: `x-webhook-timestamp`, `x-webhook-signature` = base64(HMAC-SHA256(timestamp + raw body, secret key)). Body: Cashfree JSON, at most 64 KB.

The signature is checked, but there is **no timestamp freshness (replay) window**: an old signed request is accepted again. The paid-once claim and the amount check make a replay harmless for money.

| Status | Meaning                                                                                                                                                                                        |
| ------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 200    | Signature valid. Also returned, without changing anything, for an event type other than `PAYMENT_SUCCESS_WEBHOOK`, an unknown `order_id`, and an amount that does not match the stored payment |
| 400    | Signed but malformed body                                                                                                                                                                      |
| 401    | Signature does not match                                                                                                                                                                       |
| 413    | Body too large                                                                                                                                                                                 |

Example (shape only): `{"type":"PAYMENT_SUCCESS_WEBHOOK","data":{"order":{"order_id":"...","order_amount":600.00}}}`

## POST handlers

| Page                                                                                                                  | Handlers                                                                                          |
| --------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| `/{slug}/{locationSlug}/book`                                                                                         | default (create booking: `Input.Date`, `Input.Guests`, `Input.StartsAt`, `Input.SpecialRequests`) |
| `.../Reservations/{code}`                                                                                             | `Update`, `Cancel`, `Order` (fields `qty_{menuItemId}`), `PayOrder` (`orderId`), `RetryRefund`    |
| `.../Reservations/{code}/Deposit`, `.../Checkout/{id}`                                                                | default (`Input.IdempotencyKey`)                                                                  |
| `/{slug}/Bookings`                                                                                                    | `Cancel` (`code`)                                                                                 |
| `/Customer/Reservations`                                                                                              | `Cancel` (`code`), `SettleAdvance` (`orderId`)                                                    |
| `/admin/login`, `/{slug}/{locationSlug}/login`, `/{slug}/Registration`, `/{slug}/Profile`, `/Logout`, `/Admin/Logout` | default                                                                                           |
| `/Staff`, `/Staff/Dashboard`                                                                                          | `Switch`                                                                                          |
| `/Staff/Reservations`, `/Manager/Reservations`                                                                        | `Seat`, `Complete`, `NoShow`; manager only: `ConfirmParty`, `DeclineParty`                        |
| `/Staff/Orders`, `/Manager/Orders`                                                                                    | `Serve`, `Cancel`                                                                                 |
| `/Manager/Menu`                                                                                                       | `Add`, `Update`, `Availability`, `Remove`                                                         |
| `/Manager/Tables`                                                                                                     | `Add`, `Rename`, `Capacity`, `Private`, `Settings`, `Remove`                                      |
| `/Manager/Locations`                                                                                                  | `Add`, `Default`, `Slug`, `Toggle`                                                                |
| `/Manager/Restaurant`, `/Manager/Restaurant/Charges`, `/Admin/Restaurants/New`                                        | default                                                                                           |
| `/Admin/Restaurants/Manage/{id}`                                                                                      | `AddLocation`, `SetLocationActive`, `AddTable`, `AddItem`, `ToggleItem`, `Charges`                |
| `/Admin/Users`                                                                                                        | `Create`                                                                                          |
| `/Admin/Payments`                                                                                                     | `Refund` (`gatewayOrderId`)                                                                       |
| `/Admin/Monitoring`                                                                                                   | `Unblock` (`ipAddress`)                                                                           |

## Telemetry endpoint

`POST /Telemetry/Collect` takes one JSON batch from the browser (`Content-Type: application/json`). It is sent with `navigator.sendBeacon`, or with `fetch` as a fallback. The response is `204 No Content` when the batch is well formed, even if the database write fails (the failure is logged by exception type only).

| Field                                                                | Type            | Rule                                                                                                                                                                    |
| -------------------------------------------------------------------- | --------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `page`                                                               | object or null  | One per page view, sent when the page is first hidden or closed                                                                                                         |
| `page.route`                                                         | string          | Page route, for example `/Restaurants/Index`. Letters, digits, `/`, `.`, `_`, `-`; up to 200 characters                                                                 |
| `page.device`                                                        | string          | `mobile` or `desktop`; anything else is stored as `other`                                                                                                               |
| `page.navigation`                                                    | string          | `navigate`, `reload`, `back_forward`, `prerender`; anything else is `other`                                                                                             |
| `page.lcp`, `page.inp`, `page.fcp`, `page.ttfb`, `page.navigationMs` | number or null  | Milliseconds, 0 to 120000. Out of range or not finite: dropped (stored as null)                                                                                         |
| `page.cls`                                                           | number or null  | Score, 0 to 10                                                                                                                                                          |
| `api`                                                                | array, up to 25 | `endpoint` (path, ids masked), `handler` (letters, digits, `_`, up to 60), `method` (`GET` or `POST`), `status` (0 to 599; 0 = no response), `durationMs` (0 to 120000) |
| `errors`                                                             | array, up to 10 | `route`, `message` (up to 300 characters after cleaning), `source` (file name only)                                                                                     |

Other fields are ignored. Invalid values are dropped one at a time; the rest of the batch is kept.

| Case                                                   | Status |
| ------------------------------------------------------ | ------ |
| Monitoring disabled (`Monitoring:Enabled` false)       | 404    |
| Content type is not JSON, or `Origin` is not this site | 403    |
| Body larger than 16 KB                                 | 413    |
| Body is not valid JSON or is `null`                    | 400    |
| Rate limit exceeded (`telemetry` policy)               | 429    |
| Accepted (stored, or storage failed and was logged)    | 204    |

Errors on this endpoint are ProblemDetails (`application/problem+json`) with a `traceId`: 400, 403, 404 and 413 as in the table above. `GET /Telemetry/Collect` returns 404. No antiforgery token is used: the beacon cannot send one. The checks above (JSON only, same-site `Origin`, size cap, field checks, rate limit) take its place. See [security.md](security.md).

## Request fields

| Form (class)                                | Fields and rules                                                                                                                                         |
| ------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Sign-in                                     | `Input.Email` (required, email, 254), `Input.Password` (required, 128)                                                                                   |
| Registration (`CustomerRegistrationDto`)    | FirstName, LastName (required, 100), Email (254), CountryCode, Phone (4-20 digits/spaces, optional `+`), Password (12-128), ConfirmPassword (must match) |
| Profile (`CustomerProfileDto`)              | FirstName, LastName, CountryCode, Phone                                                                                                                  |
| Booking (`BookingDto`)                      | Date, Guests (1-40), StartsAt (required), SpecialRequests (200)                                                                                          |
| Booking change (`BookingChangeDto`)         | Guests (at least 1; the location's online limit applies), SpecialRequests (200)                                                                          |
| New restaurant (`RestaurantCreateDto`)      | Name, LocationName, City, State, Country (100), Street (200), ZipCode (20), OpensAt, ClosesAt                                                            |
| New location (`NewLocationDto`)             | Name, City, State, Country (100), Street (200), ZipCode (20), Phone? (15)                                                                                |
| Restaurant details (`RestaurantDetailsDto`) | Phone (required, 15), Description? (500)                                                                                                                 |
| Charges (`RestaurantChargesDto`)            | TaxPercent (0-100), SystemAccessFee (0-10000); domain allows 0-28 and 0-500                                                                              |
| New table (`NewTableDto`)                   | TableLabel (20), TableCapacity (at least 1; the location's table sizes or private range apply)                                                           |
| New menu item (`NewMenuItemDto`)            | ItemName (100), ItemDescription? (300), ItemCategory? (50), ItemPrice (0.01-100000)                                                                      |
| New user (`StaffUserCreateDto`)             | FirstName, LastName, Email, Password (12-128), Role, RestaurantId (for Staff, Manager)                                                                   |

Guest limits are per location (`LocationSetting`, saved on `/Manager/Tables`). Up to `MaxGuestsPerBooking` book straight away; larger parties up to `MaxPartyGuests` need manager confirmation. The booking pages and the server refuse anything outside the location's limits.

Handler parameters without a class:

| Handlers                                   | Parameters                                                                                                                                                                                                                                                                                                                                                      |
| ------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Reservations `Seat`, `Complete`, `NoShow`  | `reservationId`                                                                                                                                                                                                                                                                                                                                                 |
| Staff and manager orders `Serve`, `Cancel` | `orderId`                                                                                                                                                                                                                                                                                                                                                       |
| `/Manager/Menu`                            | `locationId` always; `Add`: name, description, category, price; `Update`: menuItemId, name, description, price, imageUrl; `Availability`: menuItemId, available; `Remove`: menuItemId                                                                                                                                                                           |
| `/Manager/Tables`                          | `Add`: locationId, label, capacity, privateDining; `Rename`: tableId, label; `Capacity`: tableId, capacity; `Private`: tableId, isPrivateDining; `Settings`: locationId, maxGuestsPerBooking, familyPartyMinGuests, maxPartyGuests, privateDiningMinSeats, privateDiningMaxSeats, maxCombinedTables, sizes (for example `1, 2, 4, 6, 8, 10`); `Remove`: tableId |
| `/Manager/Locations`                       | `Toggle`: locationId, active; `Default`: locationId; `Slug`: locationId, slug                                                                                                                                                                                                                                                                                   |
| `/Admin/Restaurants/Manage/{id}`           | `SetLocationActive`: targetLocationId, active; `ToggleItem`: itemId, available                                                                                                                                                                                                                                                                                  |

## Responses and errors

**Error responses for JSON requests** (`Accept: application/json`) use ProblemDetails (RFC 9457). Every one carries a `traceId`, which is the request's trace identifier. Quote it when reporting a problem; it appears in the server log.

| Exception                                                  | Status | `title` and `detail`                                              |
| ---------------------------------------------------------- | ------ | ----------------------------------------------------------------- |
| `DomainException` (a business rule refused the request)    | 422    | "The request was refused", with the rule's message                |
| `DbUpdateConcurrencyException` (the row changed meanwhile) | 409    | "The data was changed by someone else"                            |
| Anything else                                              | 500    | "An unexpected error occurred". No exception text, no stack trace |

Pages (`Accept` is HTML) keep the error page: `/Error/500` for an unhandled exception, and the status-code pages for 404 and the others. The error page shows no exception details.

**Validation errors.** Razor Pages show validation messages next to the fields (`ModelState`) and return the same page with the typed values. The JSON handlers (`IsEmailAvailable`, `Search`) keep their 200 responses, because the scripts in `wwwroot/js` depend on them; they do not return ValidationProblemDetails.

| Case                                                                          | Result                                                  |
| ----------------------------------------------------------------------------- | ------------------------------------------------------- |
| Success                                                                       | Redirect with a toast                                   |
| Invalid input or business rule                                                | Page again with errors, or redirect with an error toast |
| Business rule refused on a form post (any page that does not catch it itself) | Redirect to the same page with an error toast           |
| Unhandled error on a JSON request                                             | 500 ProblemDetails (see below)                          |
| Unhandled error on a page                                                     | Error page (`/Error/500`)                               |
| Unknown record or another account's record                                    | 404                                                     |
| Filled honeypot, injection pattern                                            | 400                                                     |
| Scanner tool, critical-risk address                                           | 403                                                     |
| Probe of an unused path                                                       | 404                                                     |
| Rate limit exceeded                                                           | 429                                                     |

## Limits and paging

- Rate limits (POST only, 429, fixed one-minute window), set with `[EnableRateLimiting]`:
  - `auth`, 20/min per address: `/admin/login`, `/{slug}/{locationSlug}/login`, `/{slug}/Registration`.
  - `checkout`, 30/min per signed-in user (per address when signed out): `/{slug}/{locationSlug}/book`, `.../Reservations/{code}`, `.../Reservations/{code}/Deposit`, `.../Checkout/{id}`, `/Customer/Reservations`.
  - `telemetry`, 300/min per address: `/Telemetry/Collect`.
  - Not limited: `/{slug}/Bookings` cancel, `/{slug}/Profile`, `/Payment/Webhook`, staff, manager and admin pages.
- Lists use `?Page=` (from 1) and `?PageSize=` (1-100, default 20).

## Outgoing: Cashfree

`CashfreeGateway` creates orders, reads status and payments, and creates and reads refunds, with headers `x-client-id`, `x-client-secret`, `x-api-version` (default `2023-08-01`). Currency is INR. Base address: `https://sandbox.cashfree.com/pg`, or `https://api.cashfree.com/pg` when `Cashfree:Environment` is `production`. Each call times out after 20 seconds. The app does not start unless `Cashfree:AppId` and `Cashfree:SecretKey` are set.

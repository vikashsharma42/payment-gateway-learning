# DineBook - Endpoints

DineBook has **no REST API project** yet (one is planned for the future). All endpoints are Razor Pages in `DineBook.Web`. Forms POST to the page address; `?handler=Name` selects `OnPostNameAsync`. Every form POST needs the antiforgery token, except the webhook.

## Pages and addresses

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
| `/{slug}/Orders` | Everyone | Old address. Redirects to `/Customer/Reservations`. |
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

Also: `/{slug}/Bookings` (customer's bookings at that restaurant), `/{slug}/Orders/{id}` (one order, by GUID), `/Error/{statusCode}`.

## JSON endpoints

| Request | Access | Response |
|---------|--------|----------|
| `GET /{slug}/Registration?handler=IsEmailAvailable&email=a@b.com` | Anonymous | `{"available": true}` |
| `GET /Admin/Users?handler=IsEmailAvailable&email=a@b.com&restaurantId=1` | Admin | `{"available": true}` |
| `GET /Admin/Users?handler=Search&term=ra&page=1&pageSize=10` | Admin | `{"items":[{"id":1,"name":"..","email":"..","role":"Staff"}],"page":1,"totalPages":1,"hasNext":false}` |

Search needs at least 2 characters; `pageSize` is limited to 1-20.

## Payment endpoints

### `GET /Payment/Result?order_id={gatewayOrderId}`
Cashfree return page. Confirms the status with Cashfree. Missing or unknown id: 404.

### `POST /Payment/Webhook`
Headers: `x-webhook-timestamp`, `x-webhook-signature` = base64(HMAC-SHA256(timestamp + raw body, secret key)). Body: Cashfree JSON, at most 64 KB.

| Status | Meaning |
|--------|---------|
| 200 | Accepted |
| 400 | Signed but malformed body |
| 401 | Signature does not match |
| 413 | Body too large |

## POST handlers

| Page | Handlers |
|------|----------|
| `/{slug}/{locationSlug}/book` | default (create booking: `Input.Date`, `Input.Guests`, `Input.StartsAt`, `Input.SpecialRequests`) |
| `.../Reservations/{code}` | `Update`, `Cancel`, `Order` (fields `qty_{menuItemId}`), `PayOrder` (`orderId`), `RetryRefund` |
| `.../Reservations/{code}/Deposit`, `.../Checkout/{id}` | default (`Input.IdempotencyKey`) |
| `/{slug}/Bookings` | `Cancel` (`code`) |
| `/Customer/Reservations` | `Cancel` (`code`), `SettleAdvance` (`orderId`) |
| Login pages, `/{slug}/Registration`, `/{slug}/Profile`, `/Logout` | default |
| `/Staff`, `/Staff/Dashboard` | `Switch` |
| `/Staff/Reservations`, `/Manager/Reservations` | `Seat`, `Complete`, `NoShow` |
| `/Staff/Orders`, `/Manager/Orders` | `Serve`, `Cancel` |
| `/Manager/Menu` | `Add`, `Update`, `Availability`, `Remove` |
| `/Manager/Tables` | `Add`, `Rename`, `Capacity`, `Remove` |
| `/Manager/Locations` | `Add`, `Default`, `Slug`, `Toggle` |
| `/Manager/Restaurant`, `/Manager/Restaurant/Charges`, `/Admin/Restaurants/New` | default |
| `/Admin/Restaurants/{id}` | `AddLocation`, `SetLocationActive`, `AddTable`, `AddItem`, `ToggleItem`, `Charges` |
| `/Admin/Users` | `Create` |
| `/Admin/Payments` | `Refund` (`gatewayOrderId`) |
| `/Admin/Monitoring` | `Unblock` (`ipAddress`) |

## Request fields

| Form (class) | Fields and rules |
|--------------|------------------|
| Sign-in | `Input.Email` (required, email, 254), `Input.Password` (required, 128) |
| Registration (`CustomerRegistrationDto`) | FirstName, LastName (required, 100), Email (254), CountryCode, Phone (4-20 digits/spaces, optional `+`), Password (12-128), ConfirmPassword (must match) |
| Profile (`CustomerProfileDto`) | FirstName, LastName, CountryCode, Phone |
| Booking (`BookingDto`) | Date, Guests (1-10), StartsAt (required), SpecialRequests (200) |
| Booking change (`BookingChangeDto`) | Guests (1-10), SpecialRequests (200) |
| New restaurant (`RestaurantCreateDto`) | Name, LocationName, City, State, Country (100), Street (200), ZipCode (20), OpensAt, ClosesAt |
| New location (`NewLocationDto`) | Name, City, State, Country (100), Street (200), ZipCode (20), Phone? (15) |
| Restaurant details (`RestaurantDetailsDto`) | Phone (required, 15), Description? (500) |
| Charges (`RestaurantChargesDto`) | TaxPercent (0-100), SystemAccessFee (0-10000); domain allows 0-28 and 0-500 |
| New table (`NewTableDto`) | TableLabel (20), TableCapacity (1-20) |
| New menu item (`NewMenuItemDto`) | ItemName (100), ItemDescription? (300), ItemCategory? (50), ItemPrice (0.01-100000) |
| New user (`StaffUserCreateDto`) | FirstName, LastName, Email, Password (12-128), Role, RestaurantId (for Staff, Manager) |

Guest limit: `Dining:MaxGuestsPerBooking` accepts 1-50, but both booking forms are fixed at 1-10.

Handler parameters without a class:

| Handlers | Parameters |
|----------|------------|
| Reservations `Seat`, `Complete`, `NoShow` | `reservationId` |
| Staff and manager orders `Serve`, `Cancel` | `orderId` |
| `/Manager/Menu` | `locationId` always; `Add`: name, description, category, price; `Update`: menuItemId, name, description, price, imageUrl; `Availability`: menuItemId, available; `Remove`: menuItemId |
| `/Manager/Tables` | `Add`: locationId, label, capacity; `Rename`: tableId, label; `Capacity`: tableId, capacity; `Remove`: tableId |
| `/Manager/Locations` | `Toggle`: locationId, active; `Default`: locationId; `Slug`: locationId, slug |
| `/Admin/Restaurants/{id}` | `SetLocationActive`: targetLocationId, active; `ToggleItem`: itemId, available |

## Responses and errors

| Case | Result |
|------|--------|
| Success | Redirect with a toast |
| Invalid input or business rule | Page again with errors, or redirect with an error toast |
| Unknown record or another account's record | 404 |
| Filled honeypot, injection pattern | 400 |
| Scanner tool, critical-risk address | 403 |
| Probe of an unused path | 404 |
| Rate limit exceeded | 429 |

## Limits and paging

- Rate limits (POST only, 429): `auth` 20/min per address on sign-in and registration; `checkout` 30/min per user on booking and payment pages.
- Lists use `?Page=` (from 1) and `?PageSize=` (1-100, default 20).

## Outgoing: Cashfree

`CashfreeGateway` creates orders, reads status and payments, and creates and reads refunds, with headers `x-client-id`, `x-client-secret`, `x-api-version`. Currency is INR.

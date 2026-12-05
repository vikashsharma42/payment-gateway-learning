# DineBook - Security

## Authentication, forms and data protection

**Sign-in and sessions**
- Cookie authentication (`DineBook.Auth`), 7-day expiry with sliding renewal. Sign-in addresses: `/{restaurantSlug}/{locationSlug}/login` for customers, staff and managers, and `/admin/login` for administrators. There is no shared `/login`. A visitor without a session is sent by `SignInRedirect`: `/Admin/...` goes to `/admin/login`; any other page goes to `/{slug}/login` for the signed-in account's restaurant, otherwise the restaurant last opened (`DineBook.Restaurant` cookie), otherwise `/` (which explains how to open a restaurant's address). **Known defect:** no page serves `/{slug}/login` (the forwarder `Restaurants/Login` was deleted), so this redirect, and the "Sign in" links that use `asp-page="/Restaurants/Login"`, do not reach a sign-in page. Customers, staff and managers can still sign in at `/{slug}/{locationSlug}/login`. Not verified at runtime (no .NET SDK in the audit). Accounts belong to a restaurant, not a location, so the location in the address only decides where the customer lands afterwards.
- `DineBook.Auth` is SameSite=Lax, because Cashfree returns the customer with a cross-site navigation and browsers drop Strict cookies on it. The production cookie policy (`UseCookiePolicy`) has a **Lax** minimum so it does not raise this cookie to Strict. The antiforgery, staff and restaurant cookies set Strict themselves and stay Strict.
- Passwords are stored as hashes. Failed sign-ins give the same message for an unknown email and a wrong password.
- Brute-force protection (`SignInPolicy`): 5 failed sign-ins for one account in 15 minutes pauses that account; 20 failures from one address in 15 minutes pauses sign-in from that address. Each pause is logged.
- Each login POST is also rate limited per address (`auth` policy: 20 per minute).
- An admin can unblock an address. Its risk and sign-in counting then starts again from that moment.

**Forms and requests**
- Antiforgery cookie `DineBook.Antiforgery`; the header name is `X-CSRF-TOKEN`. A POST answered with 400 (missing or expired token) is logged as `CsrfRejected`. Only `/Payment/Webhook` has `[IgnoreAntiforgeryToken]`.
- Other cookies (all HttpOnly, Secure, SameSite=Strict, 30 days): `DineBook.Location` (the staff member's chosen location, re-checked against their restaurant on every request) and `DineBook.Restaurant` (the last restaurant opened, used by `SignInRedirect`).
- Rate limit `checkout` on POSTs of the booking, booking-details, deposit, checkout and `/Customer/Reservations` pages: 30 per minute per signed-in user, or per address when signed out. The full page list is in [api.md](api.md) (Limits). `/{slug}/Bookings` cancel and `/{slug}/Profile` are not rate limited.
- Honeypot: a hidden field `website_url` on the admin and location sign-in, registration, profile, checkout, deposit, booking and booking-details forms. `SecurityMiddleware` refuses any POST (400) in which that field is filled in, whatever the page.
- Security middleware runs first on every request:
  - refuses addresses at Critical risk (403);
  - refuses known scanner tools (403);
  - answers probes of paths this site does not use, such as `/wp-admin` and `/.env`, with 404;
  - refuses SQL injection and script-injection patterns in the query string and small form posts (400). Only field names are logged, not the payload;
  - logs scripted clients and any address above 180 requests in one minute. These are logged, not refused.
- Razor encodes output and the data layer uses parameters. The code has no raw SQL and no `Html.Raw`.

**Risk scoring** (`RiskScoring`)
- Points per event: SQL injection 40, script injection 40, scanner 30, honeypot 20, CSRF rejection 10, failed or locked sign-in 2, scripted client or high request rate 5.
- The score is the total for one address over the last hour. Medium from 30, High from 60, Critical from 80. Critical addresses are refused.
- Scores are cached for 30 seconds per server.

**Headers and hosting**
- Security headers on every response: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), microphone=(), geolocation=()`, `Cross-Origin-Opener-Policy: same-origin`. HSTS and the cookie policy (Lax minimum, HttpOnly, Secure) are production only.
- Content-Security-Policy is enforced (also in Development, which only adds local `localhost` connections). Scripts come only from the site itself and `https://sdk.cashfree.com` (Bootstrap is served from `wwwroot/lib`). Inline styles are allowed. Images: self, any `https:` and `data:`. `connect-src` and `frame-src` allow `*.cashfree.com`; `form-action` allows self and `*.cashfree.com`; `frame-ancestors` is none.
- Data Protection keys go to `DataProtection:KeysPath` when set, so cookies work across servers. When it is not set, keys are not saved to a shared folder.
- Forwarded client addresses are used only when `Proxy:TrustForwardedHeaders` is `true`.

**Duplicates and money**
- Serializable transactions protect the table check and the duplicate-booking check.
- The payment webhook checks its signature (HMAC-SHA256, fixed-time comparison) and the paid amount. Duplicate Cashfree notifications are safe (see "Paid once"). There is **no timestamp window**, so a captured signed request can be replayed; the amount check and the paid-once claim limit the effect to nothing.
- Payment decisions for one booking are serialized by the booking lock (see "Booking lock").

**Logs and retention**
- `SecurityEvents` keeps 30 days. A background job deletes older events every six hours.
- Emails never log the recipient address. Email errors are logged with the subject only.

## Authorization and permissions

- Manager pages take the restaurant from the signed-in account. The staff location is checked on every request.
- `AdminAccountSeeder` creates the first admin when none exists and never changes an existing one. It does nothing (only a log warning) when `Admin:Email` or `Admin:Password` is blank, or when `Admin:Email` already belongs to a non-admin account.
- Admin refunds store the refund id first, so a retry is safe. The order status is not changed.

| Area | Who | Enforced by |
|------|-----|-------------|
| `/Admin/...` (except login, logout) | Admin | Folder policy `AdminOnly` |
| `/Manager/...` | Manager | Folder policy `ManagerOnly`, `ManagerPageModel` |
| `/Staff/...` | Staff, Manager | Folder policy `StaffArea`, plus `[Authorize(Roles = "Staff,Manager")]` on each staff page |
| `/Customer/...` | Customer | Folder policy `CustomerOnly` |
| `/{slug}/...` customer pages | Customer of that restaurant | Checks inside the page (`IsCustomerOf`, ownership) |
| `/{slug}/{locationSlug}/Checkout/{id}` | Signed-in user who owns the booking | `[Authorize]` on the page, then an ownership check (another account's order is 404) |
| `/Payment/Webhook` | Cashfree | Signature check, no antiforgery |

Pages under `/{slug}/...` have no folder rule. A new page there must check the user itself.

## Passwords

PBKDF2 (HMAC-SHA256), 100,000 iterations, 16 byte salt, 32 byte hash, fixed-time comparison (`PasswordHasher`). New passwords need at least 12 characters in the registration and staff forms.

## Secrets

Never put secrets in `appsettings.json`, code, docs or git. Use user-secrets in Development and environment variables on a server (key list in [testing.md](testing.md)). The app refuses to start without `Cashfree:AppId` and `Cashfree:SecretKey`, and, when `Email:Enabled` is true, without `Email:ApiKey` and a valid `Email:SenderEmail`.

## Old admin password in git history

The project owner reports that the admin password has been changed (2026-12-05). The old value is still in git history (commit `70ed12a`), so never reuse it anywhere. Rewriting history is optional and only on the owner's request.

# DineBook - Security

## Authentication, forms and data protection

**Sign-in and sessions**
- Cookie authentication (`DineBook.Auth`), 7-day expiry with sliding renewal. Sign-in addresses: `/{restaurantSlug}/{locationSlug}/login` for customers, staff and managers, and `/admin/login` for administrators. There is no shared `/login`. `/{slug}/Login` forwards to the default location's sign-in. A visitor without a session is sent by `SignInRedirect`: `/Admin/...` goes to `/admin/login`; any other page goes to the sign-in of the signed-in account's restaurant, otherwise the restaurant last opened (`DineBook.Restaurant` cookie), otherwise `/` (which explains how to open a restaurant's address). Accounts belong to a restaurant, not a location, so the location in the address only decides where the customer lands afterwards.
- `DineBook.Auth` is SameSite=Lax, because Cashfree returns the customer with a cross-site navigation and browsers drop Strict cookies on it. The production cookie policy (`UseCookiePolicy`) has a **Lax** minimum so it does not raise this cookie to Strict. The antiforgery, staff and restaurant cookies set Strict themselves and stay Strict.
- Passwords are stored as hashes. Failed sign-ins give the same message for an unknown email and a wrong password.
- Brute-force protection (`SignInPolicy`): 5 failed sign-ins for one account in 15 minutes pauses that account; 20 failures from one address in 15 minutes pauses sign-in from that address. Each pause is logged.
- Each login POST is also rate limited per address (`auth` policy: 20 per minute).
- An admin can unblock an address. Its risk and sign-in counting then starts again from that moment.

**Forms and requests**
- Antiforgery cookie `DineBook.Antiforgery`; the header name is `X-CSRF-TOKEN`. Rejected form posts are logged.
- Rate limit `checkout` on POSTs that change bookings or payments: 30 per minute per signed-in user, or per address when signed out.
- Honeypot: a hidden field `website_url` on the sign-in, registration, profile, checkout, booking and booking-details forms. A filled-in field means a form-filling bot, and the request is refused.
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
- Security headers on every response: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, a strict Referrer-Policy and Permissions-Policy, `Cross-Origin-Opener-Policy: same-origin`.
- Content-Security-Policy is enforced. Scripts come from the site and the Bootstrap and Cashfree hosts. Inline styles are allowed.
- Data Protection keys go to `DataProtection:KeysPath` when set, so cookies work across servers. When it is not set, keys are not saved to a shared folder.
- Forwarded client addresses are used only when `Proxy:TrustForwardedHeaders` is `true`.

**Duplicates and money**
- Serializable transactions protect the table check and the duplicate-booking check.
- The payment webhook checks its signature and the paid amount. Duplicate Cashfree notifications are safe (see "Paid once").
- Payment decisions for one booking are serialized by the booking lock (see "Booking lock").

**Logs and retention**
- `SecurityEvents` keeps 30 days. A background job deletes older events every six hours.
- Emails never log the recipient address. Email errors are logged with the subject only.

## Authorization and permissions

- Folder rules (`Startup`): `/Admin` needs the Admin role (`AdminOnly`); `/Manager` needs Manager (`ManagerOnly`);
  `/Staff` needs Staff or Manager (`StaffArea`); `/Customer` needs Customer (`CustomerOnly`).
- Manager pages take the restaurant from the signed-in account, so a manager changes only their own restaurant.
- Staff and managers work at one restaurant; the location they chose is checked on every request.
- `AdminAccountSeeder` creates the first admin from `Admin:Email` and `Admin:Password` when no admin exists. `appsettings.json` leaves both blank; the values come from user-secrets or environment variables. The seeder never changes an existing admin.
- Admin, staff and manager pages list rows in pages (20 per page by default, up to 100).
- `/Admin/Payments` has a Refund button (popup, POST `?handler=Refund`) for paid payments that took money and have no refund yet. It calls `PaymentService.RefundAsync`, which stores the refund id first, so a retry is safe. The order's status is not changed.

| Area | Who | Enforced by |
|------|-----|-------------|
| `/Admin/...` (except login, logout) | Admin | Folder policy `AdminOnly` |
| `/Manager/...` | Manager | Folder policy `ManagerOnly`, `ManagerPageModel` |
| `/Staff/...` | Staff, Manager | Folder policy `StaffArea` |
| `/Customer/...` | Customer | Folder policy `CustomerOnly` |
| `/{slug}/...` customer pages | Customer of that restaurant | Checks inside the page (`IsCustomerOf`, ownership) |
| `/Payment/Webhook` | Cashfree | Signature check, no antiforgery |

Pages under `/{slug}/...` have no folder rule. A new page there must check the user itself.

## Passwords

PBKDF2 (HMAC-SHA256), 100,000 iterations, 16 byte salt, 32 byte hash, fixed-time comparison (`PasswordHasher`). New passwords need at least 12 characters in the registration and staff forms.

## Secrets

Never put secrets in `appsettings.json`, code, docs or git. Use user-secrets in Development and environment variables on a server (key list in [testing.md](testing.md)).

## Old admin password in git history

The project owner reports that the admin password has been changed (2026-12-05). The old value is still in git history (commit `70ed12a`), so never reuse it anywhere. Rewriting history is optional and only on the owner's request.

# DineBook - Security

## Authentication, forms and data protection

**Sign-in and sessions**
- Cookie authentication, one cookie per app: the customer app uses `DineBook.Auth` and the admin app uses `DineBook.Admin.Auth`. Signing in to one app does not sign in to the other. 7-day expiry with sliding renewal. Sign-in addresses: `/{restaurantSlug}/{locationSlug}/login` on the customer app for customers (only the Customer role is accepted), `/{restaurantSlug}/{locationSlug}/login` on the admin app for staff and managers (only the Staff and Manager roles are accepted), and `/admin/login` on the admin app for administrators. There is no shared `/login`. A visitor without a session is sent by `SignInRedirect`: `/Admin/...` goes to `/admin/login`; any other page goes to `/{slug}/login` for the signed-in account's restaurant, otherwise the restaurant last opened (`DineBook.Restaurant` cookie), otherwise `/` (the platform entry point, which redirects a visitor without a session to `/admin/login`). **Known defect:** no page serves `/{slug}/login` (the forwarder `Restaurants/Login` was deleted), so this redirect, and the "Sign in" links that use `asp-page="/Restaurants/Login"`, do not reach a sign-in page. Customers, staff and managers can still sign in at `/{slug}/{locationSlug}/login`. Not verified at runtime (no .NET SDK in the audit). Accounts belong to a restaurant, not a location, so the location in the address only decides where the customer lands afterwards.
- The customer cookie `DineBook.Auth` is SameSite=Lax, because Cashfree returns the customer with a cross-site navigation and browsers drop Strict cookies on it. The production cookie policy (`UseCookiePolicy`) has a **Lax** minimum so it does not raise this cookie to Strict. The antiforgery, staff and restaurant cookies set Strict themselves and stay Strict.
- Passwords are stored as hashes. Failed sign-ins give the same message for an unknown email and a wrong password.
- Brute-force protection (`SignInPolicy`): 5 failed sign-ins for one account in 15 minutes pauses that account (from any address); 20 failures from one address in 15 minutes pauses sign-in from that address. Each pause is logged.
- Every signed-in request re-reads the account (`OnValidatePrincipal`). A turned-off account, or one whose role or restaurant changed, is signed out at that request. Admins turn accounts on and off on Admin > Users.
- The live email check (`handler=IsEmailAvailable`) is limited to 60 requests a minute per address (`emailcheck` policy).
- Each login POST is also rate limited per address (`auth` policy: 20 per minute).
- An admin can unblock an address. Its risk and sign-in counting then starts again from that moment.

**Forms and requests**
- Antiforgery cookie `DineBook.Antiforgery`; the header name is `RequestVerificationToken`. A POST answered with 400 (missing or expired token) is logged as `CsrfRejected`. Only `/Payment/Webhook` has `[IgnoreAntiforgeryToken]`.
- Other cookies (all HttpOnly, Secure, SameSite=Strict, 30 days): `DineBook.Location` (set by the Staff page picker; staff and managers are only given their assigned location, so this cookie does not grant access) and `DineBook.Restaurant` (the last restaurant opened, used by `SignInRedirect`).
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
- Cache-Control on pages that do not set their own: signed-in responses get `no-store`, anonymous ones `private, no-cache` (`SecurityHeaders.cs`). Pages that set their own header keep it, and static files keep the header set in `Startup.cs`. Shared caches never store a page.
- Security headers on every response: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), microphone=(), geolocation=()`, `Cross-Origin-Opener-Policy: same-origin`. HSTS and the cookie policy (Lax minimum, HttpOnly, Secure) are production only.
- Cashfree keys are not in configuration files. Each restaurant's sandbox and production app ids and secret keys are in its row, and the secrets are encrypted (see below). `Cashfree:Sandbox` and `Cashfree:Production` in user-secrets are read only by the Development seeder. Any old keys in user-secrets (`Cashfree:AppId`, `Cashfree:SecretKey`) are no longer read.
- Each restaurant's Cashfree secret key is encrypted with ASP.NET Data Protection (purpose `DineBook.Cashfree.SecretKey.v1`) before it is saved in `Restaurant.SandboxSecretKeyEncrypted` or `ProductionSecretKeyEncrypted`. It is never rendered, returned or logged; pages show only the app id and environment. The Data Protection key ring must be kept on the server; if it is lost, the stored secrets cannot be decrypted and each restaurant must enter its key again.
- Content-Security-Policy is enforced (also in Development, which only adds local `localhost` connections). Scripts come only from the site itself and `https://sdk.cashfree.com` (Bootstrap is served from `wwwroot/lib`). Inline styles are allowed. Images: self, any `https:` and `data:`. `connect-src` allows `*.cashfree.com` and `countriesnow.space` (the public state and city list on the New restaurant form), and `frame-src` allows `*.cashfree.com`; `form-action` allows self and `*.cashfree.com`; `frame-ancestors` is none.
- Data Protection keys go to `DataProtection:KeysPath` when set, so cookies and saved Cashfree secrets keep working across restarts and servers. When it is not set, keys are not saved to a shared folder. Set it per environment (for example the `DataProtection__KeysPath` environment variable on each server), not in the shared settings. Restrict that folder to the app's account, because anyone who can read the keys can decrypt the stored Cashfree secrets. The production path is not recorded in this repo; confirm it is set on each server.
- Forwarded client addresses are used only when `Proxy:TrustForwardedHeaders` is `true`.

**Duplicates and money**
- Serializable transactions protect the table check and the duplicate-booking check.
- The payment webhook checks its signature (HMAC-SHA256, fixed-time comparison) and the paid amount. Duplicate Cashfree notifications are safe (see "Paid once"). There is **no timestamp window**, so a captured signed request can be replayed; the amount check and the paid-once claim limit the effect to nothing.
- Payment decisions for one booking are serialized by the booking lock (see "Booking lock").

**Logs and retention**
- `SecurityEvents` keeps 30 days. A background job deletes older events every six hours.
- Emails never log the recipient address. Email errors are logged with the subject only.
- Unhandled exceptions are logged once by `GlobalExceptionHandler` with the exception type, method, request path and trace id. The query string and the request body are not logged. The stack trace goes to the server log only.
- Errors shown to a visitor never include an exception message, a stack trace, a SQL error or a gateway response body. JSON errors use ProblemDetails with a fixed title and detail; the only text from an exception shown to a visitor is the message of a `DomainException`, which is written for the user.
- The trace id in an error response is the ASP.NET request identifier. It is not a session or a user identifier.

## Real user monitoring (privacy and controls)

- Collected in the visitor's browser: Core Web Vitals (LCP, INP, CLS), FCP, TTFB, page load time, API request timings and status, and uncaught script errors. Source: `wwwroot/js/rum.js`.
- Never collected: passwords, tokens, cookies, storage, form values, query strings (except the `handler` name of a same-site request), and record ids (booking codes and numbers are masked in endpoint paths). Page routes come from the server.
- Not sent when Do Not Track is on. Only a sample of page views is measured (`Monitoring:SampleRate`).
- Error messages: cut to 300 characters, and the server removes web and e-mail addresses. Stack traces are never sent. Script names are file names only.
- `POST /Telemetry/Collect` is anonymous and exempt from the antiforgery token, because a beacon cannot send one. It accepts only JSON, only from the same site (`Origin`), caps the body at 16 KB, checks every value on the server, and is rate limited per address. Nothing a visitor sends can change any record other than a performance row.
- The dashboard `/Admin/Performance` is under the `/Admin` folder rule, so only administrators can read it. It shows no visitor identity, no address and no session.
- Samples are hard-deleted after `Monitoring:RetentionDays` (default 30).
- Telemetry is not a security log: a failed write is logged without its message, and a telemetry failure never changes the page a visitor sees.

## Authorization and permissions

- Staff and manager pages take the restaurant and location from the signed-in account. The location is checked on every request.
- The dashboard at `/{slug}/{locationSlug}` loads only the signed-in account's own restaurant and location. A different slug in the address redirects to the account's own address; no other location's data is loaded.
- `AdminAccountSeeder` creates the first admin when none exists and never changes an existing one. It does nothing (only a log warning) when `Admin:Email` or `Admin:Password` is blank, or when `Admin:Email` already belongs to a non-admin account.
- Admin refunds store the refund id first, so a retry is safe. The order status is not changed.

| Area | Who | Enforced by |
|------|-----|-------------|
| `/Admin/...` (except login, logout) | Admin | Folder policy `AdminOnly` |
| `/Staff/...` (pages moved here from `/Manager/...`; the manager pages use `ManagerPageModel`) | Staff, Manager | Folder policy `StaffArea`, plus `[Authorize(Roles = "Staff,Manager")]` on each page; manager-only pages also require `Manager` | 
| `/Customer/...` | Customer | Folder policy `CustomerOnly` |
| `/{slug}/...` customer pages | Customer of that restaurant | Checks inside the page (`IsCustomerOf`, ownership) |
| `/{slug}/{locationSlug}/Checkout/{id}` | Signed-in user who owns the booking | `[Authorize]` on the page, then an ownership check (another account's order is 404) |
| `/Payment/Webhook` | Cashfree | Signature check, no antiforgery |

Pages under `/{slug}/...` have no folder rule. A new page there must check the user itself.

## Passwords

PBKDF2 (HMAC-SHA256), 600,000 iterations for new passwords, 16 byte salt, 32 byte hash, fixed-time comparison (`PasswordHasher`). Each hash stores its own iteration count, so existing hashes (100,000) still verify and keep that count until the password changes. An unknown email does the same hashing work as a real one. New passwords need at least 12 characters in the registration and staff forms.

## Secrets

Never put secrets in `appsettings.json`, code, docs or git. Use user-secrets in Development and environment variables on a server (key list in [testing.md](testing.md)). The app refuses to start, when `Email:Enabled` is true, without `Email:ApiKey` and a valid `Email:SenderEmail`.

## Old admin password in git history

The project owner reports that the admin password has been changed (2026-12-05). The old value is still in git history (commit `70ed12a`), so never reuse it anywhere. Rewriting history is optional and only on the owner's request.

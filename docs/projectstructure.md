# DineBook - Project Structure

## Solution

```
DineBook.slnx
├── DineBook.Domain/              Entities, value objects (Money, Address, RestaurantSlug, Bill, PhoneNumbers), rules, enums, security scoring. References only Common.
├── DineBook.Common/              ValueObject base (its IDomainEvent is unused; the live one is in Domain/Abstractions)
├── DineBook.Infrastructure/      EF Core context, configurations, seeders, DB-Schema scripts
├── DineBook.Application/         Use cases (ReservationService, MenuService, PaymentService, StaffWorkService, SecurityService, ...)
├── DineBook.Payments/            Cashfree gateway behind IPaymentGateway
├── DineBook.Pdf/                 Customer bill PDF (QuestPDF); logo and fonts from the web host
├── DineBook.Email/               Brevo sender and Razor email templates
├── DineBook.Web.Shared/          Razor class library: shared layouts and partials, Components, ViewComponents, Helpers, Infrastructure, Models, Validation
├── DineBook.Customer/            Razor Pages site for customers (restaurant pages, reservations, payments, telemetry). Local ports 5081 / 7081
└── DineBook.Web.Admin/                 Razor Pages site for admins, staff and managers (admin, staff and dashboard pages). Local ports 5082 / 7082
```

Project references: Web -> Application, Infrastructure, Common, Web.Shared. Customer -> Application, Infrastructure, Common, Pdf, Web.Shared. Web.Shared -> Application, Infrastructure, Common, Pdf. Application -> Common, Domain, Infrastructure, Payments, Email. Infrastructure -> Domain. Domain -> Common. Payments and Email reference no DineBook project. There is no `DineBook.API` and no `DineBook.Tests` project.

Application services (`Application/Services`): `ReservationService`, `FoodOrderService`, `MenuService`, `PaymentService`, `RestaurantAdminService`, `StaffLocationService`, `StaffWorkService`, `CustomerService`, `RegistrationService`, `WebAuthenticationService`, `PlatformMonitorService`, `SecurityService`, and `AdminAccountSeeder`. All are registered in `AddDineBookApplication()`, except `WebAuthenticationService`, which is registered in `Web/Startup.cs`.

## Where code lives

| Code | Folder / file |
|------|---------------|
| Entities and business rules | `DineBook.Domain/Entities` |
| Enums, value objects | `DineBook.Domain/Enums`, `ValueObjects` |
| Validation, exceptions | `DineBook.Domain/Validation`, `Exceptions` |
| Risk scoring, sign-in limits | `DineBook.Domain/Security/RiskScoring.cs` |
| Use cases | `DineBook.Application/Services` (interfaces in `Services/Interface`) |
| Domain events (dispatcher, subscriber, handler) | `DineBook.Domain/Events` (event), `DineBook.Application/Events` |
| Password hashing, claims | `DineBook.Application/Security` |
| Real user monitoring: browser script | `DineBook.Web.Admin/wwwroot/js/rum.js` |
| Real user monitoring: telemetry endpoint | `DineBook.Web.Admin/Pages/Telemetry` |
| Real user monitoring: validation and queries | `DineBook.Application/Services/PerformanceService.cs` |
| Real user monitoring: performance dashboard | `DineBook.Web.Admin/Pages/Admin/Performance` |
| Real user monitoring: browser test (Node) | `DineBook.Web.Admin/tools/test-rum.js` |
| Errors: global handler, page filter for business rules | `DineBook.Web.Shared/Infrastructure/GlobalExceptionHandler.cs`, `DomainErrorPageFilter.cs` |
| Vendored front-end libraries | `DineBook.Web.Admin/wwwroot/lib/alpine` (Alpine.js 3.14.9 CSP build). |
| Picture files (WebP): dishes, restaurants, sign-in pictures | `DineBook.Web.Admin/wwwroot/img/dishes`, `img/restaurant`, `img/auth` |
| Picture generator (placeholders, dish list) | `DineBook.Web.Admin/tools/make-images.py`, `tools/dish-list.json` |
| Picture path update for existing databases | `DineBook.Infrastructure/Database/DB-Schema/image-update.sql` |
| Booking (`Dining`) and `Site` settings, validated at startup | `DineBook.Application/Configuration` |
| DbContext, seeders | `DineBook.Infrastructure/Database` |
| Table mappings | `DineBook.Infrastructure/Database/Configurations` |
| SQL scripts | `DineBook.Infrastructure/Database/DB-Schema` |
| Cashfree | `DineBook.Payments/Cashfree`, `Gateway` |
| Email sender and templates | `DineBook.Email`, `Views/Emails` |
| Pages and handlers | Customer app: `DineBook.Customer/Pages/{Customer,Restaurants,Reservations,Payments,Telemetry}`, plus `Checkout`, `Logout`, `Error` at the top of `Pages/`. Admin app: `DineBook.Web.Admin/Pages/{Admin,Staff}`, plus `Dashboard`, `Logout`, `Error` at the top of `Pages/`. Shared partials are in `DineBook.Web.Shared/Pages/Shared`. The root `/` is a route mapped in `Startup.cs`, not a page. Every page is a `.cshtml` and `.cshtml.cs` pair |
| Form input classes | `DineBook.Web.Admin/Dtos` |
| Middleware, headers, sign-in redirect, cookies, base page, security log cleanup job | `DineBook.Web.Shared/Infrastructure` |
| View helpers and models | `DineBook.Web.Shared/Helpers`, `Models` |
| Styles, scripts, images | `DineBook.Web.Admin/wwwroot/{js/rum.js,img,fonts}` (follows the reference layout: Metronic theme CSS and JS in `wwwroot/theme`, custom CSS in `wwwroot/styles`, scripts in `wwwroot/scripts` (including `amCharts`), DataTables, intl-tel-input, libphonenumber and jQuery validation in `wwwroot/external`; toastr, Alpine.js and Font Awesome are in `wwwroot/lib`) |
| Image conversion script | `DineBook.Web.Admin/tools/optimize-images.sh` (needs ImageMagick) |
| Email models and templates | `DineBook.Email/EmailModels`, `Views/Emails/<Name>/Html.cshtml`, `Views/Shared/_EmailLayout.cshtml` |
| Startup, pipeline, DI | `DineBook.Customer/Startup.cs` and `Program.cs` (customer app: refund retry, payment reconcile and hold expiry jobs); `DineBook.Web.Admin/Startup.cs` and `Program.cs` (admin app: security log cleanup job, admin and staff policies) |
| Settings | `DineBook.Web.Admin/appsettings.json` and `DineBook.Customer/appsettings.json`. Launch ports are in each project's `Properties/launchSettings.json` |
| Docs | `docs/` |

## Adding a feature
1. Rule in Domain. 2. Method on a service interface and service. 3. Register a new service in `Application/DependencyInjection`. 4. Mapping and SQL script if data changes. 5. Page and DTO in Web. 6. Update docs.

Example, a new manager action: rule on the entity in `Domain/Entities`; method on `IRestaurantAdminService` and `RestaurantAdminService`; a handler `OnPostXxxAsync(..., CancellationToken ct)` in `Pages/Staff/*.cshtml.cs` calling `RunAsync(...)`; a form button in the matching `.cshtml`; a row in the POST handlers table of [api.md](api.md); a line in [changelog.md](changelog.md).


## Dashboard pages (added 2026-12-23)

- `DineBook.Web.Admin/Pages/Dashboard.cshtml` and `.cshtml.cs`: the one dashboard for staff and managers, at `/{slug}/{locationSlug}`. Role decides the links and the dish count. The page sets `Layout = "_AppLayout"` with `ViewData["Shell"] = "staff"` (the same shell the Staff pages use), loads the amCharts scripts in its own `@section Scripts`, and shows the server toast from `TempData["Toast"]` through the layout's toast host.
- `DineBook.Web.Admin/Pages/Staff/Dashboard.cshtml.cs`: old address helper, now redirects. Its `.cshtml` view is unused (see [changelog.md](changelog.md) for the removal status).

## Admin layout (added 2026-12-27)

- `DineBook.Web.Shared/Pages/Shared/_ApplicationLayout.cshtml`: the one layout for every page. It reads `ViewData["Shell"]` (`public`, `staff`, `admin` or `login`) and draws the matching shell: the public header with location pill and footer (header and footer are `d-print-none`), the Metronic staff or admin shell with its header, footer and side menu, or the centred sign-in card. It holds the toast host and loads jQuery, DataTables and toastr. The public shell also loads the shared confirm and submit-once script and the pay, celebrate and image-fallback partials (`_PayDepositScript`, `_CelebrateScript`, `_ImgFallbackScript`).
- `DineBook.Web.Shared/Pages/Shared/_Aside.cshtml`: the side menu for the staff and admin shells, chosen by role. Admin gets the platform menu. Staff and Manager get the service menu, and Manager also gets the restaurant block (tables, settings, menu).
- `DineBook.Web.Shared/Pages/Shared/Components/LocationPill/`: the location pill and its picker modal. The picker rows are built by the layout script from `data-locations`, not by a loop.
- The Staff header, mobile header, footer, scroll-to-top and page loader partials (`_StaffHeader`, `_StaffHeaderMobile`, `_StaffFooter`, `_StaffScrolltop`, `_StaffPageLoader`) are used by the Metronic shells in `_AppLayout`.
- `Pages/Admin/Dashboard.cshtml` uses `_AppLayout` with the admin shell (set by `Pages/Admin/_ViewStart.cshtml`). Its recent activity table is a DataTables table fed by the page's `ActivityData` handler; the revenue chart is drawn by the page script with amCharts 5.

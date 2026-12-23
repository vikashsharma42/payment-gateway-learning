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
└── DineBook.Web/                 Razor Pages site (the only front end)
```

Project references: Web -> Application, Infrastructure, Common. Application -> Common, Domain, Infrastructure, Payments, Email. Infrastructure -> Domain. Domain -> Common. Payments and Email reference no DineBook project. There is no `DineBook.API` and no `DineBook.Tests` project.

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
| Real user monitoring: browser script | `DineBook.Web/wwwroot/js/rum.js` |
| Real user monitoring: telemetry endpoint | `DineBook.Web/Pages/Telemetry` |
| Real user monitoring: validation and queries | `DineBook.Application/Services/PerformanceService.cs` |
| Real user monitoring: performance dashboard | `DineBook.Web/Pages/Admin/Performance` |
| Real user monitoring: browser test (Node) | `DineBook.Web/tools/test-rum.js` |
| Errors: global handler, page filter for business rules | `DineBook.Web/Infrastructure/GlobalExceptionHandler.cs`, `DomainErrorPageFilter.cs` |
| Shell navigation (HTMX, customer and Admin shells) | `DineBook.Web/wwwroot/js/shell-nav.js` |
| Vendored front-end libraries | `DineBook.Web/wwwroot/lib/htmx` (htmx 2.0.4), `wwwroot/lib/alpine` (Alpine.js 3.14.9 CSP build) |
| Picture files (WebP): dishes, restaurants, sign-in pictures | `DineBook.Web/wwwroot/img/dishes`, `img/restaurant`, `img/auth` |
| Picture generator (placeholders, dish list) | `DineBook.Web/tools/make-images.py`, `tools/dish-list.json` |
| Picture path update for existing databases | `DineBook.Infrastructure/Database/DB-Schema/image-update.sql` |
| Booking (`Dining`) and `Site` settings, validated at startup | `DineBook.Application/Configuration` |
| DbContext, seeders | `DineBook.Infrastructure/Database` |
| Table mappings | `DineBook.Infrastructure/Database/Configurations` |
| SQL scripts | `DineBook.Infrastructure/Database/DB-Schema` |
| Cashfree | `DineBook.Payments/Cashfree`, `Gateway` |
| Email sender and templates | `DineBook.Email`, `Views/Emails` |
| Pages and handlers | `DineBook.Web/Pages/{Admin,Manager,Staff,Customer,Restaurants,Reservations,Payments,Shared}`, plus `Checkout`, `Logout`, `Error` at the top of `Pages/`. The root `/` is a route mapped in `Startup.cs`, not a page. Every page is a `.cshtml` and `.cshtml.cs` pair |
| Form input classes | `DineBook.Web/Dtos` |
| Middleware, headers, sign-in redirect, cookies, base page, security log cleanup job | `DineBook.Web/Infrastructure` |
| View helpers and models | `DineBook.Web/Helpers`, `Models` |
| Styles, scripts, images | `DineBook.Web/wwwroot/{css/site.css,js,img,fonts}` (Bootstrap is in `wwwroot/lib`) |
| Image conversion script | `DineBook.Web/tools/optimize-images.sh` (needs ImageMagick) |
| Email models and templates | `DineBook.Email/EmailModels`, `Views/Emails/<Name>/Html.cshtml`, `Views/Shared/_EmailLayout.cshtml` |
| Startup, pipeline, DI | `DineBook.Web/Startup.cs`, `Program.cs` |
| Settings | `DineBook.Web/appsettings.json` |
| Docs | `docs/` |

## Adding a feature
1. Rule in Domain. 2. Method on a service interface and service. 3. Register a new service in `Application/DependencyInjection`. 4. Mapping and SQL script if data changes. 5. Page and DTO in Web. 6. Update docs.

Example, a new manager action: rule on the entity in `Domain/Entities`; method on `IRestaurantAdminService` and `RestaurantAdminService`; a handler `OnPostXxxAsync(..., CancellationToken ct)` in `Pages/Manager/*.cshtml.cs` calling `RunAsync(...)`; a form button in the matching `.cshtml`; a row in the POST handlers table of [api.md](api.md); a line in [changelog.md](changelog.md).


## Dashboard pages (added 2026-12-23)

- `DineBook.Web/Pages/Dashboard.cshtml` and `.cshtml.cs`: the one dashboard for staff and managers, at `/{slug}/{locationSlug}/dashboard`. Role decides the links and the dish count.
- `DineBook.Web/Pages/Staff/Dashboard.cshtml.cs` and `Pages/Manager/Dashboard.cshtml.cs`: old addresses, now redirects. Their `.cshtml` views are unused (see [changelog.md](changelog.md) for the removal status).

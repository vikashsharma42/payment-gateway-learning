# DineBook - Project Structure

## Solution

```
DineBook.slnx
├── DineBook.Domain/              Entities, value objects (Money, Address, RestaurantSlug), rules, security scoring. No dependencies.
├── DineBook.Common/              ValueObject base, IDomainEvent
├── DineBook.Infrastructure/      EF Core context, configurations, seeders, DB-Schema scripts
├── DineBook.Application/         Use cases (ReservationService, MenuService, PaymentService, StaffWorkService, SecurityService, ...)
├── DineBook.Payments/            Cashfree gateway behind IPaymentGateway
├── DineBook.Email/               Brevo sender and Razor email templates
└── DineBook.Web/                 Razor Pages site (the only front end)
```

Project references: Web -> Application, Infrastructure, Common. Application -> Common, Domain, Infrastructure, Payments, Email. Infrastructure -> Domain. Domain -> Common.

## Where code lives

| Code | Folder / file |
|------|---------------|
| Entities and business rules | `DineBook.Domain/Entities` |
| Enums, value objects | `DineBook.Domain/Enums`, `ValueObjects` |
| Validation, exceptions | `DineBook.Domain/Validation`, `Exceptions` |
| Risk scoring, sign-in limits | `DineBook.Domain/Security/RiskScoring.cs` |
| Use cases | `DineBook.Application/Services` (interfaces in `Services/Interface`) |
| Domain event handlers | `DineBook.Application/Events` |
| Password hashing, claims | `DineBook.Application/Security` |
| Booking and site settings | `DineBook.Application/Configuration` |
| DbContext, seeders | `DineBook.Infrastructure/Database` |
| Table mappings | `DineBook.Infrastructure/Database/Configurations` |
| SQL scripts | `DineBook.Infrastructure/Database/DB-Schema` |
| Cashfree | `DineBook.Payments/Cashfree`, `Gateway` |
| Email sender and templates | `DineBook.Email`, `Views/Emails` |
| Pages and handlers | `DineBook.Web/Pages/{Admin,Manager,Staff,Customer,Restaurants,Reservations,Payments,Shared}`, `Checkout.cshtml` |
| Form input classes | `DineBook.Web/Dtos` |
| Middleware, headers, redirects, base page | `DineBook.Web/Infrastructure` |
| View helpers and models | `DineBook.Web/Helpers`, `Models` |
| Styles, scripts, images | `DineBook.Web/wwwroot/{css/site.css,js,img,fonts}` |
| Startup, pipeline, DI | `DineBook.Web/Startup.cs`, `Program.cs` |
| Settings | `DineBook.Web/appsettings.json` |
| Docs | `docs/` |

## Adding a feature
1. Rule in Domain. 2. Method on a service interface and service. 3. Register a new service in `Application/DependencyInjection`. 4. Mapping and SQL script if data changes. 5. Page and DTO in Web. 6. Update docs.

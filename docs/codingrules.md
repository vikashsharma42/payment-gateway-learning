# DineBook - Coding Rules

Settings come from `.editorconfig` and `DineBook.Web.csproj`; the rest are conventions seen in the code.

## Build rules (enforced)
- .NET 10. `DineBook.Web` has `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `AnalysisLevel=latest-all`.
- Use `var` (`csharp_style_var_*` are errors).
- No sync-over-async (VSTHRD002) and no `async void` (VSTHRD100, VSTHRD101). Suppress only with `#pragma` and a reason.
- 4 spaces. Follow `.editorconfig`.

## Naming
| Item | Style | Example |
|------|-------|---------|
| Classes, methods, properties | PascalCase | `FoodOrderService` |
| Interfaces | `I` prefix | `IMenuService` |
| Private fields | `_camelCase` | `_payments` |
| Locals, parameters | camelCase | `restaurantId` |
| Async methods | `Async` suffix | `PlaceOrderAsync` |
| Page handlers | `On{Verb}{Name}Async` | `OnPostRefundAsync` |
| Input classes | `...Dto`, `...Query` | `BookingDto` |
| Slugs | lowercase, digits, single hyphens, max 60 | `spice-garden` |
| Scripts | kebab-case | `menu-cart.js` |

## Code rules
- Entities: validate in the constructor with `DomainValidation<T>.Ensure(...)`, private setters, throw `DomainException` through it. Add children through the parent.
- Business rules go in Domain or Application, not in pages. Pages call service interfaces and do not read the database directly.
- Every handler is `async Task` and passes a `CancellationToken`.
- Catch `DomainException` in pages and show it as a toast or model error. Redirect after a successful POST.
- Pages inherit `AppPageModel` (manager pages `ManagerPageModel`).
- Read-only queries use `AsNoTracking()`.
- No inline scripts (CSP). Put JavaScript in `wwwroot/js`. Styles go in `wwwroot/css/site.css`.
- No raw SQL built from input, no `Html.Raw`, no secrets in the repository.
- Existing block-style namespaces: match the file you edit.

## Change discipline
- Smallest change that solves the task. No unrelated refactors, renames or reformatting.
- Keep each file's existing line endings and encoding.
- New packages only when the task needs them, and say so.

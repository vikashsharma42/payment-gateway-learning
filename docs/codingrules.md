# DineBook - Coding Rules

Settings come from `.editorconfig` and `DineBook.Web.csproj`; the rest are conventions seen in the code.

## Build rules (enforced)
- .NET 11. `DineBook.Web.Admin`, `Application`, `Domain`, `Infrastructure` and `Payments` have `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `AnalysisLevel=latest-all`. `Common` and `Email` do not (they also set `Nullable` and `ImplicitUsings` to disabled). The VSTHRD analyzers are referenced by `DineBook.Web.Admin` only.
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
| Scripts | kebab-case | `booking-steps.js` (only when a script is shared; page scripts are inline) |

## Code rules
- Entities: validate in the constructor with `DomainValidation<T>.Ensure(...)`, private setters, throw `DomainException` through it. Add children through the parent.
- **Foreign keys are set by the parent, never by a constructor.** A child is added with a parent method, like `Reservation`'s parent `AddReservation(reservation)`: the parent checks the rule, sets the child's foreign key, and adds the child to its collection. Example: `Restaurant.AddUser(user)` sets `user.RestaurantId`; `Location.AddStaff(user)` sets the staff member's location; `ApplicationUser.AddRole(role)` attaches the role. A constructor takes only the child's own values. Do not add a parameter named `...Id` to a constructor.
- Business rules go in Domain or Application, not in pages. Pages call service interfaces and do not read the database directly.
- Every handler is `async Task` and takes a `CancellationToken`. Today's one exception is the synchronous `IActionResult OnGet()` in `Admin/Login.cshtml.cs`. A handler that only redirects returns `Task.FromResult`.
- Business rules: a `DomainException` that a POST handler does not catch is shown by `DomainErrorPageFilter` as a toast, and the page redirects to itself (Post/Redirect/Get). Do not write `catch (DomainException) { ToastError(...) }` for that. Catch `DomainException` in a handler only when the page must show something else: the form again with the typed values (`Page()`), field errors, or a reload of the data.
- Do not catch exceptions just to log them: `GlobalExceptionHandler` logs every unhandled exception once. Catch only where the code can recover, must roll back a transaction, retry, clean up, or translate an exception into a domain message (for example a unique-key violation).
- Pages inherit `AppPageModel` (manager pages in `Pages/Staff/` use `ManagerPageModel`). Exceptions today: `Payments/Webhook`, `Admin/Logout` and `Error` derive from `PageModel`.
- Read-only queries use `AsNoTracking()`. Load relations with `Include`/`ThenInclude`, add `AsSplitQuery()` when there are two or more collections, and project with `Select` what the page uses (see agents.md, Data access rules).
- Inline scripts must carry the CSP nonce: `<script nonce="@ViewContext.HttpContext.CspNonce()">`. There is no custom CSS or JS folder now (only `wwwroot/js/rum.js`). Style with the Metronic and Bootstrap 4 classes in `wwwroot/lib/theme`.
- No raw SQL built from input, no `Html.Raw`, no secrets in the repository.
- Existing block-style namespaces: match the file you edit.
- Form-bound classes: input classes are `...Dto` in `DineBook.Web.Admin/Dtos`; the sign-in pages use a nested `InputModal` class.
- Entities have public constructors that validate their own values (never a foreign key), private setters, a private parameterless constructor for EF, `virtual` navigation properties next to each foreign key, and private lists exposed as `IReadOnlyCollection`.
- A new service goes in `Application/Services` with its interface in `Services/Interface`, and is registered in `AddDineBookApplication()`.

Example page handler (real code, `Pages/Staff/Menu.cshtml.cs`): a rule failure becomes a toast, then the page redirects. Dishes are not deleted; managers mark them unavailable.
```csharp
public Task<IActionResult> OnPostAvailabilityAsync(long locationId, long menuItemId, bool available, CancellationToken ct)
{
    _returnLocationId = locationId;
    return RunAsync(async ws =>
    {
        await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
        await Admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
    }, available ? "Dish is available." : "Dish marked unavailable.", ct);
}
```

## Change discipline
- Smallest change that solves the task. No unrelated refactors, renames or reformatting.
- Keep each file's existing line endings and encoding.
- New packages only when the task needs them, and say so.

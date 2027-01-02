# Application structure (agent guide)

Read this before you build or change any page. It covers every layer, from the browser to the database. Follow it for every manager, staff, and admin page. For a new page, copy the structure described here, not names from any other project.

## 0. Projects and their jobs

| Project | Holds |
|---|---|
| `DineBook.Domain` | Entities, value objects, enums, domain rules (for example `Table.Label`, `LocationBookingPolicy.Create`). No EF, no web code. |
| `DineBook.Application` | Services (`IRestaurantAdminService`, `IStaffLocationService`, `IStaffWorkService`, `IReservationService`, `IPaymentService`, and the rest). Business rules that need more than one entity live here. |
| `DineBook.Infrastructure` | `ApplicationDbContext` (EF Core, `Database/`) and the dependency-injection setup (`DependencyInjection/`). |
| `DineBook.Common` | DataTables request and response types, the model binder, `ApplySorting`, `ApplySearch`, `ApplyPaging`, and shared string and query helpers. No business rules. |
| `DineBook.Email` | `IEmailSender` (Brevo and disabled implementations), `IEmailService`, and the Razor email views under `Views/Emails/<Name>/`. |
| `DineBook.Pdf` | Bill PDFs (`BillPdfService`, `BillDocument`, fonts, the logo provider). |
| `DineBook.Payments` | The payment gateway (Cashfree) and its configuration. |
| `DineBook.Web.Admin` | Razor Pages, page models, the shell layout, scripts, styles, and the web infrastructure (`Infrastructure/`: filters, middleware, background services). |

## 1. Request path (server side)

1. **Middleware** (`Infrastructure/SecurityMiddleware.cs`, `SecurityHeaders.cs`): sets the security headers. The Content-Security-Policy gets a fresh nonce per request, stored in `HttpContext.Items`. Inline scripts must carry it.
2. **Authorization**: pages under `/Staff` need the `StaffArea` policy (`Startup.cs`). Manager pages inherit `ManagerPageModel`, which requires the Manager role.
3. **Page filters** (in this order):
   - `AjaxModelValidationFilter` (`DineBook.Common/Filters`, shared with the customer app): an invalid form posted by script gets `{ icon, title, text }` with status 400. A handler marked `[SkipValidation]` (a remote name check) is not answered here.
   - `DomainErrorPageFilter`: a `DomainException` thrown by a page gets `{ icon, title, text }` with status 400 for AJAX, and a redirect with a message for normal page posts.
4. **Page model**, then the view.

## 2. Page model (`.cs`)

- Constructor injection into `private readonly` fields. Nothing is passed through a base class constructor. A base class holds no services.
- Base classes: `AppPageModel` (any signed-in user; provides `CurrentUserId`, `FindWorkspaceAsync`, and `Ok()`); `ManagerPageModel` (manager pages; provides `LoadWorkspaceAsync`, `AssignedWorkspaceAsync`, `SignedInLocationId()`, `RequireAssignedLocation`, `RequireTableAtAssignedLocation`).
- `OnGetAsync(CancellationToken ct)`: `await LoadWorkspaceAsync(_applicationDbContext, ct); return Page();`.
- **List handler** `OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)`:
  1. `if (request == null) return BadRequest();`
  2. Load the workspace. If there is none, return `new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true)`.
  3. Build `IQueryable<dynamic> query` from `_applicationDbContext`. The projection's property names are the DataTables column names (camelCase). Filter to the restaurant and the location. Use `IgnoreQueryFilters()` only where the service does the same.
  4. `var totalRecords = await query.CountAsync(ct);`
  5. `query = query.ApplySorting(request).ApplySearch(request, "searchable,columns");`
  6. `var totalRecordsFiltered = await query.CountAsync(ct);`
  7. `var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);`
  8. `return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);`
- **Save and action handlers** (add, edit, status, delete, availability, remove):
  - No `ModelState` check in the handler. The filter answers invalid input.
  - `var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);`
  - Call the service that holds the business rule. For a child row, check the parent first (`MenuChecks.EnsureOnMenuAsync`, `MenuChecks.EnsureCategoryAsync`, `RequireTableAtAssignedLocation`).
  - `return Ok();`. No message is returned; the page script shows the message.
  - A rule that fails throws `DomainException`. The filter sends the text back.
- **The location** always comes from the sign-in claim (`SignedInLocationId()`), never from a form field.
- **URLs** are not stored in properties. The markup and scripts call `@Url.Page(...)`.

## 3. Razor page (`.cshtml`)

- Header: `@page`, `@model`, and `ViewData["Title"]` only. No route variables, no CSS-class variables, no URL variables. A `ViewData` flag the layout needs is allowed, with a comment that says why.
- No `foreach` for rows, no service calls, no database access. Rows load through DataTables.
- URLs are inline: `@Url.Page("/Staff/Menu/Categories/Add")`, `@Url.Page("/Staff/Menu/Categories/Index", "IndexData")` for the DataTables source, and `@Url.Page("/Staff/Menu/Categories/Index", "Status")` for actions.
- Header bar: the title on the left; on the right, the search input `kt_subheader_search_input`, the total `kt_subheader_total`, and the add button.
- Table: `<table id="xxxTable">` with `<thead>` only.
- Popup container: `<div class="modal fade" id="menu-modal" tabindex="-1" aria-hidden="true"><div class="modal-dialog" id="menu-modal-dialog"></div></div>`.
- The page script goes last, in `@section Scripts`, inline, with `nonce="@ViewContext.HttpContext.CspNonce()"`.

## 4. Popup (add and edit)

- A partial page with `Layout = null;`.
- Form: `class="modal-content" data-ajax="true" data-ajax-method="POST" data-ajax-begin="onBegin" data-ajax-complete="onComplete" data-ajax-success="onSuccess" data-ajax-failure="onFailure" data-success="<the success message>"`. The form posts to its own page with `asp-page`, so the antiforgery token is added.
- The popup carries its own inline `<script>` with `onBegin`, `onComplete`, `onSuccess`, `onFailure` and `$.validator.unobtrusive.parse`, as the reference popups do. The index page's `showModal` adds the page nonce to popup scripts before it inserts them, so the browser runs them. Messages use toastr; Swal is not used.
- Parts: `modal-header` (title and a `close` button), `modal-body` (fields and `data-form-error`), `modal-footer` (Cancel with `data-dismiss="modal"`, and the submit button).
- Fields use DataAnnotations on the `InputModel` class. Select lists come from `IEnumerable<SelectListItem>` built in `OnGetAsync` and bound with `asp-items`.

## 5. Frontend (scripts and styles)

**Index page script**, in this order:

1. Top-level helpers (not inside `ready`):
   - `esc(value)`: escapes `& < > " '`. Use it for any value written into HTML.
   - `editButton(data, type, row)`: an `<a class="btn btn-sm btn-outline-primary showModal" data-modal-url="@Url.Page(...)/${row.id}/edit">` with no `href`.
2. Popup callbacks are not defined here. Each popup's inline script defines them (section 4).
3. `$(document).ready(function () { ... })`, in this order:
   - Move the popup to the body, so its backdrop covers the sidebar: `$('body > .page-modal').remove(); $('#menu-modal').addClass('page-modal').appendTo('body');`
   - `$('#xxxTable').dataTable({ ajax: { url: "@Url.Page(..., "IndexData")", type: "POST", headers: { 'RequestVerificationToken': $('@Html.AntiForgeryToken()').val() } }, serverSide: true, order: [0, "asc"], pageLength: 25, language: { searchPlaceholder: "Search", emptyTable: "..." }, dom: <footer string>, columnDefs: [ ... ], "initComplete": function (settings, json) { $("#kt_subheader_total").html(...) } });`
   - Search: `$('#kt_subheader_search_input').on('keyup', ...)`: `table.search(value).draw()`, then the total from `table.page.info().recordsDisplay`.
   - Popup: `$(document).on("click", ".showModal", ...)`: `$.get(url)` puts the HTML in `#menu-modal-dialog` and shows the modal.
   - Actions: `$(document).on("click", "button.js-post", ...)`: `$.ajax` POST to `data-url` with `data-field` = `data-value`; confirm if `data-confirm`; toast `data-success`; reload.
   - Toggles: `$(document).on("change", "input.js-toggle", ...)`: `$.ajax` POST with `data-field`/`data-value` and `data-name` = checked; toast `data-on` or `data-off`; reload.
   - Reload: `$(document).on('<module>.added <module>.edited', ...)`: `ajax.reload(null, false)`. The popup's `onSuccess` triggers the event named in its form's `data-event`.

**Footer string** (`dom`): `<'row'><'row'<'col-sm-12'tr>><'row'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7 dataTables_pager'lp>>`

**Layout and assets**:
- Historical (before the single layout, 2026-12-28; now see `_AppLayout.cshtml`). Scripts for the operations shell (`isOpsShell` in `_Layout.cshtml`), in this order: the theme scripts bundle (jQuery 3.4.1 and Bootstrap 4 modal and toast code, plus KTUtil and KTApp), DataTables, Toastr, unobtrusive AJAX.
- Stylesheets: the theme bundle (`lib/theme/styles/plugins.bundle.css` and `style.bundle.css`, which holds Bootstrap 4.5.3), `utilities.css` (gap, font-weight, gutter and row-column classes that Bootstrap 4 lacks), Font Awesome, `site.css`, `chrome.css`, and for tables `lib/datatables/datatables.bundle.css`.
- Historical: the font was set on `:root` in the deleted `site.css`. The Metronic theme sets it now.

## 6. Mail

- Send one message through `IEmailService.SendAsync(model)`. The service renders and sends it.
- Each email has a model class that derives from `BaseEmailModel`, and a Razor view at `DineBook.Email/Views/Emails/<ModelName>/`.
- Rendering: `IRazorViewToStringRenderer.RenderViewToStringAsync(viewPath, model)` returns the HTML body. `EmailService.RenderAsync` builds an `EmailMessage(To, Subject, HtmlBody)`.
- Delivery: `IEmailSender.SendAsync(message)`. The Brevo implementation sends it; the disabled one logs and does nothing (used in development). A send that the provider rejects throws; the caller decides whether that matters.
- Subjects and short text: `DineBook.Application/Services/EmailText.cs`.
- Do not build HTML strings in code. Put the markup in the view.

## 7. Application services and business rules

- A service holds the rule and the transaction. A page calls the service; the page does not repeat the rule.
- Each write checks the signed-in location first. Child rows are checked against their parent before the change.
- Services take `restaurantId` and `locationId` as parameters. They never read the request.
- Services return domain results, or throw `DomainException` with a message the user can read.
- Register each service in `DineBook.Application/DependencyInjection/IServiceCollectionExtensions.cs` with `AddScoped`.

## 8. Data access

- One `ApplicationDbContext` (`DineBook.Infrastructure/Database/`), registered by the infrastructure dependency-injection setup.
- Reads in a page use `AsNoTracking()`. Filter by restaurant and location in the query.
- Child rows (dish sizes, choices, options, time windows) are reached through their parent's navigation, filtered on the parent's location.
- Booking-setting rows (`LocationDepositRule`, `LocationTableSize`) have no DbSet; reach them with `_applicationDbContext.Set<T>()` through `LocationSetting`.

## 9. Background work and infrastructure

- Hosted services in `DineBook.Web.Admin/Infrastructure/`: `ReservationHoldExpiryService`, `RefundRetryService`, `SecurityLogCleanupService`. Each runs on a timer and must not throw out of its loop.
- Payments: `DineBook.Payments` (Cashfree) is called through `IPaymentService`. Secrets are protected with `PaymentSecretProtector`.
- Security: the antiforgery cookie is `DineBook.Antiforgery`, the header is `RequestVerificationToken`, and cookies are strict. Threat checks are in `ThreatDetector`.
- Errors: `GlobalExceptionHandler` logs unexpected errors; `AdminAlerter` sends alerts to administrators.

## 10. Deliberate differences from the reference style

- The antiforgery header is `RequestVerificationToken` (set in `Startup.cs`).
- `esc()` is used, so user data cannot inject markup.
- The popup is moved to `body` on load, so its backdrop covers the sidebar.
- Confirmations use `window.confirm`, because the app has no SweetAlert.
- Bootstrap 4 is used, with its jQuery modal and toast API (`$(el).modal(...)`, `$(el).toast(...)`).
- Success and error messages use toastr. Swal is not used.

## 11. Checklist before a page is finished

- Razor pages and page models use explicit types, not `var`.
- Notifications use `toastr`, not SweetAlert or `window.showToast`.
- Classes are Metronic and Bootstrap 4 classes, with no custom prefixes.

- No reference-project name in any code, comment, or document.
- Razor header has only the title (plus a documented layout flag).
- The page script is inline with the nonce, and has no `href="#"` on any link.
- The popup has its inline callback script, and has `data-success`.
- Every handler returns `Ok()` or throws `DomainException`; none returns a message, and none checks `ModelState`.
- Every service call that writes checks the location first.
- Every inline script passes a syntax check.
- Bootstrap 4 only: no `data-bs-*`, `btn-close`, `form-select`, `text-bg-*`, `visually-hidden`, or `bootstrap.*` JavaScript.

# Designing staff and manager pages

Rules for the look and the behaviour of the operations pages (`Pages/Staff/`, the manager pages and the sidebar workspace). They follow the admin page structure described below. Every page uses one layout, `Pages/Shared/_AppLayout.cshtml`, which loads the Metronic theme only (`lib/theme`) with jQuery, DataTables and toastr. The page's shell comes from `ViewData["Shell"]`: `public`, `staff`, `admin` or `login`. The side menu for staff and admin is chosen by role in `_AppAside.cshtml`.

## Layout and folders

- One folder per area, with an `Index` page and popup pages beside it: `Pages/Staff/Tables/` (Index, Add, Edit) and `Pages/Staff/Settings/` (Index, Edit). Index is the page the sidebar opens (`asp-page="/Staff/Tables/Index"`).
- Keep each `@page` route absolute (`/{slug}/{locationSlug}/Staff/...`), so a moved file keeps its address.
- The shell is set by folder: `Pages/_ViewStart.cshtml` sets `public`, `Pages/Staff/_ViewStart.cshtml` sets `staff`, `Pages/Admin/_ViewStart.cshtml` sets `admin`. `Pages/Admin/Login.cshtml` sets `login`. Do not repeat the header or footer in a page.
- The layout shows the server message in `TempData["Toast"]` through toastr. A page with no restaurant or location to link to sets `ViewData["NoStaffNav"] = true`, which hides the side menu.

## Popups are pages

- A popup is its own Razor page with `Layout = null`, for example `Tables/Add.cshtml`. It is a form and nothing else: no `<html>`, no shared header.
- The index page opens it with a button that has `js-open-popup` and `data-modal-url="<Url.Page(...)>"`. The page script fetches the URL and puts the HTML in the modal (`#table-modal-dialog`), then shows it.
- The popup's `<form>` has `data-ajax="true"` and posts with `asp-page`, so it carries the antiforgery token.
- The page script posts the form with `fetch`, expects JSON `{ ok, message }`, closes the popup on success, shows the message, and refreshes the table in place (it fetches the current page and replaces `#tables-panel`).
- Handlers that a script calls return JSON through `ManagerPageModel.RunJsonAsync` (or `InvalidFormResult` for a bad form). Do not let a business rule redirect a script call: `DomainErrorPageFilter` redirects on a `DomainException`, which a fetch cannot follow. The handler catches the exception and returns HTTP 400 with the message.
- Do not use Bootstrap's `data-toggle="modal"` with an inline `<div class="modal">` per row. One modal per page, filled on demand.

## Page scripts

- Custom JavaScript goes in the page's own `@section Scripts { }`, Shared scripts in `wwwroot/js` are for things used by many pages outside the Menu folder (there are none now: every page script is inline with the CSP nonce). Menu pages keep their own script in their `Index.cshtml`.
- Wrap a page script in an IIFE. Find the page root by its id (for example `categories-page`) and attach listeners to that root, not to `document`. Every page loads in full, so the listeners are set up on each visit.
- Use event delegation on the page root (not on elements that a refresh replaces).
- Call the server with `fetch` and the `__RequestVerificationToken` field. Do not add a second AJAX library to a page.
- Check each script with `node --check` before the change is recorded.

## Look

- Use Bootstrap 4 classes only: `btn`, `btn-primary`, `btn-outline-secondary`, `form-control`, `custom-select`, `custom-control custom-switch`, `alert`, `card`, `modal`, `table`, and the utility classes (`mb-3`, `d-flex`, `gap-2`, `fw-bold`, `text-muted`).
- Do not write custom CSS classes (`mgr-*`, `st-*`, `ops-*`, `dbk-*`). Their stylesheets were deleted, so those classes do nothing. Do not add a stylesheet for one page.
- Do not write custom CSS for a page. If Bootstrap does not give a style that a page needs, ask first.
- DineBook uses Bootstrap 4.5.3 from the theme bundle in `wwwroot/lib/theme/`. Use the Bootstrap 4 names: `ml-*`, `mr-*`, `pl-*`, `pr-*` (not `ms-*` and `me-*`), `text-left` and `text-right`, `float-left` and `float-right`, `custom-select`, `sr-only`, `badge badge-*`, `close`, `data-toggle`, `data-target` and `data-dismiss`. The `gap-*`, `fw-*`, `g-*`, `row-cols-*` and `d-grid` classes come from `wwwroot/css/utilities.css`.
- Buttons: primary action `btn-primary`; secondary `btn-outline-secondary`; row actions `btn-sm btn-outline-primary` (edit) and `btn-outline-danger` (remove).
- Toggles are switches (`custom-control custom-switch`) that take effect at once; they post with script and refresh the row.
- A status is shown as a pill (`label label-inline`) in the status column. The switch that changes it sits in the Actions column, before Edit and Remove, not in the status column.
- Forms in popups: label above input, `form-text` for hints, and a `alert-danger` line for an error from the server.
- Modal footers: `modal-footer justify-content-end`, with Cancel (`btn-light`, `data-dismiss="modal"`) first and the primary action last, so the primary button is on the right.
- Required fields: do not write an asterisk by hand. `wwwroot/scripts/app.js` adds it after the label of any input with `data-val-required`, `data-val-requiredif` or `required`.
- Destructive actions ask first (`window.confirm`, as the Tables page does now).

## Saves use the sign-in location

- A manager's location is on the sign-in claim `location_id`. Every save reads it through `ManagerPageModel.SignedInLocationId` and uses it as the foreign key. Do not take a `locationId` from the form.

## Menu folders

- `Pages/Staff/Menu/` holds everything for the menu: `Index` (overview), one subfolder per table (Menus, Categories, Dishes, Sizes, Choices, Options, Times) with `Index`, `Add` and `Edit`, the shared message frame `_PopupFrame.cshtml`, and `MenuChecks.cs` (static checks). Each Index page carries its own popup script.

## Lists, popups and jQuery (menu pages)

- Lists use DataTables (`wwwroot/lib/datatables/jquery.dataTables.min.js` styled by the site CSS). The Razor page renders only the empty `<table>`; the page script loads rows from the page's `IndexData` JSON handler (`?handler=IndexData`).
- Razor has no `foreach` for lists or dropdowns. Dropdown options are `IEnumerable<SelectListItem>` built in the page model and bound with `asp-items`.
- Popups are Bootstrap modals (`#menu-modal`) that load a popup page with `$.get`. Popup forms post with jQuery `$.ajax` (`data-ajax-form`). On success the modal closes, the message shows, and the table reloads.
- jQuery is `wwwroot/lib/jquery/jquery.min.js` (3.4.1). It loads in `_AppLayout.cshtml`, not deferred, because the page scripts use it at once.
- Each page's script is in its own `Index.cshtml`, scoped to the page root (`<page>-page`).

## Server-side lists (menu and settings pages)

- The table is `serverSide: true` and posts to the page's own handler (`IndexData`, `RulesData`, `SizesData`) with `RequestVerificationToken` in the headers.
- The handler builds the query from the DbContext: a projection whose property names are the DataTables column names (camelCase), then `DataTablesPageAsync(rows, request, "searchable,columns")`.
- Edit URLs are built in the script from the table's `data-post-url` base and the row id.

## Frontend structure for staff pages (CSP-safe)

- Each staff page's jQuery is an inline page script in its own `.cshtml` (inside `<script nonce="...">`), written as page scripts: `$(function () { ... })`, `dataTable` with `ajax`/`columnDefs`, and `$(document).on` handlers.
- Razor puts the values the script needs on the page root as data attributes (`data-source`, `data-post-url`). The antiforgery token comes from the page's own `__RequestVerificationToken` input.
- No inline `<script>` blocks in staff pages. The production Content-Security-Policy is `script-src 'self'`, which blocks inline scripts.

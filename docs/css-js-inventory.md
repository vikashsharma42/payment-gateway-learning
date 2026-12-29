# CSS and JS inventory (Phase 1)

> **Historical (2026-12-27).** This inventory was taken before the migration. The custom CSS and JS files it lists were deleted in phases 3 to 5 (2026-12-28), except `wwwroot/js/rum.js`, which is kept. The layouts it names (`_Layout`, `_StaffLayout`, `_AdminLayout`, `_CustomerLayout`) are replaced by `_AppLayout`. Read it only as a record. See `changelog.md` for what changed.

Date: 2026-12-27. Scope: `DineBook.Web.Admin/wwwroot/css` and `wwwroot/js` (vendor files under `wwwroot/lib` are excluded and used only as the reference for "not custom").

**Status: inventory only. No code, style or script was changed, and nothing was deleted.** Phase 2 starts only after review.

## Method

- A Python script (kept outside the repo) read every `.cshtml` and `.cs` file under `Pages`, `ViewComponents` and `Infrastructure`, plus `_Layout.cshtml` and `_StaffLayout.cshtml`.
- Loading: direct `~/css/...` and `~/js/...` tags, `ViewData["PageCss"]`, and `ViewData["AuthStyles"]`. Conditions are read from the `@if` blocks in `_Layout.cshtml`.
- Classes: selectors in custom CSS that are not in any CSS under `wwwroot/lib`. A class counts as used when it appears in a `class` attribute, a `classList` call or an `addClass`-style string in a page or custom JS.
- Functions: names defined in custom JS (`function name(`, `name = function`, `window.name =`). A reference is any other use of the name in a page or another custom JS file.

**Limits:** matching is by text, not by parsing. A name such as `money` or `fill` can also match C# code or a different function, so a "used" result needs a manual check before anything is removed. Rows with the **Shared name** flag need that check first.

## Corrections to the Phase 1 brief

- `DineBook.API` and `DineBook.Tests` do not exist in this repo (the top-level projects are Application, Common, Domain, Email, Infrastructure, Payments, Pdf and Web). The changelog header says the same. Nothing in those projects is in scope.
- `BaseUserPageModel` does not exist. The base classes are `AppPageModel` (any signed-in user) and `ManagerPageModel` (manager pages), as `admin-page-structure.md` describes.
- The brief lists `Pages/Dashboard.cshtml` with the staff pages. It uses the shared `_Layout` (ops shell), not `_StaffLayout`. `Dashboard.cshtml` also sets `PageCss` to `staff-v2.css`.
- SweetAlert2 is already in `lib/theme/scripts/plugins.bundle.js`, so the Swal calls in Staff pages need no extra file.
- The `#CommonModal` id used in the brief is used by Staff pages (for example `Pages/Staff/Tables/Index.cshtml`).
- The Staff layout does not load any DineBook CSS or JS. The 29 Staff pages (`Pages/Staff/**`, plus `Staff/_ViewStart.cshtml`) use it through `_ViewStart`.
- `docs/designing.md` says "The reference theme is not used" under Look. That contradicts the current staff layout, which uses the Metronic theme. Record this in changelog during Phase 2.

## 1. Files and where they load

Two files are not loaded by any page or layout: `css/booking-detail.css` and `external/jquery.validate/jquery.unobtrusive-ajax.js`. They are candidates for removal.

Tags in `_Layout.cshtml` that are not DineBook files (Metronic, DataTables, Toastr, Font Awesome, amCharts, Alpine) are excluded from this table.

"`PageCss` on N page(s)" lists the pages that set the value. "direct tag" means a page includes the file in its own markup.

| File | Kind | Bytes | Loaded by | Condition |
|---|---|---:|---|---|
| `css/admin-dashboard.css` | CSS | 2,828 | `PageCss` on 5 page(s): `Admin/Dashboard.cshtml`, `Admin/Orders.cshtml`, `Admin/Reports.cshtml`, `Admin/Reservations.cshtml`, `Admin/Settings.cshtml` | - |
| `css/admin-forms.css` | CSS | 3,175 | `PageCss` on 7 page(s): `Admin/Index.cshtml`, `Admin/Restaurants/Customers.cshtml`, `Admin/Restaurants/Index.cshtml`, `Admin/Restaurants/Locations.cshtml`, `Admin/Restaurants/Menu.cshtml`, `Admin/Restaurants/Staff.cshtml`, `Admin/Restaurants/Tables.cshtml` | - |
| `css/admin-ops.css` | CSS | 1,870 | `PageCss` on 2 page(s): `Admin/Monitoring/Index.cshtml`, `Admin/Payments.cshtml` | - |
| `css/admin-theme.css` | CSS | 32,335 | `_Layout.cshtml` | admin or manager shell |
| `css/admin-wizard.css` | CSS | 7,581 | `PageCss` on 2 page(s): `Admin/Restaurants/Add.cshtml`, `Admin/Restaurants/Edit.cshtml` | - |
| `css/auth.css` | CSS | 7,705 | `_Layout.cshtml`; `AuthStyles` | only when a page sets `AuthStyles` (`Admin/Login.cshtml`, `Restaurants/LocationLogin.cshtml`, `Restaurants/Registration.cshtml`) |
| `css/book-page.css` | CSS | 8,012 | `PageCss` on 1 page(s): `Restaurants/Book.cshtml` | - |
| `css/booking-detail-v2.css` | CSS | 5,481 | `PageCss` on 1 page(s): `Reservations/Details.cshtml` | - |
| `css/booking-detail.css` | CSS | 10,792 | **not loaded anywhere** | - |
| `css/checkout-page.css` | CSS | 3,766 | `PageCss` on 1 page(s): `Checkout.cshtml` | - |
| `css/chrome.css` | CSS | 18,847 | `_Layout.cshtml` | always |
| `css/customer-home.css` | CSS | 4,166 | `PageCss` on 1 page(s): `Customer/Index.cshtml` | - |
| `css/dining.css` | CSS | 7,020 | `PageCss` on 1 page(s): `Customer/Reservations.cshtml` | - |
| `css/guest-pages.css` | CSS | 5,839 | `PageCss` on 2 page(s): `Restaurants/Bookings.cshtml`, `Restaurants/OrderDetails.cshtml` | - |
| `css/location.css` | CSS | 1,807 | `PageCss` on 1 page(s): `Restaurants/Location.cshtml` | - |
| `css/payment-result.css` | CSS | 2,894 | `PageCss` on 1 page(s): `Payments/Result.cshtml` | - |
| `css/payments.css` | CSS | 4,518 | `PageCss` on 1 page(s): `Customer/Payments.cshtml` | - |
| `css/performance.css` | CSS | 2,676 | `PageCss` on 1 page(s): `Admin/Performance/Index.cshtml` | - |
| `css/profile.css` | CSS | 1,428 | `PageCss` on 1 page(s): `Restaurants/Profile.cshtml` | - |
| `css/restaurant-details.css` | CSS | 4,445 | `PageCss` on 1 page(s): `Admin/Restaurants/Details.cshtml` | - |
| `css/restaurant-pages.css` | CSS | 1,984 | `PageCss` on 2 page(s): `Restaurants/Index.cshtml`, `Restaurants/Menu.cshtml` | - |
| `css/site.css` | CSS | 96,223 | `_Layout.cshtml` | always |
| `css/staff-v2.css` | CSS | 11,097 | `PageCss` on 2 page(s): `Dashboard.cshtml`, `NotAssigned.cshtml` | - |
| `css/type-calm.css` | CSS | 1,439 | `_Layout.cshtml` | always (inside `#page-styles`) |
| `css/utilities.css` | CSS | 2,316 | `_Layout.cshtml` | always |
| `js/address-select.js` | JS | 5,253 | direct tag in 3 file(s): `Admin/Restaurants/Add.cshtml`, `Admin/Restaurants/Edit.cshtml`, `Admin/Restaurants/Locations.cshtml` | - |
| `js/admin-charts.js` | JS | 7,601 | `_Layout.cshtml` | admin or operations (Manager/Staff) shell |
| `js/admin-refund.js` | JS | 599 | direct tag in 1 file(s): `Admin/Payments.cshtml` | - |
| `js/app.js` | JS | 3,653 | `_Layout.cshtml` | always |
| `js/auto-submit.js` | JS | 348 | direct tag in 2 file(s): `Admin/Restaurants/Menu.cshtml`, `Admin/Restaurants/Tables.cshtml` | - |
| `js/booking-summary.js` | JS | 16,229 | direct tag in 1 file(s): `Restaurants/Book.cshtml` | - |
| `js/boot.js` | JS | 346 | `_Layout.cshtml` | always |
| `js/celebrate.js` | JS | 1,752 | `_Layout.cshtml` | always |
| `js/checkout.js` | JS | 2,261 | direct tag in 1 file(s): `Checkout.cshtml` | - |
| `js/email-availability.js` | JS | 3,487 | direct tag in 1 file(s): `Restaurants/Registration.cshtml` | - |
| `js/form-validation.js` | JS | 6,132 | `_Layout.cshtml` | always |
| `js/img-fallback.js` | JS | 1,462 | direct tag in 4 file(s): `Customer/Reservations.cshtml`, `Reservations/Details.cshtml`, `Restaurants/Location.cshtml`, `Restaurants/Menu.cshtml` | - |
| `js/media-reveal.js` | JS | 2,462 | `_Layout.cshtml` | always |
| `js/menu-cart.js` | JS | 12,823 | direct tag in 1 file(s): `Reservations/Details.cshtml` | - |
| `js/menu-chips.js` | JS | 6,697 | direct tag in 2 file(s): `Reservations/Details.cshtml`, `Restaurants/Menu.cshtml` | - |
| `js/modal-open.js` | JS | 326 | `_Layout.cshtml` | always |
| `js/password-strength.js` | JS | 895 | direct tag in 1 file(s): `Restaurants/Registration.cshtml` | - |
| `js/password-toggle.js` | JS | 1,105 | direct tag in 1 file(s): `Restaurants/Registration.cshtml` | - |
| `js/pay-deposit.js` | JS | 3,871 | `_Layout.cshtml` | always |
| `js/phone-field.js` | JS | 9,740 | `_Layout.cshtml` | always |
| `js/print.js` | JS | 317 | direct tag in 1 file(s): `Restaurants/OrderDetails.cshtml` | - |
| `js/required-marks.js` | JS | 1,998 | `_Layout.cshtml` | always |
| `js/rum.js` | JS | 12,115 | `_Layout.cshtml` | only when monitoring is enabled and the sample rate is above zero |
| `js/sidebar-toggle.js` | JS | 1,653 | `_Layout.cshtml` | always |
| `js/table-pager.js` | JS | 3,546 | `_Layout.cshtml` | admin shell only |
| `js/ux.js` | JS | 7,304 | `_Layout.cshtml` | always |
| `js/wizard.js` | JS | 10,421 | direct tag in 2 file(s): `Admin/Restaurants/Add.cshtml`, `Admin/Restaurants/Edit.cshtml` | - |
| `external/jquery.validate/jquery.unobtrusive-ajax.js` | JS | 19,689 | **not loaded anywhere** | - |


## 2. Custom CSS classes used by pages (defined only in custom CSS)

Classes defined in custom CSS and not in lib CSS: 990. Used by at least one page: 605. Defined but not found in any page or JS: 353.

| Class | Defined in | Used by (pages / shared files) |
|---|---|---|
| `.admin-topbar-avatar` | admin-theme.css, chrome.css | `Pages/Shared/_Layout.cshtml` |
| `.admin-topbar-bell` | admin-theme.css, chrome.css | `Pages/Shared/_Layout.cshtml` |
| `.admin-topbar-name` | admin-theme.css, chrome.css | `Pages/Shared/_Layout.cshtml` |
| `.admin-topbar-search` | admin-theme.css | `Pages/Shared/_Layout.cshtml` |
| `.admin-topbar-user` | admin-theme.css, chrome.css | `Pages/Shared/_Layout.cshtml` |
| `.af-card` | admin-forms.css, admin-theme.css, chrome.css | `Pages/Admin/Index.cshtml`, `Pages/Admin/Restaurants/Customers.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml`, `Pages/Admin/Restaurants/Menu.cshtml` (+2 more) |
| `.app-content` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.app-layout` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.app-sidebar` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNav.cshtml` |
| `.auth-brand` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-brand-dot` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-error` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-eye` | site.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-eye-off` | site.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-foot` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-form-side` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-grid` | auth.css | `Pages/Restaurants/Registration.cshtml` |
| `.auth-heading` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-hint` | auth.css | `Pages/Restaurants/Registration.cshtml` |
| `.auth-icon` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-input-wrap` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-kicker` | auth.css, site.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-label` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-lede` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-panel` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-panel--wide` | auth.css | `Pages/Restaurants/Registration.cshtml` |
| `.auth-scene` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-screen` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-stack` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-strength` | auth.css | `Pages/Restaurants/Registration.cshtml` |
| `.auth-strength-label` | auth.css | `Pages/Restaurants/Registration.cshtml` |
| `.auth-submit` | auth.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-table` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-tagline` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.auth-toggle` | auth.css, site.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.avatar` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.b-good` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.b-mid` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.b-poor` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.bd` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-alert` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-alert-soft` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-alert-text` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-back` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-cancel-row` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-change` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-change-form` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-code` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-date` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-due-amount` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-facts` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-head` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-kicker` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-label` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-manage` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-manage-note` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-manage-title` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-muted` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next-action` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next-label` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next-sub` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next-text` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-next-title` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-order` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-order-due` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-order-head` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-order-no` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-order-table` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-orders` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-section-title` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-status` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-ticket` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-time` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-title` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-top` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bd-when` | booking-detail-v2.css | `Pages/Reservations/Details.cshtml` |
| `.bill-row` | site.css | `Pages/Customer/Reservations.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.bill-summary` | site.css | `Pages/Customer/Reservations.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.bill-total` | site.css | `Pages/Customer/Reservations.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.bk` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-actions-row` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-aside` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-aside-list` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-card` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-card-title` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-col` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-col-left` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-col-right` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-counter-row` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-credit` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-day-form` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-deposit` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-deposit-amount` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-deposit-label` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-deposit-terms` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-deposit-total` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-empty` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-field` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-fieldset` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-filter-grid` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-filters` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-footer` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-form` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-hero` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-kicker` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-layout` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-lead` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-muted` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-note` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-party` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-perks` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-requests` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-review-head` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-show-times` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-signin` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-stale` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-stale-title` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-step` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-summary` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-summary-row` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-title` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-type-group` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-type-name` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-type-option` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.bk-type-range` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.booking-kicker` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.booking-panel` | book-page.css, site.css | `Pages/Restaurants/Book.cshtml` |
| `.booking-steps` | site.css | `Pages/Shared/_BookingSteps.cshtml` |
| `.booking-steps-num` | site.css | `Pages/Shared/_BookingSteps.cshtml` |
| `.booking-times` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.brand-mark` | admin-theme.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.btn-brand` | admin-theme.css, chrome.css, site.css | `Pages/Admin/Index.cshtml`, `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Admin/Restaurants/Index.cshtml` (+16 more) |
| `.btn-check` | book-page.css | `Pages/Restaurants/Book.cshtml` |
| `.btn-menu` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.cart` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-count` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-empty` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-footer` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.cart-grand` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-head` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-hint` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-list` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-mobile-bar` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-mobile-summary` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.cart-note` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.cart-title` | site.css | `Pages/Reservations/Details.cshtml` |
| `.cart-totals` | site.css | `Pages/Reservations/Details.cshtml` |
| `.ck-amount` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-amount-label` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-crumbs` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-details` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-eyebrow` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-head` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-item-cat` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-item-name` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-layout` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-minimum` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-minimum-note` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-note` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-panel` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-panel-title` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-pay` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-pay-btn` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-ref` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-row` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-row-credit` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-row-due` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-row-strong` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-sub` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-summary` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-table` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-table-wrap` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-title` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-totals` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.ck-trust` | checkout-page.css | `Pages/Checkout.cshtml` |
| `.customer-brand` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.customer-header` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.customer-header-inner` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.customer-main` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.customer-nav` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.customer-signout` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.date-chip` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.date-chip-date` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.date-chip-day` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.date-chips` | book-page.css, site.css | `Pages/Restaurants/Book.cshtml` |
| `.dbk-activity` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-activity-dot` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml` |
| `.dbk-activity-item` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-activity-text` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-activity-time` | admin-theme.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-activity-title` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-amchart` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-amount` | site.css | `Pages/Admin/Performance/Index.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-chart-body` | admin-theme.css | `Pages/Admin/Orders.cshtml` |
| `.dbk-chart-canvas` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-chart-head` | admin-theme.css | `Pages/Admin/Orders.cshtml` |
| `.dbk-chart-note` | admin-dashboard.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-chart-panel` | admin-theme.css | `Pages/Admin/Orders.cshtml` |
| `.dbk-code` | site.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Performance/Index.cshtml` (+1 more) |
| `.dbk-empty` | site.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+2 more) |
| `.dbk-hero` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-hero-img` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-hero-sub` | chrome.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-hero-text` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-hero-title` | chrome.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-kpi` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-kpi--amber` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-kpi--rose` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+3 more) |
| `.dbk-kpi--sand` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` (+3 more) |
| `.dbk-kpi-foot` | chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Dashboard.cshtml` |
| `.dbk-kpi-icon` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-kpi-label` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-kpi-value` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-kpis` | admin-theme.css, chrome.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+4 more) |
| `.dbk-list` | site.css | `Pages/Admin/Performance/Index.cshtml` |
| `.dbk-list-item` | site.css | `Pages/Admin/Performance/Index.cshtml` |
| `.dbk-list-main` | site.css | `Pages/Admin/Performance/Index.cshtml` |
| `.dbk-list-meta` | site.css | `Pages/Admin/Performance/Index.cshtml` |
| `.dbk-muted` | admin-theme.css, site.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+6 more) |
| `.dbk-overview` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-page-top` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` (+3 more) |
| `.dbk-panel` | admin-theme.css, site.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Performance/Index.cshtml` (+1 more) |
| `.dbk-panel-head` | admin-theme.css, site.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+2 more) |
| `.dbk-panel-title` | site.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml` (+2 more) |
| `.dbk-period` | admin-theme.css | `Pages/Admin/Orders.cshtml` |
| `.dbk-period-btn` | admin-theme.css | `Pages/Admin/Orders.cshtml` |
| `.dbk-pill` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reservations.cshtml` (+5 more) |
| `.dbk-pill--danger` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.dbk-pill--success` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.dbk-range` | admin-theme.css | `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Reports.cshtml` |
| `.dbk-revenue` | admin-theme.css | `Pages/Admin/Dashboard.cshtml` |
| `.dbk-search` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.dbk-settings` | admin-theme.css | `Pages/Admin/Settings.cshtml` |
| `.dbk-settings-card` | admin-theme.css | `Pages/Admin/Settings.cshtml` |
| `.dbk-settings-link` | admin-theme.css | `Pages/Admin/Settings.cshtml` |
| `.dbk-settings-list` | admin-theme.css | `Pages/Admin/Settings.cshtml` |
| `.dbk-settings-nav` | admin-theme.css | `Pages/Admin/Settings.cshtml` |
| `.dbk-share` | admin-theme.css | `Pages/Admin/Reports.cshtml` |
| `.dbk-size-picker` | chrome.css | `Pages/Admin/Payments.cshtml` |
| `.dbk-tab` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reservations.cshtml` |
| `.dbk-table` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reservations.cshtml` |
| `.dbk-table-card` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reservations.cshtml` (+1 more) |
| `.dbk-tabs` | admin-theme.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Reservations.cshtml` |
| `.dbk-title` | admin-theme.css, site.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Reports.cshtml` (+3 more) |
| `.dbk-toolbar` | admin-theme.css | `Pages/Admin/Payments.cshtml`, `Pages/Admin/Restaurants/Index.cshtml` |
| `.dbk-toolbar--end` | admin-theme.css | `Pages/Admin/Payments.cshtml` |
| `.dining-card` | site.css | `Pages/Customer/Reservations.cshtml` |
| `.dish-card` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-card-body` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-card-desc` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-card-media` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-card-name` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-card-price` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-fallback` | site.css | `Pages/Customer/Reservations.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.dish-grid` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.dish-img` | dining.css, site.css | `Pages/Customer/Reservations.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.dn-actions` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-bill` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-bill-actions` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-bill-summary` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-card` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-card-top` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-date` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-dot` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-empty` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-empty-icon` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-empty-title` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-eyebrow` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-food` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-food-title` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-footnote` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-group` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-head` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-main` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-meta` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-name` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-name-row` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-note-danger` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-paid-note` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-settle` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-settle-fill` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-settle-label` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-settle-track` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-sub` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-summary` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-summary-item` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-summary-label` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-table` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-title` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.dn-when` | dining.css | `Pages/Customer/Reservations.cshtml` |
| `.form-label` | book-page.css, site.css, staff-v2.css | `Pages/Admin/Performance/Index.cshtml`, `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml` (+10 more) |
| `.fw-semibold` | utilities.css | `Pages/Customer/Reservations.cshtml`, `Pages/Reservations/Details.cshtml`, `Pages/Restaurants/OrderDetails.cshtml`, `Pages/Staff/Settings/Edit.cshtml` |
| `.g-2` | utilities.css | `Pages/Admin/Performance/Index.cshtml`, `Pages/Admin/Restaurants/Menu.cshtml`, `Pages/Shared/_CheckGroup.cshtml` |
| `.g-3` | utilities.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml`, `Pages/Admin/Restaurants/Staff.cshtml` (+4 more) |
| `.g-4` | utilities.css | `Pages/Admin/Performance/Index.cshtml` |
| `.gap-2` | utilities.css | `Pages/Admin/Index.cshtml`, `Pages/Admin/Restaurants/Menu.cshtml`, `Pages/Admin/Restaurants/Tables.cshtml`, `Pages/Restaurants/Location.cshtml` (+4 more) |
| `.gap-3` | utilities.css | `Pages/Customer/Reservations.cshtml` |
| `.gp-actions` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-back` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-badges` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-card` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-card-head` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-card-title` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-crumbs` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-dish` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-empty` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-empty-icon` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-empty-title` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-eyebrow` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-facts` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-head` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-head-row` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-layout` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-main` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-note` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-receipt` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-side` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-sub` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-table` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-timeline` | guest-pages.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-title` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.gp-when-day` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.gp-when-time` | guest-pages.css | `Pages/Restaurants/Bookings.cshtml` |
| `.guest-count` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.guest-step` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.guest-stepper` | site.css | `Pages/Restaurants/Book.cshtml` |
| `.has-toggle` | auth.css, site.css | `Pages/Admin/Login.cshtml`, `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.header-location` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.home-eyebrow` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-greeting` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link-arrow` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link-icon` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link-note` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link-text` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-link-title` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-links` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next-body` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next-date` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next-link` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next-title` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-next-when` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-section-title` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-stat` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-stat-label` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-stat-value` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-stats` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-sub` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.home-title` | customer-home.css | `Pages/Customer/Index.cshtml` |
| `.how-step` | location.css, site.css | `Pages/Restaurants/Location.cshtml` |
| `.how-step-num` | location.css, site.css | `Pages/Restaurants/Location.cshtml` |
| `.how-steps` | location.css, site.css | `Pages/Restaurants/Location.cshtml` |
| `.is-action` | booking-detail-v2.css, booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.is-active` | admin-theme.css, chrome.css, site.css, staff-v2.css | `Pages/Admin/Monitoring/Index.cshtml`, `Pages/Admin/Orders.cshtml`, `Pages/Admin/Settings.cshtml`, `Pages/Dashboard.cshtml` |
| `.is-cancelled` | guest-pages.css, site.css | `Pages/Restaurants/OrderDetails.cshtml` |
| `.is-closed` | site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.is-current` | admin-forms.css, admin-wizard.css, guest-pages.css, site.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.is-done` | admin-forms.css, admin-wizard.css, booking-detail-v2.css, guest-pages.css, site.css | `Pages/Admin/Index.cshtml`, `Pages/Reservations/Details.cshtml`, `Pages/Restaurants/OrderDetails.cshtml` |
| `.link-brand` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.location-address` | site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.location-chevron` | chrome.css, site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.location-icon` | site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.location-name` | site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.location-picker` | chrome.css, site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.location-pill` | chrome.css, site.css | `Pages/Shared/Components/LocationPill/Pill.cshtml` |
| `.location-pill-caret` | chrome.css, site.css | `Pages/Shared/Components/LocationPill/Pill.cshtml` |
| `.location-row` | chrome.css, site.css | `Pages/Shared/Components/LocationPill/Picker.cshtml` |
| `.logout-icon` | chrome.css, site.css | `Pages/Shared/_ConfirmModal.cshtml` |
| `.logout-modal` | chrome.css, site.css | `Pages/Shared/_ConfirmModal.cshtml` |
| `.media-skel` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Restaurants/Location.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card` | restaurant-pages.css, site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card-body` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card-desc` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card-media` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card-name` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-card-price` | restaurant-pages.css, site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-chip` | restaurant-pages.css, site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-chip-list` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-chip-media` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-chips` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-chips-sticky` | site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-grid` | booking-detail.css, restaurant-pages.css, site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.menu-layout` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.menu-order` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.menu-section-title` | restaurant-pages.css, site.css | `Pages/Reservations/Details.cshtml`, `Pages/Shared/_MenuGrid.cshtml` |
| `.min-w-0` | chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.nav-group-label` | admin-theme.css, chrome.css, site.css, type-calm.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.notice-icon` | restaurant-pages.css, site.css | `Pages/Restaurants/Index.cshtml` |
| `.notice-kicker` | site.css | `Pages/Restaurants/Index.cshtml` |
| `.notice-panel` | restaurant-pages.css, site.css | `Pages/Restaurants/Index.cshtml` |
| `.notice-text` | site.css | `Pages/Restaurants/Index.cshtml` |
| `.notice-title` | site.css | `Pages/Restaurants/Index.cshtml` |
| `.oc-body` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-chart` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-head` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-note` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-panel` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-period` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-period-btn` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.oc-title` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.open-status` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.open-status-dot` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.order-detail` | site.css | `Pages/Customer/Reservations.cshtml` |
| `.order-detail-row` | site.css | `Pages/Customer/Reservations.cshtml` |
| `.page-stagger` | admin-theme.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.pay-bar-fill` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-bar-label` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-bar-row` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-bar-track` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-bar-value` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-bars` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-card` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-card-title` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-empty` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-empty-icon` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-empty-title` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-eyebrow` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-head` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-ref` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-status-dot` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-sub` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-summary` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-table` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-table-wrap` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-title` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-total` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.pay-total-note` | payments.css | `Pages/Customer/Payments.cshtml` |
| `.perf-band` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpi` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpi-label` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpi-note` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpi-top` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpi-value` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-kpis` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-marker` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.perf-rating` | performance.css | `Pages/Admin/Performance/Index.cshtml` |
| `.pf-actions` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-alert` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-card` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-eyebrow` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-field` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-grid` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-head` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-section` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-section-title` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-sub` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.pf-title` | profile.css | `Pages/Restaurants/Profile.cshtml` |
| `.phone-country` | site.css | `Pages/Shared/_PhoneField.cshtml` |
| `.phone-field` | admin-wizard.css, site.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml`, `Pages/Restaurants/Profile.cshtml` (+1 more) |
| `.phone-national` | admin-wizard.css, site.css | `Pages/Shared/_PhoneField.cshtml` |
| `.plate` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.pr` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-actions` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-amount` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-badge` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-detail` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-facts` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-headline` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.pr-status-pill` | payment-result.css | `Pages/Payments/Result.cshtml` |
| `.preorder` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.preorder-intro` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.preorder-title` | booking-detail.css | `Pages/Reservations/Details.cshtml` |
| `.qty-add` | site.css | `Pages/Reservations/Details.cshtml` |
| `.qty-btn` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.qty-control` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.qty-stepper` | site.css | `Pages/Reservations/Details.cshtml` |
| `.qty-value` | booking-detail.css, site.css | `Pages/Reservations/Details.cshtml` |
| `.quick-book` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.quick-book-fields` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.quick-book-text` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.rd-address` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-badge` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-badges` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-card` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-chip` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-chips` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-facts` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-grid` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-hero` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-hero-body` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-muted` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-tabs` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-title` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.rd-wide` | restaurant-details.css | `Pages/Admin/Restaurants/Details.cshtml` |
| `.restaurant-title` | chrome.css, site.css | `Pages/Shared/_RestaurantHeader.cshtml` |
| `.risk-meter` | admin-ops.css | `Pages/Admin/Monitoring/Index.cshtml` |
| `.rst-actions` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-badges` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-body` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-card` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-facts` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-grid` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-icon` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-link` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-name` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-photo` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-sub` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.rst-tag` | admin-theme.css | `Pages/Admin/Restaurants/Index.cshtml` |
| `.secure-badge` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.setup-progress` | admin-forms.css | `Pages/Admin/Index.cshtml` |
| `.setup-steps` | admin-forms.css | `Pages/Admin/Index.cshtml` |
| `.side-chevron` | chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.side-group` | chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.side-label` | chrome.css, type-calm.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.side-link` | admin-theme.css, chrome.css, site.css, type-calm.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.side-logout` | admin-theme.css, chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.side-sub` | chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-brand` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-collapse` | admin-theme.css, chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-footer` | chrome.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-open` | chrome.css | `Pages/Shared/_Layout.cshtml` |
| `.sidebar-panel` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-scroll` | chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-signout` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-user` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-user-name` | admin-theme.css, chrome.css, site.css, type-calm.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.sidebar-user-role` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_SidebarNavBody.cshtml` |
| `.site-footer` | admin-theme.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.site-footer-brand` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.site-footer-copy` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.site-footer-inner` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.site-footer-tag` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.skip-link` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.slot-radio` | site.css | `Pages/Shared/_SlotGroup.cshtml` |
| `.st-address` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-card` | admin-theme.css, staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-card-title` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-action` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-actions` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-date` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-grid` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-location` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-main` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-role` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-dash-side` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-empty` | admin-theme.css, staff-v2.css | `Pages/Dashboard.cshtml`, `Pages/NotAssigned.cshtml` |
| `.st-empty-icon` | staff-v2.css | `Pages/Dashboard.cshtml`, `Pages/NotAssigned.cshtml` |
| `.st-empty-title` | staff-v2.css | `Pages/Dashboard.cshtml`, `Pages/NotAssigned.cshtml` |
| `.st-hero` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-hero-text` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-kicker` | admin-theme.css, staff-v2.css, type-calm.css | `Pages/Dashboard.cshtml` |
| `.st-kpi-link` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-muted` | staff-v2.css | `Pages/Dashboard.cshtml`, `Pages/NotAssigned.cshtml` |
| `.st-note` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-panel` | admin-theme.css, staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-panel-head` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-phone` | staff-v2.css | `Pages/Dashboard.cshtml` |
| `.st-title` | admin-theme.css, staff-v2.css, type-calm.css | `Pages/Dashboard.cshtml` |
| `.surface` | auth.css | `Pages/Restaurants/LocationLogin.cshtml`, `Pages/Restaurants/Registration.cshtml` |
| `.time-chip` | chrome.css, site.css | `Pages/Shared/_SlotGroup.cshtml` |
| `.time-grid` | chrome.css, site.css | `Pages/Shared/_SlotGroup.cshtml` |
| `.time-group-title` | book-page.css, site.css | `Pages/Restaurants/Book.cshtml` |
| `.topbar-context` | site.css | `Pages/Shared/_Layout.cshtml` |
| `.utility-actions` | site.css | `Pages/Error.cshtml`, `Pages/Logout.cshtml` |
| `.utility-actions--stack` | site.css | `Pages/Logout.cshtml` |
| `.utility-code` | site.css | `Pages/Error.cshtml` |
| `.utility-panel` | site.css | `Pages/Error.cshtml`, `Pages/Logout.cshtml` |
| `.utility-text` | site.css | `Pages/Error.cshtml`, `Pages/Logout.cshtml` |
| `.utility-title` | site.css | `Pages/Error.cshtml`, `Pages/Logout.cshtml` |
| `.venue-actions` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-dish-rail` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-dock` | site.css | `Pages/Restaurants/Location.cshtml`, `Pages/Restaurants/Menu.cshtml` |
| `.venue-facts` | location.css, site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-hero` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-hero-body` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-hero-image` | location.css, site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-kicker` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-lede` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.venue-title` | site.css | `Pages/Restaurants/Location.cshtml` |
| `.workspace-main` | admin-theme.css, chrome.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.workspace-topbar` | admin-theme.css, site.css | `Pages/Shared/_Layout.cshtml` |
| `.wz` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-anchor` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-aside` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-card` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-crumbs` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-feature` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-feature-icon` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-features` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-grid` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-head` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-head-icon` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-heading` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-help` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-icon-field` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-lead` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-main` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-nav` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-page` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-panel` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-photo` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-review` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-side` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-side-icon` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-spacer` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-span-2` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-split` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-step` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-step-label` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-step-num` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-steps` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-switch` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |
| `.wz-title` | admin-wizard.css | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` |

### 2b. Custom CSS classes not found in any page or JS (candidates for removal)

`.af-role`, `.af-step`, `.af-step-num`, `.af-steps`, `.auth-card`, `.auth-field-icon`, `.auth-field-row`, `.auth-form`, `.auth-form--wide`, `.auth-form-panel`, `.auth-links`, `.auth-media`, `.auth-media--admin`, `.auth-media--register`, `.auth-skip`, `.auth-split`, `.auth-sub`, `.auth-switch`, `.auth-title`, `.avail-badge`, `.back-link`, `.bill-remaining`, `.booking-actions`, `.booking-alert`, `.booking-alert-soft`, `.booking-aside`, `.booking-aside-list`, `.booking-cancel-row`, `.booking-card`, `.booking-change`, `.booking-change-form`, `.booking-code`, `.booking-date`, `.booking-due-amount`, `.booking-empty`, `.booking-facts`, `.booking-filter-date`, `.booking-filter-form`, `.booking-filter-guests`, `.booking-filter-submit`, `.booking-filters`, `.booking-head`, `.booking-hero`, `.booking-layout`, `.booking-manage`, `.booking-manage-closed`, `.booking-order`, `.booking-order-due`, `.booking-order-table`, `.booking-orders`, `.booking-orders-body`, `.booking-page`, `.booking-perks`, `.booking-signin`, `.booking-stale`, `.booking-status`, `.booking-summary`, `.booking-summary-row`, `.booking-ticket`, `.booking-time`, `.booking-title`, `.booking-top`, `.booking-when`, `.callout-card`, `.customer-shell`, `.d-grid`, `.date-block`, `.dbk-actions`, `.dbk-activity-dot--order`, `.dbk-activity-dot--paid`, `.dbk-activity-dot--payment`, `.dbk-badge`, `.dbk-badge--danger`, `.dbk-badge--success`, `.dbk-badge--warning`, `.dbk-bar-count`, `.dbk-bar-fill`, `.dbk-bar-row`, `.dbk-bar-track`, `.dbk-bars`, `.dbk-chart`, `.dbk-chart-canvas--donut`, `.dbk-charts`, `.dbk-count`, `.dbk-donut`, `.dbk-donut-wrap`, `.dbk-kicker`, `.dbk-kpi-foot--good`, `.dbk-legend`, `.dbk-page-head`, `.dbk-panels`, `.dbk-person`, `.dbk-person-avatar`, `.dbk-pill--neutral`, `.dbk-pill--warning`, `.dbk-quick`, `.dbk-quick-tile`, `.dbk-quicklink`, `.dbk-quicklinks`, `.dbk-section-title`, `.dbk-stat`, `.dbk-stat--attention`, `.dbk-stat-label`, `.dbk-stat-value`, `.dbk-stats`, `.dbk-swatch`, `.deposit-amount`, `.deposit-box`, `.dining-actions`, `.dining-facts`, `.dining-group`, `.dining-top`, `.directory-hero`, `.directory-kicker`, `.directory-lead`, `.directory-step`, `.directory-step-number`, `.directory-step-title`, `.directory-steps`, `.directory-title`, `.dish`, `.dish-price`, `.empty-state`, `.empty-state-icon`, `.error-code`, `.fact-grid`, `.flow-panel`, `.flow-panel-body`, `.fw-bold`, `.fw-medium`, `.fw-normal`, `.g-0`, `.gap-0`, `.gap-1`, `.gap-4`, `.gap-5`, `.hstack`, `.is-attention`, `.is-danger`, `.is-empty`, `.is-good`, `.is-met`, `.is-mid`, `.is-muted`, `.is-none`, `.is-open`, `.is-past`, `.is-poor`, `.is-short`, `.is-single`, `.is-status-awaitingmanagerconfirmation`, `.is-status-confirmed`, `.is-status-pendingpayment`, `.is-success`, `.is-warning`, `.is-wide`, `.link-light`, `.location-card`, `.location-card-title`, `.location-details`, `.md-group-title`, `.md-groups`, `.md-head`, `.md-kicker`, `.md-link`, `.md-link-hint`, `.md-link-name`, `.md-links`, `.md-stat`, `.md-stat--attention`, `.md-stat-label`, `.md-stat-value`, `.md-stats`, `.md-title`, `.menu-banner`, `.menu-banner-body`, `.menu-banner-desc`, `.menu-banner-image`, `.menu-banner-meta`, `.menu-banner-title`, `.menu-category`, `.menu-item-media`, `.menu-kicker`, `.mg-empty`, `.mg-head`, `.mg-kicker`, `.mg-panel`, `.mg-panel-title`, `.mg-stat`, `.mg-stat-value`, `.mg-stats`, `.mg-title`, `.mgr-empty`, `.mgr-head`, `.mgr-kicker`, `.mgr-mini-label`, `.mgr-panel`, `.mgr-panel-title`, `.mgr-readonly-grid`, `.mgr-settings-group-title`, `.mgr-sub`, `.mgr-tabs`, `.mgr-title`, `.mgr-two`, `.next-step`, `.next-step-action`, `.next-step-label`, `.next-step-sub`, `.next-step-text`, `.next-step-title`, `.ops-card`, `.ops-empty`, `.ops-empty-state`, `.ops-empty-text`, `.ops-empty-title`, `.ops-head`, `.ops-kicker`, `.ops-note`, `.ops-strip`, `.ops-table`, `.ops-tile`, `.ops-tile-label`, `.ops-tile-value`, `.ops-title`, `.order-timeline`, `.other-location`, `.other-location-go`, `.other-locations`, `.page-header`, `.page-heading`, `.page-hero`, `.pagination-links`, `.pay-amount`, `.pay-terms`, `.perf-trend-bar`, `.photo-credit`, `.pr-danger`, `.pr-muted`, `.pr-success`, `.pr-warning`, `.preorder-head`, `.price`, `.rd-badge-closed`, `.rd-badge-open`, `.rd-location`, `.rd-location-address`, `.rd-location-head`, `.rd-location-meta`, `.rd-location-name`, `.rd-pill`, `.rd-pill-production`, `.rd-pill-sandbox`, `.receipt`, `.result-amount`, `.result-card`, `.result-danger`, `.result-icon`, `.result-muted`, `.result-success`, `.result-warning`, `.risk-cell`, `.rs-actions`, `.rs-badges`, `.rs-card`, `.rs-card-head`, `.rs-facts`, `.rs-grid`, `.rs-initial`, `.rs-kpis`, `.rs-name`, `.rs-sub`, `.rst-tag--closed`, `.rst-tag--open`, `.sd-action`, `.sd-action--attention`, `.sd-action-label`, `.sd-action-link`, `.sd-action-value`, `.sd-actions`, `.sd-address`, `.sd-card`, `.sd-card-title`, `.sd-empty`, `.sd-grid`, `.sd-head`, `.sd-kicker`, `.sd-phone`, `.sd-switch`, `.sd-switch-field`, `.sd-table-item`, `.sd-table-label`, `.sd-table-list`, `.sd-table-seats`, `.sd-title`, `.setup-ring`, `.setup-ring-inner`, `.side-sub-link`, `.skel-line`, `.skel-line-short`, `.skeleton`, `.skeleton-card`, `.skeleton-line`, `.slot-clock`, `.slot-list`, `.slot-row`, `.slot-time`, `.st-action`, `.st-action-label`, `.st-action-link`, `.st-action-value`, `.st-actions`, `.st-chart-empty`, `.st-dash-role--manager`, `.st-dash-role--staff`, `.st-grid`, `.st-head`, `.st-layout`, `.st-line-qty`, `.st-lines`, `.st-order`, `.st-order-actions`, `.st-order-badges`, `.st-order-head`, `.st-order-id`, `.st-order-meta`, `.st-order-no`, `.st-orders`, `.st-page-head`, `.st-plan`, `.st-quick`, `.st-seat-dot`, `.st-seat-meta`, `.st-seat-table`, `.st-seat-tile`, `.st-switch`, `.st-switch-field`, `.st-table-item`, `.st-table-label`, `.st-table-list`, `.status-banner`, `.status-banner-danger`, `.status-banner-muted`, `.status-banner-success`, `.status-banner-warning`, `.step-number`, `.suggest-item`, `.suggest-list`, `.suggest-panel`, `.suggest-skel`, `.suggest-status`, `.summary-sticky`, `.trust-list`, `.vstack`


## 3. Custom JS functions and their references

A reference is any use of the name (a call, or a handler passed by name), counted in pages and in custom JS. The definition is not counted. **Shared name** is `yes` when the name is also defined in a vendor library or is a common JS or DOM word: a text match there may be a different function, so check it by hand before any change.

| Function | Defined in | Shared name | Referenced in pages | Referenced in other custom JS | Same-file refs |
|---|---|---|---|---|---|
| `addError` | rum.js | yes | - | - | 2 |
| `addHeading` | wizard.js | yes | - | - | 4 |
| `addRow` | wizard.js | yes | `Pages/Staff/Settings/Edit.cshtml` | - | 26 |
| `apply` | sidebar-toggle.js | yes | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Staff/Settings/Edit.cshtml` | - | 3 |
| `applyFilter` | phone-field.js | yes | - | - | 2 |
| `attach` | password-toggle.js | yes | - | - | 1 |
| `buildPicker` | phone-field.js | no | - | - | 1 |
| `buildRow` | menu-cart.js | no | - | - | 1 |
| `celebrate` | celebrate.js | yes | `Pages/Shared/_Layout.cshtml` | - | 1 |
| `change` | menu-cart.js | yes | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml`, `Pages/Admin/Settings.cshtml` (+11 more) | `address-select.js`, `admin-charts.js`, `auto-submit.js`, `booking-summary.js`, `email-availability.js`, `form-validation.js`, `menu-chips.js`, `phone-field.js`, `ux.js`, `wizard.js` | 7 |
| `check` | email-availability.js | yes | `Infrastructure/AjaxModelValidationFilter.cs`, `Infrastructure/SecurityMiddleware.cs`, `Pages/Admin/Orders.cshtml` (+21 more) | `admin-charts.js`, `app.js`, `form-validation.js`, `wizard.js` | 8 |
| `checkPhones` | wizard.js | no | - | - | 1 |
| `checkStale` | booking-summary.js | yes | - | - | 5 |
| `checkedValues` | wizard.js | yes | - | - | 3 |
| `choose` | phone-field.js | yes | `Pages/Reservations/Details.cshtml.cs`, `Pages/Restaurants/Book.cshtml`, `Pages/Restaurants/Book.cshtml.cs` (+1 more) | `booking-summary.js` | 3 |
| `chosenRadio` | booking-summary.js | yes | - | - | 2 |
| `clear` | ux.js | yes | - | - | 2 |
| `clearFeedback` | email-availability.js | yes | - | - | 2 |
| `close` | phone-field.js | yes | `Pages/Admin/Payments.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml`, `Pages/Admin/Restaurants/Locations.cshtml.cs` (+21 more) | `app.js` | 5 |
| `computeInp` | rum.js | no | - | - | 1 |
| `confirmAndPay` | booking-summary.js | no | - | - | 2 |
| `currentKey` | booking-summary.js | no | - | - | 2 |
| `currentSection` | menu-chips.js | no | - | - | 2 |
| `describeRequest` | rum.js | no | - | - | 1 |
| `digitsOf` | phone-field.js | yes | - | - | 3 |
| `draw` | admin-charts.js | yes | `Pages/Dashboard.cshtml` | - | 4 |
| `drawAll` | admin-charts.js | no | - | - | 3 |
| `errorFor` | form-validation.js | no | - | - | 2 |
| `escapeId` | required-marks.js | yes | - | - | 1 |
| `fail` | booking-summary.js | yes | - | `img-fallback.js` | 2 |
| `fetch` | rum.js | yes | `Infrastructure/ThreatDetector.cs`, `Pages/Staff/Tables/Add.cshtml.cs`, `Pages/Telemetry/Collect.cshtml.cs` | `address-select.js`, `booking-summary.js`, `email-availability.js`, `pay-deposit.js` | 3 |
| `field` | wizard.js | yes | `Infrastructure/DomainErrorPageFilter.cs`, `Infrastructure/SecurityMiddleware.cs`, `Infrastructure/ThreatDetector.cs` (+24 more) | `booking-summary.js`, `form-validation.js`, `password-toggle.js`, `phone-field.js`, `required-marks.js`, `ux.js` | 27 |
| `fieldsFor` | ux.js | no | - | - | 1 |
| `fieldsOf` | form-validation.js | no | - | - | 2 |
| `fill` | address-select.js | yes | `Infrastructure/ThreatDetector.cs`, `Pages/Admin/Restaurants/Index.cshtml`, `Pages/Customer/Payments.cshtml` (+4 more) | `admin-charts.js`, `phone-field.js` | 11 |
| `fillReview` | wizard.js | no | - | - | 1 |
| `findRoot` | admin-charts.js | no | - | - | 1 |
| `finishProgress` | ux.js | no | - | - | 2 |
| `flagImage` | phone-field.js | no | - | - | 2 |
| `flush` | rum.js | yes | - | - | 2 |
| `group` | phone-field.js | yes | `Pages/Admin/Orders.cshtml`, `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Edit.cshtml` (+38 more) | `form-validation.js`, `required-marks.js`, `table-pager.js`, `wizard.js` | 1 |
| `groupsOf` | phone-field.js, table-pager.js | no | - | - | 2 |
| `hasServerError` | wizard.js | no | - | - | 1 |
| `init` | img-fallback.js, password-toggle.js, phone-field.js, table-pager.js | yes | - | `rum.js` | 7 |
| `initSlotForm` | booking-summary.js | no | - | - | 2 |
| `insertRow` | menu-cart.js | yes | - | - | 1 |
| `isPostForm` | form-validation.js | no | - | - | 3 |
| `isRequired` | required-marks.js | no | - | - | 1 |
| `itemLabel` | menu-cart.js | no | - | - | 2 |
| `keepDateField` | booking-summary.js | no | - | - | 1 |
| `keepInRow` | menu-chips.js | no | - | - | 1 |
| `labelFor` | required-marks.js | no | - | - | 1 |
| `labelText` | form-validation.js | no | - | - | 1 |
| `lines` | wizard.js | yes | - | `boot.js` | 3 |
| `loadCashfree` | booking-summary.js, pay-deposit.js | no | - | - | 2 |
| `loadCities` | address-select.js | no | - | - | 2 |
| `loadStates` | address-select.js | no | - | - | 2 |
| `lockSpy` | menu-chips.js | no | - | - | 1 |
| `lookup` | email-availability.js | yes | - | - | 1 |
| `mark` | required-marks.js | yes | `Pages/Dashboard.cshtml`, `Pages/Shared/_SidebarNavBody.cshtml` | - | 4 |
| `markServerErrors` | ux.js | no | - | - | 1 |
| `maskPath` | rum.js | no | - | - | 1 |
| `measure` | menu-chips.js | yes | `Pages/Admin/Performance/Index.cshtml` | - | 5 |
| `messageSpan` | form-validation.js | no | - | - | 1 |
| `money` | menu-cart.js | no | `Infrastructure/RefundRetryService.cs`, `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Dashboard.cshtml.cs` (+7 more) | `admin-charts.js` | 11 |
| `move` | phone-field.js | yes | `Pages/Shared/_Layout.cshtml` | `menu-chips.js`, `ux.js` | 2 |
| `navbarHeight` | menu-chips.js | no | - | - | 2 |
| `navigationEntry` | rum.js | yes | - | - | 1 |
| `observe` | rum.js | yes | - | - | 4 |
| `offset` | menu-chips.js | yes | `Infrastructure/OrderChartBuilder.cs` | - | 3 |
| `onHidden` | rum.js | no | - | - | 2 |
| `onScroll` | menu-chips.js | yes | - | - | 1 |
| `open` | phone-field.js | yes | `Infrastructure/AppPageModel.cs`, `Infrastructure/SignInRedirect.cs`, `Pages/Admin/Index.cshtml` (+28 more) | `checkout.js`, `form-validation.js`, `menu-cart.js`, `modal-open.js`, `pay-deposit.js`, `sidebar-toggle.js`, `wizard.js` | 1 |
| `openConfirm` | ux.js | no | - | - | 1 |
| `openSections` | form-validation.js | no | - | - | 1 |
| `otherValue` | form-validation.js | no | - | - | 1 |
| `pageData` | rum.js | no | - | - | 1 |
| `phone` | wizard.js | yes | `Pages/Admin/Restaurants/Add.cshtml`, `Pages/Admin/Restaurants/Add.cshtml.cs`, `Pages/Admin/Restaurants/Customers.cshtml` (+21 more) | `phone-field.js` | 5 |
| `pick` | ux.js | yes | `Pages/Restaurants/Location.cshtml`, `Pages/Staff/Menu/Choices/Add.cshtml`, `Pages/Staff/Menu/Choices/Add.cshtml.cs` (+2 more) | - | 5 |
| `plural` | wizard.js | no | - | - | 5 |
| `post` | address-select.js, pay-deposit.js | yes | `Infrastructure/AppPageModel.cs`, `Infrastructure/DomainErrorPageFilter.cs`, `Infrastructure/SecurityMiddleware.cs` (+43 more) | `form-validation.js`, `modal-open.js` | 6 |
| `prepare` | form-validation.js | yes | - | - | 1 |
| `rangeOfSelectedType` | booking-summary.js | no | - | - | 2 |
| `read` | sidebar-toggle.js | yes | `Infrastructure/AppPageModel.cs`, `Pages/Admin/Settings.cshtml.cs`, `Pages/Checkout.cshtml.cs` (+6 more) | `app.js`, `menu-cart.js`, `menu-chips.js`, `rum.js` | 1 |
| `readConfig` | admin-charts.js | no | - | - | 1 |
| `recheck` | form-validation.js | no | - | - | 2 |
| `recordApi` | rum.js | no | - | - | 2 |
| `reformat` | phone-field.js | no | - | - | 3 |
| `refreshStepper` | booking-summary.js | no | - | - | 3 |
| `refreshSummaries` | wizard.js | no | - | - | 3 |
| `release` | pay-deposit.js | yes | - | `admin-charts.js` | 2 |
| `render` | table-pager.js | yes | `Pages/Staff/_ViewStart.cshtml` | `menu-cart.js` | 2 |
| `resolveSeries` | admin-charts.js | no | - | - | 1 |
| `restaurantParam` | email-availability.js | no | - | - | 1 |
| `reveal` | media-reveal.js | no | `Pages/Shared/_Layout.cshtml` | `password-toggle.js` | 3 |
| `round` | rum.js | yes | `Pages/Admin/Restaurants/Index.cshtml`, `Pages/Shared/_ConfirmModal.cshtml`, `Pages/Shared/_Layout.cshtml` | `password-toggle.js`, `phone-field.js` | 8 |
| `round2` | menu-cart.js | no | - | - | 3 |
| `rule` | form-validation.js | no | `Infrastructure/AppPageModel.cs`, `Infrastructure/DomainErrorPageFilter.cs`, `Pages/Admin/Logout.cshtml.cs` (+11 more) | `booking-summary.js`, `required-marks.js`, `wizard.js` | 26 |
| `scan` | media-reveal.js | yes | `Pages/Restaurants/Book.cshtml` | - | 2 |
| `scriptName` | rum.js | no | - | - | 1 |
| `scrollToSection` | menu-chips.js | no | - | - | 1 |
| `selectedType` | booking-summary.js | no | - | - | 2 |
| `send` | rum.js | yes | `Pages/Reservations/Details.cshtml.cs`, `Pages/Restaurants/Profile.cshtml.cs`, `Pages/Telemetry/Collect.cshtml.cs` | - | 2 |
| `setActive` | menu-chips.js | yes | - | - | 3 |
| `setAll` | menu-cart.js | no | - | - | 9 |
| `setBusy` | booking-summary.js | no | - | - | 3 |
| `setProgress` | booking-summary.js | no | - | - | 1 |
| `setQty` | menu-cart.js | no | - | - | 4 |
| `setStatus` | address-select.js | no | - | - | 7 |
| `setStep` | booking-summary.js | no | - | - | 2 |
| `settleAfterError` | media-reveal.js | no | - | - | 2 |
| `setup` | phone-field.js, table-pager.js | yes | `Pages/Admin/Index.cshtml`, `Pages/Admin/Restaurants/Index.cshtml` | - | 2 |
| `show` | form-validation.js, wizard.js | yes | `Infrastructure/DomainErrorPageFilter.cs`, `Pages/Admin/Payments.cshtml`, `Pages/Checkout.cshtml.cs` (+20 more) | `admin-refund.js`, `app.js`, `boot.js`, `img-fallback.js`, `modal-open.js`, `pay-deposit.js`, `sidebar-toggle.js`, `table-pager.js`, `ux.js` | 8 |
| `showChosenTime` | booking-summary.js | no | - | - | 3 |
| `showTaken` | email-availability.js | no | - | - | 1 |
| `showToast` | app.js | no | - | `checkout.js` | 0 |
| `sortedNames` | address-select.js | no | - | - | 2 |
| `startProgress` | ux.js | no | - | - | 2 |
| `stepIsValid` | wizard.js | no | - | - | 1 |
| `stepperButton` | menu-cart.js | no | - | - | 2 |
| `swapToLetter` | img-fallback.js | no | - | - | 2 |
| `syncCards` | menu-cart.js | no | - | - | 1 |
| `syncRow` | menu-cart.js | no | - | - | 1 |
| `syncSelected` | phone-field.js | no | - | - | 3 |
| `syncToScroll` | menu-chips.js | no | - | - | 5 |
| `trimOldest` | app.js | no | - | - | 1 |
| `update` | ux.js | yes | `Infrastructure/ThreatDetector.cs`, `Pages/Checkout.cshtml`, `Pages/Restaurants/Book.cshtml` | `menu-chips.js` | 2 |
| `updateCounter` | booking-summary.js | yes | - | - | 2 |
| `updateTotals` | menu-cart.js | no | - | - | 2 |
| `useDefault` | img-fallback.js | no | - | - | 2 |
| `validate` | form-validation.js | yes | - | - | 2 |
| `visibleItems` | phone-field.js | no | - | - | 5 |
| `watch` | media-reveal.js | no | - | - | 2 |
| `write` | sidebar-toggle.js | yes | `Infrastructure/ThreatDetector.cs` | `form-validation.js` | 2 |

Functions with at least one reference: 134.

### 3b. Custom JS functions never referenced (candidates for removal)

`__dineAdminChartsBound`, `dineRumSoftNavigation`, `dineValidate`, `doNotTrack`, `onerror`

## 4. Reproducing this inventory

The script is `/home/claude/work/inventory.py`, outside the repo, and it is not part of the change set. Its output is the tables above.

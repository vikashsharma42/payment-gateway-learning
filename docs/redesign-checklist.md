# DineBook redesign checklist

## Customer and public pages

Scope: public-facing and Customer-facing pages and their shared customer components.
Out of scope and unchanged: Manager, Staff, SuperAdmin and Admin pages, their layouts, navigation, components and styles.

A page is complete only when its own markup and styles were redesigned. Shared CSS alone does not count.
New styles are scoped to `body.customer-shell` (set by the layout for public and customer pages) or use class names that only customer pages use.

Resume at (customer): Restaurants/Location.cshtml (finish venue hero and featured dishes), then Restaurants/Menu.cshtml
Resume at (Manager and Staff): Staff/Reservations.cshtml

## Pages

| Page                                   | Area                     | Status                                                                                            |
| -------------------------------------- | ------------------------ | ------------------------------------------------------------------------------------------------- |
| Pages/Directory.cshtml                 | Public                   | Removed. `/` is a route in `Startup.cs` that redirects to `/Admin/Login`                          |
| Pages/Error.cshtml                     | Public                   | Complete                                                                                          |
| Pages/Logout.cshtml                    | Public                   | Complete                                                                                          |
| Pages/Restaurants/Index.cshtml         | Public                   | Complete                                                                                          |
| Pages/Restaurants/Location.cshtml      | Public                   | Partially redesigned (booking cards and steps redesigned; venue hero and featured dishes not yet) |
| Pages/Restaurants/Menu.cshtml          | Public                   | Pending                                                                                           |
| Pages/Restaurants/LocationLogin.cshtml | Customer login           | Partially redesigned (links grouped; form not redesigned)                                         |
| Pages/Restaurants/Registration.cshtml  | Customer registration    | Partially redesigned (links grouped; form not redesigned)                                         |
| Pages/Restaurants/Book.cshtml          | Customer booking         | Pending                                                                                           |
| Pages/Restaurants/Bookings.cshtml      | Customer                 | Pending                                                                                           |
| Pages/Restaurants/Orders.cshtml        | Customer                 | Pending                                                                                           |
| Pages/Restaurants/OrderDetails.cshtml  | Customer                 | Pending                                                                                           |
| Pages/Restaurants/Profile.cshtml       | Customer profile         | Pending                                                                                           |
| Pages/Reservations/Details.cshtml      | Customer                 | Pending                                                                                           |
| Pages/Reservations/Deposit.cshtml      | Customer deposit         | Pending                                                                                           |
| Pages/Checkout.cshtml                  | Customer checkout        | Pending                                                                                           |
| Pages/Payments/Result.cshtml           | Customer payment result  | Pending                                                                                           |
| Pages/Customer/Index.cshtml            | Customer dashboard       | Pending                                                                                           |
| Pages/Customer/Reservations.cshtml     | Customer history         | Pending                                                                                           |
| Pages/Customer/Payments.cshtml         | Customer payment history | Pending                                                                                           |

## Shared customer components and layout

| Item                                                              | Used by                       | Status                          |
| ----------------------------------------------------------------- | ----------------------------- | ------------------------------- |
| Pages/Shared/\_Layout.cshtml (customer branch: header and footer) | All customer and public pages | Complete (customer branch only) |
| Pages/Shared/\_LocationPill.cshtml                                | Menu, Book, Location          | Pending                         |
| Pages/Shared/\_RestaurantHeader.cshtml                            | Menu, Book, Location          | Pending                         |
| Pages/Shared/\_BookingSteps.cshtml                                | Book, Deposit, Payment result | Pending                         |
| Pages/Shared/\_MenuGrid.cshtml                                    | Menu                          | Pending                         |
| Pages/Shared/\_SlotGroup.cshtml                                   | Book                          | Pending                         |
| Pages/Shared/\_PhoneField.cshtml                                  | Registration, Profile         | Pending                         |

## Not changed (internal or shared with internal pages)

- Pages/Shared/\_LogoutModal.cshtml: used by the layout for every signed-in role, including Manager and Staff. Left unchanged.
- Pages/Shared/\_SidebarNav.cshtml: shared workspace sidebar. Markup unchanged; Manager and Staff styling is scoped to body.ops-shell.
- Pages/Shared/\_Pager.cshtml: used by Staff, Manager and Admin pages. Left unchanged.
- Pages/Shared/\_RoleNav.cshtml: not referenced by any page. Left unchanged.
- Pages/Payments/Webhook.cshtml and Pages/Telemetry/Collect.cshtml: endpoints with no UI. Not in scope.
- Admin Razor Pages: listed in the Platform administration section below.

Total in-scope pages: 20 (4 complete, 3 partially redesigned, 13 pending).
In-scope shared components: 7 (1 complete, 6 pending).

## Manager and Staff pages (operations workspace, body.ops-shell)

Scope: Manager and Staff Razor Pages and their operations layout. Admin pages and SuperAdmin layout are out of scope.
Manager and Staff use the operations shell. Styles live under `body.ops-shell`, so Admin pages keep their original look.
Staff pages now use the workspace shell (sidebar and top bar) instead of the public header.

| Page                                    | Area    | Status                                                                          |
| --------------------------------------- | ------- | ------------------------------------------------------------------------------- |
| Pages/Manager/Dashboard.cshtml          | Manager | Complete (link hints under Setup are new short descriptions; check the wording) |
| Pages/Manager/Reservations.cshtml       | Manager | Pending                                                                         |
| Pages/Manager/Tables.cshtml             | Manager | Pending                                                                         |
| Pages/Manager/Locations.cshtml          | Manager | Pending                                                                         |
| Pages/Manager/Restaurant.cshtml         | Manager | Pending                                                                         |
| Pages/Manager/Menu.cshtml               | Manager | Pending                                                                         |
| Pages/Manager/Orders.cshtml             | Manager | Pending                                                                         |
| Pages/Manager/Restaurant/Charges.cshtml | Manager | Pending                                                                         |
| Pages/Staff/Dashboard.cshtml            | Staff   | Complete                                                                        |
| Pages/Staff/Reservations.cshtml         | Staff   | Pending                                                                         |
| Pages/Staff/Orders.cshtml               | Staff   | Pending                                                                         |
| Pages/Staff/Index.cshtml                | Staff   | Pending (check whether it only redirects)                                       |

Shared operations components:

| Item                                                                                  | Used by                     | Status                                                         |
| ------------------------------------------------------------------------------------- | --------------------------- | -------------------------------------------------------------- |
| Pages/Shared/\_Layout.cshtml (workspace shell for Manager and Staff; ops-shell class) | Manager and Staff           | Foundation done (sidebar and top bar scoped; markup unchanged) |
| Pages/Shared/\_SidebarNav.cshtml                                                      | Admin and Manager and Staff | Scoped styling only (ops-shell); markup unchanged              |
| Pages/Shared/\_Pager.cshtml                                                           | Admin and Manager and Staff | Not changed; uses Bootstrap classes and is shared with Admin   |

Not in the Manager and Staff scope: there is no Manager or Staff profile or account-settings page in the project. Report this rather than inventing one.

Total Manager and Staff pages: 12 (2 complete: Staff Dashboard, Manager Dashboard; 10 pending). Foundation: complete.

## Platform administration (SuperAdmin area: the /Admin pages, UserRole.Admin)

Scope: the /Admin folder, protected by the AdminOnly policy (`RequireRole(UserRole.Admin)`).
No role named SuperAdmin exists in the code. The code's comments describe the Admin role as the SuperAdmin view, so this section uses the Admin role. Roles were not renamed or added.
Styles live under `body.admin-shell`, which the layout sets only for the Admin role.

| Page                                  | Area          | Status                                                                    |
| ------------------------------------- | ------------- | ------------------------------------------------------------------------- |
| Pages/Admin/Dashboard.cshtml          | Admin         | Complete (the sidebar's sign-out replaces the page's own sign-out button) |
| Pages/Admin/Restaurants/Index.cshtml  | Admin         | Pending                                                                   |
| Pages/Admin/Restaurants/New.cshtml    | Admin         | Pending                                                                   |
| Pages/Admin/Restaurants/Manage.cshtml | Admin         | Pending                                                                   |
| Pages/Admin/Users/Index.cshtml        | Admin         | Pending                                                                   |
| Pages/Admin/Payments.cshtml           | Admin         | Pending                                                                   |
| Pages/Admin/Monitoring/Index.cshtml   | Admin         | Pending                                                                   |
| Pages/Admin/Performance/Index.cshtml  | Admin         | Pending                                                                   |
| Pages/Admin/Index.cshtml              | Admin         | Pending (check whether it only redirects)                                 |
| Pages/Admin/Login.cshtml              | Admin sign-in | Pending                                                                   |
| Pages/Admin/Logout.cshtml             | Admin         | Pending (2 lines; check whether it only redirects)                        |

Total Admin pages: 11 (1 complete, 10 pending).
Resume at (Admin): Restaurants/Index.cshtml

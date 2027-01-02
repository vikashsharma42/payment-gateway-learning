# Changelog

> Newest first. Where a later change differs from an earlier one, the later one applies. Current behaviour is described in the other files in this folder. Older entries use old file names (`README.md`, `architecture.md`) and may name files, scripts or projects (`DineBook.API`, `DineBook.Tests`, `menu-per-location-migration.sql`) that no longer exist.

## Add restaurant: table sizes and deposit rules now reach the server (2027-01-02)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: two hidden text areas are added inside each location, named `Settings.TableSizes` and `Settings.DepositRules`. The submit handler already wrote the table size and deposit rule rows into these text areas, but they did not exist, so nothing was sent. The server then used its defaults (Standard 1 to 9, Family party 10 to 40), which is why the review showed the new bands and the save still failed.
- **Open:** the row and submit handler logic is unchanged. Verify by saving a location with Standard 1 to 20 and Family party 21 to 50, and check the stored bands.
- **Schema impact:** none.

## Security monitor: refused requests are not logged each time, and the refusal is a page (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Infrastructure/SecurityMiddleware.cs`: a request from an address at critical risk is refused without writing a `RiskRestricted` row. The row that crossed the threshold is already in the log, and each refused request used to add another row.
- **Changed:** the same file: a browser page request gets an HTML page with "Your access has been temporarily restricted..." (HTML-encoded). Script requests still get the message as plain text.
- **Open:** `DineBook.Customer/Infrastructure/SecurityMiddleware.cs` has the same code and is not changed yet.
- **Schema impact:** none. No table or column changed; the table simply gets fewer rows.

## Add restaurant: hints under booking fields and save suggestions (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: a short hint under each booking setting that has a rule (online limit, family minimum, largest party, combined tables, private room fewest and most seats). The deposit rules section explains how the Standard and Family party bands should cover the guest range.
- **Changed:** the same page's `onFailure` adds a tip after the server message for the four known rule failures (family minimum, largest party, deposit band, private room maximum). The server message is still shown first; the toast stays for 10 seconds.
- **Open:** the tips match the current server wording. If the domain messages change, update `saveSuggestions` in the same file.
- **Schema impact:** none.

## Add restaurant: repeater messages replace the default "This field is required." (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: the plain `required` attribute is removed from the 38 location repeater fields that have `data-val` and a message. The browser-style rule from `required` overrode our message, so each field showed "This field is required." The `data-val-required` rule still makes the field mandatory.
- **Open:** the Cuisine and Amenity checkboxes outside the repeater keep their `required` attributes (see the earlier entry).
- **Schema impact:** none.

## Add restaurant: AJAX save with defined callbacks (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: the form posts by AJAX again (`data-ajax` and its callbacks), as the Phoenix pages do. `onBegin`, `onComplete`, `onSuccess` and `onFailure` are defined at the top level of the page script, so the library finds them and the CSP does not block them. Success shows a toastr and follows the redirect to the list; failure shows the server's `text` in a toastr.
- **Note:** the server's success toast is stored in TempData and is read by the AJAX follow-up, so only the page's own toastr is shown.
- **Open:** server-side errors are shown as one toast, not beside the fields. Client checks run before the post, so this is rare.
- **Schema impact:** none.

## Add restaurant: every required repeater field shows its message (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: the table size and deposit rule fields in each location (22 inputs) had only a native `required`. With the form set to `novalidate` they showed nothing, so they now have `data-val` and a message ("Seats is required.", "Deposit is required.", and so on). Rows copied by Add size and Add deposit rule keep the attributes.
- **Changed:** the location phone and email messages read "Location phone is required." and "Location email is required.".
- **Open:** the Amenity checkboxes are still not checked (see the entry above).
- **Schema impact:** none.

## Add restaurant: save posts normally, location messages name the field (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml`: the form no longer uses unobtrusive AJAX. Its `data-ajax-begin`, `data-ajax-success`, `data-ajax-failure` and `data-ajax-complete` named functions do not exist on this page, so the library evaluated them as strings and the CSP blocked it (the save error). The wizard's submit is a normal post now.
- **Changed:** the same form has `novalidate`, so the browser's "Please fill out this field." bubble no longer replaces our messages. Location name gets `data-val` and its message. Location phone and email messages read "Phone is required." and "Email is required.".
- **Open:** the Cuisine and Amenity checkboxes keep their `required` attributes, which no longer make the browser check them. Cuisine is still checked by the wizard. Amenity is not checked anywhere, so it may be saved empty.
- **Schema impact:** none.

## AJAX validation filter follows the shared structure (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No.
- **Changed:** `DineBook.Common/Filters/AjaxModelValidationFilter.cs`: the skip check reads `[SkipValidation]` with `inherit: true`, and the AJAX check uses the new `IsAjaxRequest()` extension. Same result as before: `{ icon, title, text }` with status 400 for AJAX POSTs. Toasts are unchanged, since the popups show `text` with toastr.
- **Changed:** `DineBook.Common/Extensions/HttpRequestExtensions.cs` (new): `IsAjaxRequest()` on `HttpRequest`, checking `X-Requested-With`.
- **Open:** the filter keeps the DineBook names and the result shape (not SweetAlert), since the reference project's result class is not in this repo.
- **Schema impact:** none.

## AJAX validation filter moved to DineBook.Common (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No.
- **Changed:** `AjaxModelValidationFilter` and `SkipValidationAttribute` moved from `DineBook.Web.Admin/Infrastructure` to `DineBook.Common/Filters` (namespace `DineBook.Common.Filters`), so the admin and customer apps share one version. The customer app's own copy (`DineBook.Customer/Infrastructure/AjaxModelValidationFilter.cs`) is removed; its registration in `Startup.cs` now uses the shared class and gets the `[SkipValidation]` rule.
- **Changed:** six `[SkipValidation]` handler files in `DineBook.Web.Admin/Pages/Admin/Restaurants` gained `using DineBook.Common.Filters;`.
- **Changed:** `docs/admin-page-structure.md` and `docs/projectstructure.md` name the new location.
- **Open:** the customer app does not yet have any `[SkipValidation]` handlers; none are needed today.
- **Schema impact:** none.

## Name checks return 400 on Add and Edit restaurant (fixed) (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No. Not run in a browser.
- **Changed:** `DineBook.Web.Admin/Infrastructure/AjaxModelValidationFilter.cs`: the AJAX validation filter now skips handlers marked `[SkipValidation]`. The remote name checks post one field, so the filter was answering 400 with the errors of the other required fields before the handler ran. This affects the six `[SkipValidation]` handlers: the restaurant, menu and category name checks on Add and Edit.
- **Open:** the earlier direct request to `IsRestaurantNameAvailable` returned 404 (a stale running build is the likely cause). Not re-checked.
- **Schema impact:** none.

## Sidebar: menu highlight code simplified (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No (node --check only).
- **Changed:** `DineBook.Web.Admin/Pages/Shared/_ApplicationLayout.cshtml`: the active-menu script keeps the best match in one pass, with no per-link guard clauses. Same behaviour as the previous commit.
- **Open:** none.
- **Schema impact:** none.

## Sidebar: only the current section is highlighted (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No (node --check on the menu script only).
- **Changed:** `DineBook.Web.Admin/Pages/Shared/_ApplicationLayout.cshtml`: the active-menu script compared each link with only the first URL segment (`/admin`), so every admin link was highlighted on every page. It now compares full page paths (ignoring the query string and a trailing `/Index`) and highlights only the longest match.
- **Open:** a menu link that is not a prefix of the page URL (for example a link to a different page of the same section) is not highlighted. Not observed.
- **Schema impact:** none.

## Add restaurant: review step grouped into cards (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No (node --check on the inline script only).
- **Changed:** `Pages/Admin/Restaurants/Add.cshtml`: the review step opens with three tiles (restaurant, locations, tables). The restaurant and each location are cards with sections (contact, address, booking settings, table sizes, deposit rules, tables). Tables and table sizes show as labels.
- **Changed:** `Pages/Admin/Restaurants/Add.cshtml`: warnings on the review when the largest party is below the family party minimum, when the private room's fewest seats is above its most, and when a location has no tables. These are hints only; the server still checks on save.
- **Open:** the table sizes and deposit rules shown on the review are still not posted on save (see the entry above).
- **Schema impact:** none.

## Add restaurant: review shows every location, dropdowns open downward, number spinners, placeholders (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No (node --check on the inline scripts only).
- **Changed:** `Pages/Admin/Restaurants/Add.cshtml`: the review step lists the restaurant and each location (address, booking settings, table sizes, deposit rules, tables). The location rows had no `location-item` class and the name input had no `data-field`, so the old review showed no locations. Review values are written with `text()`.
- **Changed:** `Pages/Admin/Restaurants/Add.cshtml`: Country, State and City dropdowns set `data-dropup-auto="false"`, so they open downward instead of up into the sub header.
- **Changed:** `Pages/Admin/Restaurants/Add.cshtml`: 40 inputs in the Add form that had no placeholder now have one.
- **Changed:** `wwwroot/styles/app.css`: removed the rules that hid the up/down arrows on number inputs (global, so every number input in the admin shows them again).
- **Open:** `Settings.TableSizes` and `Settings.DepositRules` are written to textareas that the Add page does not contain, so the table sizes and deposit rules are not posted. This predates this change and is not fixed here.
- **Schema impact:** none.

## Add restaurant: State and City load after Country is picked (2027-01-02)

- **Built:** No (SDK not installed). **Tested:** No (node --check on the inline script only).
- **Changed:** `Pages/Shared/_AddressSelectScript.cshtml`: the Country and State listeners are bound through jQuery when it is on the page, because bootstrap-select fires a jQuery `change` event that native listeners never receive. Each filled select is refreshed with `selectpicker('refresh')` so the new options show.
- **Changed:** `wwwroot/styles/app.css`: `.iti` (intl-tel-input wrapper) is block and full width, so the Phone input lines up under its label.
- **Open:** the Add page's Name remote check returned 404 on a direct request in the developer's environment (handler `OnPostIsRestaurantNameAvailableAsync` exists in `Pages/Admin/Restaurants/Add.cshtml.cs`). Likely a stale running build; not verified. The Location repeater fields keep plain `required` attributes on purpose: `asp-for` does not bind inside the repeater rows, so the browser check is kept there. This is a decision, not a gap.
- **Schema impact:** none.

## Add restaurant: Country is a dropdown (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** Country on each location is a dropdown of country names from the public address API. The list loads once per page. States and cities follow the chosen country, as before.
- **Changed:** the address script still accepts a text Country box, so the Edit page is unaffected.
- **Open:** not built or run here. The list comes from the public API, so it needs a connection.

## Add restaurant: SweetAlert confirm when removing a location (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** removing a location asks with a SweetAlert confirmation, not the browser's alert. The location is removed only after Yes.
- **Open:** not built or run here.

## Add restaurant: location fields laid out in one grid (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the location fields are in one grid: Location name, then Phone and Email, Street, Country and Zip, then State and City. Labels are aligned and the "Booking settings" heading no longer sits beside the Zip field.
- **Changed:** the location markup had two extra closing `</div>` tags, which are removed.
- **Open:** not built or run here.

## Add restaurant: table sizes and deposit rules as rows (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** table sizes and deposit rules are rows with labelled fields (seats and minimum order; booking type, guest range, deposit, advance %, cancel %), not text to type.
- **Changed:** on submit each location's rows are written to its hidden text box, so the server and the domain parser are unchanged.
- **Changed:** the booking type list offers Standard and Family party only. `LargeParty` is kept for existing rows and is not offered for new ones, as the domain does.
- **Open:** the server still requires both text boxes (`LocationDto`). Rows that are blank are stopped by the browser before submit.
- **Open:** not built or run here.

## Add restaurant: repair broken page script (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the page script had a syntax error from an earlier edit, which stopped the whole page script from running. The location remove handler is restored. Both inline scripts now pass a syntax check.
- **Open:** not built or run here.

## Add restaurant: table column headers with asterisks (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the table rows have a header row with "Table label" and "Seats", each with a red asterisk, because the repeater does not add asterisks itself.
- **Open:** not built or run here.

## Add restaurant: asterisks on the required location fields (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** each location field that is required (NOT NULL in the database or required by the server) has a red asterisk on its label. The restaurant phone gets its asterisk from the layout, because it now has a required attribute.
- **Open:** the table Label and Seats columns have no label elements, so they have no asterisk. Tell me if you want one on the Tables heading.
- **Open:** not built or run here.

## Add restaurant: required fields follow the NOT NULL columns (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** Restaurant phone is required (`Restaurant.Phone` is NOT NULL, and the page model did not mark it).
- **Changed:** the four location settings with a database default (food order, cutoff hours, deposit window, deposit retries) and the two text settings (table sizes, deposit rules) are no longer required on the page. They are prefilled with their defaults, so they are not left blank.
- **Open:** `LocationDto` still marks table sizes and deposit rules `[Required]` on the server, so a blank value is still rejected there. Relax it if you want these optional.
- **Open:** not built or run here.

## Add restaurant: Add table no longer copies the location (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the tables are declared as a nested repeater (`repeaters` option) on the location repeater. The Add table button is then handled by the table repeater, not the location repeater, which used to copy the whole location.
- **Changed:** the manual table repeater setup is removed.
- **Open:** not built or run here. Check that table names save correctly for two or more locations.

## Add restaurant: one message per location field (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the location and table fields no longer carry a `title` tooltip. The validation message under the field is the only message, so it no longer appears twice.
- **Open:** not built or run here.

## Add restaurant: Is Open as a Metronic switch, location messages as "X is required." (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** Is Open uses the Metronic `switch switch-outline switch-success` toggle instead of a checkbox.
- **Changed:** the location and table validation messages follow the form's "X is required." wording, such as "Owner name is required.".
- **Open:** not built or run here.

## Add restaurant: solid style on location fields (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the location and table fields use `form-control form-control-solid`, like the rest of the form.
- **Open:** not built or run here.

## Add restaurant: professional messages for location fields (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the tooltip titles on the location and table fields are replaced with clear messages (for example "Enter the location email address."). Each field also has a validation message, so the same text shows in red under the field. Two titles had been copied to the wrong fields, and a few had typos; these are fixed.
- **Open:** not built or run here.

## Add restaurant: step 2 fields are required (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the location and table fields on step 2 have the HTML `required` attribute, so `form.valid()` checks them on Next. The server already requires these fields. The IsPrivate checkbox stays optional.
- **Open:** not built or run here.

## Add restaurant: plain wizard script, as in the reference page (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the Add restaurant script is rewritten in the plain style of the reference wizard. Next uses the wizard's `form.valid()` check and requires a cuisine on step 1. The JSON rebuild of repeater rows and the custom step checks are removed.
- **Changed:** the first location and its first table are the markup, as in the reference. The `data-locations` attribute is removed.
- **Open:** if the server rejects a save, the page comes back with one blank location, and the typed rows are lost. The reference page works the same way. Tell me if you want the rows kept.
- **Open:** not built or run here.

## Add restaurant: Next names the fields that fail (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the warning on Next lists the labels of the fields that failed the step's check, so the cause is visible.
- **Open:** the cause of the step 1 failure is not known yet. Browser-filled fields (Phone, Email, Sandbox keys) show no check mark in the last screenshot.

## Add restaurant: Next scrolls to the first invalid field (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** when a step fails, Next scrolls to the first field that needs attention. Step 1 usually fails on the Cuisines group, which needs at least one box ticked.
- **Open:** not built or run here.

## Add restaurant: Next checks the whole step (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** `stepIsValid` checks every field in the step instead of stopping at the first invalid one, so all the step's errors show when Next is clicked.
- **Changed:** a toastr warning says the step must be completed before moving on. Phoenix uses SweetAlert here; the repo reserves SweetAlert for confirmations.
- **Open:** not built or run here.

## Address script: accept jQuery rows (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** `bindAddress` unwraps a jQuery object before `querySelector`. The repeater passes a row as jQuery, which threw "scope.querySelector is not a function" and stopped the state and city load.
- **Open:** the console also reports a CSP block on an inline icon font (`font-src 'self' https://fonts.gstatic.com`). It comes from a plugin stylesheet, not this change.

## Add restaurant: first visit from the markup, no OnGet seed (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** removed the `OnGet` that seeded T1 to T3. The first visit now builds one blank location with one blank table row in the script, as Phoenix does. `Input` stays initialized so the view does not throw.
- **Open:** not built or run here.

## Add restaurant: fix null reference on first visit (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** `Input` is now created on the page model, and `Input.Locations` starts as an empty list. The first visit used to leave `Input` null, so the page threw a NullReferenceException at `Model.Input.Locations`.
- **Changed:** `OnGet` adds one blank location with tables T1, T2 and T3, as the wizard expects.
- **Changed:** the location JSON is written in camelCase (`JsonSerializerDefaults.Web`), so the row fill finds each field. A `null` value from the attribute falls back to an empty list.
- **Changed:** removed a stray `required"` in the cuisine and amenity checkboxes.
- **Open:** not built or run here. The nested "Add table" button is still inside the outer location repeater.

## Add restaurant: repeater rows built as in Phoenix (2027-01-02)

- **Built:** No. **Tested:** No.
- **Changed:** the Add restaurant page no longer loops over the model to render location or table rows. The markup holds one blank location with one blank table row. The repeater uses them as templates (`initEmpty: true`), and posted rows are rebuilt from a JSON attribute on `#LocationsRepeater`, as Phoenix and the earlier Tables repeater do.
- **Changed:** a rebuilt row is set up for phone and address after its values are filled. A saved state or city is kept through `data-selected`.
- **Open:** the nested "Add table" button is also inside the outer location repeater. If it adds a location instead of a table, give the nested repeater its own handler.

## Add restaurant: several locations in one save (2027-01-02)

- **Built:** No. No .NET SDK here. **Tested:** No.
- **Changed (backend):** `CreateRestaurantRequest` takes a list of `NewLocationRequest` (address, booking policy, tables) instead of one location. `RestaurantAdminService` checks each location's name and table labels, saves the restaurant, then adds every location's tables. The menu goes to the first location.
- **Changed (page):** Add restaurant has three steps: Restaurant, Locations, Review. Locations is a Metronic repeater (`data-repeater-list="Input.Locations"`) with plain field names, as Phoenix does. Each location has its address, booking settings and a nested tables repeater. One location is shown on a first visit, with T1, T2 and T3.
- **Changed:** state and city are still filled from the public API by JavaScript. `_AddressSelectScript` now binds each location row (`data-address-scope`) through `window.DineBookAddress.init`. Edit keeps its behaviour.
- **Removed:** the server-side `StateOptions`, `CityOptions` and `ErrorStep` references from the Add page. They came from the Edit page and left the Add page unable to compile.
- **Open:** nested repeaters (tables inside locations) and the settings field names (`Settings.X`) depend on the Metronic repeater naming them as `Input.Locations[i].Tables[j].Label` and `Input.Locations[i].Settings.X`. Check this on the first run. The outer repeater's create button must not be triggered by an inner "Add table" button; if it is, the nested add needs its own handler.

## Restaurant list data sources use path-style URLs (2027-01-02)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:** `Restaurants/Staff/Index.cshtml`, `Restaurants/Tables/Index.cshtml` and `Restaurants/Customer/Index.cshtml` set `data-table-url` and `data-toggle-url` as literal paths (`/Admin/Restaurants/{Page}/{id}?handler=...`) instead of `@Url.Page(..., new { id })`. The handler names are unchanged, and the routes are the same `{id:long}` folder routes.
- **Open:** `Restaurants/Location/Index.cshtml` still uses `@Url.Page` for `data-table-url` and `data-toggle-url`. Manual test: open the Staff, Tables and Customers tabs, check the table loads, and toggle an active or availability switch.

## Restaurant admin popups use path-style URLs (2027-01-02)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No. The inline scripts passed `node --check`.
- **Changed:** `Restaurants/Staff/Index.cshtml` builds the Add and Edit popup URLs from `data-edit-base` with the row id as a path segment (`/Admin/Restaurants/Staff/Edit/{id}/{userId}`).
- **Changed:** `Restaurants/Tables/Index.cshtml` does the same for `/Admin/Restaurants/Tables/Add/{id}/{locationId}` and `/Admin/Restaurants/Tables/Edit/{id}/{locationId}/{tableId}`.
- **Changed:** `Restaurants/MenuManagement/Index.cshtml` sets the Add and Edit popup URLs per tab in a `switch`, for the menu categories, choices, dishes, menus, options, sizes and times routes. The `__ID__` placeholder is removed.
- **Open:** the popup routes are unchanged, so `api.md` needs no edit. Manual test: open each Add and Edit popup from its list and check the URL and save.

## Catalog Dishes list shows an image column (2027-01-02)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No. The inline script passed `node --check`.
- **Changed:** `MenuManagement/Catalog/Dishes/Index.cshtml` adds an Image column as the first column (48px thumbnail, fallback `/img/dishes/default.webp` in the browser when `imageUrl` is empty). Column targets shifted by one.
- **Changed:** `MenuManagement/Catalog/Dishes/Index.cshtml.cs` adds `imageUrl = i.ImageUrl` to the server-side projection. The stored value is not changed.
- **Changed:** `docs/api.md` notes the new `imageUrl` field in the Catalog Dishes `IndexData` JSON.
- **Open:** the Items tab on the Menu page (`MenuManagement/Index`) does not show images yet. The user has not confirmed which list should have it. Manual test: open a dish list with and without an image.

## Restaurant header shared across all restaurant tabs (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** the restaurant header card is a shared partial, `Pages/Admin/Restaurants/_RestaurantHeader.cshtml`, shown on Details, Locations, Tables, Customers, Staff and Menu. It replaces each page's old subheader with the name. Action buttons (Add location, Add table, Add staff) sit in a row under the header.
- **Changed:** `Models/RestaurantTabsModel.cs` now takes the restaurant and computes the initials, address and dash text for the header. Each tab page's `Tabs` property passes the restaurant. `DetailsModel` lost its header helpers.
- **Open:** the Menu page's "Manage this restaurant's menu for …" line is removed with its subheader. The location is still chosen from the dropdown on the page. Check the header on phone widths.

## Restaurant details: no horizontal scroll (2027-01-01)

- **Built:** No. **Tested:** No.
- **Fixed:** the Details page had no `container-fluid`, so its rows ran past the right edge and added a horizontal scrollbar. The page body is now inside `container-fluid`, as other admin pages are.
- **Open:** check the page at phone and tablet widths.

## Portal content background is white (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** `wwwroot/styles/app.css` sets the body, wrapper and content areas to white. The header, sidebar and aside keep their dark green.
- **Open:** check the login page, which uses its own background image and is not affected by this rule, and check the header on each page.

## Restaurant details layout matches the mockup (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** `Details.cshtml` uses a white header card (logo, name, Active badge, address, phone, email, description, All Restaurants and Edit Details buttons), then a Restaurant Details card with an Edit button, a Cuisines and Amenities card, and a full-width Tax and Fees card. Only Metronic and Bootstrap classes, and the theme greens. The custom style block is removed.
- **Changed:** the restaurant tabs (`_RestaurantTabs.cshtml`) are pills, as in the mockup.
- **Open:** the mockup's photos are not in the app: the logo and the cover image are initials and a green tile, because restaurants have no image fields. Horizontal scrolling and clipping were not checked in a browser.

## Restaurant details page redesigned (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** `Pages/Admin/Restaurants/Details.cshtml` has a banner with a logo circle (the restaurant's initials), name, Active badge, address, phone and description, with Edit details and All restaurants buttons. The information cards below are unchanged apart from a Hours line and icons in the headers.
- **Changed:** `Details.cshtml.cs` adds `Initials` for the logo.
- **Changed:** the banner gradient uses the admin theme greens (`#204A3E`, `#285C4D`, `#3E806A`, from `wwwroot/styles/app.css`).
- **Changed:** the restaurant tab strip (`_RestaurantTabs.cshtml`) has an icon on each tab. It is shared, so every restaurant page gets the icons.
- **Open:** the mockup shows a cover photo. Restaurants have no image fields, so the banner uses a colour. A cover or logo image needs a new field on the restaurant and a schema change, which is not done here.

## Admin icons use FontAwesome; Menu location label readable (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** icons on all admin pages now use FontAwesome (`fas fa-*`), as Phoenix does. The Keenthemes and flaticon classes were replaced: the close X (`flaticon2-cancel-music` to `fas fa-times`), search, lock, file, delete, phone, email, eye, clock, calendar and back arrow. 80 icons in 61 files. FontAwesome is already in `plugins.bundle.css`, so nothing new loads.
- **Changed:** the Location label on the Menu page is white so it reads on the green bar.
- **Changed:** Add, Edit, Save, Delete and Remove buttons on the admin pages now have FontAwesome icons (plus, pen, save, trash). Staff pages are not changed.
- **Open:** the request was "fix spacing" across the portal. Spacing was not changed beyond the Location label. Send the pages and the spacing problems you see, and I will fix them one page at a time.

## Popup dropdowns show (2027-01-01)

- **Built:** No. **Tested:** No.
- **Fixed:** the dropdowns in popups (for example Dish and Day on the time window popup) were blank. `popup.js` now sets up bootstrap-select on the popup's `.selectpicker` selects after the popup opens. The popup forms only called `refresh`, which does nothing before setup.
- **Open:** open the popups that have dropdowns (time window, dish, size, choice, option) and confirm the lists show.

## Popups open again: admin layout loads popup.js (2027-01-01)

- **Built:** No. The .NET SDK is not on this machine. **Tested:** No.
- **Fixed:** the popup buttons on the Menu page (and any `data-popup-url` link) did nothing. `_ApplicationLayout.cshtml` did not load `wwwroot/scripts/popup.js` and had no `#ShowModal` host or `#popup-nonce` element. Both are added, and the script loads after `app.js`.
- **Open:** open each popup once (Menu page Add buttons and Edit buttons) to confirm it loads and saves.

## Menu page moved to MenuManagement/Index, inline popups and dead handlers removed (2027-01-01)

- **Built:** No. The .NET SDK is not on this machine, so the solution was not built. Checked by grep: no `Restaurants/Menu` admin page name or `MenuModel` remains in the admin project. **Tested:** No.
- **Changed:** `Pages/Admin/Restaurants/Menu.cshtml` and `.cs` moved to `Pages/Admin/Restaurants/MenuManagement/Index.cshtml` and `.cs`. The class is now `IndexModel` in namespace `...Restaurants.MenuManagement`. The route is unchanged: `/Admin/Restaurants/{id}/menu`.
- **Changed:** the Add buttons and the table Edit buttons open the folder popups (`data-popup-url`) from `Configuration/*` and `Catalog/Dishes`. The inline popups and their JS were removed. The table keeps the status switches, the availability switch and delete.
- **Changed:** `_RestaurantTabs.cshtml` links to `/Admin/Restaurants/MenuManagement/Index`.
- **Removed:** the handlers with no caller in `IndexModel`: the add and save handlers for categories, dishes, sizes, choices, options, time windows and menus, and their redirect helpers. Also the unused dropdown lists (`CategoryOptions`, `DishOptions`, `GroupOptions`, `DayOptions`) and `EditId`. The Application service methods they called are kept for the API.
- **Open:** build the solution and fix any compile errors. Not done here.

## Catalog/Categories deleted (2027-01-01)

- **Built:** No. The .NET SDK is not on this machine. Checked by grep: nothing else referenced `MenuManagement/Catalog/Categories`. **Tested:** No.
- **Removed:** `Pages/Admin/Restaurants/MenuManagement/Catalog/Categories` (Index, Add, Edit). Its routes `/Admin/Restaurants/{id}/menu/categories/{locationId}` and its `/add` and `/edit/{categoryId}` routes no longer exist. The category list is the Categories tab on the Menu page, and its popups come from `Configuration/Categories`.
- **Open:** the Menu page still has inline popups. Moving its tabs to the folder popups is the next change.

## Categories moved to MenuManagement/Catalog (2027-01-01)

- **Built:** No. The .NET SDK is not on this machine, so the solution was not built. Checked by a script: no old page names or namespaces remain, and the namespaces match the folders. **Tested:** No.
- **Changed:** `Restaurants/Categories` moved to `Restaurants/MenuManagement/Catalog/Categories` (food categories, with Dishes). Namespace and `Url.Page` references updated in its Index, Add and Edit pages.
- **Kept URLs:** the Categories pages keep their absolute routes (`/Admin/Restaurants/{id}/menu/categories/...`). No URL changes.
- **Docs:** `docs/api.md` and `docs/database.md` name routes and EF table names, not folders. Those stay correct and were not changed.
- **Open:** build the solution and fix any compile errors. Not done here.

## Menu folders moved under MenuManagement (2027-01-01)

- **Built:** No. The .NET SDK is not on this machine, so the solution was not built. Checked by a script: no old page names or namespaces remain, each moved `.cs` namespace matches its folder, and no empty old folder is left. **Tested:** No.
- **Changed:** folders moved under `DineBook.Web.Admin/Pages/Admin/Restaurants/MenuManagement/`:
  - `Dishes` to `Catalog/Dishes`
  - `MenuMenus` to `Configuration/Menus`, `MenuCategories` to `Configuration/Categories`, `MenuDishes` to `Configuration/Dishes`, `MenuOptions` to `Configuration/Options`, `MenuChoices` to `Configuration/Choices`, `MenuSizes` to `Configuration/Sizes`, `MenuTimes` to `Configuration/Times`.
- **Changed:** namespaces updated to match the new folders. `asp-page` links to the moved pages updated to the new page names.
- **Kept URLs:** the configuration pages' relative `@page` templates are replaced with the full original route (for example `/Admin/Restaurants/MenuMenus/Add/{id:long}/{locationId:long}`). The catalog pages keep their absolute routes. No URL changes.
- **Open:**
  - Build the solution and fix any compile errors. Not done here.
  - Check the docs that name the old folders (`docs/` files listed above), and update them.
  - `Restaurants/Tables` was not in the move list and was left as it was. `Restaurants/Categories` was moved in the next entry.

## Menu page selects use the picker (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by reading the code and by grep only. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Menu.cshtml`: every `<select>` has the Phoenix picker classes (`form-control form-control-solid selectpicker`) and `data-live-search="true"`. The page script calls `selectpicker()` on load and `refresh` on every `shown.bs.modal`, so pickers inside popups render too.
- **Open:**
  - Not compiled. The theme bundle already includes bootstrap-select; no new asset was added.
  - Other admin pages with selects still need the same init. Not done here.

## Field-specific required messages (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked with `node --check` and by reading the code. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/wwwroot/scripts/validate-options.js` wraps `$.validator.unobtrusive.parse`. Before each parse, a required field that still has the generic text "This field is required." gets its message from its label: "Name is required.", "Phone is required.", and so on. Fields with a model message keep it.
- **Reverted:** the toast `try/catch` in `Menu.cshtml.cs` `OnPostAddCategoryAsync`. Backend rule errors go to the global exception handling again.
- **Open:**
  - Fields whose label has no `for` id get no new message and keep the generic text.
  - Model-bound fields should use `[Required(ErrorMessage = ...)]` where the wording matters. Not done here.
  - Not compiled.

## Required fields use jQuery Validate messages, not the browser bubble (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by grep and tag count only. **Tested:** No.
- **Changed:** 79 hand-written `required` attributes on inputs, selects and textareas under `DineBook.Web.Admin/Pages` are replaced by `data-val="true" data-val-required="This field is required."`. The browser bubble no longer shows, and `app.js` still adds the red asterisk because it reads `data-val-required`.
- **Changed:** `Pages/Admin/Restaurants/Menu.cshtml`: the Add category popup form is attached to jQuery Validate (`$.validator.unobtrusive.parse`), so its message shows inline.
- **Open:**
  - Pages with `data-val-required` fields that do not call `$.validator.unobtrusive.parse` show no inline message and do not stop an empty submit on the client. The server still rejects them. These are: `DineBook.Web.Admin/Pages/Admin/Restaurants/Tables.cshtml`, `DineBook.Web.Admin/Pages/Admin/Restaurants/Locations.cshtml`, `DineBook.Web.Admin/Pages/Admin/Restaurants/Staff.cshtml`, `DineBook.Web.Admin/Pages/Shared/Components/_LocationSettingsFields.cshtml`. The developer should decide whether to add parse to each.
  - Messages are generic ("This field is required."). Model-specific text (for example from `[Required(ErrorMessage = ...)]`) is not used on these popups.
  - Not compiled.

## Users table: Active Projects column removed (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by reading the code and by tag count only. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Users.cshtml`: the "Active Projects" header and column are removed, and the remaining column targets are renumbered.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Users.cshtml.cs`: the `activeProjects` placeholder is removed from the row data.
- **Open:**
  - The Users table has six columns now. Check the sort and search on the Role, Status and Actions columns after the renumbering.

## Admin Users header readable on the light subheader (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by reading the Razor. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Users.cshtml` header. The title and the record count used white text on the light `subheader-solid` bar, so they were hard to read (the same fault as the Menu header). The title is now an `h1` in dark text, "Admin · Users", matching the other admin pages. The total is muted text. The invented `text-nowrap-cus` class is replaced by Bootstrap's `text-nowrap`.
- **Open:**
  - The Users table has an "Active Projects" column, which is not a restaurant concept. Left as is; the developer should say whether it stays or what replaces it.
  - The Details and Edit links are still placeholders (see the entry from 2026-12-30).
  - Not compiled or viewed in a browser.

## Modal footers right-aligned, primary button on the right (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by grep only (no other markup changed). **Tested:** No.
- **Changed:** 42 Razor files under `DineBook.Web.Admin/Pages/Admin/` and `Pages/Staff/` (every add, edit and popup modal, plus `Restaurants/Menu.cshtml`, `Restaurants/Locations.cshtml`, `Restaurants/Staff.cshtml`, `Restaurants/Tables.cshtml`): the modal footer class changed from `justify-content-start` to `justify-content-end`. Cancel stays first, the primary action stays last, so Cancel sits left of the primary button on the right.
- **Changed:** `docs/designing.md` states the footer order.
- **Open:**
  - Not compiled or viewed in a browser.

## Required marker from app.js on the menu forms (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by `node --check` and by reading the Razor. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/wwwroot/scripts/app.js` adds the red `*` to any field with the `required` attribute, not only to fields with `data-val-required` or `data-val-requiredif`. Applies to every page that loads app.js.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Menu.cshtml` (Add dish labels) and `Pages/Admin/Restaurants/MenuDishes/Add.cshtml` (Name and Price labels): the hand-written `<span class="text-danger">*</span>` is removed, so the asterisk is not shown twice.
- **Changed:** `docs/designing.md` states that required markers come from app.js.
- **Open:**
  - The Cashfree key labels in `Pages/Admin/Restaurants/Add.cshtml` still carry a hand-written asterisk. Those fields are required by the wizard script, not by an attribute, so they need a decision (add a `data-val-required` rule or keep the marker).
  - Not compiled or viewed in a browser.

## Menu header shows the location name (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by grep only. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/Pages/Admin/Restaurants/Menu.cshtml` header text printed the literal `Model.CurrentLocation`. It now shows the location name, or "no location selected" when none is chosen.
- **Open:**
  - UI review of the admin pages (contrast of the Location label on the header bar, and other Metronic alignment) is not done.

## Required asterisk and inline validation messages, as in the reference admin (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by `node --check` and grep only. **Tested:** No.
- **Added:** `DineBook.Web.Admin/wwwroot/scripts/app.js`. On load and on DOM change it adds a red `*` after the label of every input, select or textarea with `data-val-required` or `data-val-requiredif`. Loaded after `validate-options.js` in `_ApplicationLayout.cshtml` and `_AccountLayout.cshtml`.
- **Added:** in `app.js`, a select is re-validated on change, so its error clears as soon as a value is picked.
- **Changed:** `wwwroot/external/jquery.validate/jquery.validate.js` adds `novalidate` to attached forms again, so jQuery Validate shows its inline messages instead of the browser bubble. Reverts the change from 2027-01-01 (validation bubble).
- **Changed:** `Pages/Login.cshtml` has `novalidate` on the login form again.
- **Open:**
  - Not yet compiled.
  - `app.js` holds only the asterisk and select-validation parts of the reference `app.js`. The DataTables defaults, AJAX 401/403 handling and Enter-key blocking are not in it.
  - The asterisk shows only on labels with text. Fields with an empty label get none.

## Remove reference-project name from code comments (2027-01-01)

- **Built:** No. The .NET SDK is not installed here. Checked by grep only. **Tested:** No.
- **Changed:** `DineBook.Web.Admin/wwwroot/scripts/popup.js` header comment and `DineBook.Web.Admin/wwwroot/external/jquery.validate/jquery.validate.js` comment on the disabled `novalidate` line no longer name the reference project. Comment text only; no code change.
- **Changed:** `docs/agents.md` rule on reference-project names is explicit. Code and code comments never name the reference project, and comments do not say a change matches another project.
- **Open:**
  - Existing mentions in `docs/` and `baseline.txt` are left as they are.
  - Not yet compiled.

## Admin pages: SelectList for dropdown options (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. Brace balance checked on each changed file; no `IReadOnlyList<SelectListItem>` or `IEnumerable<SelectListItem>` declarations left in `DineBook.Web.Admin/Pages`. **Tested:** No, needs a build and a check of each dropdown (staff role and location, menu category, dish, group, day, order and reservation status, performance metric, address state and city).
- **Changed:** the dropdown option properties in about 20 page models under `DineBook.Web.Admin/Pages` are `SelectList` instead of `IReadOnlyList<SelectListItem>` or `IEnumerable<SelectListItem>`. Their values are wrapped as `new SelectList(items, "Value", "Text")`, and list literals became `List<SelectListItem>` initializers. Covers `Menu`, `Staff`, `Tables`, `Orders`, `Reservations`, `Performance`, and the add and edit pages under `Restaurants`.
- **Open:**
  - Not pushed.

## Admin add and edit page models: classic constructors (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. Brace balance checked on each changed file. **Tested:** No, needs a build.
- **Changed:** 17 add and edit page models under `DineBook.Web.Admin/Pages/Admin/Restaurants/` (`MenuCategories`, `MenuChoices`, `MenuDishes`, `MenuMenus`, `MenuOptions`, `MenuSizes`, `MenuTimes/Edit`, `Staff`, `Tables`) moved from primary constructors to a classic constructor. Each has `private readonly` fields and assigns them in the constructor. No behaviour change.
- **Open:**
  - `Staff/Edit` still takes `userId` in its POST. That id is the staff member being edited, so it can't be replaced with `CurrentUserId`, which is the signed-in admin. Not changed.
  - Not pushed.

## Admin restaurant Add and Edit: no required attribute, errors by validator (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. The page scripts were syntax-checked with `node --check`. **Tested:** No, needs a browser check that the wizard still stops on an empty field and that server errors show under their fields on Add and Edit.
- **Changed:**
  - `Pages/Admin/Restaurants/Add.cshtml` and `Edit.cshtml`: the plain `required` attribute is removed from the inputs, selects and textareas, as in the reference project. Field rules come from the data annotations, and server errors show in the existing `asp-validation-for` spans.
  - The wizard step check in both pages (`stepIsValid`) now uses the unobtrusive validator (`validator.element`) for each control on the step, instead of `checkValidity()`. The cuisine checkbox group still uses its custom check.
- **Open:**
  - A server error on a field in another wizard step is set on that step's span, which is hidden until the user goes there. The page summary at the top shows the message, but the user may need to move to the step to see the field.
  - Not pushed.

## Admin restaurant Add and Edit: restaurant name remote check (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. **Tested:** No, needs a check that a duplicate restaurant name shows the message on Add and on Edit, and that Edit does not flag the restaurant's own name.
- **Changed:**
  - `Models/RestaurantCreateDto.cs` and `RestaurantEditDto.cs`: `Name` has `[PageRemote(PageHandler = "IsRestaurantNameAvailable")]`. Both pages already bind through `InputModal`, which inherits these DTOs.
  - `IRestaurantAdminService` and `RestaurantAdminService`: new `IsRestaurantNameAvailableAsync(name, exceptRestaurantId)`, with the same rule as create and update (exact name, own restaurant excluded on edit).
  - `Pages/Admin/Restaurants/Add` and `Edit`: `[SkipValidation]` handler `OnPostIsRestaurantNameAvailableAsync` returns `JsonResult`. The name input carries `data-val-remote-additionalfields=" __RequestVerificationToken"`.
- **Open:**
  - These are full pages, not popups. Their `required` attributes are kept.
  - Not pushed.

## Admin popups: every add and edit binds through Input (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. A text search found no plain `name=` fields left in the popup views and no loose handler parameters in the popup page models. Div balance was checked on the changed views. **Tested:** No, needs a browser check of the category, choice, dish, option, size, time, staff and table popups, and of the duplicate-name message on menu and category.
- **Changed:**
  - Page models under `DineBook.Web.Admin/Pages/Admin/Restaurants/` (`MenuCategories`, `MenuChoices`, `MenuDishes`, `MenuOptions`, `MenuSizes`, `MenuTimes/Edit`, `Staff`, `Tables/Edit`): a `[BindProperty] InputModal Input` with the data annotations, loaded in `OnGetAsync` and read in `OnPostAsync`. The handler parameters keep only the route values.
  - `Staff/Add.cshtml.cs`: the `NewStaffInput` class is renamed `InputModal`.
  - Category name: `PageRemote` on `Input.Name` for `MenuCategories/Add` and `Edit`, using the new `IsMenuCategoryNameAvailableAsync` (case-insensitive, per location, the category being edited excluded).
  - Views: fields use `asp-for="Input.X"`, and labels use `asp-for` too. No hand-written `id` on the popup fields, so Razor generates `Input_X`. Remote-validated name fields carry `data-val-remote-additionalfields=" __RequestVerificationToken"`, as in the sample. Checkboxes use `asp-for` and no longer set `checked` by hand.
  - `MenuTimes/Edit`: the day options use the day name as the value, so `asp-for` selects the right one. The times use `DisplayFormat` `HH:mm`.
- **Open:**
  - The remaining `PageRemote` checks need uniqueness rules in the services. Restaurant name already has one (`RestaurantAdminService`, about line 83 and 345) but its popups are not converted yet. Dish, table, staff and option names have no rule, so they have no remote check.
  - `Staff/Edit` still does not save the role, as before; `Input.Role` is bound so the select keeps its value.
  - The `Menu.cshtml` index page still has its own inline add and edit forms with the old ids. They are not popups and are not changed here.
  - Not pushed.

## Admin menu and dish popups: InputModal with PageRemote (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. The attribute usings match the reference project (`Microsoft.AspNetCore.Mvc`, `System.ComponentModel.DataAnnotations`). **Tested:** No, needs a check that the menu name popup shows the duplicate message and that the Dishes popups still save.
- **Changed:**
  - `DineBook.Application/Services/Interface/IRestaurantAdminService.cs` and `RestaurantAdminService.cs`: new `IsMenuNameAvailableAsync(restaurantId, locationId, name, exceptMenuId)`, which checks the same rule as `RenameMenuAsync` (case-insensitive, per location), with the menu being edited excluded.
  - `Pages/Admin/Restaurants/MenuMenus/Add` and `Edit`: a `[BindProperty] InputModal Input` with `Name` marked `[Required]`, `[StringLength(50)]` and `[PageRemote(PageHandler = "IsMenuNameAvailable")]`. New `[SkipValidation]` handlers `OnPostIsMenuNameAvailableAsync` return `JsonResult`. The views bind `asp-for="Input.Name"`.
  - `Pages/Staff/Menu/Dishes/Add` and `Edit`: the class is `InputModal` and the locals use explicit types. These pages have no uniqueness rule in the services, so they have no `PageRemote` yet.
- **Open:**
  - The other add and edit popups still need the same treatment. The service rules exist for restaurant name (`RestaurantAdminService` line ~83 and ~345), category name per location (~685) and menu name. Dish, table, staff and option names have no uniqueness rule in the services, so no `PageRemote` is added for them.
  - Not pushed.

## Admin popups: one layout for every popup (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. The inline scripts were syntax-checked with `node --check` (38 of 38 passed) and the div balance of each popup was checked. **Tested:** No, needs a browser check that each popup opens at the new width and that Save and Cancel sit in the footer.
- **Changed:** 38 popup files under `DineBook.Web.Admin/Pages` (the `data-ajax` forms in `Admin/Restaurants/*`, `Staff/Menu/*` and `Staff/Tables/*`) now follow one layout: `modal-dialog modal-dialog-centered modal-lg`, then `modal-content`, then the `modal-header` (an `h5.modal-title` with the close button) outside the form, then the form with the antiforgery token, a `card-body` with the fields, and a `modal-footer justify-content-start` holding the buttons. The submit button is `btn btn-success font-weight-bolder mr-2` and the other buttons are `btn btn-secondary font-weight-bolder`. Ids, `data-ajax` attributes, field names and scripts are unchanged.
- **Open:**
  - `modal-lg` is back on the dialog, as in the sample. This reverses the "modal-lg removed" entry above; the fallback wrapper strings in the `Staff/Menu`, `Staff/Tables` and `Admin/Restaurants/Menu` index scripts still use the old class and may need the same change.
  - Any footer button that is not a submit or cancel now uses the cancel style.
  - Not pushed.

## Admin popups: select pickers initialised, required removed (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. The inline scripts were syntax-checked with `node --check` (38 of 38 passed). **Tested:** No, needs a check in the browser that each popup's selects open as pickers and that validation messages still show.
- **Changed:**
  - 38 popup files under `DineBook.Web.Admin/Pages` (the `data-ajax` forms in `Admin/Restaurants/*` and `Staff/Menu/*`, `Staff/Tables/*`): each popup script now calls `$(document).find('#<FormId> .selectpicker').selectpicker('refresh');` and then `$.validator.unobtrusive.parse("#<FormId>");`, the same pattern as the reference project. A popup without a script block gets one with the nonce.
  - The plain HTML `required` attribute is removed from the popup inputs, selects and textareas. The server-side `data-val-*` rules are kept, so the unobtrusive validator still checks the form.
  - `Admin/Restaurants/MenuTimes/Add.cshtml`: the selects had the misspelled classes `selectpickerl` and `fform-control`; they are now `selectpicker` and `form-control`.
  - Inline `<script>` blocks in these popups now carry `nonce="@ViewContext.HttpContext.CspNonce()"`.
- **Open:** the cause of the select picker styling not showing is assumed to be that popups never initialised the plugin; bootstrap-select CSS and JS are in the theme bundles. Not confirmed in a browser. Not pushed.

## Admin date and time pickers (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. The JavaScript helper was syntax-checked with `node --check`. **Tested:** No, needs a browser check of the Performance filters, a restaurant Add/Edit form, the Menu times popups and a Menu window popup.
- **Changed:**
  - Time: the 16 `type="time"` inputs in `Pages/Staff/Menu/Times/Add.cshtml`, `Edit.cshtml`, `Pages/Admin/Restaurants/Menu.cshtml` (4 window inputs, plus the add and edit windows), `MenuTimes/Add.cshtml`, `MenuTimes/Edit.cshtml`, `Restaurants/Add.cshtml` and `Restaurants/Edit.cshtml` are now text inputs in the picker markup (`input-group input-group-solid date`, `data-time-wrap`), with `data-target` and `placeholder="HH:mm"`. Names, ids, `asp-for`, `required` and values are kept. An input with no id gets the id ASP.NET generates (`Input_<Property>`).
  - `Pages/Shared/_ApplicationLayout.cshtml`: a shared `initTimePickers` initializes `[data-time-wrap]` with `datetimepicker({ format: 'HH:mm' })` on page load and on every Bootstrap modal `shown.bs.modal`, so the time pickers also work in popups.
  - Date: `Pages/Admin/Performance/Index.cshtml`: the From and To filters use the date picker markup from the sample (`datepicker-input`, bootstrap-datepicker 1.9.0 in the bundle) with `format: 'yyyy-mm-dd'`, the format `ParseDay` expects. The ids and names (`perf-from`, `perf-to`, `From`, `To`) are kept.
- **Open:**
  - The sample's date format `dd-M-yyyy` is not used. Switching the server to that format would be a separate change.
  - The Restaurant Add and Edit `OpensAt` and `ClosesAt` values have `required`; the browser picker does not remove the required check.
  - Not pushed.

## Admin popups: default dialog width, modal-lg removed (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. Razor markup and class strings only. **Tested:** No, needs a check that each popup opens at the default width.
- **Changed:** 43 popup files under `DineBook.Web.Admin/Pages`, the `modal-lg` class removed from the `modal-dialog` element (59 occurrences, including the fallback wrapper strings in the scripts of `Staff/Menu`, `Staff/Tables` and `Admin/Restaurants/Menu`). The dialog is now `modal-dialog modal-dialog-centered` with `role="document"`.
- **Open:** the field classes, select classes and footer button classes of these popups are not changed. Not pushed.

## Admin theme: leftover blue and terracotta colours replaced (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. CSS only. **Tested:** No, needs a visual check of the sidebar and buttons.
- **Changed:**
  - `wwwroot/theme/layout/aside/dark.css`: menu active, hover and open states `#014C6C` and `#1b1b28` to `#285C4D`; scrollbar, bullets and arrows `#637099`, `#5c5e81` and `#1e1e2d` to `#3E806A`.
  - `wwwroot/styles/app.css`: `#015A82` and `#03698B` to `#3E806A`; `#005980` to `#204A3E`; terracotta `#A83014` to `#285C4D`; `#8F2812` to `#204A3E`.
  - `wwwroot/theme/styles/style.bundle.css`: `#03698B` to `#3E806A`; `#005980` to `#204A3E`.
- **Open:**
  - The large blue background behind the sidebar and the content cards in the screenshot is not set by any rule I could find in these files. It needs a browser inspection (computed background on the sidebar and content wrapper) to find the source.
  - The orange `#ff4400` classes in `app.css` (`symbol-webority`) are not changed.
  - Not pushed.

## Performance list requests: page route value no longer binds to Query.Page (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. **Tested:** No, needs a reload of the Performance page and a check that the list requests return 200.
- **Cause:** the debugger showed `ModelState` with one invalid entry, key `Page`, value `/Admin/Performance/Index`. Razor Pages puts the page path in the route value `page`, and it bound to `PerformanceQuery.Page`, which is an int. The conversion failed, so `AjaxModelValidationFilter` answered every `ListData` POST with 400.
- **Changed:** `Pages/Admin/Performance/Index.cshtml.cs`:
  - `PerformanceQuery.Page` is marked `[BindNever]`. The server sets it from `start` and `length` in `ListData` and in the paging code, and the page never reads it from the request.
  - Added `using Microsoft.AspNetCore.Mvc.ModelBinding;`.
- **Side effect:** a GET with `?Page=` in the query string no longer sets the page number. Nothing in the UI sends it.
- **Open:** not built or run. Confirm the five list tables load and the `views` table pages correctly. The icon-font `data:` block and the shared CSP are unchanged (see the entry below).
- Not committed.

## Admin layout: console errors fixed (2027-01-01)

- **Built:** No. The .NET SDK here is 10.0.116 and the projects target .NET 11; NuGet (`api.nuget.org`) is blocked. **Tested:** No, needs a reload of the Performance page and a check of the browser console.
- **Changed:** `Pages/Shared/_ApplicationLayout.cshtml`:
  - Removed the `<script src="/scripts/app.js">` reference. The file does not exist in the repository, and the browser logged a 404 for it.
  - Added `nonce="@ViewContext.HttpContext.CspNonce()"` to the three inline `<script>` blocks (the `KTAppSettings` block and the two `$(document).ready` blocks). The CSP blocked them without the nonce, so `KTAppSettings` was never defined and Metronic's `scripts.bundle.js` threw `ReferenceError`.
- **Open:**
  - The `POST /Admin/Performance/Index?handler=ListData` requests still return 400. The browser confirmed the request reaches the server. Its cause needs the 400 response body from the Network tab.
  - The icon font loaded as a `data:` URI is blocked because `font-src` in the shared CSP (`DineBook.Common/Web/Infrastructure/SecurityHeaders.cs`) allows only `'self'` and `https://fonts.gstatic.com`. Adding `data:` would loosen the policy for `DineBook.Customer` too, so it was not changed here. Decide whether the icons need it.
  - Not committed.

## Reverted the antiforgery token change on list pages (2027-01-01)

- **Built:** No. **Tested:** No.
- **Changed:** `Pages/Admin/Performance/Index.cshtml`, `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`: the DataTables request header is the inline `$('@Html.AntiForgeryToken()').val()` again, the same as the reference project's list pages. `Pages/Admin/Orders.cshtml`: the hidden antiforgery input added in the previous entry is removed. These three files now match the last commit.
- **Open:** the 400 responses on `POST /Admin/Performance/Index?handler=ListData` are not explained by this. Check the response body in the browser's network tab to find the cause.

## Admin list requests: antiforgery token read from the page's hidden input (2027-01-01)

- **Built:** No. Razor and script changes, not run here. **Tested:** No, needs a run of the Performance, Dashboard and Orders pages.
- **Changed:**
  - `Pages/Admin/Performance/Index.cshtml`, `Pages/Admin/Dashboard.cshtml`, `Pages/Admin/Orders.cshtml`: the DataTables request header `RequestVerificationToken` is read from `input[name="__RequestVerificationToken"]`, not from an inline `$('@Html.AntiForgeryToken()')` in the script.
  - `Pages/Admin/Orders.cshtml`: renders `<div hidden>@Html.AntiForgeryToken()</div>`, which it did not have before.
- **Why:** the security log recorded 20 "CsrfRejected" events for `POST /Admin/Performance/Index?handler=ListData` in one page load. The middleware records any 400 response on a POST as a CSRF rejection, so the real cause may not be the token. The inline token was the only difference from the pages that work.
- **Open:**
  - Not confirmed. If the rejections continue, read the 400 response body in the browser's network tab: it may come from model validation or a domain error rather than the token.
  - `SecurityMiddleware` labels every 400 on a POST as "missing or expired form token". Changing that label needs a separate change.
  - Not committed.

## Admin theme uses the Modern Sage and Emerald palette (2027-01-01)

- **Built:** No, CSS and markup only. Verified by counting replacements and searching for leftover old colours. **Tested:** No, needs a visual check in the browser.
- **Changed:**
  - Palette, from the developer's recommendation: primary buttons and top bar `#285C4D`, button hover `#204A3E`, secondary accent and success `#3E806A`, sidebar, brand and mobile header `#202B27`, main background `#F5F7F3`, headings `#202B27`, borders `#E5EAE5`, active navigation tint `#D5E5DC`. Cards stay `#FFFFFF`.
  - `wwwroot/theme/styles/style.bundle.css`, `theme/layout/aside/dark.css`, `theme/layout/brand/dark.css`, `theme/layout/header/base/light.css`, `theme/layout/header/menu/light.css`: colours mapped to the palette. The sidebar gradient in `aside/dark.css` is now the solid `#202B27`.
  - `wwwroot/styles/app.css`, `wwwroot/styles/wizard-4.css`: terracotta accents to `#285C4D`.
  - `Pages/Shared/_Aside.cshtml`: the brand div no longer uses `bg-success`, so the sidebar brand takes `#202B27`.
  - `Pages/Shared/_ApplicationLayout.cshtml` and `_AccountLayout.cshtml`: the colour config's `primary` is `#285C4D`.
  - `Pages/Admin/Dashboard.cshtml`, `Orders.cshtml`, `Payments.cshtml`, `Reports.cshtml`: chart fill and stroke are `#285C4D`.
- **Open:**
  - The Metronic success colour is now `#3E806A`, and `bg-success` is used on the login page and the scroll-to-top button, so both take the emerald.
  - Not committed.

## Remaining teal replaced in the theme bundle (2027-01-01)

- **Built:** No, CSS only. Verified by counting the replacements. **Tested:** No, needs a visual check in the browser.
- **Changed:** `DineBook.Web.Admin/wwwroot/theme/styles/style.bundle.css`: `#03759B` to `#a24a31` (19 places: `.bg-success`, which the sidebar brand, the scroll-to-top button and the login page use, and `.subheader-solid`, the welcome strip) and `#01678D` to `#8c3d28` (4 places, borders).
- **Open:** `bg-success` is also used on the login page and the scroll-to-top button, so both change colour too. Not yet committed.

## Admin theme uses terracotta throughout (2027-01-01)

- **Built:** No, CSS and one markup class only. Verified by counting the replacements. **Tested:** No, needs a visual check in the browser.
- **Changed:**
  - Metronic blue replaced by terracotta in the theme CSS: `#3699ff` to `#cf3f1d`, `#187de4` to `#a83014`, `#e1f0ff` to `#fde8e1`, and `rgba(54,153,255,…)` to `rgba(207,63,29,…)`. Files: `wwwroot/theme/styles/style.bundle.css` (409 primary, 15 hover, 30 light, 59 rgba replacements), `wwwroot/theme/layout/header/base/light.css` (8), `header/menu/light.css` (92), `aside/dark.css` (53), `brand/dark.css` (8).
  - `Pages/Shared/_Header.cshtml`: the top bar uses `bg-primary` instead of `bg-success`, so it follows the primary colour.
  - `wwwroot/theme/layout/brand/dark.css`: mobile header background `#a24a31` (was `#1a1a27`).
- **Open:**
  - The Metronic success colour (`#1bc5bd`) is unchanged, as are the other status colours (info, warning, danger). Status chips and badges keep their colours.
  - The sidebar gradient and brand colour from the previous entry are unchanged.

## Admin sidebar and brand use the earlier terracotta colours (2027-01-01)

- **Built:** No, CSS only. Verified by reading the changed lines. **Tested:** No, needs a visual check in the browser.
- **Changed:**
  - `DineBook.Web.Admin/wwwroot/theme/layout/aside/dark.css`: `.aside` and `.aside-menu` use the sidebar gradient `#bd5a3c` to `#a24a31` to `#8c3d28` (was `#03759B`). The gradient comes from the earlier Super Admin theme (`DineBook.Web/wwwroot/css/admin-theme.css` in commit `6c298f52`).
  - `DineBook.Web.Admin/wwwroot/theme/layout/brand/dark.css`: `.brand` background is `#a24a31` (was `#1a1a27`).
- **Open:**
  - The top bar in the screenshot is still blue. Its colour is not set in the files changed here, so it still needs to be found.
  - The mobile header (`.header-mobile`) and the Metronic blue accents (`#3699ff`) are unchanged.

## Popup shell classes match across admin popups (2027-01-01)

- **Built:** No (SDK not installed; NuGet blocked). Verified by grep and by counting the changes per file. **Tested:** No.
- **Changed:** 43 `.cshtml` files under `DineBook.Web.Admin/Pages` that contain a popup (modal). In each one:
  - The dialog is `modal-dialog modal-dialog-centered modal-lg` with `role="document"`. Any `id` is kept (`DishModalDialog`, `CategoryModalDialog`).
  - The header is `modal-header`. The one header with `border-0 pb-0` was changed.
  - The close button is `btn btn-xs btn-icon btn-light-dark btn-circle close` with a `flaticon2-cancel-music` icon. The icon font is in the theme bundle. The old button was `close` with `&times;`. This applies to the popups in `Restaurants/Menu.cshtml`, `Staff.cshtml`, `Tables.cshtml` as well.
  - The footer is `modal-footer justify-content-start`. It was `modal-footer` or `modal-footer justify-content-end`.
  - Page scripts, ids, form fields, and the `data-*` attributes are not changed.
- **Open:**
  - Not changed yet, so the popups still differ in these: field classes (`form-group col-md-6`, `col-6`, `form-control` on selects), the `selectpicker` class on selects (the sample uses it; it needs the plugin's refresh call in each popup), and the footer button classes.
  - The sample's failure callback uses SweetAlert (`swal.fire`). Not copied: this project uses toastr for notifications.
  - Index pages keep an empty container with the same dialog class, as before.

## Build fixes: analyzer errors in admin restaurant pages (2027-01-01)

- **Built:** No. The .NET 11 SDK is not installed here, and NuGet is blocked. The errors come from a build log on the developer's Windows machine (`TreatWarningsAsErrors` is on). Verified by reading and by checking each reported line against the file. **Tested:** No.
- **Changed:**
  - `docs/agents.md`: the no-`var` rule now covers Razor markup (`.cshtml`) only. Page models (`.cshtml.cs`) always use `var`, as IDE0007 and the repo's `.editorconfig` require.
  - 35 local declarations in `DineBook.Web.Admin/Pages/Admin/Restaurants/**/*.cshtml.cs` changed from an explicit type to `var`, at the lines the analyzer flagged (IDE0007).
  - `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml.cs`: `StateOptions` and `CityOptions` are `SelectList` properties, and `PostedOption` returns a `SelectList`, as the MenuTimes Add page does (CA1859). The view's `asp-items` binding is unchanged.
  - `DineBook.Web.Admin/Models/RestaurantCreateDto.cs`: `Tables` is a `Collection<RestaurantTableRow>` instead of `List<RestaurantTableRow>` (CA1002). The repeater binding is unchanged; only the type changed.
- **Open:**
  - Not compiled here. The next build on the developer's machine must confirm these fixes. Other `.cshtml.cs` files may have explicit types that the analyzer has not reported yet.

## Agent rules: commit directly, no zip unless asked (2026-12-31)

- **Built:** No, documentation only. **Tested:** No.
- **Changed:**
  - `docs/agents.md`, "Delivering changed files": no zip unless the developer asks; commit each task directly to git with the developer's own identity and no Claude attribution; no push unless asked.
  - `docs/agents.md`, "Do not": changed "Commit or push without being asked" to "Push without being asked", since committing is now required.
- **Open:**
  - Earlier commit `bcb8121` is authored as Claude. It is not rewritten, because that needs a force push to the shared branch.

## Menu time window Add popup follows the popup pattern (2026-12-31)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Admin/Restaurants/MenuTimes/Add.cshtml.cs`: constructor injection into `private readonly` fields (was a primary constructor); `RestaurantId`, `LocationId`, `LocationName`, `DishOptions` and `DayOptions` are page properties set in `OnGetAsync`; the form values are in `[BindProperty] Input` (`MenuItemId`, `Day`, `StartTime`, `EndTime`); dropdowns are `IEnumerable<SelectListItem>`; no `var`.
  - `OnPostAsync` takes the restaurant and location from the route, not from the form. Before, it passed `Input.RestaurantId` and `Input.LocationId`, which the form never posted, so they were 0.
  - `DineBook.Web.Admin/Pages/Admin/Restaurants/MenuTimes/Add.cshtml`: the four fields are named `Input.MenuItemId`, `Input.Day`, `Input.StartTime` and `Input.EndTime`. The route and the popup script are unchanged.
- **Open:**
  - Check in the browser that a time window is added and the Menu list reloads.
  - The service must reject a location that does not belong to the restaurant. Not checked here.

## Admin sidebar logo and dashboard activity table (2027-01-01)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/wwwroot/styles/app.css`: `#kt_brand` background is the theme's dark `#202B27` (was white). The white DineBook logo was invisible on the white header.
  - `DineBook.Web.Admin/Pages/Admin/Dashboard.cshtml`: the Recent activity table loads its rows client-side, with no paging, counter or search. The handler returns five rows in one response and does not return `recordsTotal` or `recordsFiltered`, so the counter showed "0 to 0 of 0 (filtered from NaN total entries)" and a pager.
- **Open:**
  - The page spacing the developer reported is not changed yet. Which gap is meant (beside the sidebar, above the welcome banner, or between cards) is still to be confirmed.
  - If the activity list ever grows past five rows, it needs server-side paging with `recordsTotal` and `recordsFiltered`.

## Admin login password eye icon (2027-01-01)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Login.cshtml`: the Show button is replaced by an eye icon (`la la-eye`, which switches to `la-eye-slash`) inside the password field, on the right. The icon button has `aria-label` and `aria-pressed`.
  - `DineBook.Web.Admin/wwwroot/styles/app.css`: `.login-password-wrap`, `.login-password-input` and `.login-password-toggle` replace the earlier row rules.
- **Open:**
  - The reference login page has no eye icon. Its theme does include the Line Awesome eye icons, so they were used here.
  - Check the icon's position and colour in the browser.

## Admin login password row layout (2027-01-01)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Login.cshtml`: the password input group has the `login-password-group` class.
  - `DineBook.Web.Admin/wwwroot/styles/app.css`: `.login-password-group` rules keep the password field and the Show button on one row, and the button matches the input height. The theme's full-width input rule had pushed the button onto its own line.
- **Open:**
  - The copyright line shows `v` with no version. The `Version` configuration value is not set in this environment. Not changed here.
  - Check the row layout at narrow widths in the browser.

## Admin login background image (2027-01-01)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/wwwroot/images/login-bg.png` (new): the photo half of the login design the developer supplied (975 x 768), cropped from the full screenshot. The page already used this path as the right-hand background, but the file was missing.
- **Open:**
  - The crop keeps a small strip of the green left panel at its left edge. Check the join in the browser and re-crop if it shows.
  - The image is about 900 KB. Consider compressing it before release.

## Admin login page UX (2027-01-01)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Login.cshtml`: the password field has a Show/Hide button (`aria-pressed` set) and a Caps Lock warning; the 16-character `maxlength` is removed so longer passwords are not cut off; the "Forgot Password?" link is removed because `/ForgotPassword` does not exist in this project; the buttons row is right-aligned.
  - The inline scripts now carry the CSP nonce, as the other admin views do. Without it the double-click guard would be blocked under `script-src 'self'` with nonce.
  - The login model and the backend are unchanged.
- **Open:**
  - Add a password reset page before the link returns.
  - Check the Caps Lock warning and Show/Hide in the browser.
  - The empty right-hand panel on the login page is still empty.

## Admin Startup split into Extensions and Seeding (2026-12-31)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Startup.cs`: now 101 lines. `ConfigureServices` and `Configure` only call the methods below, in the same order as before.
  - `DineBook.Web.Admin/Extensions/IServiceCollectionExtensions.cs` (new): the service registrations, grouped as `AddAdminRazorPages`, `AddAdminDataTables`, `AddAdminWebMarkupMin`, `AddAdminErrorHandlingAndCompression`, `AddAdminAuthentication` (antiforgery, cookie sign-in, authorization), `AddAdminRateLimiting`, `AddAdminDataProtection`, `AddAdminApplicationServices`. The client-key helpers used by the rate limits moved here too.
  - `DineBook.Web.Admin/Extensions/IApplicationBuilderExtensions.cs` (new): `UseAdminErrorPages`, `UseAdminForwardedHeaders`, `UseAdminStaticFiles`, and the cache and content-type helpers.
  - `DineBook.Web.Admin/Seeding/DataSeeding.cs` (new): `SeedDataAsync` and `ReadSeedKeys`, moved unchanged from `Startup`.
  - `DineBook.Web.Admin/Program.cs`: calls `DataSeeding.SeedDataAsync` (was `Startup.SeedDataAsync`); adds `using DineBook.Web.Seeding;`.
  - The code is copied line for line. The only changes are the parameters that replace the `_configuration` and `_environment` fields.
- **Open:**
  - Build in Visual Studio. The new classes are `public static` in `DineBook.Web.Extensions` and `internal static` in `DineBook.Web.Seeding`.
  - The reference project's `Startup` and `Extensions/IServiceCollectionExtensions.cs` were the pattern. Its file name keeps the `I` prefix, as the reference does.

## Security headers and RealPhotos moved to DineBook.Common (2026-12-31)

- **Built:** No, the .NET SDK is not installed here. **Tested:** No.
- **Changed:**
  - `DineBook.Common/Web/Infrastructure/SecurityHeaders.cs` (new): `SecurityHeadersExtensions` (`CspNonce()`, `UseSecurityHeaders()`), copied unchanged from commit `8fa4ade^` where it lived in the deleted `DineBook.Web.Shared` project. Namespace `DineBook.Web.Infrastructure` is kept, so call sites need no change.
  - `DineBook.Common/Web/Helpers/RealPhotos.cs` (new): `RealPhotos` (`Dish()`, `VenueBackground()`), copied unchanged from the same commit. Namespace `DineBook.Web.Helpers` is kept.
  - No other files changed. `DineBook.Common` already references `Microsoft.AspNetCore.App`, and both web projects already reference `DineBook.Common` and import both namespaces in `_ViewImports.cshtml` and `Startup.cs`.
- **Open:**
  - Build both web projects in Visual Studio to confirm the `CspNonce`, `UseSecurityHeaders` and `RealPhotos` errors are gone.
  - The `DineBook.Common` files sit under `Web/` while their namespaces stay `DineBook.Web.*`. The IDE shows namespace-folder hints for these; they are not errors.

## DataProtection:KeysPath added to appsettings (2026-12-31)

- **Built:** No (SDK not installed here; NuGet blocked). JSON parsed with Python; not run. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/appsettings.json` and `DineBook.Customer/appsettings.json`: added `"DataProtection": { "KeysPath": "" }`. Empty means not set, as before (`Startup.cs` checks `IsNullOrWhiteSpace`).
- **Open:**
  - The production folder is not in the repo. Set it in `appsettings.Production.json` on the server, or as `DataProtection__KeysPath`, and restrict that folder to the app's account.

## Restaurant Locations page restored; tab strip uses a model (2026-12-31)

- **Built:** No. `dotnet build` could not run (NETSDK1045; NuGet blocked). Verified by reading, grep, and `node --check` on the inline scripts only. **Tested:** No.
- **Changed:**
  - `Pages/Admin/Restaurants/Locations.cshtml`: the `@page` directive, the add form and the page scripts had been wrapped in Razor comments since before this session. They are restored. The `var restaurant` local is replaced by `Model.Restaurant`.
  - `Models/RestaurantTabsModel.cs` (new): record `(RestaurantId, ActiveTab)` with `TabClass` and `TabCurrent`.
  - `Pages/Admin/Restaurants/_RestaurantTabs.cshtml`: now a model-bound partial; no `var` or local functions.
  - `Details`, `Menu`, `Staff`, `Tables`, `Locations`, `Customers` (`.cshtml` and `.cshtml.cs`): a `Tabs` property replaces the `ViewData["RestaurantId"]` and `ViewData["ActiveTab"]` lines; the views call `<partial name="_RestaurantTabs" model="Model.Tabs" />`.
- **Open:**
  - The restored Locations page has not been run in a browser. Its add form posts to `OnPostAddAsync` and its table to `LocationsData`, as before.

## Admin pages: Razor variables moved to the page models (2026-12-31)

- **Built:** No. It was 18:17 IST, so a build was due before 19:00. `dotnet build` fails with NETSDK1045 (the installed SDK is 10.0.116, and the projects target .NET 11), and NuGet restore is blocked (api.nuget.org returns 403 through the proxy). Verified by reading, grep and `node --check` only. **Tested:** No.
- **Changed:**
  - Admin pages converted so that values come from the page model: Dashboard, Orders, Payments, Performance/Index, Reports, Restaurants/Customers, Restaurants/Details, Restaurants/Staff, Restaurants/Tables, Restaurants/Menu. Their `.cshtml.cs` files hold the new computed properties and handler values.
  - Restaurants Add and Edit: `var` in the handlers replaced by explicit types (`Restaurant`, `Location`, `string`, `LocationBookingPolicy`). `Add.cshtml.cs` gained `using DineBook.Domain.Entities;`.
  - `Restaurants/Performance/Index.cshtml`: removed a stray `,` in the page script (already in HEAD; it was a syntax error that stopped the DataTable from loading).
- **Open:**
  - `Restaurants/Locations.cshtml`: the whole body is inside a Razor comment, so nothing renders. Needs a decision: restore or leave as a stub.
  - `Restaurants/_RestaurantTabs.cshtml` (a partial with no page model) still builds `var` locals and functions in a `@{ }` block.
  - `value="@Model.X"` on the popup inputs is kept, because `asp-for` would change their posted names.
  - About 100 `var` declarations remain in other admin page models (not in Add or Edit).

## Restaurant Add and Edit: view values come from the page model (2026-12-31)

- **Built:** No (SDK not installed here; NuGet blocked). Verified by reading, grep and `node --check` on the inline scripts. **Tested:** No.
- **Changed:**
  - `Pages/Admin/Restaurants/Add.cshtml.cs` and `Edit.cshtml.cs`: new computed properties `SettingsFields`, `CuisineGroup`, `AmenityGroup`, `StateOptions`, `CityOptions` (the last two keep a posted value and a placeholder).
  - `Add.cshtml` and `Edit.cshtml`: the `@{ }` variable block is now only `ViewData["Title"]`; partials bind to `Model.*`; State and City use `asp-for` with `asp-items`; the Cashfree fields use `asp-for` instead of `name` and `value="@..."`.
- **Open:**
  - The other 35 admin pages with inline `@{ }` variables are not converted yet (list from the scan: Dashboard, Orders, Payments, Reports, and the restaurant Details, Tables, Staff and Menu pages).
  - Handler locals still use `var` in `Add.cshtml.cs` and `Edit.cshtml.cs` (not part of this change).

## Shared wizard script deleted (2026-12-31)

- **Built:** No (SDK not installed here; NuGet blocked). **Tested:** No.
- **Changed:**
  - Deleted `DineBook.Web.Admin/Pages/Shared/_WizardScript.cshtml` on the developer's explicit confirmation ("yes delete"). No page referenced it; the Add and Edit restaurant pages hold their wizard code inline.
- **Open:**
  - `Helpers/BookingPolicyText.ParseTables` is no longer called by Add. It is still in the code.

## Restaurant Add and Edit use the Phoenix wizard-4 layout (2026-12-31)

- **Built:** No (SDK not installed here; NuGet blocked). Verified by reading, grep and `node --check` on the inline scripts only. **Tested:** No. Not checked in a browser.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Admin/Restaurants/Add.cshtml` and `Edit.cshtml`: Metronic wizard-4 steps (`wizard-nav`, `wizard-step`, `step-content`, action buttons) run by KTWizard, as on the Phoenix assessment form. The wizard script is inline on each page. Add has 5 steps, Edit 4. Next checks the step being left; the last step copies the entered values into the review.
  - Add: Tables is a repeater (`data-repeater-list="Input.Tables"`). Rows are seeded from the `data-tables` JSON on the first load or after a failed post.
  - `Models/RestaurantCreateDto.cs`: `TablesText` replaced by `Tables` (a list of `RestaurantTableRow`: `Label`, `Seats`, `IsPrivate`).
  - `Pages/Admin/Restaurants/Add.cshtml.cs`: rows are turned into `NewTableRequest`s; a blank list adds a model error. `var` removed from the two phone lines.
  - Messages are toastr (`ToastSuccess`/`ToastError`); these pages have no SweetAlert calls.
- **Open:**
  - `Pages/Shared/_WizardScript.cshtml` (a shared script written earlier this session, not in git) is no longer referenced. It should be deleted; awaiting the developer's explicit confirmation.
  - `Helpers/BookingPolicyText.ParseTables` is no longer called by Add. It is still in the code and can be removed on confirmation.
  - The repeater rows, the step checks and the review are untested in a browser.

## Data Protection key path documented (2026-12-31)

- **Built:** No (SDK not installed here; NuGet blocked). Documentation only. **Tested:** No.
- **Changed:**
  - `docs/security.md`: the `DataProtection:KeysPath` note now says to set it per environment (for example `DataProtection__KeysPath` on each server), to restrict the folder to the app's account, and that the production path is not recorded in the repo.
- **Open:**
  - The production `DataProtection:KeysPath` value is not set in the repo and has not been confirmed on the servers.

## Admin charts render: chart containers use the height class (2026-12-31)

- **Built:** No. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and reading only. **Tested:** No.
- **Changed:**
  - Six chart containers in `DineBook.Web.Admin/Pages` had `h-300px` as a bare attribute, not a class, so they had no height and amCharts drew nothing. They now use `class="h-300px"` (Metronic's class, defined in `wwwroot/theme/styles/style.bundle.css`):
    - `Pages/Dashboard.cshtml`: `bookings-chart`, `orders-chart`
    - `Pages/Admin/Dashboard.cshtml`: `revenue-chart`
    - `Pages/Admin/Reports.cshtml`: `revenue-chart`
    - `Pages/Admin/Payments.cshtml`: `revenueChart`
    - `Pages/Admin/Orders.cshtml`: `orders-chart`
- **Open:**
  - Not confirmed in a browser. The chart data endpoints and the amCharts 5 files were checked by reading only.

## Toasts use Metronic's toastr; custom toastr references removed (2026-12-31)

- **Built:** No. It is 09:56 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and reading only. **Tested:** No.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Shared/_ApplicationLayout.cshtml` and `DineBook.Customer/Pages/Shared/_ApplicationLayout.cshtml`: the links to `~/lib/toastr/toastr.min.css` and `~/lib/toastr/toastr.min.js` are removed. The layouts use the toastr library in `theme/scripts/plugins.bundle.js` (it sets `window.toastr`) and its styles in `theme/styles/plugins.bundle.css`, both loaded by the layouts already.
- **Open:**
  - `DineBook.Web.Admin/wwwroot/lib/toastr/` (`toastr.min.css`, `toastr.min.js`, 2 files) is deleted on the developer's explicit confirmation on 2026-12-31. No layout refers to it now. The customer project serves its static files from the admin project's `wwwroot`, so it is covered too.
  - The toast fault is not confirmed. The browser console error for one page is needed.
- **Schema:** none.

## DineBook.Web.Admin: icon helper deleted; toast in its own script block (2026-12-31)

- **Built:** No. It is 09:58 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and reading only. **Tested:** No. The toast fault is not reproduced in a browser.
- **Deleted (on the developer's explicit confirmation, 2026-12-31):** `DineBook.Web.Admin/Helpers/Icons.cs` (50 lines: the static `Icons` class, its `Svg` method and 30 SVG icon definitions). Nothing in the admin project referred to it after the Font Awesome change.
- **Changed:**
  - `DineBook.Web.Admin/Pages/Shared/_ApplicationLayout.cshtml`: the server toast (`#toast-host`) runs in its own `$(document).ready` block, after the menu and logout code. It was inside the same callback, so an error earlier in that callback, on any page, would stop the toast. The logic is unchanged.
- **Open:**
  - The toast fault is not confirmed. The developer reports that no admin page shows the toast, including after a failed sign-in and after a success. The browser console error for one of those pages is needed to confirm the cause.
  - The customer project's changes from earlier in this turn (toastr stylesheet, 17 icon replacements) are kept, as the developer asked.
- **Schema:** none.

## DineBook.Web.Admin: SVG icon calls replaced with Font Awesome (2026-12-31)

- **Built:** No. It is 09:54 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and reading only. **Tested:** No.
- **Changed:**
  - 39 `Icons.Svg(...)` calls in 9 files under `DineBook.Web.Admin/Pages/` are replaced with Font Awesome `<i class="fas fa-...">` tags. The mapping is calendar to calendar-alt, orders to shopping-bag, shield to shield-alt, clock, check, card to credit-card, users, tables to th-large, store, menu to book-open, lock, rupee to rupee-sign, mail to envelope, eye-off to eye-slash, and eye. Calls at size 22 get `fa-lg`; the others keep the surrounding text size. Font Awesome is already in the admin's plugin bundle.
- **Open:**
  - `DineBook.Web.Admin/Helpers/Icons.cs` (50 lines) has no references left in the admin project. It is not deleted yet, because deletion needs the developer's explicit confirmation.
  - The toast in the admin layout looks correct by reading (stylesheet, host, and script in the ready handler). The reported failure has not been reproduced; the page and action are needed.
- **Schema:** none.

## DineBook.Customer: toasts show; icons use Font Awesome (2026-12-31)

- **Built:** No. It is 09:52 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and reading only. **Tested:** No. The toast fix is not verified in a browser.
- **Changed:**
  - `DineBook.Customer/Pages/Shared/_ApplicationLayout.cshtml`: the page loads `~/lib/toastr/toastr.min.css`, as the admin layout does. The toast script loaded toastr's JavaScript but not its stylesheet, so the toast container had no position and the message did not show.
  - `DineBook.Customer/Pages/Restaurants/Registration.cshtml`, `Location.cshtml`, `LocationLogin.cshtml`: the 17 `Helpers.Icons.Svg(...)` calls are replaced with Font Awesome `<i class="fas fa-...">` tags. The mapping is mail to envelope, lock, eye, eye-off to eye-slash, user, pin to map-marker-alt, clock, phone, and arrow to arrow-right. Font Awesome (the `.fas` class) comes from the Metronic plugin bundle already loaded by the layout.
- **Open:**
  - `DineBook.Customer/Helpers/Icons.cs` (50 lines) is no longer used by the customer pages. It is not deleted yet, because deletion needs the developer's explicit confirmation.
  - The admin project has its own copy of the helper and its calls. Not changed.
- **Schema:** none.

## DineBook.Customer: no reference to Shared; needed code copied into the project (2026-12-31)

- **Built:** No. It is 09:51 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and file counts only. **Tested:** No.
- **Changed:**
  - `DineBook.Customer/DineBook.Customer.csproj`: the ProjectReference to `DineBook.Web.Shared` is removed.
  - Copied from the Shared project (as it was at commit `8fa4ade^`, before the folder was deleted) into `DineBook.Customer`: `Infrastructure/` (15 files: AppPageModel, AppRoles, CurrentUser, DashboardAddress, DomainErrorPageFilter, GlobalExceptionHandler, HttpContextCurrentUserProvider, PaymentSecretProtector, RestaurantCookie, SecurityLogCleanupService, SecurityMiddleware, ThreatDetector, AjaxModelValidationFilter, ClientInfo, OrderChartBuilder), `Helpers/` (BookingPolicyText, Icons, Money, ResponsiveImage, WebRootBillLogoProvider), `Models/RestaurantHeader.cs`, `Validation/` (four files; namespace `DineBook.Web.Validation`), and `Pages/Shared/` (22 files: layouts, partials and components).
  - Not copied: the admin-only classes (AdminAlerter, ApplicationAuthorize, PaymentReconcileService, RefundRetryService, ReservationHoldExpiryService, SecurityHeaders), `SignInRedirect`, and the helpers and models the customer does not use.
  - `DineBook.Customer/Startup.cs`: the login and access-denied handlers redirect to `/`. The `SignInRedirect` references are removed.
  - `DineBook.Customer/Pages/_ViewImports.cshtml`: adds `DineBook.Domain` and `DineBook.Common.Extensions`.
  - `docs/projectstructure.md`: the Shared tree line and project references are updated, and the Shared paths now point at `DineBook.Web.Admin`.
- **Open:**
  - `DineBook.Customer/DineBook.Customer.csproj` still links its static files to `..\DineBook.Web.Admin\wwwroot` (a Content link). That is a reference from the customer project to the admin project's folder, and it is not removed here.
  - The sign-in page's account query and the staff links are not changed in this project.
  - `DineBook.Customer/Pages/Restaurants/LocationLogin.cshtml.cs` still calls `LoginAsync` with more arguments than the interface declares (already open).
  - `DineBook.Web.Shared` is deleted; the copies in the customer project are the only copies of these files outside the admin project.
- **Schema:** none.

## DineBook.Web renamed to DineBook.Web.Admin; Shared project removed (2026-12-31)

- **Built:** No. It is 09:47 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by git status, grep and the move's file counts only. **Tested:** No.
- **Changed:**
  - The project folder, csproj and solution entry: `DineBook.Web/` and `DineBook.Web.csproj` are now `DineBook.Web.Admin/` and `DineBook.Web.Admin.csproj`. The folder was merged with the existing `DineBook.Web.Admin/` (no file paths collided). Namespaces still use the `DineBook.Web.*` prefix; only the assembly name changed, and `Pages/_ViewImports.cshtml` imports `DineBook.Web.Admin` for tag helpers.
  - `DineBook.slnx`: the project path is updated.
  - `DineBook.Customer/DineBook.Customer.csproj`: the Content link points at `..\DineBook.Web.Admin\wwwroot`.
  - `.editorconfig` comment and `DineBook.Email/README.txt` (the `--project` example for user-secrets) name `DineBook.Web.Admin`.
  - Current docs (`docs/*.md` except `changelog.md`, `changelog-archive.md` and `baseline.txt`, which are history): the project name and paths are updated.
- **Open:**
  - The C# namespaces still say `DineBook.Web.*`. About 160 files use them. Renaming them is a separate, larger change.
  - `DineBook.Web.Admin/Properties/launchSettings.json` and `DineBook.Customer/Properties/launchSettings.json` still name the profile `DineBook.Web`.
  - The committed change is `8fa4ade`. It is not pushed.
- **Schema:** none.

## Shared sign-in: one account query per attempt (2026-12-31)

- **Built:** No. It is 09:36 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by reading and grep only. **Tested:** No.
- **Changed:**
  - `DineBook.Application/Services/WebAuthenticationService.cs`: the account lookup is split out. `FindAccountAsync(email, restaurantId)` loads the account once, with its roles. `SignInAsync(user, password)` checks the password and issues the cookie, and a null account still does the same hashing work as a real account. `LoginAsync(email, password, restaurantId)` keeps its signature and calls the two, so the staff and customer callers are unchanged.
  - `DineBook.Application/Services/Interface/IWebAuthenticationService.cs`: adds `FindAccountAsync` and `SignInAsync`.
  - `DineBook.Web/Pages/Login.cshtml.cs` (the shared sign-in page): the handler loads the account with `FindAccountAsync`, checks the inactive status, then signs in with `SignInAsync` on that same account. The separate account query in the page is removed. The `var` declarations in the page model are replaced with explicit types (`bool`, `string`, `long?`, `ApplicationUser`, `LocationContext`). The messages and the order of checks are unchanged.
- **Database calls per sign-in attempt (estimate, counting the queries in code):**
  - Before: location lookup (only with a link) + 3 lockout counts + the page's account lookup + `LoginAsync`'s account lookup = 5 to 6 reads. Success adds 1 restaurant and location lookup.
  - After: location lookup (only with a link) + 3 lockout counts + 1 account lookup = 4 to 5 reads. Success adds the same 1 lookup.
  - Net saving: one account query per attempt.
- **Open:**
  - The three lockout counts are kept. Loading the window's failure rows into memory would let one attacking address make the server load more rows per attempt. Merging them into fewer queries needs a careful rewrite and a test database.
  - The restaurant and location lookup on success could be folded into the account query. Not done: it needs the entity navigations checked, and no compiler is available.
  - `DineBook.Web/Pages/Staff/LocationLogin.cshtml.cs` still has `var` declarations (not changed here).
  - `DineBook.Customer/Pages/Restaurants/LocationLogin.cshtml.cs` calls `LoginAsync` with more arguments than the interface declares. That project was already out of step and is not changed.
- **Schema:** none.

## DineBook.Web: admin-only sign-in page deleted; one shared sign-in page (2026-12-31)

- **Built:** No. It is 09:30 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by git status and grep only. **Tested:** No.
- **Deleted (on the developer's explicit confirmation, 2026-12-31):** `DineBook.Web/Pages/Admin/Login.cshtml` (70 lines) and `DineBook.Web/Pages/Admin/Login.cshtml.cs` (128 lines). This removes the `/admin/login` address. Administrators and everyone else now sign in on the shared `/Login` page (`DineBook.Web/Pages/Login.cshtml(.cs)`).
- **Open (broken references, not changed):**
  - `DineBook.Web/Pages/Logout.cshtml` line 26 and `DineBook.Web/Pages/Error.cshtml` line 13 use `asp-page="/Admin/Login"`. The page no longer exists, so these links fail when rendered.
  - `DineBook.Web/Pages/Logout.cshtml.cs` line 92 redirects to `/Admin/Login`. It fails at runtime for administrators who sign out.
  - Comments in `DineBook.Web/Pages/Logout.cshtml.cs` (line 91), `DineBook.Web/Pages/Staff/LocationLogin.cshtml.cs` (line 18) and `DineBook.Web/Startup.cs` (line 182) still name `/admin/login`.
  - `DineBook.Customer` links to `/Admin/Login` in `Logout.cshtml`, `Error.cshtml` and `Logout.cshtml.cs`. Not changed.
  - The developer said the links already point to `/login`. That does not match this repository, so they still need repointing.
- **Schema:** none.

## DineBook.Web: no reference to Shared; customer colours use the old brand (2026-12-31)

- **Built:** No. It is 09:28 IST, so a build was due. The .NET 11 SDK is not installed here (only .NET 10.0.116 is available) and NuGet (api.nuget.org) is blocked, so `dotnet build` cannot run. Verified by grep and file comparison only. **Tested:** No.
- **Changed:**
  - `DineBook.Web/DineBook.Web.csproj`: the ProjectReference to `DineBook.Web.Shared` is removed.
  - `DineBook.Web.Shared` is deleted (folder and its `DineBook.slnx` line), on the developer's explicit confirmation on 2026-12-31. It held csproj, Helpers, Infrastructure, Models, Pages/Shared, Validation, ViewComponents and Pages/_ViewImports.cshtml. The customer project's needed files were copied first (see below).
  - Copied from `DineBook.Web.Shared` into `DineBook.Web` (only the files the customer project uses): `Infrastructure/` (AppPageModel, AppRoles, CurrentUser, DashboardAddress, DomainErrorPageFilter, GlobalExceptionHandler, HttpContextCurrentUserProvider, PaymentSecretProtector, RestaurantCookie, SecurityLogCleanupService, SecurityMiddleware, ThreatDetector, AjaxModelValidationFilter, ClientInfo, OrderChartBuilder), `Helpers/` (BookingPolicyText, Icons, Money, ResponsiveImage, WebRootBillLogoProvider), `Models/` (CheckGroup, LocationSettingsDto, LocationSettingsFields, RestaurantCreateDto, RestaurantEditDto, RestaurantHeader), `Validation/` (four files; namespace `DineBook.Web.Validation`), `ViewComponents/LocationPillViewComponent.cs`, and `Pages/Shared/` (Components/LocationPill/Picker and Pill, Components/_BookingSteps, _CheckGroup, _LocationSettingsFields, _MenuGrid, _RestaurantHeader, _SlotGroup, _AddressSelectScript, _CelebrateScript, _ImgFallbackScript, _PayDepositScript).
  - Not copied: the six classes (AdminAlerter, ApplicationAuthorize, PaymentReconcileService, RefundRetryService, ReservationHoldExpiryService, SecurityHeaders), `SignInRedirect`, and the helpers and models the customer project does not use.
  - `DineBook.Web/Startup.cs`: the login and access-denied handlers redirect to `/`. The `SignInRedirect` references are removed.
  - `DineBook.Web/Pages/_ViewImports.cshtml`: adds `DineBook.Domain` and `DineBook.Common.Extensions`.
  - Colours (customer project files only): `wwwroot/styles/app.css` and `wwwroot/styles/wizard-4.css` move from teal `#03759B` (and `#01678D`, `#014C6C`, `#009BA3`) to the old brand red `#CF3F1D`, with hover `#A83014`, darkest `#8F2812` and tint `#CF3F1D1A`. These values come from the old theme's `--brand`, `--brand-hover` and sidebar gradient. `Pages/Shared/_ApplicationLayout.cshtml` and `_AccountLayout.cshtml`: the Metronic palette's primary becomes `#CF3F1D` and its light primary becomes `#FDE8E1`.
- **Open:**
  - The vendor bundle `wwwroot/theme/styles/style.bundle.css` still paints `.btn-primary`, links and other Metronic components in blue `#3699FF`. Nothing in `app.css` overrides them yet. A decision is needed on overriding them in `app.css`.
  - `#1BC5BD` (success) and `#FF4400` (accent) are kept as they are.
  - `DineBook.Customer` (a third web project, not in the two-project rule) still references `DineBook.Web.Shared` in `DineBook.Customer/DineBook.Customer.csproj` (line 19). That project no longer loads until the reference is removed or the project is deleted. Not changed: the developer said to delete only the Shared project.
  - The customer project's `AppPageModel` still sends staff and managers to the dashboard. The change to the restaurant login page was dropped with the earlier reset and is not reapplied here.
- **Schema:** none.

## Admin dashboard at /Dashboard, as in Phoenix (2026-12-29)

- **Built:** No. The .NET SDK is not installed here, so no build could run. **Tested:** No. Verified by reading the changed code and grepping the docs only.
- **Changed:** `DineBook.Web/Pages/Admin/Dashboard.cshtml` now has `@page "/Dashboard"`. The page name stays `/Admin/Dashboard`, so the `AdminOnly` folder policy, `Url.Page("/Admin/Dashboard")` and `RedirectToPage("/Admin/Dashboard")` all still work and now generate `/Dashboard`. The staff dashboard keeps its own route, `/{slug}/{locationSlug}`, so the two do not clash.
- **Docs:** `docs/api.md`, `docs/testing.md`, `docs/projectstructure.md` and `docs/security.md` now give `/Dashboard` as the admin dashboard address.
- **Open:** `DineBook.Customer/Pages/Logout.cshtml.cs` still sets `CancelPage = "/Admin/Dashboard"` in its unreachable admin branch. Remove it if the customer logout keeps no admin branch.
- **Schema:** none.

## Admin role groups in one place (2026-12-29)

- **Built:** No. The .NET SDK is not installed here, so no build could run. **Tested:** No. Verified by reading the changed code only.
- **Added:** `DineBook.Web.Shared/Infrastructure/AppRoles.cs`: role name constants (`AdminRole`, `StaffRole`, `ManagerRole`), `StaffAreaRoles` (the comma-separated string for `[Authorize]`) and `StaffAreaUserRoles` (the array for page lists).
- **Changed:** `DineBook.Web/Startup.cs` (the `AdminOnly` and `StaffArea` policies use `AppRoles`); `DineBook.Web/Pages/Dashboard.cshtml.cs` (`AllowedRoles = AppRoles.StaffAreaUserRoles`); `DineBook.Web/Pages/Staff/Details.cshtml.cs` (`[Authorize]` uses `AppRoles.StaffAreaRoles`). The role set is unchanged: Staff and Manager for the staff area, Admin for admin.
- **Not changed:** role checks written with `IsInRole(nameof(...))` in `Staff/Reservations`, `Admin/Login`, `Logout` and the shared `_Header`, `_Aside` and `_RestaurantHeader` views still use role names directly. Move them to `AppRoles` if you want one name source everywhere.
- **Schema:** none.

## Admin dashboard returns 403 to non-staff (2026-12-29)

- **Built:** No. The .NET SDK is not installed here, so no build could run. **Tested:** No. Verified by reading the changed code only.
- **Changed:** `DineBook.Web/Pages/Dashboard.cshtml.cs`. A visitor who is not Staff or Manager now gets HTTP 403 instead of a redirect to `/Restaurants/Location`, which is a customer page the admin app does not serve. This follows the Phoenix base page, which answers a wrong role with `Forbidden()`.
- **Added:** `Forbidden()` on `DineBook.Web.Shared/Infrastructure/AppPageModel.cs`, beside `Ok()`, as the Phoenix base page has. The dashboard calls it.
- **Added:** `AllowedRoles` list and `HasAllowedRole()` on `AppPageModel`, as the Phoenix base page has. Each page sets its own list in its constructor. The dashboard sets Staff and Manager and checks the list.
- **Open:** the other cross-app links listed in the previous entry are still broken at runtime.
- **Schema:** none.

## Cross-app link helper removed (2026-12-29)

- **Built:** No. The .NET SDK is not installed here (`dotnet` not found), so no build could run. **Tested:** No. Verified by grep and by parsing both `appsettings.json` files as JSON.
- **Why:** the reference Phoenix project is a single app with no second site, no base-URL settings and no cross-app links. The earlier link helper was removed to follow that layout.
- **Removed:** `DineBook.Web.Shared/Infrastructure/SiteLinks.cs`; the `Apps` section from `DineBook.Web/appsettings.json` and `DineBook.Customer/appsettings.json` (the admin file matches git HEAD again).
- **Reverted to `asp-page` and `RedirectToPage`:** the public header and footer in `_ApplicationLayout`; admin logout (customer branch and "Stay signed in" link restored); admin dashboard redirect for non-staff; staff login "Create an account" and "Skip to the menu" links; customer logout (admin cancel link and admin redirect restored); customer "Administrator sign in" link and error page "Back to the sign-in page" link.
- **Open:** links that point to a page in the other app are now broken at runtime, because each app has its own routes. These are: the admin dashboard redirect to `/Restaurants/Location`; the staff login links to `/Restaurants/Registration` and `/Restaurants/Menu`; the customer logout and error page links to `/Admin/Login`; the admin logout and layout links to `/Restaurants/Index`, `/Customer/Reservations` and `/Restaurants/Profile`. Decide whether to remove these links, keep them as plain paths on one host, or add a different approach.
- **Schema:** none.

## Split into two web apps: DineBook.Customer and DineBook.Web (2026-12-29)

- **Built:** No. The build rule requires a build before 19:00 IST, but the .NET SDK is not installed here (`dotnet` not found), so nothing could compile. **Tested:** No. Verified by grep for cross-app page names, file listings and reading the changed code only. The first build on a developer machine is the real check.
- **What changed:** DineBook is now two web apps on one solution. `DineBook.Customer` serves customers (restaurant pages, menu, booking, reservations, payments, telemetry, checkout). `DineBook.Web` serves administrators, staff and managers (admin pages, staff pages, the staff dashboard). Each app has its own sign-in and its own cookie.
- **Local ports:** Customer `https://localhost:7081` and `http://localhost:5081`. Admin `https://localhost:7082` and `http://localhost:5082`. Set in each `Properties/launchSettings.json`.
- **Cookies:** customer `DineBook.Auth` (unchanged name); admin renamed from `DineBook.Auth` to `DineBook.Admin.Auth`. Staff and admins must sign in again after this change.
- **Sign-in rules:** the customer login accepts only the Customer role (`LocationLogin` in the customer app). The staff login accepts only Staff and Manager (`Pages/Staff/LocationLogin` in the admin app). The admin login accepts only Admin. The role check runs in `WebAuthenticationService.LoginAsync` before the cookie is issued (new `allowedRoles` and `wrongRoleMessage` parameters).
- **Cross-app links:** links to pages in the other app use the base addresses in `Apps:Customer:BaseUrl` and `Apps:Admin:BaseUrl` (appsettings in both apps). The helper is `DineBook.Web.Shared/Infrastructure/SiteLinks.cs`. The public header and footer in `_ApplicationLayout` use it. Changed links: admin logout "Stay signed in" goes to the staff dashboard; a non-staff visitor to the admin dashboard goes to the customer location page; the staff login's "Create an account" and "Skip to the menu" go to the customer app; the customer logout's admin redirect and "Administrator sign in", and the customer error page's "Back to the sign-in page", go to the admin sign-in.
- **Added:** `DineBook.Customer/` (`DineBook.Customer.csproj`, `Program.cs`, `Startup.cs`, `appsettings.json`, `Properties/launchSettings.json`, `Pages/` with the customer pages, plus copies of `_ViewStart`, `_ViewImports`, `Error`, `Logout`). The customer project shares the static files in `DineBook.Web/wwwroot` through a linked `Content` item. `DineBook.Web/Pages/Staff/LocationLogin.cshtml(.cs)` (staff and manager login). `DineBook.Web.Shared/Infrastructure/SiteLinks.cs`. `DineBook.slnx` lists the new project.
- **Moved from DineBook.Web to DineBook.Customer:** `Pages/Restaurants/`, `Pages/Reservations/`, `Pages/Payments/`, `Pages/Telemetry/`, `Pages/Customer/`, `Pages/Checkout.cshtml(.cs)`. The customer `LocationLogin` keeps its role list (Customer only).
- **Startups:** the admin app keeps `SecurityLogCleanupService` and the admin and staff conventions. The customer app runs `RefundRetryService`, `PaymentReconcileService` and `ReservationHoldExpiryService`. Admin seeding (`SeedDataAsync`) stays in the admin app only. The customer app's root `/` redirects to `/Error/404`.
- **Changed:** `WebAuthenticationService.LoginAsync` (role check); `DineBook.Web/Pages/Logout.cshtml(.cs)` (no customer branch; staff redirect to `/Staff/LocationLogin`); `DineBook.Web/Pages/Dashboard.cshtml.cs` (IConfiguration injected for the customer redirect); `DineBook.Customer/Pages/Logout.cshtml(.cs)`; `DineBook.Customer/Pages/Error.cshtml`; `_ApplicationLayout.cshtml`; `docs/projectstructure.md`, `docs/security.md`, `docs/architecture.md`, `docs/api.md`.
- **Open:**
  - Not compiled. Watch for IDE0005 (unused usings) becoming errors under `TreatWarningsAsErrors` in the customer `Startup.cs`, after the seeding code was removed.
  - The helpers `CacheControlFor`, `StaticContentTypes`, `ClientPartitionKey`, `IsEmailCheck` and `ClientKey` are now duplicated in both `Startup.cs` files. They should move to the shared library.
  - Both apps share one DataProtection application name (`DineBook`) and key path, so antiforgery and auth cookies from one app can be read by the other if the same key path is used. Give the admin app its own application name or key folder if that matters.
  - Uploads written under one app's `wwwroot` are not seen by the other app's copy of the static files (the customer app links to the admin app's folder on disk).
  - The customer error page's "Back to the sign-in page" now sends customers to the admin sign-in, which kept the old behaviour. Decide whether it should go to the customer home page instead.
  - The customer app's root `/` redirects to `/Error/404`. The old single app had a platform root. Decide the customer app's home page.
- **Schema:** none.

## Shared code moved to DineBook.Web.Shared (2026-12-29)

- **Built:** No. The build rule requires a build before 19:00 IST, but the .NET SDK is not installed here (`dotnet` not found), so no build could run. **Tested:** No. Verified by file listing, grep for old paths, and reading the project references only. The first build on a developer machine is the real check.
- **Step:** first step of splitting DineBook into two apps (Customer and Admin). This step creates the shared Razor class library only. The two apps, their cookies, their ports and the page moves are not done yet.
- **Added:** `DineBook.Web.Shared/DineBook.Web.Shared.csproj` (Razor SDK, same analyzer settings as DineBook.Web, references Application, Infrastructure, Common and Pdf) and `DineBook.Web.Shared/Pages/_ViewImports.cshtml` (the web project's usings, without its tag helper line, because the web assembly is not referenced by the library).
- **Moved (same namespaces, `git mv` where possible):** `Pages/Shared/` (layouts, partials, Components) to `DineBook.Web.Shared/Pages/Shared/`; `ViewComponents/LocationPillViewComponent.cs`; `Helpers/`, `Infrastructure/`, `Models/`, `Validation/` (all `.cs` files).
- **Changed:** `DineBook.Web/DineBook.Web.csproj` (references DineBook.Web.Shared), `DineBook.slnx` (new project), `docs/projectstructure.md` (tree, references, moved paths, and the layout and aside file names, which were out of date: `_ApplicationLayout.cshtml` and `_Aside.cshtml`).
- **Open:**
  - Not compiled. Check for `TreatWarningsAsErrors` and analyzer warnings on the first build.
  - `DineBook.Web/Pages/Shared` no longer exists; the web project's `Pages/_ViewStart.cshtml` still applies to the shared partials by path, which should keep current behaviour. Confirm on the first run.
  - `Infrastructure/SecurityHeaders.cs` only mentions the old Startup class in a comment.
- **Schema:** none.

## Unused wwwroot files deleted (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by a grep for each deleted name (no references left) and a check that every local `src` and `href` in `Pages` still resolves.
- **Deleted, on the developer's explicit confirmation ("yes delete"):**
  - `wwwroot/lib-archive/` (the old `lib` copies: theme, datatables, intl-tel-input, jquery-validate, jquery-unobtrusive, libphonenumber, amcharts)
  - `wwwroot/lib/alpine/` (`cdn.min.js`)
  - `wwwroot/scripts/amCharts/radar.js`
  - `wwwroot/external/libphonenumber/` (`libphonenumber-max.js`; the folder is now gone)
  - `wwwroot/fonts/` (Inter and Plus Jakarta Sans fonts and their licence texts; the folder is now gone)
  - `wwwroot/img/flags/` (country flag SVG and WebP files)
  - `wwwroot/img/auth/` (empty folder)
  - `wwwroot/PHOTO_ASSET_NOTES.txt`
- **Kept:** `wwwroot/favicon.ico` (browsers request it by default), `wwwroot/lib/toastr`, `wwwroot/lib/fontawesome`.
- **Impact:** restoring any of these needs the project zip sent earlier or git history.
- **Open:** `validate-options.js` mentions libphonenumber, but no page loads the library now. Check that phone validation still behaves as intended.
- **Schema:** none.

## Shared layout follows the reference layout; amCharts and bundle CSS from the reference (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by file comparison, a check that every local `src` and `href` in `Pages` resolves, and a grep for `_AppLayout` (none left in code).
- **Changed:** `Pages/Shared/_AppLayout.cshtml` renamed to `_ApplicationLayout.cshtml`. All 36 pages with `Layout = "_ApplicationLayout"` and the comments that name it are updated.
- **Added:** `Pages/Shared/_Header-Mobile.cshtml` (reference markup), rendered in the Metronic shells when the side menu shows. `Pages/Shared/_Scrolltop.cshtml` now uses the reference markup.
- **Changed:** `wwwroot/scripts/amCharts/` (index, xy, animated, radar) and `wwwroot/theme/styles/plugins.bundle.css` and `style.bundle.css` are now the reference copies, replacing DineBook's versions. The rebranded bundle CSS from `lib/theme` is no longer loaded.
- **Kept:** toastr (`wwwroot/lib/toastr`) and the toast script in the layout. The role-based side menu, public customer shell, location pill and real-user monitoring stay in the code.
- **Open:**
  - The reference `_Page-Loader` shows `~/images/Loader.gif`, which the reference upload does not include. DineBook keeps its spinner.
  - The reference `_ValidationScriptsPartial` points at `~/lib/jquery-validation*` paths that do not exist. DineBook keeps the `external/jquery.validate` paths.
  - The footer, header role labels and aside menu items keep DineBook's text and role logic.
  - The `_ApplicationLayout` header and body markup are not yet matched line by line to the reference (`_Header` and `_Aside` still differ in code).
- **Schema:** none.

## wwwroot folders follow the reference layout (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by byte comparison with the reference files, a check that every local `src` and `href` in `Pages` resolves to a file under `wwwroot`, and a grep for old `lib/` paths (none left in `Pages`).
- **Changed:** vendor files moved from `wwwroot/lib` to the reference layout, and the references in `Pages` repointed:
  - `lib/theme` to `wwwroot/theme` (the layouts load `/theme/...`). Its two bundle CSS files stay as DineBook's own versions, because they carry the staff rebrand and differ from the reference copies. Its other files were identical.
  - `lib/datatables` to `wwwroot/external/datatables` (added `jquery.dataTables.min.js`).
  - `lib/intl-tel-input` to `wwwroot/external/intlTelInput` (all files identical). Pages and the Restaurants forms use `/external/intlTelInput/...`. The layout link used the lower-case `intltelinput` path and is now `intlTelInput`.
  - `lib/libphonenumber` to `wwwroot/external/libphonenumber`.
  - `lib/jquery-validate` and `lib/jquery-unobtrusive` to `wwwroot/external/jquery.validate` (added `validate-options.js`, not referenced by any page).
  - `lib/amcharts` to `wwwroot/scripts/amCharts`. These files differ from the reference copies, so DineBook's versions are kept.
  - `_ValidationScriptsPartial.cshtml` loads `/external/jquery.validate/jquery.validate.js` and `jquery.validate.unobtrusive.js` in place of the two missing `lib/jquery-validation*` paths.
- **Kept in `wwwroot/lib`:** `toastr` (for toast messages; the reference layout has no toast library), `alpine` and `fontawesome`. None of these has a reference-layout equivalent.
- **Archived, not deleted:** the old folders are in `wwwroot/lib-archive/` (`theme`, `datatables`, `intl-tel-input`, `jquery-validate`, `jquery-unobtrusive`, `libphonenumber`, `amcharts`).
- **Changed:** `Pages/Shared/_AppLayout.cshtml`, `Pages/Shared/_ValidationScriptsPartial.cshtml`, `Pages/Admin/Login.cshtml` (comment), the amCharts pages (`Dashboard`, `Admin/Dashboard`, `Admin/Orders`, `Admin/Payments`, `Admin/Reports`), the intl-tel-input pages (`Admin/Restaurants/Add`, `Edit`, `Locations`, `Restaurants/Profile`, `Registration`), `docs/projectstructure.md`, `baseline.txt`.
- **Open:**
  - The reference layout's `styles/app.css`, `account.css` and `wizard-4.css` are in `wwwroot/styles`, and its `scripts/validate-options.js` is in `wwwroot/scripts`. Those files were not changed.
  - `wwwroot/fonts`, `images`, `img` and `js` stay as they are. The reference layout uses `Fonts`, `assets` and `scripts`, and the case differs.
  - The reference layout's other `amCharts` file (`radar.js`) and its unused vendor libraries are not copied, because no page loads them.
  - The Task 119 and Task 120 script files described in earlier entries are still missing from the upload and git history.
- **Schema:** none.

## Missing theme, style and vendor files restored (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by byte comparison with the supplied reference upload, a `node --check` of `validate-options.js`, and a scan of the layout references only.
- **Cause:** `_AppLayout.cshtml` and `_AccountLayout.cshtml` link `/theme/...`, `/styles/...`, `/scripts/validate-options.js` and `/external/...`, but those folders were not in the upload, so the admin and account shells loaded no theme CSS.
- **Added:** `wwwroot/theme/` (the whole theme folder from the reference upload: layout header, aside and brand CSS, the two bundle CSS and bundle JS, and the fonts they use), `wwwroot/styles/` (`app.css`, `account.css`, `wizard-4.css`), `wwwroot/scripts/validate-options.js`, `wwwroot/external/cropper/cropper.bundle.css`, `wwwroot/external/datatables/datatables.bundle.css`, `wwwroot/external/fullcalendar/fullcalendar.bundle.css`, `wwwroot/external/jquery.validate/jquery.validate.js` and `jquery.validate.unobtrusive.js`, and `wwwroot/external/intlTelInput/` (`intlTelInput.css`, `flags.png`, `flags@2x.png`).
- **Not copied:** the reference upload's `assets/` folder (customer images and project documents, not referenced by DineBook), and its risk-assessment and chart scripts, which DineBook does not load. Existing `wwwroot/external/jquery.validate/jquery.unobtrusive-ajax.js` was kept.
- **Changed:** `docs/projectstructure.md` (styles and scripts row), `baseline.txt`.
- **Open:**
  - `/theme/styles/style.bundle.css` and `plugins.bundle.css` from the reference upload differ from `wwwroot/lib/theme/styles/` (the staff rebrand). The layouts now load the reference versions. Decide whether to point them at `~/lib/theme/styles/`.
  - `_AppLayout.cshtml` links `~/external/intltelinput/intltelinput.css` (lower case). The folder is `intlTelInput`, so this resolves on Windows only. Change the link to `intlTelInput` for Linux hosts.
  - `_AppLayout.cshtml` and `_AccountLayout.cshtml` still reference `~/lib/jquery-validation/dist/jquery.validate.min.js` and `~/lib/jquery-validation-unobtrusive/jquery.validate.unobtrusive.min.js`. Neither path exists (`lib/jquery-validate/` holds the non-minified files). Not changed.
  - The "Task 122" entry said the aside and brand CSS were copied to `wwwroot/lib/theme/layout`. They were not in the upload. They are now under `wwwroot/theme/layout`, where the existing links point.
  - The "Task 119" and "Task 120" entries name `wwwroot/scripts/staff-orders.js`, `kt-app-settings.js`, `toast-host.js` and `public-shell.js`. None of these files exist in the upload or in git history, and no page links them.
- **Schema:** none.

## Environment logos for the side menu (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Added:** `wwwroot/images/logo.png` (production), `stagingLogin.png` (STAGING badge) and `devLogin.png` (DEV badge). Generated for DineBook with the Poppins Bold font from Phoenix.
- **Changed:** `Pages/Shared/_Aside.cshtml` brand uses `<environment>` tags for Production, Staging and Development, as Phoenix does.
- **Open:** any other environment name shows no logo. Tell me if you use other names (for example "Test").
- **Schema:** none.

## Side menu uses Phoenix's dark aside and brand CSS (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** `_AppLayout.cshtml` loaded only the header theme CSS, so the aside kept the default light colours. Phoenix gets its dark aside from `theme/layout/aside/dark.css` and `theme/layout/brand/dark.css`.
- **Changed:** copied those two files from Phoenix into `wwwroot/lib/theme/layout/aside` and `wwwroot/lib/theme/layout/brand`, and linked them in `_AppLayout.cshtml` after the header CSS.
- **Changed:** `_Aside.cshtml` brand block uses Phoenix's markup (`brand flex-column-auto bg-success`, the Metronic toggle). The wordmark is text, because DineBook has no logo image like Phoenix's `/images/logo.png`.
- **Schema:** none.

## Side menu matches Phoenix (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Shared/_Aside.cshtml` uses Phoenix's aside markup: the Metronic brand toggle icon, `menu-nav`, `menu-item` and `menu-link` with a Font Awesome icon on every item, and a submenu with bullet items.
- **Unchanged:** the role logic (Admin, Staff and Manager), every link and its route values, the section headings (Platform, Service, Restaurant).
- **Open:** the custom side-menu CSS in `admin-theme.css` and `site.css` still styles this menu. It is removed in the CSS cleanup phase. The active-item highlight is still DineBook's.
- **Schema:** none.

## Shared app layout: inline scripts moved to files (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Shared/_AppLayout.cshtml` has no inline nonce scripts. Three files in `wwwroot/scripts`, loaded with `<script src asp-append-version>` as Phoenix does:
  - `kt-app-settings.js` (the Metronic `KTAppSettings` object)
  - `toast-host.js` (shows the server message through toastr)
  - `public-shell.js` (public shell only: confirm forms, submit-once forms, location picker rows)
- **Unchanged:** the load order and the `shell == "public"` condition.
- **Open:** `Pages/Shared/_AccountLayout.cshtml` has the same `KTAppSettings` pattern and is next.
- **Schema:** none.

## Staff orders: inline script moved to a file, Phoenix pattern (2026-12-28)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Staff/Orders.cshtml` no longer has an inline `<script nonce>`. Its script is `wwwroot/scripts/staff-orders.js`, loaded with `<script src asp-append-version>` as Phoenix does.
- **Changed:** Razor values (index, serve and cancel URLs, and the anti-forgery token) are data attributes on `#kt_content`. The JS reads them from there.
- **Pattern:** the remaining 46 inline-script pages follow this. Google Fonts stays, because Phoenix loads Poppins from Google Fonts too.
- **Schema:** none.

## Shared folder named and grouped like the reference project (2026-12-28)

- **Renamed:** Staff partials to the reference names: `_StaffHeader` to `_Header`, `_StaffFooter` to `_Footer`, `_StaffHeaderMobile` to `_Header-Mobile`, `_StaffPageLoader` to `_Page-Loader`, `_StaffScrolltop` to `_Scrolltop`. `_AppAside` is now `_Aside`.
- **Moved:** the feature partials into `Pages/Shared/Components/`: `_BookingSteps`, `_CheckGroup`, `_LocationSettingsFields`, `_MenuGrid`, `_RestaurantHeader`, `_SlotGroup`. References now use `Components/<name>`.
- **Updated:** the references in 7 views and code files. A search finds no old partial name left, and every partial name a page uses resolves to a file.
- **Kept:** `_AppLayout` (authenticated) and `_AccountLayout` (public), which already give the two-layout split the reference uses. No file was deleted.
- **Open:** `Components/LocationPill/Picker.cshtml` and `Pill.cshtml` are not used by any page. They need your confirmation before they are moved to the archive.
- **Open:** the script partials (`_AddressSelectScript`, `_WizardScript`, `_PayDepositScript`, `_CelebrateScript`, `_ImgFallbackScript`) are still in `Shared`. Moving them to `wwwroot/scripts` is a separate step.
- **Open:** this upload does not contain the earlier Staff layout, sidebar and popup changes. Its Staff pages use `_AppLayout`.
- **Built:** No, the .NET SDK is not installed here.

## My dining rendered on the server (2026-12-28)

- **Changed:** `Pages/Customer/Reservations.cshtml.cs`: the page model still calls the same services (`CustomerService`, `PaymentService`, `ReservationService`) for every booking, bill, payment and cancellation. It now also builds the display values for each booking card (`StayView`), its food orders (`OrderView`) and items (`ItemView`) on the server. The rules are the ones the old page script used: upcoming first, deposit states and labels, retry limits, bill totals, and the checkout and bill links.
- **Changed:** `Pages/Customer/Reservations.cshtml` prints the server values with Razor. The JavaScript that built the cards, the order tables and the cancel popups from a JSON attribute is removed. The page only keeps the Cashfree SDK script.
- **Added:** `Pages/Customer/_StayCard.cshtml`: one booking card with its food orders, bill and cancel popup. Forms post to the page handlers (`PayDeposit`, `SettleAdvance`, `Cancel`, `Bill`), so antiforgery tokens come from the form tags.
- **Open:** the order and item rows use `@foreach`. The docs say lists use DataTables, but these rows sit inside a card, so DataTables was not used. Say if you want them moved to DataTables instead.
- **Open:** the Index and Payments customer pages were not changed.
- **Open:** not built or tested. The .NET SDK is not installed here, so compile and check the card, the deposit button, Pay now, Cancel and Download bill in a browser.
- **Built:** No, the .NET SDK is not installed here.

## Phone numbers as in the reference project (2026-12-28)

- **Changed:** phone numbers are stored as the full international number with the plus sign (+919876543210). The browser posts it from the phone input and the server validates it with the `[PhoneNumber]` attribute (libphonenumber, as in the reference project). The server does no custom reshaping.
- **Removed:** the custom phone code: `PhoneNumbers` (domain value object), its uses in the page models, the country and dial-code rules in `CountryRules`, `PhoneDisplay`, and the domain check `PhoneNumbers.EnsureStored`. The customer's country (`CountryCode`) stays on the account.
- **Added:** `DB-Schema/phone-e164-conversion.sql`. It adds the plus sign to the stored phones of existing rows. Run it once, after this change is deployed.
- **Built:** No (no .NET SDK in the agent environment).

## Removed unused page (2026-12-28)

- **Removed:** `DineBook.Web/Pages/NotAssigned.cshtml` and its code-behind. No link, redirect or route refers to it.
- **Built:** No (no .NET SDK in the agent environment).

## Phone fields on every page use the phone input (2026-12-28)

- **Changed:** Restaurant Add, Edit and Locations, Profile and Registration use one `tel` input per phone with `intl-tel-input`, and post the full number and the country code. The server validates with the library (see the entry above).
- **Removed:** the phone partial `_PhoneField.cshtml`, its model `PhoneFieldModel.cs`, and `wwwroot/js/phone-field.js`.
- **Changed:** the wizard's phone step shows the posted number and no longer checks digit counts itself.
- **Built:** No (no .NET SDK in the agent environment).

## Phone numbers: libphonenumber on the server, intl-tel-input in the browser (2026-12-28)

- **Changed:** `DineBook.Domain` validates phone numbers with `libphonenumber-csharp` (9.0.7, the same package and version as the reference project). `PhoneNumbers.Resolve`, `EnsureStored`, `National` and `Format` use the library. The stored format is unchanged: dial code plus national digits.
- **Changed:** the Add restaurant page uses one `tel` input per phone with the `intl-tel-input` plugin, and posts the full number and the country code.
- **Built:** No (no .NET SDK in the agent environment).

## Menu page: sizes, choices and diet shown to customers (2026-12-28)

- **Built:** No (no .NET SDK here). **Tested:** No. Checked by reading the code, `node --check` and tag balance.
- **Problem:** the customer menu grouped dishes by category, but each card showed only the name, description and price. Sizes, topping groups (choices and their options), and diet or gluten-free labels were stored but never shown.
- **Changed:**
  - `Restaurants/Menu.cshtml.cs`: reads the available sizes and the choice groups with their options for the dishes on the page, through `ApplicationDbContext` (read only). The Application services are unchanged.
  - `Shared/_MenuGrid.cshtml`: adds sizes, choice groups (with the rule, for example "Choose up to 3") and options (with extra price) to each dish. A dish with sizes shows "From" the lowest size price. Diet and gluten-free labels sit above the description.
  - `Restaurants/Menu.cshtml`: passes the sizes and choices to the grid through `ViewData`, and the card script draws them as text (no raw HTML).
- **Served times:** each dish card lists its ordering windows from `MenuItemAvailability` ("Mon 12:00 PM to 3:00 PM", Monday first), or "Served all day" when it has none. The page shows the times only; it does not block ordering outside them, and the ordering rules still apply on order.
- **Not changed:** ordering, prices charged, the Application services, and the staff menu pages.

## Booking page: clearer steps on phones (2026-12-28)

- **Built:** No (no .NET SDK here). **Tested:** No. Checked by reading the markup and by a tag-balance check.
- **Changed (`Restaurants/Book.cshtml`, markup only):**
  - The short checklist in the header card is hidden on phones (`d-none d-md-block`), so the date and time choices start sooner.
  - Step 1 now says "Step 1 of 2. Pick a time, then continue to review." (the review step already said "Step 2 of 2").
  - Show times is full width on phones and inline from the medium breakpoint up.
- **Not changed:** the script, the form fields and names, the Cashfree confirm and pay path, and amounts. The server still checks every rule on confirm.
- **Not yet done:** the venue page (`Location.cshtml`) and the checkout page (`Checkout.cshtml`), both part of the booking flow. These are the next candidates.

## Project cleanup: inline styles, stale references and docs (2026-12-28)

- **Built:** No (no .NET SDK here). **Tested:** No. Checked by search, `node --check` and tag balance.
- **Inline styles:** static sizes moved to theme classes: chart heights (`h-300px`, was 280px, a 20px change), filter widths (`w-175px`, `w-200px`), and the payment progress bar (`h-10px`, and `progress-sm` in the cart script). Left as inline styles on purpose: the widths JavaScript sets (strength meter, progress bars, Monitoring, reservation totals) and two layout caps (the sign-in card at 440px and the payment result list at 480px).
- **Stale comments:** comments that named deleted files (`pay-deposit.js`, `img-fallback.js`, `menu-cart.js`, `booking-summary.js`, `form-validation.js`, `staff/dashboard.js`) now name the inline script or the page. Header comments such as "Moved from wwwroot/js/... " remain as history.
- **Docs (current behaviour):** `designing.md`, `projectstructure.md`, `architecture.md`, `codingrules.md`, `booking-page-ui.md` and `admin-page-structure.md` describe `_AppLayout`, the shell by folder, `_AppAside`, and the deleted files. `css-js-inventory.md` is marked historical. `changelog-archive.md` is unchanged.
- **Decision recorded:** on public pages everyone sees the public header, including staff and admin. The shell follows the folder, not the role.
- **Not changed:** services, routes and payment logic in `.cs`.

## Placeholder images removed (2026-12-28)

- **Deleted (by the developer's "yes, delete"):** 43 placeholder files in `wwwroot/img/dishes` (all except `default.webp`), `wwwroot/img/auth` (`signin.webp`, `register.webp`, `admin-login.webp`), and `wwwroot/img/restaurant` (`admin-hero.svg`, `admin-hero.webp`, `wizard-dining.webp`).
- **Kept:** `img/dishes/default.webp` and `img/restaurant/hero.webp` (fallbacks used by pages), the flags with their licence file, and the favicon.
- **Impact:** dishes without a photo fall back to `default.webp`, then to a letter tile. The sign-in pages show no picture until the Pexels script adds `signin.webp`, `register.webp` and `admin-login.webp`. The 11 dish photos and 2 venue backgrounds from Wikimedia (`Helpers/RealPhotos.cs`) are unaffected.
- **Next:** run `tools/image-sourcing/Get-DineBookImages.ps1` on Windows, then remove the Wikimedia links in `RealPhotos.cs`.

## Bootstrap 4 classes only in the views (2026-12-28)

- **Built:** No (no .NET SDK here). **Tested:** No. Verified by a search of every view for Bootstrap 5 class names and by a tag-balance check of the edited files.
- **Changed:** the bundled CSS is Bootstrap 4.5.3 (`lib/theme`). Bootstrap 5 classes were replaced with Bootstrap 4 or Metronic classes that the bundle defines:
  - `form-label` and `form-control-label` (labels, 64 uses) to `font-weight-bold`.
  - `row g-3` (no gutter class in Bootstrap 4) to `row`.
  - `fw-semibold` to `font-weight-bold`, and `fs-1` to `font-size-h1`.
  - `Pages/Staff/Settings/Edit.cshtml`: `gap-2` replaced with `align-items-center` and `mr-2` on the note.
- **Left as they are:** `text-decoration-none`, `form-check` and `form-check-input` (defined in the bundle). Hook classes such as `phone-field`, `js-*` and `show-icon`, which have no CSS and are not Bootstrap classes. Leftover names `breadcrumb-first-before` and `symbol-square` in `Staff/Details.cshtml` and `Staff/Settings/Index.cshtml` (not defined anywhere, so they do nothing).
- **Not changed:** services, routes and payment logic.

## One layout for every area, shell by folder and side menu by role (2026-12-28)

- **Built:** No (no .NET SDK here). **Tested:** No. Verified by reading, `node --check` on the inline scripts, and a tag-balance check of `_AppLayout.cshtml` and `_AppAside.cshtml`.
- **Changed:** every page now uses `Pages/Shared/_AppLayout.cshtml`. The layout reads `ViewData["Shell"]`:
  - `public` (set in `Pages/_ViewStart.cshtml`): the customer header, location pill and footer. Shared customer scripts (confirm, submit-once, location picker) and the pay, celebrate and image-fallback partials load only here.
  - `staff` (set in `Pages/Staff/_ViewStart.cshtml`, and in `Dashboard` and `NotAssigned`): the Metronic staff shell. It hides the side menu when `NoStaffNav` is set.
  - `admin` (new `Pages/Admin/_ViewStart.cshtml`): the Metronic admin shell.
  - `login` (`Pages/Admin/Login.cshtml` sets it): a centred card, no menu.
- **Side menu by role:** `Pages/Shared/_AppAside.cshtml` replaces `_AdminAside` and `_StaffAside`. The Admin role gets the platform menu. Staff and Manager get the service menu, and Manager also gets the restaurant block.
- **Behaviour change to check:** the staff and admin shells are chosen by folder, not by role. A signed-in admin on a public page gets the public header, as before. A staff member on a public page gets the public header too (the open item from phase 4 stays open).
- **Deleted (by the developer's "yes, delete", after the list was shown):** `Pages/Shared/_Layout.cshtml`, `_CustomerLayout.cshtml`, `_AdminLayout.cshtml`, `_AdminLoginLayout.cshtml`, `_StaffLayout.cshtml`, `_SidebarNav.cshtml`, `_SidebarNavBody.cshtml`, `_ConfirmModal.cshtml`, `_StaffAside.cshtml`, `_AdminAside.cshtml`; `wwwroot/css/` (all six files: `admin-theme.css`, `auth.css`, `chrome.css`, `site.css`, `type-calm.css`, `utilities.css`) and the 13 JS files `admin-charts.js`, `app.js`, `boot.js`, `celebrate.js`, `form-validation.js`, `media-reveal.js`, `modal-open.js`, `pay-deposit.js`, `phone-field.js`, `required-marks.js`, `sidebar-toggle.js`, `table-pager.js`, `ux.js`. Only `wwwroot/js/rum.js` remains (kept). `wwwroot/css/` is empty and removed.
- **Layouts not used now:** none. The old list above is deleted.
 `_Layout.cshtml`, `_CustomerLayout.cshtml`, `_AdminLayout.cshtml`, `_AdminLoginLayout.cshtml`, `_StaffLayout.cshtml`, `_SidebarNav.cshtml`, `_SidebarNavBody.cshtml`, `_ConfirmModal.cshtml`, `_StaffAside.cshtml`, `_AdminAside.cshtml`, and the 19 custom CSS and JS files only `_Layout` loaded.
- **Not changed:** services, routes, and payment logic in `.cs`.

## Customer, restaurant and payment pages on the Metronic customer layout, phase 4 (2026-12-28)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). **Tested:** No. Verified by reading the code, `node --check` on every inline script in these views and partials, a tag-balance check, and a check that every `data-*` attribute and element id that a script uses exists in the page. The C# has not been compiled.
- **Changed:** the customer, restaurant and payment pages now set `Layout = "_CustomerLayout"`, a new Metronic shell (`Pages/Shared/_CustomerLayout.cshtml`). It loads only the theme (`lib/theme`), jQuery, DataTables, toastr and the Cashfree SDK where a page needs it. It replaces `_Layout` for these pages.
  - Pages: `Checkout`, `Customer/Index`, `Customer/Reservations`, `Customer/Payments`, `Payments/Result`, `Reservations/Details`, `Restaurants/Index`, `Restaurants/Menu`, `Restaurants/Book`, `Restaurants/Location`, `Restaurants/LocationLogin`, `Restaurants/Registration`, `Restaurants/Profile`, `Restaurants/Bookings`, `Restaurants/OrderDetails`, `Logout`, `Error`.
  - `Restaurants/Orders` is still a redirect to `/Customer/Reservations`, and `Payments/Webhook`, `Telemetry/Collect` are endpoints. None of them renders a page.
  - `Restaurants/Bookings` and `.cs`: the table is DataTables fed by the new `BookingsData` handler (GET). One shared cancel dialog replaces the per-row dialogs. The `Cancel` POST and its refund are unchanged.
  - `Restaurants/OrderDetails`: items in a DataTable from a JSON list in the page (`data-items`). Print is a button script, not `print.js`. The header and footer are hidden when printing (`d-print-none`), which replaces the print rule that was in `site.css`. The badge markup no longer repeats the `badge` class (`StatusBadge.For` already returns it).
  - `Restaurants/Profile`: Metronic form, same fields, same honeypot, same phone partial.
  - `Shared/_PhoneField`: the country select is built from `SelectListItem` in C# (no loop). The flag picker that `phone-field.js` provided is not loaded, so the page shows a plain country select and number box. The server still validates the number.
  - Partials ported from the custom JS files, with the same behaviour: `_PayDepositScript` (from `pay-deposit.js`), `_CelebrateScript` (from `celebrate.js`), `_ImgFallbackScript` (from `img-fallback.js`), and inline page scripts for checkout (`checkout.js`), cart and menu chips (`menu-cart.js`, `menu-chips.js`), booking steps (`booking-summary.js`), and registration (`email-availability.js`, `password-strength.js`, `password-toggle.js`).
  - `Shared/Components/LocationPill`: a Metronic button; the picker rows are built by the layout script from `data-locations`.
- **Not changed:** services in `DineBook.Application`, routes, payment logic in `.cs` (Cashfree return, webhook, checkout amounts, deposit rules), and everything under `_archive`.
- **Deleted (by the developer's "Delete 1", after the list was shown):** `wwwroot/css/book-page.css`, `booking-detail-v2.css`, `checkout-page.css`, `customer-home.css`, `dining.css`, `guest-pages.css`, `location.css`, `payment-result.css`, `payments.css`, `profile.css`, `restaurant-pages.css`; `wwwroot/js/booking-summary.js`, `checkout.js`, `email-availability.js`, `img-fallback.js`, `menu-cart.js`, `menu-chips.js`, `password-strength.js`, `password-toggle.js`, `print.js`. Nothing referenced them by path after the pages above moved (a few comments still name them, in `Book.cshtml`, `_ImgFallbackScript.cshtml` and the other partials, and are harmless).
- **Schema:** none.
- **Open:**
  - Staff or manager viewing a customer page now sees the customer header (the `_CustomerLayout` header), not the staff header. Say if staff should keep their own header on these pages.
  - `wwwroot/js/rum.js` is kept. `_CustomerLayout` loads it when real user monitoring is on (`Monitoring.Enabled` and `SampleRate`, which default to on and 1.0 in `appsettings.json`).
  - Client-side form checks (`form-validation.js`, `required-marks.js`) are no longer loaded on these pages. The server still validates every form.
  - The phone field's flag picker is gone on Profile and Registration (see above).
  - Confirm the Cashfree sandbox checks in `docs/testing.md` (section "Customer pages on the Metronic customer layout, phase 4") before this ships. The payment code is unchanged, but the Result page, the checkout page and the deposit buttons all changed their markup.
  - Everything in this entry needs a build, a browser run and the checks in `docs/testing.md`.

## Admin area fully on Metronic, no custom CSS or JS (phase 3 complete, 2026-12-28)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). **Tested:** No. Verified by reading the code, `node --check` on each inline script, and a tag-balance check of each view. The C# has not been compiled.
- **Changed:** every page under `Pages/Admin` now uses Metronic (`_AdminLayout`, or the new `_AdminLoginLayout` for sign-in), DataTables, jQuery, toastr and SweetAlert2 from the theme bundles. No admin page loads a custom CSS or JS file, and no admin view uses `foreach`, `PageCss` or the `dbk-*`, `wz-*`, `rst-*` or `af-card` classes.
  - `Pages/Admin/Index` (`/Admin`): now redirects to `/Admin/Restaurants`, which holds the same list. The page used to duplicate it.
  - `Pages/Admin/Restaurants/Index`: summary cards and a server-side DataTable (`IndexData`) replace the card grid and the server pager.
  - `Pages/Admin/Login` and new `Pages/Shared/_AdminLoginLayout.cshtml`: a Metronic sign-in card without the side menu or header. Password show/hide and the double-submit guard are an inline page script.
  - `Pages/Admin/Performance/Index` and `.cs`: KPI cards, and seven lists loaded by one handler, `ListData`, which takes the filters from the form. Recent page views are paged on the server. The Core Web Vitals band graphic (custom CSS) is replaced by a rating badge.
  - `Pages/Admin/Restaurants/Details`: Metronic cards. The chip lists are comma-separated text.
  - `Pages/Admin/Restaurants/Customers` and `.cs`: DataTable (`CustomersData`), and on/off by AJAX (`SetActive` returns JSON).
  - `Pages/Admin/Restaurants/Locations` and `.cs`: DataTable (`LocationsData`), open/close by AJAX (`SetActive` returns JSON), and the add form stays a POST in a modal.
  - `Pages/Admin/Restaurants/Staff` and `.cs`: DataTable (`StaffData`), one shared edit modal filled from the clicked row, and `Edit` returns JSON. The add form stays a POST.
  - `Pages/Admin/Restaurants/Tables` and `.cs`: location dropdown (GET form), DataTable (`TablesData`), in-or-out-of-service switch and edit modal by AJAX (`ToggleAvailability` and `EditTable` return JSON).
  - `Pages/Admin/Restaurants/Add` and `Edit`: the five-step (Add) and four-step (Edit) wizard on Metronic form classes. The wizard, address and checkbox partials (`_WizardScript`, `_AddressSelectScript`, `_CheckGroup`, `_LocationSettingsFields`) are now Bootstrap 4 classes, and the wizard and address scripts are inline partials with the CSP nonce. Same code, same field names.
  - `Pages/Admin/Restaurants/Menu` and `.cs` (converted by a delegated agent, reviewed by the author): DataTables per tab (`List` handler), one shared edit modal per kind of edit, and the row actions return JSON. Plain add forms still POST and redirect with a toast. See the handler list in `docs/api.md`.
- **Deleted (by the developer's instruction, after the list was shown):** `wwwroot/css/admin-dashboard.css`, `admin-forms.css`, `admin-ops.css`, `admin-wizard.css`, `performance.css`, `restaurant-details.css`; `wwwroot/js/address-select.js`, `admin-refund.js`, `auto-submit.js`, `wizard.js`. Nothing in the project referenced them after the pages above moved.
- **Not changed:** services in `DineBook.Application`, routes, the refund rules, and every file under `_archive`. The shared files `_Layout` loads for the customer pages (`admin-theme.css`, `admin-charts.js`, `rum.js` and others) are not admin-only and stay until phase 4.
- **Schema:** none.
- **Open:**
  - The admin home `/Admin` is now a redirect to `/Admin/Restaurants`. Say if it should show something else.
  - The Restaurants list lost its photo cards (a decorative image). The wizard lost its side panel and photo.
  - The phone field's flag picker (`phone-field.js`) is not loaded on admin pages. The country select and number box still work as plain fields.
  - Staff edit: the role select is posted but the `Edit` handler does not save the role. This was already so before this change. Fix in the service or handler, then test.
  - Menu: several "Add" forms still POST and redirect. Each `List` call reloads categories, items and menu tables, so it runs several queries. A narrower query is a follow-up.
  - Performance recent views are paged on the server. The other six lists load in one go, which is fine for their sizes.
  - Everything in this entry needs a build, a run in the browser and the checks in `docs/testing.md` (section "Admin area on Metronic, phase 3 complete").

## Admin reservations, reports, settings, monitoring and payments on the Metronic admin layout, phase 3 (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). **Tested:** No. Verified by reading the code, `node --check` on each inline script, and a tag-balance check of each view. The C# has not been compiled.
- **Changed:** five admin pages now use `_AdminLayout`, Metronic markup and DataTables, with no `foreach`, no `dbk-*` classes and no custom CSS or JS file:
  - `Pages/Admin/Reservations.cshtml` and `.cs`: a status dropdown (GET form, `asp-items`) and a DataTable from `IndexData`. `StatusOptions` and the summary counts are new.
  - `Pages/Admin/Reports.cshtml` and `.cs`: KPI cards, the revenue line chart (amCharts, in the page) and a DataTable from `BookingsData`.  - `Pages/Admin/Settings.cshtml`: a Metronic card with the monitoring settings. The `.cs` is unchanged.
  - `Pages/Admin/Monitoring/Index.cshtml` and `.cs`: risky addresses (`RiskData`) and recent events (`EventsData`) are DataTables. `Unblock` now returns JSON `{ ok, message }` (400 when the address is invalid) and the page confirms with SweetAlert and reloads both tables. It no longer redirects with a toast.
  - `Pages/Admin/Payments.cshtml` and `.cs`: the table is server side (`PaymentsData`), the recent list loads from `RecentData`, and the trend chart is in the page. The refund is a SweetAlert confirm and an AJAX POST to `Refund`, which now returns JSON `{ ok, type, message }` (the page shows a toastr message of that type). The refund modal and `admin-refund.js` are no longer used. `CanRefund` is one rule, used by the handler's table rows.
- **Changed:** `docs/api.md` (the new handlers and the Refund response), `docs/testing.md` (manual checks R1 to R3, S1, M1 to M3, P1 to P5).
- **Not changed:** services in `DineBook.Application`, routes, the refund rules, and every CSS and JS file. Nothing was deleted.
- **Schema:** none.
- **Open:**
  - Payments summary cards now count **all** payments, not only the rows on one page (the page is no longer paged by the server). The labels say "all payments".
  - Payments: the refund response is now JSON, not a redirect. A direct form post to `Refund` no longer returns to the page. Only the AJAX call from the page uses it.
  - Monitoring: a leftover line binds `#kt_subheader_search_input` (not on this page; harmless). Remove it when the page is next edited.
  - Reports: the `.cs` has an unused `using` (`DineBook.Common.DataTables.Implementation`). It does no harm.
  - `asp-items` on a `<select name=...>` without `asp-for` (Reservations, Orders): confirm the options render.

## Admin orders on the Metronic admin layout, phase 3 (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). **Tested:** No. Verified by reading the code, `node --check` on the page script, and a tag-balance check of the view. The C# has not been compiled.
- **Changed:** `Pages/Admin/Orders.cshtml` uses `_AdminLayout` and Metronic markup in place of the `dbk-*` classes and `admin-dashboard.css`. The order table is DataTables, filled by `IndexData` (no `foreach`, no server pager). The status tabs (a `foreach`) are now a dropdown built with `asp-items`, submitted as a GET form. The orders trend chart script is in the page (amCharts 5, Day, Week, Month and Year).
- **Changed:** `Pages/Admin/Orders.cshtml.cs`: `OnGetAsync` takes the optional `status`, builds the dropdown options and the summary counts (including a new total of all orders), and keeps the chart. `OnPostIndexDataAsync` is new and returns DataTables JSON. `IsPaid` is read from the `Payments` navigation in the query, because the computed `IsPaid` property cannot be translated to SQL.
- **Changed:** `docs/api.md` (the `IndexData` handler and the dropdown), `docs/testing.md` (manual checks O1 to O5).
- **Not changed:** services, routes, the order statuses, and other admin pages. Nothing was deleted.
- **Schema:** none.
- **Open:**
  - The Placed column is shown in the viewer's browser time zone (JavaScript), not the server's stored offset. Check that this is acceptable.
  - The summary card that said "Orders on this page" now shows all orders. The page no longer knows the number of rows on a page.
  - `asp-items` on a `<select>` with only `name` (no `asp-for`): confirm it renders the options in the browser.
  - `_Pager` is still used by other admin pages.

## Unused custom CSS and JS moved to an archive (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment). **Tested:** No. Verified by the inventory script: no page, layout or code file references the three files.
- **Moved (not permanently deleted), by request:**
  - `DineBook.Web/wwwroot/css/staff-v2.css` to `DineBook.Web/_archive/wwwroot/css/` (no page loaded it after the dashboard and NotAssigned moved to the Metronic layouts).
  - `DineBook.Web/wwwroot/css/booking-detail.css` to `DineBook.Web/_archive/wwwroot/css/` (never loaded by any page, so nothing that rendered is changed).
  - `DineBook.Web/wwwroot/external/jquery.validate/jquery.unobtrusive-ajax.js` was moved to the archive and then restored to its place at the developer's request (kept, not loaded by any page; the layouts use the `lib/` copy).
- **Archive location:** `DineBook.Web/_archive/` is outside `wwwroot`, so it is not served. A note is in `_archive/README.txt`. Restore by moving a file back.
- **Not deleted:** the other 50 custom CSS and JS files are still loaded by `_Layout.cshtml` pages (the admin, customer, restaurant and auth pages). They can move when those pages move to a Metronic layout (phases 3 and 4). Removing them now would break those pages.
- **Schema:** none.
- **Open:** `wwwroot/external/jquery.validate/jquery.unobtrusive-ajax.js` stays. Decide with the developer in phase 5 whether to keep the copy.

## Phase 3 start: admin dashboard on the Metronic admin layout (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). **Tested:** No. Verified by reading the code, by `node --check` on each inline script, and by a tag-balance check of the view.
- **Changed:** `Pages/Shared/_AdminLayout.cshtml` (new): a copy of `_StaffLayout` with the admin side menu. The Staff header, mobile header, footer, scroll-to-top and page loader partials are shared.
- **Changed:** `Pages/Shared/_AdminAside.cshtml` (new): the admin side menu (Dashboard, Restaurants, Reservations, Orders, Payments, Reports, Performance, Monitoring, Settings). Links carry no route values.
- **Changed:** `Pages/Admin/Dashboard.cshtml` uses `_AdminLayout` and Metronic markup in place of the `dbk-*` classes. The recent activity list (a `foreach` in the view) is now a DataTables table filled by `ActivityData`. The revenue chart script is in the page; `admin-charts.js` and `admin-dashboard.css` are no longer used by this page.
- **Changed:** `Pages/Admin/Dashboard.cshtml.cs`: `OnGetAsync` loads only the stats and the revenue. The merge of bookings, orders and payments moved to `OnPostActivityDataAsync`, which returns JSON. The merge logic is the same as the view had.
- **Changed:** `docs/api.md` (the new `ActivityData` handler), `docs/projectstructure.md` (admin layout), `docs/testing.md` (manual checks A1 to A4).
- **Not changed:** services in `DineBook.Application`, routes, the other admin pages, `_Layout.cshtml`, and every CSS and JS file. Nothing was deleted.
- **Schema:** none.
- **Open:**
  - The other admin pages still use `_Layout` with `foreach` tables. They are next.
  - The new recent activity table has no icons (the view had one per kind). Kind badges replace them. Check that this is acceptable.
  - The revenue chart tooltip and label formatting is basic (the old `admin-charts.js` formatted money). Check in the browser.
  - Deleting the unused custom CSS and JS waits for an explicit "yes, delete" (see the deletion list in the reply).

## Phase 2: staff and operations pages on the Metronic layout (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). It is due before 19:00 IST and was not possible here. **Tested:** No. Verified by reading the code, by `node --check` on each inline script, and by a tag-balance check of each Razor file.
- **Changed:** `Pages/Shared/_StaffLayout.cshtml` shows the server message in `TempData["Toast"]` with toastr (a `#toast-host` and a nonce-protected script after the jQuery and toastr scripts). Before this, messages set on a Staff page were not shown, because the staff layout had no toast host. The side menu is drawn only when the page does not set `ViewData["NoStaffNav"] = true`.
- **Changed:** `Pages/Dashboard.cshtml` (phase 2, first page) no longer has its own toast code; the layout shows the message now.
- **Changed:** `Pages/NotAssigned.cshtml` uses `_StaffLayout` with Metronic markup and `NoStaffNav`. It no longer uses `staff-v2.css`.
- **Changed:** `docs/designing.md` (the layout line that said the reference theme was not used, which is now corrected; plus the staff toast and `NoStaffNav` rule), `docs/testing.md` (manual checks D11 and D12).
- **Audit:** every page under `Pages/Staff/**` already inherits `_StaffLayout` (through `Pages/Staff/_ViewStart.cshtml`). None of them uses a custom class or loads a custom CSS or JS file. Popups set `Layout = null`. Nothing needed changing there.
- **Not changed:** `.cs` files, services, routes, handlers, DataTables columns, popups and the sign-in flows. Nothing was deleted.
- **Schema:** none.
- **Open:**
  - `_StaffHeaderMobile` still draws the menu button on `NotAssigned`, where the side menu is hidden, so that button does nothing there. Hide it too, or leave it, in a later change.
  - `css/staff-v2.css` is no longer loaded by any page, and no class defined only in it is used by a page. It is a deletion candidate (see the deletion request below).
  - `css/booking-detail.css` is not loaded anywhere, but `Pages/Reservations/Details.cshtml` still uses its classes (`cart-footer`, `preorder`, and others). Those classes have no style today. Decide during phase 4 (customer pages).
  - `external/jquery.validate/jquery.unobtrusive-ajax.js` is not loaded anywhere. Deletion candidate.
  - Phase 2 step 5 (deleting the unused files) waits for an explicit "yes, delete". The files to be removed are listed in the reply that accompanies this entry.
  - Phase 3 (admin pages) waits for review.

## Dashboard on the Metronic staff layout, phase 2 (first page) (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run). It is due before 19:00 IST and was not possible here. **Tested:** No. Verified by reading the code, by a `node --check` on the page script, and by a tag-balance check of the Razor file.
- **Changed:** `DineBook.Web/Pages/Dashboard.cshtml` sets `Layout = "_StaffLayout"` and uses Metronic markup (subheader, `card card-custom`, `row` and `col-*`, `list-group`, `btn-group`) in place of the `st-*`, `dbk-*` and `oc-*` classes. Ids, data attributes, the AJAX handlers and the amCharts code are unchanged.
- **Changed:** the amCharts scripts load in the page's own `@section Scripts`. `_StaffLayout` does not load them, and `_Layout` (unchanged) still loads them for the other pages that use them.
- **Changed:** the period buttons use `btn-primary` and `btn-light` (class `js-period`) instead of the custom `is-active` class.
- **Changed:** the server toast (`TempData["Toast"]`) is shown by the page script with toastr. `_StaffLayout` has no toast host, so without this the dashboard message (for example the missing web address one) would not be shown.
- **Changed:** `docs/projectstructure.md` (the dashboard layout note) and `docs/testing.md` (manual checks D8 to D10).
- **Not changed:** `Pages/Dashboard.cshtml.cs` (its handlers and routes are the same), `_Layout.cshtml`, `_StaffLayout.cshtml`, and every CSS and JS file. Nothing was deleted.
- **Schema:** none.
- **Open:**
  - `staff-v2.css` is still used by `Pages/NotAssigned.cshtml`, so it stays until that page moves.
  - The comment in `Pages/Dashboard.cshtml.cs` names `wwwroot/js/staff/dashboard.js`, which does not exist. Fix when the .cs file is next touched.
  - `_StaffLayout` has no toast host. Other staff pages that rely on the `TempData["Toast"]` message may not show it. Not checked for each page yet; to check in phase 2.
  - Phase 2 is not finished. The other Manager and Staff pages already use `_StaffLayout`, and the shared styles they still use are checked in the next step.

## CSS and JS inventory, phase 1 of the Metronic move (2026-12-27)

- **Built:** No (the .NET SDK is not installed in this environment, so `dotnet build` could not run. No `.cs` or `.cshtml` file changed). **Tested:** No. Verified by reading code and by a script that matched references in the pages and in the custom JS.
- **Changed:** `docs/css-js-inventory.md` (new). It lists the 25 custom CSS files and 27 custom JS files (plus one unused vendor copy under `wwwroot/external`), where each loads, the custom CSS classes used by pages, and the custom JS functions and their references.
- **Found:** `css/booking-detail.css` and `external/jquery.validate/jquery.unobtrusive-ajax.js` are not loaded anywhere. `js/rum.js` loads only when monitoring is enabled.
- **Found:** the brief's names that do not match the repo: `DineBook.API` and `DineBook.Tests` do not exist; `BaseUserPageModel` does not exist (the base classes are `AppPageModel` and `ManagerPageModel`). `Pages/Dashboard.cshtml` uses the shared `_Layout`, not `_StaffLayout`.
- **Found:** `docs/designing.md` says the reference theme is not used. That contradicts `_StaffLayout`, which uses the Metronic theme. To fix in phase 2.
- **Deleted:** nothing. The inventory is the input to phase 2, which waits for review.
- **Schema:** none.
- **Open:** phase 2 (staff and operations pages) waits for review. Name matching in the inventory is a text match: rows marked as shared names need a manual check before any deletion.

## Staff dashboard uses the Manager full-width workspace (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the shared dashboard (`Pages/Dashboard.cshtml`) showed a gap on the right for Staff. Manager's `<body>` gets `admin-shell` with the full-width rules, but Staff's body had only `ops-shell`, so `site.css` kept the 1200px cap.
- **Changed:** `Pages/Shared/_Layout.cshtml` gives Staff the same body classes as Manager (`ops-shell admin-shell`). Staff pages on the Metronic layout are not affected.
- **Schema:** none.

## Staff food orders: stray brace removed (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** `Pages/Staff/Orders.cshtml` lost its `@section Scripts {` opener, so its script ran in the body and the closing `}` printed on the page below the table.
- **Changed:** the script is wrapped in `@section Scripts { ... }` with the CSP nonce, so it runs after jQuery loads and the stray `}` is gone.
- **Schema:** none.

## Booking settings edit is a page, not a popup (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Staff/Settings/Edit.cshtml` uses the Staff layout (no `Layout = null`). Its form is a normal POST, not AJAX, and its scripts sit in `@section Scripts` with the CSP nonce, so they run after jQuery loads.
- **Changed:** Save redirects to Booking settings on success. A rule that fails (`DomainException`) is shown in a validation summary on the same page, and the saved values are reloaded.
- **Changed:** the "Edit Booking Settings" link in `Settings/Index.cshtml` is a plain link. Its popup click handler is removed.
- **Removed:** the settings popup AJAX handlers (`settingsEditBegin/Complete/Success/Failure`).
- **Changed:** after a successful save, the toast "Booking settings Successfully Saved!" shows on Settings through `TempData["SettingsSaved"]`.
- **Schema:** none.

## Staff menu dropdowns use SelectList (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** dropdown lists in the Staff menu popups now use `SelectList` with `"Value", "Text"`, the same as Choices. Affected: Sizes/Add (dish), Options/Add (group), Dishes/Add (category), Times/Add (dish and day), Times/Edit (day).
- **Changed:** those selects use the Choices markup: `form-control form-control-solid selectpicker` with `data-search="true"`.
- **Unchanged:** Choices/Add, `DayChoices` helper, the Settings page (its row-level select is driven by script).
- **Schema:** none.

## Staff popups: one Add/Edit URL pattern across the Staff folder (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** Edit routes were `{section}/{id}/edit` and the Add links were built from the Add page. The Menu Edit form posted to `/Staff/Menu/Edit/{id}`, which is not a page, so the save could not reach the handler.
- **Changed:** every Staff index page with popups (Tables, Menu, Menu Sizes, Options, Choices, Times, Dishes, Categories) now builds its Add link as `Url.Page(index)/add` and its Edit link as `Url.Page(index)/edit/{id}`.
- **Changed:** Edit page routes are now `{section}/edit/{id:long}` (Tables uses `tables/edit/{tableId:long}`). Handlers and page models are unchanged.
- **Changed:** `Menu/Edit.cshtml` form posts to `asp-page="/Staff/Menu/Edit" asp-route-id="@Model.MenuId"`.
- **Not changed:** `Settings/Edit` (no id) and the Settings popup handlers; the sidebar layout.
- **Schema:** none.

## Staff popups: own handler names; Add popups match Edit markup (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** every popup defined the same global `onBegin`, `onComplete`, `onSuccess` and `onFailure`. The form called whichever copy loaded last, so a save could run another popup's success handler. That is why Edit showed a success message without the expected result.
- **Changed:** 18 popups under `DineBook.Web/Pages/Staff`: handlers are named per popup (for example `menuEditSuccess`, `menuCategoriesAddFailure`) and the form attributes point to those names.
- **Changed:** Add popups in Menu (Categories, Choices, Dishes, Options, Sizes, Times) rebuilt with the Edit markup: modal-dialog wrapper, card body, footer with primary Save. Each keeps its own fields.
- **Removed:** the global `onBegin`, `onComplete`, `onSuccess` and `onFailure` in `Pages/Staff/Settings/Index.cshtml`. The Settings Edit popup has its own handlers.
- **Schema:** none.

## Staff menu popups: links, layout nonce (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause 1:** the staff layout's Metronic settings script had no CSP nonce, so the browser blocked it and `KTAppSettings is not defined` followed.
- **Cause 2:** the Add button's address came from `Url.Page("/Staff/Menu/Add")`, which rendered empty. The Edit address was relative (no leading slash) and gave a 404.
- **Changed:** `DineBook.Web/Pages/Shared/_StaffLayout.cshtml`: the settings script has the nonce.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Index.cshtml`: Add and Edit addresses are built from `Url.Page("/Staff/Menu/Index")` plus `/add` and `/edit/{id}`, giving `/{slug}/{locationSlug}/staff/menu/add` and `/staff/menu/edit/{id}`.
- **Not app code:** the "unload is not allowed" warning comes from Visual Studio's Browser Link tool in development. It does not come from the app.
- **Schema:** none.

## Staff menu add popup matches the edit popup (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Add.cshtml`: markup now follows the approved Edit popup (modal-dialog wrapper, card body, footer with primary Save). Title "Add menu", event `menus.added`.
- **Edit:** kept as approved (`Edit.cshtml`, `Edit.cshtml.cs`).
- **Schema:** none.

## Staff menu edit popup matches the add popup (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Edit.cshtml`: markup and script now follow `Add.cshtml` (modal-content, modal-body, modal-footer, success button, `menus.edited` event). Title is "Edit menu".
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Edit.cshtml.cs`: follows `Add.cshtml.cs`. The name is trimmed and saved with `RenameMenuAsync`, then `Ok()`.
- **Nonce:** the popup has no nonce attribute, by design. The menu page adds the nonce to popup scripts when it loads them. The page's own script keeps its nonce.
- **Schema:** none.

## Staff popups use one common modal; validation parsed directly (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** 25 files under `DineBook.Web/Pages/Staff/Menu`, `Pages/Staff/Tables` and `Pages/Staff/Settings`. Every popup now loads into `#CommonModal` (was `#ShowModal`), so the close after save works on every index page.
- **Changed:** the 16 popup forms that wait for `$(document).ready` now parse validation directly, because the popup is inserted after ready has fired.
- **Not changed:** the 17 popup save handlers (`.cshtml.cs`). An invalid AJAX save never reaches them: `AjaxModelValidationFilter` answers with a 400 JSON error first. The `Page()` returns are in the GET handlers only.
- **Schema:** none.

## Staff menu edit popup: layout and close fixes (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Edit.cshtml`: layout replaced with the agreed edit popup markup. The success handler closes `#CommonModal` (the modal the menu page uses) instead of `#ShowModal`. Validation is parsed directly, because the popup is inserted after `document.ready` has fired.
- **Backend:** `EditModel` is unchanged (it already matches the version agreed).
- **Schema:** none.

## Staff menu Edit button: correct edit address (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the Edit button added `/{id}/edit` to the menu index address, which gives `/staff/menu/{id}/edit`. That route does not exist (404). The edit page's route is `/staff/menu/edit/{id}`.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Index.cshtml`: the Edit button builds its address from the edit page's own route.
- **Schema:** none.

## Staff menu popup: save works under the content security policy (2026-12-27)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the menu page loaded its popups without adding the page's CSP nonce to their scripts, and it had a `debugger` statement. The browser blocked the popup's script, so jQuery unobtrusive ajax fell back to `eval` and the CSP refused it.
- **Changed:** `DineBook.Web/Pages/Staff/Menu/Index.cshtml`: restored the nonce on popup scripts (same as the sizes page), added the modal wrapper when the popup has none, and removed the `debugger` statement.
- **Schema:** none.

## Confirmed deletion: staff-layout.css (2026-12-27)

- **Removed:** `DineBook.Web/wwwroot/css/staff-layout.css`, moved out of the project to `archive/staff-layout.css` on the developer's explicit confirmation ("yes delete"). Moved rather than deleted, per the repo rule.
- **Checked:** no layout or page references it (search of the DineBook.Web folder before the move).
- **Impact:** the Staff sidebar and headings use only the Metronic bundle and the new header CSS.
- **Built:** No, the .NET SDK is not installed here.

## ## Staff layout matches the reference structure (2026-12-27)

- **Changed:** `Pages/Shared/_StaffLayout.cshtml` now builds the body the same way as the reference project's application layout: a page loader, a mobile header, an aside, a wrapper with header, content and footer, and a scroll-to-top button. Each part is a partial: `_StaffPageLoader`, `_StaffHeaderMobile`, `_StaffAside`, `_StaffHeader`, `_StaffFooter`, `_StaffScrolltop`. The partials are named with a `_Staff` prefix so they do not clash with the shared partials that Manager and Admin use.
- **Changed:** the body classes match the reference (`subheader-fixed`, `aside-fixed`, `aside-minimize-hoverable`, `page-loading`). The aside has a brand toggle and mobile burger.
- **Added:** `wwwroot/lib/theme/layout/header/base/light.css` and `header/menu/light.css`, copied from the reference project's theme. Only the light header files are used, so the DineBook look stays. The reference's dark aside and dark brand files are not copied.
- **Kept on purpose:** the DineBook colours and text (terracotta from the bundle, DineBook name and footer). The reference's green header, green brand and Quick-User panel are not copied.
- **Open:** `wwwroot/css/staff-layout.css` is still in the project and unused. It needs your confirmation before it is moved to the archive.
- **Open:** not built or tested in a browser. Check the aside toggle, the mobile burger, the Menu submenu and the Logout button.
- **Built:** No, the .NET SDK is not installed here.

## Staff sidebar uses only the Metronic theme (2026-12-27)

- **Changed:** `Pages/Shared/_StaffLayout.cshtml`: the sidebar uses Metronic's own menu markup. The Menu group is now a Metronic submenu (`menu-item-submenu`, `menu-toggle`, `menu-submenu`, `menu-subnav`) in place of the `<details>` element.
- **Fixed:** the sidebar markup had an extra `</li></ul>` after the menu, which pushed the "Menu" label outside the sidebar.
- **Removed from the layout:** the link to `wwwroot/css/staff-layout.css`. The Staff colours and spacing now come only from the Metronic bundle, which is recoloured to the DineBook terracotta.
- **Open:** `wwwroot/css/staff-layout.css` is no longer used and still sits in the project. It needs your confirmation before it is moved to the archive.
- **Open:** the Menu toggle uses `href="#"` because the Content Security Policy blocks `javascript:` links. Check that clicking Menu opens the submenu and does not scroll the page.
- **Built:** No, the .NET SDK is not installed here.

## Delete and action confirms use SweetAlert2 (2026-12-27)

- **Changed:** the Staff confirms (delete on Tables and Categories; the post actions on Orders and Reservations) use `Swal.fire` with a Continue and Cancel choice, in place of `window.confirm`. The action runs only after Continue.
- **No new library:** SweetAlert2 is already in the Metronic `plugins.bundle.js` and its CSS is in `style.bundle.css`, the same as the reference project. Nothing was copied from outside.
- **Open:** not built or tested in a browser. Check that Cancel does nothing and Continue deletes.
- **Built:** No, the .NET SDK is not installed here.

## Staff popups match the reference project's Projects popups (2026-12-27)

- **Reverted:** the page block and unblock (`KTApp.blockPage` / `KTApp.unblockPage`) added in the entry above. the reference project's Projects Add and Edit popups do not block the page. That block came from the Assessment wizard page, which is not a popup.
- **Matches the reference project now:** each Staff Index has the shared click handler on `a.showModal` and its reload listener (with the header count). Each Add and Edit popup has the same form attributes, the same callback names (`onBegin`, `onComplete`, `onSuccess`, `onFailure`), and triggers `<module>.added` or `<module>.edited`.
- **Kept on purpose:** toastr instead of SweetAlert, and a modal instead of the drawer.
- **Open:** not built or tested in a browser.
- **Built:** No, the .NET SDK is not installed here.

## Popup callbacks block and unblock the page, as in the reference project (2026-12-27)

- **Changed:** every Staff popup (Add and Edit partials, Settings Edit) calls `KTApp.blockPage` with "Saving..." in `onBegin`, and `KTApp.unblockPage` in `onSuccess` and `onFailure`. the reference project's Assessment Add page does the same.
- **Kept on purpose:** messages stay on toastr (not SweetAlert) and popups stay modals (not full pages with a redirect), as you asked for DineBook.
- **Open:** not built or tested in a browser. Check that the overlay clears after Save both on success and on a validation error.
- **Built:** No, the .NET SDK is not installed here.

## Add triggers are anchors, as in the reference project (2026-12-27)

- **Changed:** the Add buttons on the Staff list pages are now `<a class="... showModal">` elements, the same as the reference project's Add trigger. The popup loader listens on `a.showModal`, the same as the reference project.
- **Open:** an anchor without `href` cannot be reached by keyboard Tab. the reference project works the same way; say if DineBook should add `tabindex="0"` and `role="button"`.
- **Open:** not built or tested in a browser. Check that the Add buttons open their popups.
- **Built:** No, the .NET SDK is not installed here.

## Staff reload listeners match the reference project (2026-12-27)

- **Changed:** the reload listener on the eight Staff list pages (Tables, Menu, Categories, Choices, Dishes, Options, Sizes, Times) now reloads the table and updates the header "N Total" count, the same as the reference project's `project.added data.edited` listener.
- **Kept on purpose:** the popup opens a modal (not the the reference project drawer), and the selector is `.showModal` instead of `a.showModal` because DineBook's Add buttons are `<button>` elements. Settings keeps its own listener because it has no table.
- **Open:** not built or tested in a browser. Check that the count updates after Add and Edit.
- **Built:** No, the .NET SDK is not installed here.

## Popup loader back in each Staff page, as in the reference project (2026-12-27)

- **Changed:** the Add and Edit popup loader is in each Staff Index page again, as the reference project does (the reference project keeps its loader in `Projects/Index.cshtml` and `Projects/Details.cshtml`). The `#ShowModal` container and `#popup-nonce` div are on each page too.
- **Changed:** `Pages/Shared/_StaffLayout.cshtml` no longer holds the popup loader. This supersedes the "One popup loader for the whole Staff folder" entry above.
- **Changed:** `Pages/Staff/Settings/Index.cshtml` runs `openRows()` inside its own loader, and the `afterPopupShown` hook is gone.
- **Open:** not built or tested in a browser. Check that Add and Edit open on every Staff page.
- **Built:** No, the .NET SDK is not installed here.

## One popup loader for the whole Staff folder (2026-12-27)

- **Changed:** `Pages/Shared/_StaffLayout.cshtml`: the common popup loader (click on `.showModal`, load the popup into `#ShowModal`, rewrite popup scripts with the CSP nonce, show the modal), the `#ShowModal` container and the `#popup-nonce` div now live in the layout once. The container is moved to `<body>` on load. This follows the the reference project pattern (one shared click handler, one reload listener per module).
- **Changed:** the nine Staff Index pages (Tables, Menu, Categories, Choices, Dishes, Options, Sizes, Times, Settings): their duplicate loader, container and nonce div are removed. Each page keeps its own reload listener (`<module>.added` / `<module>.edited`).
- **Changed:** `Pages/Staff/Settings/Index.cshtml` runs its own refresh (`openRows`) after the popup opens, through `window.afterPopupShown`.
- **Open:** not built or tested in a browser. Check that Add and Edit open on every Staff page, that Settings still opens its popup, and that the lists reload after save.
- **Built:** No, the .NET SDK is not installed here.

## Tables Add popup stacking fix (2026-12-27)

- **Changed:** `Pages/Staff/Tables/Index.cshtml`: the `#ShowModal` container is moved to `<body>` when the page script runs. In the screenshot the Add popup's form did not show, and the page's table header and footer sat above the dimmed backdrop, which points to the modal being trapped in a parent stacking context.
- **Open:** not confirmed in a browser. If Add still does not show, check the response of `/spice-route/south/staff/tables/add` in the browser's Network tab and whether `#ShowModal .modal-dialog` exists.
- **Built:** No, the .NET SDK is not installed here.

## Removed unused theme-brand.css (2026-12-27)

- **Removed:** `DineBook.Web/wwwroot/css/theme-brand.css`, moved out of the project on the developer's explicit confirmation ("yes delete"). Moved rather than deleted, per the repo rule; the copy is kept outside the repo.
- **Checked:** no page, layout or script references `theme-brand.css` (search of `.cshtml`, `.md` and `.txt` files before the move).
- **Open:** the Staff theme is unchanged by this removal; check the Staff pages in a browser.
- **Built:** No, the .NET SDK is not installed here.

## Status as a pill, switch in Actions, popup Edit and toggle URLs (2026-12-27)

- **Changed:** `Pages/Staff/Menu/Categories/Index.cshtml` and `Menu/Dishes/Index.cshtml`: the status column shows a pill (Active or Inactive, Available or Unavailable). The switch that changes it moved into the Actions column, before Edit and Remove, in the same style as Tables.
- **Fixed:** the toggle URLs in Categories and Dishes pointed at a placeholder page (`/Staff/Menu/__FOLDER__/Index`). They now point at their own pages.
- **Checked:** every Staff Edit button opens its own Edit popup. Each Add and Edit popup has its own heading and submit label, and each Edit route matches its list. The reported Add-opens-for-Edit case is not reproduced by reading the code, so it is open until a screenshot or steps are confirmed.
- **Changed:** `docs/designing.md`: the status pill and switch placement rule.
- **Open:** the new layout is checked by reading only. Check the status column, the switch and the Edit popup in a browser.
- **Built:** No, the .NET SDK is not installed here. Checked by the Staff verification script (no leftover placeholders, Swal or route expressions; every inline script parses).

## Staff theme in the DineBook terracotta (2026-12-27)

- **Changed:** `wwwroot/lib/theme/styles/style.bundle.css`: the Metronic primary blue (`#3699ff`, its light and alpha variants) is replaced with the DineBook brand `#b85b3f` in place. The body background (`#005980`) is now a warm light tint (`#faf6f3`), and the subheader (`#03759B`, border `#01678D`) is the brand colour (`#b85b3f`, border `#91432f`).
- **Removed:** `wwwroot/css/theme-brand.css` (created earlier in this change, no longer linked). Moved out of the project to a folder outside the repo on the developer's confirmation (2026-12-27).
- **Open:** the colours are checked by reading only. Check buttons, links, badges, the Menu group, switches and the subheader in a browser.
- **Built:** No, the .NET SDK is not installed here. Checked by searching the bundles for the old blue (none left).

## Staff layout in Metronic: role links, collapsible Menu, readable labels (2026-12-27)

- **Changed:** `Pages/Shared/_StaffLayout.cshtml`: Staff see Dashboard, Bookings, Orders and Details. Managers also see Restaurant (Tables, Booking settings) and Menu. Before, every user saw the manager links.
- **Changed:** the Menu group is a native `details` element, so its seven sub-links (Menus, Categories, Dishes, Sizes, Choices, Options, Ordering times) collapse and no longer spill out of the sidebar.
- **Changed:** every sidebar link carries the location slug, as the DineBook sidebar does. The brand logo links to the Dashboard, because Tables is manager-only.
- **Added:** `wwwroot/css/staff-layout.css`: readable section labels and the Menu group's styles, loaded by `_StaffLayout`.
- **Open:** The colours and the collapsing menu are checked by reading only. Check them in a browser on the Bookings and Tables pages, for both a manager and a staff user.
- **Built:** No, the .NET SDK is not installed here. Checked by `verify` (no leftover Swal, route expressions or old callbacks), `div` balance and `node --check` on the inline scripts.

## Staff folder matched to the reference popups (2026-12-27)

- **Changed:** `Pages/Staff/Menu/{Add,Edit}.cshtml` and `Menu/{Categories,Choices,Dishes,Options,Sizes,Times}/{Add,Edit}.cshtml`: each popup carries its own inline script (`onBegin`, `onComplete`, `onSuccess`, `onFailure`, validation parse), as the Tables popups do. Success and error messages are toastr. The form's `data-ajax-begin` and `data-ajax-complete` attributes are set on all of them (Categories Edit lacked them).
- **Changed:** `Menu/Index`, `Menu/{Categories,Choices,Dishes,Options,Sizes,Times}/Index`: the shared popup callbacks are removed, because each popup defines its own. The list pages still listen for the module's `added` and `edited` events to reload the table.
- **Changed:** `Pages/Staff/Tables/{Add,Edit,Index}.cshtml`: the popup script is inline again and the Index page keeps only the list code.
- **Checked, no change needed:** `Pages/Staff/Settings/{Index,Edit}.cshtml` already use an inline popup script and the `settings.edited` event. `Orders` and `Reservations` are list pages with their own action scripts. No Swal, no `GetRouteValue`, no `BadRequest()` and no `RedirectToPage` remain in the Staff folder.
- **Changed:** `docs/admin-page-structure.md`: the reload event is `<module>.added` and `<module>.edited`, and the popup's inline script is described in section 4.
- **Open:** Not compiled or opened in a browser. The reference drawer and popup wording are checked by reading only.
- **Built:** No, the .NET SDK is not installed here. Checked by grep for leftover Swal, route expressions and the old callbacks, `div` balance, and `node --check` on every inline script in the Staff folder.

## Compile fixes, Swal replaced by toastr, Tables popups (2026-12-27)

- **Changed:** `Pages/Staff/Menu/Edit.cshtml`, `Menu/Categories/Edit`, `Menu/Choices/Edit`, `Menu/Dishes/Edit`, `Menu/Options/Edit`, `Menu/Sizes/Edit`, `Menu/Times/Edit` and `Tables/Edit.cshtml`: the form's `asp-route-id` / `asp-route-tableId` expressions (`@Context.GetRouteValue(...)`) are removed. The route id is bound from the page route, so the form posts to the same record.
- **Changed:** `Pages/Staff/Tables/Add.cshtml.cs`: removed the stray `workspace.Current.Id = ...` line in `OnGetAsync`.
- **Changed:** `Pages/Staff/Reservations.cshtml`: the `else` block is closed before the closing `div` tags, and the script is inside `@section Scripts`.
- **Changed:** `Tables/Index`, `Menu/Categories/Index`, `Orders` and `Reservations`: the Swal confirm dialogs are `window.confirm`.
- **Changed:** `Tables/Add.cshtml` and `Tables/Edit.cshtml`: success and error messages are toastr. The inline callback script (`onBegin`, `onComplete`, `onSuccess`, `onFailure`, validation parse) is kept in the popup, as in the reference popups.
- **Changed:** `docs/admin-page-structure.md`, `docs/security.md`, `docs/agents.md`: the antiforgery header is `RequestVerificationToken` (from `Startup.cs`). Popups carry their inline script. Agents update related docs in the same change.
- **Open:** Only the Tables popups are matched to the reference so far. The other staff modules (Menu and Settings) still use their own popup scripts and are not yet matched line for line. `Pages/Staff/Settings/Edit` in this zip is still a full page with an inline script.
- **Built:** No, the .NET SDK is not installed here. Checked by grep for leftover Swal and route expressions, `div` balance, and `node --check` on the inline scripts.

## Markdown docs brought up to date (2026-12-26)

- **Changed:** `docs/testing.md`, `docs/designing.md` and `docs/admin-page-structure.md` no longer describe htmx requests, boosted navigation, the `NoBoost` flag, `data-bs-*` attributes or the old `wwwroot/js/staff/` files. The manual tests describe full page loads.
- **Built:** No, the .NET SDK is not installed here, and the build is not run after 19:00 IST.

## Unused files removed (2026-12-26)

- **Deleted (confirmed by the developer):** `wwwroot/js/menu-tables.js`, `Pages/Shared/_LogoutModal.cshtml`, `Pages/Shared/_OrderChartPanel.cshtml`, and the `archive/` folder at the project root (six old snapshots). No page or script referenced them. Git history keeps them.
- **Kept:** `wwwroot/css/booking-detail.css` is still in use: `booking-detail-v2.css` imports it.
- **Built:** No, the .NET SDK is not installed here, and the build is not run after 19:00 IST.

## Bootstrap 4 colours and form controls in the stylesheets (2026-12-26)

- **Changed:** the button rules in `site.css` set colours directly (`background-color`, `border-color`, hover, focus, active and disabled states) instead of the Bootstrap 5 `--bs-btn-*` variables, which Bootstrap 4 does not read. The brand colour is used for primary and outline-primary buttons.
- **Changed:** the Bootstrap 4 components that take the theme colour now use the brand colour: `text-primary`, `bg-primary`, `badge-primary`, `progress-bar`, `page-link` (active and links), the switch and checkbox checked state, and the focus ring on `custom-select` and `form-control`.
- **Changed:** `.form-select` rules are renamed `.custom-select` in `site.css` and `admin-forms.css`, the Bootstrap 4 name.
- **Changed:** the table hover colour is a `.table-hover tbody tr:hover` rule, in `site.css` and in the admin theme.
- **Removed:** the inert `--bs-*` variables in `site.css`, `admin-theme.css`, and the `dining.css` fallback.
- **Open:** the colours are checked by code reading only. Check the buttons, switches, links and tables on each shell in a browser (`docs/testing.md`, T6).
- **Built:** No, the .NET SDK is not installed here, and the build is not run after 19:00 IST.

## Staff lists on DataTables, htmx removed, handlers answer Ok() (2026-12-26)

- **Changed:** `Pages/Staff/Orders` and `Pages/Staff/Reservations` render their rows through DataTables. Rows load from the `IndexData` POST handlers (server-side paging, sorting and search), as the other staff lists do. The status cards are counts from the page model.
- **Changed:** the Orders and Reservations actions (Mark served, Cancel, Seat, Complete, No-show, Confirm party, Decline) are called by the page script and answer `Ok()`. The success message comes from the button's `data-success`, and the list reloads. Manager-only actions answer a `DomainException` for other roles instead of `Forbid()`.
- **Changed:** the Index handlers throw `DomainException` for a missing list request instead of returning `BadRequest()`. Add and Edit POST handlers already answer `Ok()`; their `Page()` and `NotFound()` returns are on the GET handlers that render the popup.
- **Changed:** htmx is removed. Every link and form loads a full page. The layout no longer loads htmx or `shell-nav.js`, the `hx-*` attributes are gone from the pages, the booking day chips are plain POST forms, and `ViewData["NoBoost"]` is removed.
- **Changed:** the scripts that listened for htmx events now run once on page load (`ux.js`, `admin-charts.js`, `phone-field.js`, `table-pager.js`, `form-validation.js`, `required-marks.js`, `booking-summary.js`, `sidebar-toggle.js`). The `whenReady` guard added earlier is removed.
- **Deleted (confirmed by the developer):** `wwwroot/lib/htmx/` and `wwwroot/js/shell-nav.js`, and the `.htmx-request` and `.nav-progress` rules in `site.css`.
- **Open:** `Pages/Staff/Settings/Edit` still answers `RedirectToPage` on save. It is a full page, not a popup, so it is an exception to the `Ok()` rule.
- **Open:** the phone number on the Reservations list shows the country code and number as stored, not the formatted display used elsewhere.
- **Open:** nothing is built or run in a browser. Check the Orders and Reservations lists, the action buttons and the booking day chips by hand (`docs/testing.md`).
- **Built:** No, the .NET SDK is not installed here, and the build is not run after 19:00 IST.

## Bootstrap 4 theme and staff popups with jQuery (2026-12-26)

- **Changed:** the site moves from Bootstrap 5 to Bootstrap 4.5.3 from the theme bundle copied into `wwwroot/lib/theme/` (styles and scripts). The files were copied, not downloaded from npm.
- **Changed:** `_Layout.cshtml` loads the theme styles and the theme scripts bundle (which provides jQuery 3.4.1 and the Bootstrap 4 modal and toast code). The Bootstrap 5 bundle and `dataTables.bootstrap5.min.js` are no longer loaded.
- **Changed:** every `data-bs-*` attribute is now `data-*`, every `btn-close` is `close`, `form-select` is `custom-select`, `visually-hidden` is `sr-only`, `text-bg-*` is `badge badge-*`, and the directional classes (`ms-`, `me-`, `text-start`, `text-end`, `float-*`, `dropdown-menu-end`) use the Bootstrap 4 names. The same change applies to `Helpers/StatusBadge.cs`.
- **Changed:** `ux.js`, `modal-open.js`, `shell-nav.js`, the Tables page and the seven Menu index pages open and close their popups with jQuery `.modal()`. `app.js` shows toasts with `.toast()`.
- **Changed:** the phone navigation is a popup (`#app-sidebar-modal`). It and the desktop sidebar share one partial, `_SidebarNavBody.cshtml`.
- **Added:** `wwwroot/css/utilities.css` gives the Bootstrap 4 theme the gap, font-weight, gutter, row-column, `d-grid`, `rounded-pill`, `vstack` and `hstack` classes it lacks.
- **Changed:** `--bs-offcanvas-width` is renamed `--sidebar-width`. The layout no longer sets `hx-disabled-elt` on `shell-root`, and the popup sidebar is in the out-of-band swap list.
- **Changed:** code comments and docs no longer name the reference project.
- **Changed:** htmx is removed. Every link and form loads a full page. The layout no longer loads htmx or `shell-nav.js`; `hx-*` attributes are removed from the pages; the htmx event listeners in `ux.js`, `admin-charts.js`, `phone-field.js`, `table-pager.js`, `form-validation.js`, `required-marks.js`, `booking-summary.js` and `sidebar-toggle.js` now run once on page load. The booking day chips are plain POST forms that render the full page. The `whenReady` guard from the Dishes fix is removed, since the scripts start with the page. `ViewData["NoBoost"]` is removed.
- **Fixed:** the empty Dishes table after navigation no longer applies, because no page is swapped in place any more.
- **Deleted (confirmed by the developer):** `wwwroot/lib/bootstrap/` (Bootstrap 5 CSS, JS and license, 1.3 MB), `wwwroot/lib/jquery/` (old jQuery copy, 92 KB) and `wwwroot/lib/datatables/dataTables.bootstrap5.min.js` (4 KB). No page or script referenced them. Git history keeps the files.
- **Open:** `Pages/Staff/Reservations` and `Pages/Staff/Orders` still render their rows with `foreach` and do not use DataTables. Several Add and Edit handlers return `Page()` on validation failure, and several Index handlers return `BadRequest()`. Both break the checklist in `docs/admin-page-structure.md` section 11 and need their own change.
- **Open:** the `.htmx-request` and `.nav-progress` rules in `site.css` are no longer used by any element; they are harmless and can be removed.
- **Open:** the `--bs-*` colour variables in `site.css`, `admin-theme.css` and `dining.css` no longer style Bootstrap components. Button and badge colours need a visual review.
- **Open:** no visual check and no browser test was run. The manual tests are in `docs/testing.md`.
- **Built:** No, the .NET SDK is not installed here, and the build is not run after 19:00 IST.

## Staff pages: popup above the sidebar, no reference-project names (2026-12-26)

- **Changed:** the menu and tables index pages move their popup to the body when the page loads. The backdrop now covers the sidebar, so a click outside the popup can no longer reach the sidebar's Logout form.
- **Changed:** the `href="#"` on the Edit links is removed (the earlier fix), so htmx no longer treats them as navigation.
- **Changed:** every code comment and markdown document no longer names another project. A rule for this is in `docs/agents.md`.
- **Removed:** `archive/staff-js-external/`, the superseded staff scripts.
- **Built:** No (no .NET SDK in the agent environment).

## Staff dashboard: AJAX charts with a jQuery page script (2026-12-26)

- **Changed:** the dashboard's chart data moved out of `OnGet` into two POST handlers: `OnPostBookingsChartAsync` (bookings per day, last 7 days) and `OnPostOrdersChartAsync(period)` (orders per day, week, month or year). The counts stay in `OnGet`.
- **Changed:** `Pages/Dashboard.cshtml` no longer embeds chart JSON (`data-chart`) or the shared `_OrderChartPanel`. The page root carries the AJAX URLs, and the period buttons are plain markup.
- **Added:** `wwwroot/js/staff/dashboard.js`: jQuery `$.ajax` calls with the antiforgery token, and amCharts 5 drawing with period switching, in style.
- **Unchanged:** `wwwroot/js/admin-charts.js` (used by the admin pages). The dashboard no longer depends on it, because the dashboard has no `data-chart` elements.
- **Built:** No (no .NET SDK in the agent environment). Verified: `dashboard.js` passes `node --check`; the dashboard has no inline scripts.

## Staff frontend: pattern in external files, CSP-safe (2026-12-26)

- **Changed:** every staff index page's jQuery moved from inline `@section Scripts` into `wwwroot/js/staff/*.js` (menus, categories, dishes, sizes, choices, options, times, tables, settings index), written in style. The production CSP (`script-src 'self'`) blocks inline scripts, so the inline blocks would not have run.
- **Changed:** Settings Edit's vanilla `booking-settings.js` is replaced by `wwwroot/js/staff/settings-edit.js` (jQuery, same markup and submit fields). The old file is archived at `archive/booking-settings-vanilla/`.
- **Changed:** the Tables list is server-side DataTables; its query is built in `OnPostIndexDataAsync` from `_applicationDbContext`.
- **Changed:** page roots carry the URLs as data attributes (`data-source`, `data-post-url`).
- **Still service-based:** the Add/Edit popup saves, row actions and workspace lookup still call services in the page model. That is the open decision from before.
- **Built:** No (no .NET SDK in the agent environment). Verified: every staff script passes `node --check`; no inline `<script>` left in `Pages/Staff`.

## Staff lists query the database in the page, structure (2026-12-25)

- **Changed:** the seven menu Index pages and the booking-settings page build their DataTables queries from `ApplicationDbContext` in the page handlers (`OnPostIndexDataAsync`, `OnPostRulesDataAsync`, `OnPostSizesDataAsync`).
- **Added:** `ManagerPageModel.DataTablesPageAsync` applies sort, search and paging (`DineBook.Common`) and counts the rows.
- **Removed:** the API controller (`Controllers/Staff`), the `IStaffListService` and its implementation, and their registrations.
- **Kept:** row actions and popup saves still use `IRestaurantAdminService` in the page model. Workspace lookup still uses `IStaffLocationService`.
- **Taken from your upload:** Payments, Reservations, `OrderItem`, the Reservation EF mapping, the Cashfree credentials, and `StringExtensions`.
- **Built:** No (no .NET SDK in the agent environment). The page scripts pass `node --check`.

## Settings and menu lists are server-side DataTables; no DB access in pages (2026-12-25)

- **Added:** `DineBook.Common` DataTables helpers (copied from the step-1 upload into the current tree), with `System.Linq.Dynamic.Core` 1.6.6 and the ASP.NET Core framework reference. `Startup.cs` calls `services.AddDataTables()`.
- **Added:** `IStaffListService` / `StaffListService` (Application): one server-side query per list (menus, categories, dishes, sizes, choices, options, ordering times, deposit rules, table sizes). Each filters to one restaurant's location and calls `ApplySorting`, `ApplySearch`, `ApplyPaging`.
- **Changed:** the staff menu and settings page models inject `IStaffListService` and return `DataTablesJsonResult` from POST handlers (`OnPostIndexDataAsync`, `OnPostRulesDataAsync`, `OnPostSizesDataAsync`). They no longer read the restaurant data themselves.
- **Changed:** the page scripts use `serverSide: true`, POST with the antiforgery header, and build edit URLs from the table base.
- **Open:** Tables still lists its rows on the client (its `IndexData` is a GET over loaded data). Reservations and Orders still use `foreach`. Built: No (no .NET SDK in the agent environment).

## Build errors from Visual Studio fixed (2026-12-25)

- **Changed:** culture-sensitive `ToString()` calls (CA1305) use `CultureInfo.InvariantCulture`: dropdown ids in `Pages/Staff/Menu/{Choices,Dishes,Options,Sizes,Times}/Add.cshtml.cs`, the day numbers in `Menu/DayChoices.cs`, and the times in `Menu/Times/Index.cshtml.cs`.
- **Changed:** `Menu/DayChoices.Create()` returns an array (CA1002: no `List<T>` return).
- **Changed:** `Settings/Index.cshtml.cs`: both branches of the JSON rows have the same type (CS0173).
- **Changed:** `ManagerPageModel.SignedInLocationId` is now the method `SignedInLocationId()`; a property must not throw (CA1065). All callers updated.
- **Changed:** page scripts on the menu, tables and settings pages start with `// @ts-nocheck`: the editor cannot see the `jQuery`, `bootstrap` and `showToast` globals from the layout. Runtime is unchanged.
- **Not changed:** the Message-level items (CA1515, CA1062, IDE0290, IDE0005, IDE0305). They are suggestions, not build errors.
- **Built:** No. The .NET SDK is not installed here. Errors were fixed from the Visual Studio list; the build was not run.

## Tables, Settings and sidebar: DataTables, toasts, no foreach (2026-12-25)

- **Changed:** `Pages/Staff/Tables/Index` uses DataTables with `IndexData`; its Add and Edit popups are modals (unchanged pages); availability and remove post with jQuery and show toasts. The page script lives in `Index.cshtml`.
- **Changed:** `Pages/Staff/Settings/Index`: the deposit rules and table sizes are two read-only DataTables loaded from `?handler=RulesData` and `?handler=SizesData`.
- **Changed:** `Pages/Staff/Settings/Edit`: the editable rule and size rows are built by `wwwroot/js/booking-settings.js` from `data-rows` (JSON written by `DepositRulesJson` and `TableSizesJson`). The Edit page stays a full-page form, because the domain saves the whole booking policy in one call.
- **Changed:** `Pages/Shared/_SidebarNav.cshtml`: the Menu links are written out one by one, with no loop.
- **Changed:** all menu and table pages show messages with `window.showToast` (the toast in `app.js`), not an inline alert.
- **Dashboard:** `Pages/Dashboard.cshtml` had no `foreach` of its own; the only loop it used was in the sidebar, now removed. It has no popups.
- **Open:** `Pages/Staff/Reservations.cshtml` and `Pages/Staff/Orders.cshtml` still use `foreach` (not converted in this pass). The Settings Edit page is still a page, not a popup.
- **Built:** No. The .NET SDK is not installed here. Verified: the page scripts and `booking-settings.js` pass `node --check`.

## Menu lists use DataTables and jQuery; popups are modals; no foreach (2026-12-25)

- **Changed:** the seven menu Index pages (`Pages/Staff/Menu/{Menus,Categories,Dishes,Sizes,Choices,Options,Times}/Index.cshtml`) render an empty table. Rows load from `?handler=IndexData` (new JSON handler in each `Index.cshtml.cs`) into DataTables. The `foreach` loops are gone.
- **Changed:** the popups are Bootstrap modals again (`#menu-modal`), loaded with `$.get`; they post with jQuery AJAX (`data-ajax-form`). Each popup's dropdowns use `asp-items` from code-behind (`CategoryOptions`, `DishOptions`, `GroupOptions`, `DayOptions`). `DayChoices.cs` builds the seven days.
- **Changed:** the page scripts use jQuery and DataTables, and each lives in its own `Index.cshtml`.
- **Added:** `wwwroot/lib/jquery/jquery.min.js` (jQuery 3.4.1, from npm: bundle interleaves its jQuery with other libraries, so it could not be cut out cleanly) and `wwwroot/lib/datatables/datatables.bundle.js` and `.css`. `_Layout.cshtml` loads them for the operations shell (`isOpsShell`).
- **Removed:** the `CommonDrawer` offcanvas used during this change. The popup content is a modal again.
- **Archived:** `archive/menu-drawer-before-datatables/` (the shared frame from before this change).
- **Open:** the Tables, Settings and Dashboard pages still use `foreach` and the older popups. The `Tables` page uses its own vanilla JS; it is not changed. Built: No. The .NET SDK is not installed here. Verified: the seven page scripts pass `node --check`.

## Menu code only inside the Menu folder; popup script per page (2026-12-25)

- **Changed:** the shared popup script `wwwroot/js/staff-popup.js` is removed. Each menu Index page (`Pages/Staff/Menu/{Menus,Categories,Dishes,Sizes,Choices,Options,Times}/Index.cshtml`) has its own script in `@section Scripts`. The script is scoped to the page root (`menus-page`, `categories-page`, ...) so boosted navigation does not leave listeners behind.
- **Changed:** the message frame `Pages/Shared/_StaffPopupFrame.cshtml` moved to `Pages/Staff/Menu/_PopupFrame.cshtml`; the pages reference it with `~/Pages/Staff/Menu/_PopupFrame.cshtml`. Each Index wraps its panel and frame in its page root.
- **Changed:** `docs/designing.md`: menu pages keep their own script; the shared-script exception is removed.
- **Archived:** the two shared files are at `archive/menu-shared-popup/`.
- **Built:** No. The .NET SDK is not installed here. The seven page scripts pass `node --check`.

## Menu pages inject their own services; base-class constructor removed (2026-12-25)

- **Changed:** the 21 code-behind files in `Pages/Staff/Menu/{Menus,Categories,Dishes,Sizes,Choices,Options,Times}` inject `IStaffLocationService` and `IRestaurantAdminService` through their own constructor into `private readonly` fields. They no longer pass services to a base constructor.
- **Changed:** the shared base `Pages/Staff/Menu/MenuPageModel.cs` is removed (archived at `archive/menu-base-with-injected-services/`). Its helpers are now `Pages/Staff/Menu/MenuChecks.cs`, static methods that take the admin service as a parameter (`EnsureOnMenuAsync`, `EnsureCategoryAsync`). Saves use `ManagerPageModel.RunJsonAsync` directly.
- **Added:** `docs/agents.md` section "Dependency injection": constructor injection into fields, no services through base constructors, no service locator.
- **Open:** no change to behaviour. Razor views are unchanged. Built: No.
- **Built:** No. The .NET SDK is not installed here (`dotnet` not found). Verified by code reading and a search for base-constructor calls in the Menu folder (none found).

## Menu split into folders per table; sign-in location claim for saves (2026-12-25)

- **Changed:** the menu page is now a folder per table: `Pages/Staff/Menu/Menus`, `Categories`, `Dishes`, `Sizes`, `Choices`, `Options` and `Times`. Each has `Index`, `Add` and `Edit` (the popups are `Layout = null` pages). The old `Pages/Staff/Menu.cshtml(.cs)` (one page with about 12 modals and `?view=` sub-views) is archived at `archive/menu-page-before-split/`. `Pages/Staff/Menu/Index.cshtml` is the overview at the same address `/{slug}/{locationSlug}/Staff/Menu/manage/menu`.
- **Added:** `Pages/Staff/Menu/MenuPageModel.cs`, the shared base for the seven folders (`SaveAsync`, `LoadTablesAsync`, `EnsureOnMenuAsync`, `EnsureCategoryAsync`).
- **Added:** `wwwroot/js/staff-popup.js` (one script for the menu folders: popups, posts, panel refresh) and `Pages/Shared/_StaffPopupFrame.cshtml` (the message line, token and modal).
- **Added:** sign-in claim `location_id` (`UserClaimsFactory.LocationIdClaim`), set from the manager's or staff member's location (`ApplicationUserRole.LocationId`). `CurrentUser.LocationId(User)` reads it. `Startup.cs` checks it on every request, against the account's location, and signs the session out if they differ. `ManagerPageModel.SignedInLocationId` returns it.
- **Changed:** every menu, table and booking-settings save uses `SignedInLocationId` as the location foreign key. A `locationId` from the form is no longer used. No Domain entity or Domain rule changed.
- **Changed:** `_SidebarNav.cshtml`: the Menu group links to the seven folder pages directly (the `?view=` links are gone).
- **Changed:** `docs/api.md` menu rows and the location claim note; `docs/designing.md` (the shared popup script, the claim rule, the menu folder layout).
- **Open:** people who signed in before this change have no `location_id` claim, so the next request signs them out once; they sign in again. The Remove and Delete buttons use `window.confirm`. Only the Tables and menu saves were moved to the claim; the Orders and Reservations pages are unchanged. Menus have no delete (the service has none).
- **Built:** No. The .NET SDK is not installed here (`dotnet` not found), so nothing was compiled. The shared popup script passes `node --check`. Not run in a browser.

## Staff Tables and Settings in folders; Tables popups are pages; designing.md (2026-12-25)

- **Changed:** `Pages/Staff/Tables.cshtml(.cs)` moved to `Pages/Staff/Tables/Index.cshtml(.cs)`. The route is unchanged. Its popups (Add table, Edit table) were Bootstrap modals with forms; they are now `Pages/Staff/Tables/Add.cshtml(.cs)` and `Edit.cshtml(.cs)`, with `Layout = null`. The index page fetches them into one modal, and posts them with script (`fetch`, JSON `{ ok, message }`), then refreshes the table in place. The availability switch and Remove button also post with script. The script is in the page's `@section Scripts`.
- **Changed:** `Pages/Staff/BookingSettings.cshtml(.cs)` and `BookingSettingsEdit.cshtml(.cs)` moved to `Pages/Staff/Settings/Index.cshtml(.cs)` and `Settings/Edit.cshtml(.cs)`. Routes are unchanged. Namespace is `DineBook.Web.Pages.Staff.Settings`. Links to the pages changed (sidebar `_SidebarNav.cshtml`, the Edit page, the redirect after save). The sidebar marks the item active for any page in its folder.
- **Added:** `Pages/Staff/ManagerPageModel.cs`: `RunJsonAsync` and `InvalidFormResult`, for handlers that a page script calls (a failed rule returns HTTP 400 with the message, not a redirect).
- **Added:** `docs/designing.md`, the rules for staff and manager page design (folders, popup pages, page scripts, Bootstrap 5 styles). `docs/agents.md` reading table points to it.
- **Changed:** `docs/api.md` rows for Tables and booking settings (routes, handlers, JSON). Its old Tables handler names (`Rename`, `Capacity`, `Private`) did not match the code and are corrected.
- **Open:** `Pages/Staff/Menu.cshtml` still has about 12 modals and is not converted. The theme CSS is not copied: the theme is Bootstrap 4 and DineBook used Bootstrap 5, so this needs a decision before it is added. The Remove button uses `window.confirm`, not the shared confirm dialog. `auto-submit.js` is still used by Menu and is kept.
- **Built:** No. A build was required (it was 12:06 IST, before 19:00), but the .NET SDK is not installed here (`dotnet` not found), so it was not run. The inline page script passes `node --check`. Not run in a browser.

## Staff and manager sign-in goes to /dashboard (2026-12-24)

- **Changed:** `Infrastructure/DashboardAddress.cs` builds `/{slug}/{locationSlug}/dashboard`. Sign-in redirects for staff and managers use it: `AppPageModel.RedirectAfterSignIn` (location sign-in) and `Pages/Admin/Login.cshtml.cs` (root and admin login for a signed-in staff account). The old `/{slug}/{locationSlug}` address still opens the same page.
- **Open:** the sidebar and dashboard "Dashboard" links still use `asp-page="/Dashboard"`, so they generate the short address. Not changed.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST. Not run in a browser.

## Staff and manager pages sit under the location address (2026-12-24)

- **Changed:** every staff and manager page now uses `/{slug}/{locationSlug}/Staff/<Page>/...`, for example `/spice-route/south/Staff/Reservations/bookings`. The `@page` directives changed in `Pages/Staff/Reservations.cshtml`, `Orders.cshtml`, `Details.cshtml`, `Menu.cshtml`, `Tables.cshtml`, `BookingSettings.cshtml` and `BookingSettingsEdit.cshtml`. They are absolute now, so the folder no longer puts `/Staff/<Page>` first.
- **Unchanged:** the dashboard stays at `/{slug}/{locationSlug}`. Sidebar and dashboard links use `asp-page` with the same `slug` and `locationSlug` values, so they follow the new addresses. `IsActive` in `_SidebarNav.cshtml` matches on the page path, which did not change.
- **Open:** old `/Staff/<Page>/{slug}/{locationSlug}/...` addresses no longer exist. Bookmarks to them will 404. `api.md` is updated.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made. Not run in a browser.

## Edit booking settings is a page; staff dashboard shows bookings per day (2026-12-24)

- **Changed:** the Edit booking settings popup is now a page, `Pages/Staff/BookingSettingsEdit.cshtml` and `.cshtml.cs`, at `/{slug}/{locationSlug}/manage/settings/edit`. Its heading reads "Edit booking settings at {location}". The Edit settings button on `Pages/Staff/BookingSettings.cshtml` is a link to it. The modal is removed, and so is the `Settings` save handler from `BookingSettings.cshtml.cs`, which now only loads the read-only summary.
- **Changed:** saving on the edit page (`OnPostSettingsAsync` in `BookingSettingsEdit.cshtml.cs`) returns to `/manage/settings` with the "Booking settings saved." toast. A rule that fails (`DomainException`) shows a toast and the form reloads, as before. The location check (`RequireAssignedLocation`) is unchanged.
- **Added:** the staff and manager dashboard (`Pages/Dashboard.cshtml`, `.cshtml.cs`) has a "Bookings per day" line chart for the last 7 days at the location, drawn with the same amCharts script as the admin Revenue overview (`js/admin-charts.js`). It sits above the Orders trend chart. Cancelled and unpaid (pending payment) bookings are not counted.
- **Added:** `IStaffWorkService.GetBookingStartTimesAsync` and `StaffWorkService` implementation: start times of the location's bookings in a date range, read with a projection of `StartsAt` only.
- **Changed:** `wwwroot/css/staff-v2.css` gets `.st-dash-main`, which stacks the two dashboard charts in the main column.
- **Open:** the "Orders trend" chart is unchanged. The staff dashboard's Orders trend chart already used amCharts, because the ops shell loads it. If the bookings chart looks wrong in a browser, check the console for `[admin-charts]` warnings. The Edit page has no "Cancel" button, only the back link. The docs/api.md route for booking settings was out of date (it said `/Staff/BookingSettings/...`) and is now corrected.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST (21:36 IST), so no build was made. Not run in a browser. `booking-settings.js` passes `node --check`.

## Admin Users page with server-side DataTables (2026-12-30)

- **Changed:** new page `DineBook.Web/Pages/Admin/Users.cshtml` and `Users.cshtml.cs` at `/Admin/Users`. It lists every staff, manager and admin login (customers are excluded), using the same DataTables setup as the other pages: `serverSide`, POST to `?handler=IndexData`, and the anti-forgery header.
- **Changed:** `IndexData` builds the query on `ApplicationDbContext` and returns `DataTablesJsonResult`. Search covers first name, last name, email and role. Sorting and paging come from the shared DataTables helpers.
- **Columns:** the sample's set: Name, Contact, Designation (with department), Active Projects, Role, Status, Actions. Department is the restaurant name ("Platform" when there is none) and Designation comes from the role: real data. Active Projects and the lockout flag are fixed placeholders (0 and not locked) because the domain has no such data; Project Manager and Sales Manager are placeholders too.
- **Open:** the Details and Edit buttons link to `/Admin/Users/Details/{id}` and `/Admin/Users/Edit/{id}`, which do not exist yet, so they show "not found" until those pages are built. Unlock appears only when `isLockedOut` is true, which the placeholder never sets.
- **Built:** No. The .NET SDK is not installed here. Not run in a browser.

## Ajax calls follow one pattern across pages (2026-12-30)

- **Changed:** on pages that use `_ApplicationLayout`, DataTables and other Ajax calls use fixed URLs (for example `/Staff/Tables/Index?handler=IndexData`) instead of `@Url.Page(...)`.
- **Changed:** the anti-forgery token for Ajax is read from `<meta name="request-verification-token">` (rendered once by the layout), instead of `@Html.AntiForgeryToken()` inside scripts.
- **Changed:** `Pages/Admin/Restaurants/Index.cshtml` no longer builds its Details and Edit links with Razor. The script builds them from fixed paths and the row id.
- **Open:** 36 pages still use `Url.Page` for navigation links and data attributes, and popup pages (`Layout = null`) still render the token in script. Those pages still need the same change.
- **Built:** No. The .NET SDK is not installed here. Not run in a browser.

## Staff dashboard at /{restaurant}/{location}; booking settings page; Add dish category dropdown (2026-12-24)

- **Changed:** the staff and manager dashboard address is `/{slug}/{locationSlug}` (`Infrastructure/DashboardAddress.cs`, `Pages/Dashboard.cshtml`). The old `/dashboard` address still works (route added in `Startup.cs`). The public location page moved to `/{slug}/{locationSlug}/info` (`Pages/Restaurants/Location.cshtml`).
- **Changed:** booking settings have their own page `Pages/Staff/BookingSettings.cshtml` and `.cshtml.cs`, with the Save handler moved there. The page shows a read-only summary, and Edit settings opens the form in a modal. The sidebar has a Booking settings link under Tables. `Pages/Staff/Tables.cshtml` no longer shows booking settings.
- **Changed:** Tables edit popup saves the label and seats only, through `RestaurantAdminService.UpdateTableAsync` (one save). Private dining has its own action.
- **Changed:** Add dish (`Pages/Staff/Menu.cshtml`): Category is a required dropdown of the location's active categories, handled by `AddMenuItemToCategoryAsync`. Description is a text area in the Add and Edit popups. The Admin Menu page still uses the free-text category.
- **Changed:** `booking-settings.js` registers its click handler once, so Add deposit rule and Add table size add one row per click.
- **Changed:** Font Awesome icons on the Add and Edit buttons of the manager and staff pages.
- **Changed:** `docs/agents.md` now requires a changelog entry and an `api.md` update for every change.
- **Open:** the running app returned 404 for `/spice-route/south` after a restart. The routes in this code match that address, so a 404 means the app that started is an older build. Rebuild (not just the Web project) and restart the app. Staff and manager dashboard links depend on `Pages/Staff/Dashboard.cshtml.cs` and `Pages/Manager/Dashboard.cshtml.cs`, which are not in this copy; check they exist.
- **Built:** No. The .NET SDK is not installed here. Not run in a browser.

## Booking settings: empty states and a sticky save bar (2026-12-24)

- **Changed:** manager booking settings (`Pages/Staff/Tables.cshtml`): an empty deposit-rules or table-sizes list says what that means, in its own row. Adding a row removes it. Save is in a bar at the bottom of the section (`.mgr-savebar` in `wwwroot/css/mgr-v2.css`), and it stays in view while scrolling. The bar notes that changes apply to new bookings.
- **Changed:** `wwwroot/js/booking-settings.js` skips the empty-state row when it writes the rows back on submit.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made. Not run in a browser. `booking-settings.js` passes `node --check`.

## Calmer type for every shell; booking settings as editable rows (2026-12-24)

- **Changed:** `wwwroot/css/type-calm.css` is loaded last, inside `#page-styles` in `Pages/Shared/_Layout.cshtml`. It cuts the wide letter-spacing, sets sidebar items and table headers to sentence case, and lightens headings and buttons. Applies to customer, manager, staff and admin.
- **Changed:** manager booking settings (`Pages/Staff/Tables.cshtml`): deposit rules and standard table sizes are editable rows with Add and Remove. `wwwroot/js/booking-settings.js` writes the rows into the same hidden `depositRules` and `sizes` fields on submit, so the server handler is unchanged.
- **Open:** the admin and customer pages still use their own tracked labels in places. The type-calm rules only override what is listed.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made. Not run in a browser. `booking-settings.js` passes `node --check`.

## Manager Tables and Menu: toggles replace the take-out and mark buttons (2026-12-24)

- **Changed:** Manager Tables: the Status badge and the "Take out of service" button are one switch, "In service" / "Out of service". Turning it posts to the existing Availability handler (`Pages/Staff/Tables.cshtml`).
- **Changed:** Manager Menu, Dishes and Categories views: the Available badge and the "Mark unavailable" button are one switch, "Available" / "Unavailable" (`Pages/Staff/Menu.cshtml`). It posts to the existing Availability handler.
- **Changed:** both pages load `js/auto-submit.js`, so a switch submits when it changes. The switch is coloured with the brand colour (`.mgr-toggle` in `wwwroot/css/mgr-v2.css`).
- **Open:** the Sizes, Choices and Ordering times sections, and the booking settings form, are still not data tables with popups.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made. Not run in a browser.

## Plus Jakarta Sans for every shell; dashboard role pill restyled (2026-12-24)

- **Changed:** the site font is now Plus Jakarta Sans, for the customer, manager, staff and admin shells. The change is in the `--font` variable and the `@font-face` in `wwwroot/css/site.css`. The file is self-hosted from `wwwroot/fonts/plus-jakarta-sans-latin-wght-normal.woff2` and `...latin-ext...woff2`, with its OFL licence in `PlusJakartaSans-LICENSE.txt`. The preload in `Pages/Shared/_Layout.cshtml` points to it.
- **Changed:** the role pill on the dashboard (`.st-dash-role` in `wwwroot/css/staff-v2.css`) has a dot, a border, and a softer tint for manager and staff.
- **Open:** the Inter files (`inter-latin*.woff2`) are unused and still in `wwwroot/fonts`. Delete them only after confirmation. Not run in a browser.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made.

## Manager Tables and Menu: table view with Add and Edit popups (2026-12-24)

- **Changed:** Manager Tables (`Pages/Staff/Tables.cshtml`) is a table with Label, Seats, Type, Status and Actions. Add table opens a popup. Edit opens a popup for label, seats and private room. Take out of service and Remove stay as row actions.
- **Added:** `OnPostEditAsync` in `Pages/Staff/Tables.cshtml.cs`. It applies rename, seat and private-room changes through the existing admin service calls, and checks seats are 1 to 40 as the admin page does.
- **Changed:** Manager Menu (`Pages/Staff/Menu.cshtml`), Dishes and Categories views: a table with Dish, Category, Price, Status and Actions. Add dish opens a popup, and Edit opens a popup for name, price, description and photo URL. Mark available or unavailable stays as a row action. The Sizes, Choices and Ordering times views keep their existing layout.
- **Open:** the Remove, Take out of service and Mark available forms still submit straight away, with no popup. The Category of an existing dish cannot be changed here, as before. Not run in a browser.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made.

## Staff and manager sidebar links open their pages again (2026-12-24)

- **Fixed:** clicking Bookings, Orders, Details, Tables, Menu or the DineBook brand in the staff and manager sidebar did nothing and stayed on Dashboard. Those pages are routed as `/{slug}/{locationSlug}/...`, and the sidebar links did not pass those two route values, so the link had no address (`Pages/Shared/_SidebarNav.cshtml`). The links now take `slug` and `locationSlug` from the current route. The Admin sidebar is unchanged, because its pages have no such route values.
- **Open:** the fix is from reading the code. It has not been run in a browser; check each link after a deploy.
- **Built:** No. The .NET SDK is not installed here, and it is after 19:00 IST, so no build was made.

## Staff and manager sidebar: pinned logout, hidden scrollbar (2026-12-24)

- **Changed:** the Logout item for staff and managers is now in a footer at the bottom of the sidebar (`Pages/Shared/_SidebarNav.cshtml`, `.sidebar-footer`), outside the scrolling list. The Admin sidebar is unchanged.
- **Changed:** the ops sidebar's list scrolls with its scrollbar hidden (`wwwroot/css/chrome.css`), so opening Menu no longer shows a scrollbar.
- **Open:** the font for the staff and manager shells is still Inter, as on every shell. The font to use has not been chosen.
- **Built:** No. The .NET SDK is not installed here, and nothing was run in a browser, so this is unverified.

## Signed-in staff no longer hit a 500 on sign-in pages (2026-12-24)

- **Fixed:** a signed-in staff member or manager who opened `/admin/login` or the booking page got `InvalidOperationException: No page named '/Dashboard' matches the supplied values`. `AppPageModel.RedirectAfterSignIn` built the `/Dashboard` address with a missing `locationSlug`. It now returns null when either part is missing, so the caller shows its own page.
- **Changed:** `Pages/Admin/Login.cshtml.cs` now takes `IStaffLocationService`. A signed-in staff member or manager goes to their own dashboard address (`DashboardAddress.For`), and a safe `ReturnUrl` still wins.
- **Open:** after a staff or manager signs in through `/admin/login` (POST), the sign-in form is shown again instead of the dashboard. Staff should sign in at their restaurant's address, which already redirects correctly.
- **Built:** No. The .NET SDK is not installed here, so this is unverified.

## Sidebar toggle for staff and managers (2026-12-24)

- **Changed:** the hide and show sidebar control, which only Admin had, now works for managers and staff too. The collapse button is rendered for every role (`Pages/Shared/_SidebarNav.cshtml`), and the show button for the ops shell (`Pages/Shared/_Layout.cshtml`). `wwwroot/js/sidebar-toggle.js` runs on the ops shell as well as the admin shell. Collapsed view keeps icons only; expanded view shows labels, as on Admin.
- **Changed (CSS):** the collapse rules in `wwwroot/css/chrome.css` and `wwwroot/css/admin-theme.css` now match `body.ops-shell` as well as `body.admin-shell`, using `:is()`. Admin styling is unchanged.
- **Open:** the sidebar links on staff and manager pages still send the user to the Dashboard. The cause was not found by reading the code (the links, routes, layout, navigation script and sign-in redirects all looked correct). It needs reproducing in the browser (the link URL shown on hover, and the request in the network tab).
- **Built:** No. The .NET SDK is not installed here, and the browser was not run, so this is unverified.

## Manager page models use constructor injection (2026-12-24)

- **Changed:** `Pages/Staff/ManagerPageModel.cs` no longer takes or declares services. Its shared helpers `LoadWorkspaceAsync` and `RunAsync` take `IStaffLocationService` as an argument. `MenuModel` and `TablesModel` inject `IStaffLocationService` and `IRestaurantAdminService` directly, as `Admin/Login` does, and pass their own fields to the helpers. Their behaviour is unchanged.
- **Checked across the portal:** no other page model passes services through a base constructor. The other page models already inject through their own constructors, and the `GetRequiredService` calls left are in background services and startup code.
- **Built:** No. The .NET SDK is not installed here, so this is unverified.
- **Open:** the hidden `reservationId` input in `Pages/Staff/Reservations.cshtml` has not been changed. The approach is still to be decided.

## Dead code removed (2026-12-24)

- **Deleted (confirmed by the developer, 2026-12-24):** `DineBook.Web/Models/LocationSwitchDto.cs`, `DineBook.Web/Pages/Staff/Dashboard.cshtml.cs`, `DineBook.Web/Pages/Staff/Index.cshtml` and `DineBook.Web/Pages/Staff/Index.cshtml.cs`. Nothing referenced them. The `/Staff` and `/Staff/Dashboard` addresses no longer have a page; `/Staff` is covered by the folder authorization rule in `Startup.cs`.
- **Built:** No. The .NET SDK is not installed here, so the removal is unverified. Check with a build before shipping.
- **Open:** the older entries above that say these files are "kept" are out of date.

## Critical bug audit and hold expiry job (2026-12-24)

- **Built:** No. The .NET SDK is not installed here (`dotnet` not found), and it is now before the 19:00 IST cut-off, so a build is still owed. **Tested:** No. Verified by reading the code only.
- **Audit (Restaurant Reservation System checklist, the 10 "Recommended priority tests"):** already handled in code, not yet tested:
  - two customers book the last table: restaurant lock, then table picked inside it (`ReservationService.CreateAsync`)
  - payment succeeds, browser closed: webhook marks paid; `PaymentReconcileService` reconciles
  - same webhook twice: conditional claim in `MarkPaidAsync`; a repeat only re-confirms the booking
  - payment after the hold expires: `DecideDepositAsync` refunds when the table was given away
  - double-click on Book: `ClientRequestId` returns the booking already made, under the restaurant lock
  - advance deducted twice: advance is recalculated from the held deposit and applied once per order (`BuildBill`, `AllocateAdvance`)
  - database fails after payment: webhook is rejected with an error, so Cashfree sends it again
  - another customer's booking: lookups are limited to the signed-in customer's own bookings
- **Gap fixed (bugs 26 and 62):** a pending booking whose deposit window closed was never released. Added `IReservationService.ReleaseExpiredDepositHoldsAsync` (implemented in `ReservationService`, with a private `ReleaseOneExpiredHoldAsync`): it takes the restaurant lock, checks the booking is still `PendingPayment` and its window closed, then calls `ReleaseUnpaid()`. Added `DineBook.Web/Infrastructure/ReservationHoldExpiryService.cs` (runs every minute) and registered it in `Startup.cs`. A deposit paid after release is refunded by `DecideDepositAsync`.
- **Open (needs a business decision):** bug 35, excess advance (food bill lower than the advance). The leftover is calculated; no policy says whether it is refunded, kept as credit or forfeited.
- **Open (not verified):** bug 36, refund amount on cancel after paying the advance. The cancel rules exist; the refund amount is not checked against the cancellation policy.
- **Customer-facing note:** a customer whose window closes while the Cashfree page is open will still be able to pay; the payment is refunded. The booking page should say so. Not changed.
- **Schema:** none.

## Dashboard layout for staff and managers (2026-12-24)

- **Built:** No. The .NET SDK is not installed in this environment (`dotnet` not found), so `dotnet build` could not run. Time was 08:58 IST, before the 19:00 cut-off, so a build is still owed. Tested: No. Verified by reading the Razor and CSS only.
- **Changed:** `DineBook.Web/Pages/Dashboard.cshtml`: the header shows a role badge (Manager or Staff) and today's date. The four figures stay the same. A two-column layout puts the orders chart beside a Shortcuts panel and the location card. Shortcuts are grouped: Bookings, Orders and Restaurant details for everyone; Tables and Menu for managers only. Each shortcut has a one-line description.
- **Changed:** `DineBook.Web/wwwroot/css/staff-v2.css`: new `st-dash-*` rules (role badge, grid, shortcut list). Collapses to one column at 1100px and below; reduced-motion respected.
- **Not changed:** the page model and the data it loads. No new queries.
- **Open:** the greeting and date use the server clock, not the restaurant's time zone. Checked on desktop and mobile widths: not yet.
- **Schema:** none.

## Staff and managers: one address per location, one folder (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only. Pages and routes below are not yet checked in a browser.
- **Changed (addresses):** staff and managers work at `https://localhost:7080/{restaurant}/{location}`. That is the dashboard. Other pages sit under it: `/{restaurant}/{location}/bookings`, `/orders`, `/details`, `/manage/tables` and `/manage/menu` (the menu is `manage/menu` because `/{restaurant}/{location}/menu` is the customer menu). The old `/{restaurant}/{location}/dashboard` address still works.
- **Changed (customers):** the public location page moved to `/{restaurant}/{location}/info`. Customers who open `/{restaurant}/{location}` are sent there. Links that were generated from the page name update on their own, but any address typed or bookmarked as `/{restaurant}/{location}` now lands on the sign-in or the info page.
- **Changed (sign-in):** staff and managers land on `/{restaurant}/{location}` after sign-in (`AppPageModel.RedirectAfterSignIn` uses the dashboard page, which now has that address).
- **Changed (roles):** the `Pages/Manager` folder is deleted. Its menu, tables and the shared base class moved to `Pages/Staff`. Managers and staff now use the same bookings and orders pages. Only managers see the party confirm and decline buttons (checked again in the handler, not just the page). The menu and tables pages are gated by the `Manager` role on their base class. The `ManagerOnly` policy is removed.
- **Changed (location):** staff and managers see only their assigned location. The location switcher is removed: the `Switch` handler and form in `Pages/Staff/Index` and `Pages/Staff/Dashboard`, and the location cookie reads on the staff pages. The menu and tables pages no longer show a location list. `LocationSwitchDto` is no longer used (file kept; see open items).
- **Changed (old addresses):** `/Staff` (the old location page) now redirects to the dashboard. `/Staff/Dashboard` and `/Manager/Dashboard` have no page. `/Manager/Reservations`, `/Manager/Orders`, `/Manager/Menu`, `/Manager/Tables` and `/Manager/Locations` no longer exist (`Locations` never had a page).
- **Changed (docs):** `docs/api.md`, `docs/security.md`, `docs/testing.md`, `docs/projectstructure.md`, `docs/codingrules.md` use the new addresses.
- **Open:** `Pages/Staff/Dashboard.cshtml.cs` and `Pages/Staff/Index.cshtml` are not used by any route now (kept). `Models/LocationSwitchDto.cs` is unused (kept until confirmed). `docs/testing.md` still names the old "Manager > Locations" menu item in one row. Hard-coded links in views were not all checked; see the test list.
- **Schema:** none.

## Build fixes for the dashboard change (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause (build errors reported):** a second `@page` line in `Pages/Dashboard.cshtml` (Razor allows one); `DashboardPath` referenced through `DashboardModel`, which exists in three namespaces, so the compiler found the wrong one; the authorization used a literal role string instead of the `nameof` form.
- **Changed:** new `DineBook.Web/Infrastructure/DashboardAddress.cs` (`DashboardAddress.For(workspace)` builds the address with escaped slugs). `Pages/Dashboard.cshtml`: one `@page`. `Pages/Dashboard.cshtml.cs`: `[Authorize(Roles = nameof(UserRole.Staff) + "," + nameof(UserRole.Manager))]`, and uses `DashboardAddress.For`.
- **Changed:** new `Pages/NotAssigned.cshtml` and `.cshtml.cs`: the page for a staff member or manager with no restaurant or no web address. `Pages/Staff/Dashboard.cshtml.cs` and `Pages/Manager/Dashboard.cshtml.cs` redirect there.
- **Not changed:** the message "types can be made internal" is an analyzer suggestion (CA1515), not an error; the public page models stay public, because Razor needs them. Unused `using` lines were not removed, because the warning did not name the file or line. Send the file and line numbers and they will be removed.
- **Schema:** none.

## Fix: "No page named '/Dashboard' matches the supplied values" (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the redirects used `RedirectToPage("/Dashboard", new { slug, locationSlug })`. When a slug was null or blank, no route matched, and the framework threw the error. Not reproduced at runtime.
- **Changed:** `Pages/Dashboard.cshtml`: a second `@page` with no route values, so `/Dashboard` is a valid page name. `Pages/Dashboard.cshtml.cs`: the address is built by `DashboardPath` (slugs escaped) and redirected with `LocalRedirect`; a location with a blank slug shows a toast and the page, without redirecting.
- **Changed:** `Pages/Staff/Dashboard.cshtml.cs` and `Pages/Manager/Dashboard.cshtml.cs`: use `DashboardPath`; with no assignment or a blank slug they go to `/Dashboard`, which shows the matching message (no loop).
- **Open:** if the error still appears, the page name and the `DineBook.Web.Pages.Dashboard` route in the error message are needed, and whether a location has an empty slug in the database.
- **Schema:** none.

## Docs updated for the dashboard change; unused dashboard views deleted (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Docs only; no code changed in this entry.
- **Docs changed:** `api.md` (page list, the Staff and Manager rows, the POST handler note for Switch); `testing.md` (sign-in redirect row 5, and new manual tests D1 to D7 for the dashboard); `projectstructure.md` (the new page and the two redirect files); `security.md` (the address check on the dashboard).
- **Deleted (confirmed by the developer, 2026-12-23):** `DineBook.Web/Pages/Staff/Dashboard.cshtml` (154 lines) and `DineBook.Web/Pages/Manager/Dashboard.cshtml` (67 lines). They were unused: both old addresses redirect to `/{slug}/{locationSlug}/dashboard`. The two `.cshtml.cs` files stay (they hold the redirect and the staff location switch, which other pages read).
- **Schema:** none.

## One dashboard for staff and managers at /{restaurant}/{location}/dashboard (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** new `DineBook.Web/Pages/Dashboard.cshtml` and `.cshtml.cs`: one page for Staff and Manager at `/{slug}/{locationSlug}/dashboard`. Managers also see the dish count, the Tables and Menu links. Staff see Restaurant details. Each account works at one location (`StaffLocationService`), so the figures are for that location.
- **Changed:** the URL is checked against the signed-in account's own restaurant and location. A different slug redirects to the right address; no other restaurant's data is loaded.
- **Changed:** `Pages/Staff/Dashboard.cshtml.cs` and `Pages/Manager/Dashboard.cshtml.cs`: `OnGetAsync` now redirects to the new page. Their views are no longer shown. The staff location switch (`OnPostSwitchAsync`) and `LocationCookie` are kept, because other pages read the cookie.
- **Unchanged:** sign-in still goes to `/Staff/Dashboard`, which redirects, so the sign-in pages are not edited. The sidebar links are unchanged and go through that redirect.
- **Behaviour change:** the manager dashboard now counts bookings, orders and tables for the manager's own location. Before, it counted across the restaurant's locations (for a single-location account the result is the same).
- **Not done:** the layout width (see the entry above). Old views `Pages/Staff/Dashboard.cshtml` and `Pages/Manager/Dashboard.cshtml` are still in the project but unused; delete them once the new page is checked.
- **Schema:** none.

## Manager and staff: workspace fills the window (2026-12-23) - NOT FIXED

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. **Not fixed:** a browser check (Manager dashboard, 1900px window, 2026-12-23 19:59 IST) showed the content still ends at about x=1485, leaving empty space on the right. The rules below did not change that; the element that sets the width is not yet identified.
- **Cause:** `site.css` caps `body.ops-shell .workspace-main` at `width: min(100%, 1200px)` (admin shares this cap). The top bar and content stop at the same edge.
- **Changed:** `DineBook.Web/wwwroot/css/chrome.css` (end of file): ops `.app-layout`, `.app-content` and `.workspace-main` take the full width, with no max-width.
- **Open:** the 1200px cap also applies to admin; it is unchanged. The thin gap at the left edge of the sidebar in the screenshot is not explained by the code read and is not changed. Needs a browser check.
- **Schema:** none.

## Manager and staff shell: remove the framed box and extra space (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only; not checked in a browser.
- **Cause:** `site.css` pads the whole `body` for the operations shell (`body.ops-shell`, padding around the top and sides). That padding framed the app in a box with empty space on the right and bottom, and pushed the sidebar in from the edges. The ops sidebar had no padding rule of its own, because the admin one only covers the admin shell.
- **Changed:** `DineBook.Web/wwwroot/css/chrome.css`: `body.ops-shell` has no padding; the ops sidebar panel gets the padding the admin sidebar has.
- **Open:** page-level spacing inside the workspace (card and section gaps) is not changed. Need a browser check at full width.
- **Schema:** none.

## Manager and staff sidebar: orange, as in admin (2026-12-23)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only; not checked in a browser.
- **Cause:** `site.css` paints every `.app-sidebar .sidebar-panel` black (`#292521`). Only the admin shell cleared it (`admin-theme.css`), so the manager and staff sidebar showed black although its orange gradient was set in `chrome.css`.
- **Changed:** `DineBook.Web/wwwroot/css/chrome.css`: `body.ops-shell .sidebar-panel` is transparent, and the ops sidebar uses admin's gradient (`#bd5a3c` to `#8c3d28`).
- **Open:** the wide-screen layout of the manager Menu page and the Orders trend chart axis labels (overlapping dates, fractional ticks) are not changed. Need a browser check.
- **Schema:** none.

## Staff and manager sign-out: labelled Logout in the navigation (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the admin sidebar has a labelled Logout item in its navigation. Staff and managers had only a small icon in the user card at the bottom of the sidebar, which can sit below the visible area, so sign-out was hard to find and looked broken. Code reading found the sign-out page and the sign-out itself correct for staff and managers. Not reproduced at runtime.
- **Changed:** `DineBook.Web/Pages/Shared/_SidebarNav.cshtml`: the Staff and Manager navigation each gain an Account group with a Logout item. It posts to the same `/Logout` page and uses the same confirm dialog as admin. The icon in the user card stays.
- **Changed:** `DineBook.Web/wwwroot/css/chrome.css`: the operations shell gets the same `side-logout` layout as the admin shell (`admin-theme.css`).
- **Open:** if sign-out still fails after this, the page it stops on and any message or trace ID shown are needed.
- **Schema:** none.

## Manager changes limited to the assigned location (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** a manager's workspace is one assigned location, but the Menu and Tables handlers checked only the restaurant. A manager could change the menu, tables or booking settings of another location in the same restaurant.
- **Changed:** `DineBook.Web/Pages/Manager/ManagerPageModel.cs`: new `RequireAssignedLocation` and `RequireTableAtAssignedLocation`, run inside `RunAsync`, so a refusal shows as a toast.
- **Changed:** `DineBook.Web/Pages/Manager/Menu.cshtml.cs`: Add, Update and Availability require the posted location to be the assigned one. Update and Availability also confirm the dish is on that location's menu.
- **Changed:** `DineBook.Web/Pages/Manager/Tables.cshtml.cs`: Add and booking Settings require the assigned location. Rename, Seats, Private and Remove require the table to be at the assigned location.
- **Not changed:** the restaurant ownership checks in `RestaurantAdminService`, and staff pages.
- **Open:** the Orders trend chart on the staff and manager dashboards shows fractional ticks (0.5, 1.0) for whole-number counts and overlapping date labels in `wwwroot/js/admin-charts.js`. Not changed: needs a browser check.
- **Schema:** none.

## Admin login: wrong-password message and staff hint (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** `/admin/login` only accepts administrator accounts (no restaurant). A staff or manager who used it got "The email or password is incorrect for an administrator account", although the password was right, so it looked like a login fault. Code reading found no fault in the restaurant login path (`/{slug}/{location}/login`) or in the post-sign-in checks.
- **Changed:** `DineBook.Web/Pages/Admin/Login.cshtml.cs`: the wrong-password toast is now "The email or password is incorrect." It stays the same for an unknown email and a wrong password, so it does not reveal which accounts exist.
- **Changed:** `DineBook.Web/Pages/Admin/Login.cshtml`: a line under the heading says restaurant staff and managers sign in on their restaurant's own login page.
- **Not changed:** who can sign in on the admin page (still administrators only), and the restaurant login.
- **Open:** a real staff or manager sign-in failure at their restaurant's login page is not reproduced. If it still fails there, the address used and the message shown are needed.
- **Schema:** none.

## Restaurant details page: tab bar and mobile hero (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only. The CSS braces were checked by count; no browser check was run.
- **Changed:** `DineBook.Web/wwwroot/css/restaurant-details.css` only. The tab bar on Admin > Restaurants > Details (Details, Locations, Tables, Customers, Staff, Menu) stays on one line and scrolls sideways on narrow screens instead of wrapping. Below 576px the hero is shorter and its title smaller.
- **Scope:** the other five tab pages load `admin-forms.css`, not this file, so they are unchanged. The tab bar markup (`_RestaurantTabs.cshtml`) is unchanged.
- **Not changed:** the login pages (`Admin/Login`, location login) were not part of this task.
- **Open:** the same nowrap tab bar could be applied to the other tab pages by moving these rules to a shared stylesheet. Not done.
- **Schema:** none.

## Staff edit and add show changes at once (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Cause:** the admin shell boosts forms with HTMX and swaps only `#main`. After a save the page could keep the old name and role until a full reload (F5), although the change was saved.
- **Changed:** `Pages/Admin/Restaurants/Staff.cshtml`: the Edit and Add staff forms have `hx-boost="false"`, so a save loads the page in full. This follows the Logout form.
- **Open:** not reproduced in a running app. If the role still looks stale after this, check the browser console and the toast message.
- **Schema:** none.

## Add staff on the restaurant Staff tab (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Restaurants/Staff.cshtml`: "Add staff" button and popup (first name, last name, email, temporary password of 12+ characters, role Staff or Manager, location). Locations listed are the active ones of this restaurant.
- **Changed:** `Pages/Admin/Restaurants/Staff.cshtml.cs`: new `OnPostCreateAsync` calls the existing `IRegistrationService.CreateStaffUserAsync` with this restaurant's id. Admin is not offered here. Domain errors (for example a duplicate email) show inside the popup, which reopens with the error (`data-open-on-load`). The restaurant loading moved to a shared `LoadAsync`.
- **Schema:** none.
- **Open:** `docs/api.md` and `docs/testing.md` are not updated.

## Details page: two-column layout after Locations removed (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Restaurants/Details.cshtml`: the Cuisines and amenities card moved into the right-hand column, so the grid is no longer half empty since the Locations card was removed. Restaurant and Tax and fees stay in the left column. Mobile stacks as before.
- **Schema:** none.

## Staff edit: name, role and location (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `DineBook.Domain/Entities/ApplicationUserRole.cs`: new `ChangeRole(UserRole)`. Only a Staff or Manager login can change, and only to Staff or Manager.
- **Changed:** `DineBook.Application/Services/Interface/IRestaurantAdminService.cs` and `RestaurantAdminService.cs`: new `UpdateStaffAsync`. It loads the user with their roles, requires the user to belong to the restaurant and to be Staff or Manager, and requires the location to belong to the restaurant. A closed location is refused unless the staff member already works there. Names go through the existing `ApplicationUser.Update`, the role through `ChangeRole`, and the location through `Location.AddStaff`.
- **Changed:** `Pages/Admin/Restaurants/Staff.cshtml` and `.cshtml.cs`: an Edit button per row opens a modal with first name, last name, role and location. The new `OnPostEditAsync` calls `UpdateStaffAsync`. A DomainException is shown as a message. The model now loads every location of the restaurant; a closed one is listed as "(closed)".
- **Not changed:** email and restaurant cannot be edited here. Changing an email needs a check that it is unique for the restaurant and a sign-in change, so it is left out.
- **Schema:** none.
- **Open:** `docs/api.md` and `docs/testing.md` are not updated.

## Pagination on admin tables; button styles (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Customers.cshtml` and `.cshtml.cs`: the list was capped at 100 rows. It now pages with `ToPagedAsync` (20 per page) and the shared `_Pager`. The stray `<div><` in the Total customers card is fixed.
- **Changed:** `Pages/Admin/Reservations.cshtml` and `.cshtml.cs`: same as Customers. The status filter tabs reset to page 1. The "Bookings on this page" figure counts the rows on the current page.
- **Added:** `wwwroot/js/table-pager.js`: pages any `<table data-paginate="N">` in the browser, 10 rows per page, with Previous and Next. An edit row stays with its item. It re-runs after boosted navigation (`htmx:load`). Loaded for the admin shell from `Pages/Shared/_Layout.cshtml`.
- **Changed:** `data-paginate="10"` on the tables of `Pages/Admin/Restaurants/Locations`, `Tables`, `Staff` and the seven tables in `Menu.cshtml`. These lists are small per restaurant, so they page in the browser.
- **Changed:** `wwwroot/css/admin-theme.css`: buttons share one radius and weight, small buttons have one padding, buttons in tables do not wrap, button groups have matching corners, disabled buttons are dimmed, and keyboard focus is visible.
- **Already paged, unchanged:** Restaurant list, restaurant customers, dashboard, orders, payments, reservations on manager and staff pages, users, monitoring, performance.
- **Schema:** none.
- **Open:** `Pages/Admin/Customers.cshtml`'s activate/deactivate form still redirects to page 1. Menu tables page in the browser, so a large menu would load in full. `docs/testing.md` is not updated.

## Location activate/deactivate; Staff tab; Details without locations; Users removed from sidebar (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Restaurants/Locations.cshtml` and `.cshtml.cs`: new Action column with an Activate or Deactivate button per location (power icon, same style as the Customers page). The new `OnPostSetActiveAsync` calls the existing `IRestaurantAdminService.SetLocationActiveAsync`, which checks the location belongs to the restaurant. The service refuses to close the last open location; that `DomainException` is shown by the error filter.
- **Changed:** `Pages/Admin/Restaurants/Details.cshtml`: the Locations card is removed. The page still shows the address from the default location.
- **Changed:** `Pages/Admin/Restaurants/_RestaurantTabs.cshtml`: new Staff tab between Customers and Menu.
- **Added:** `Pages/Admin/Restaurants/Staff.cshtml` and `.cshtml.cs`: read-only list of the restaurant's staff and managers (name, email, phone, role, location, status). Customers and admins are not listed. Queries `ApplicationDbContext` directly, as the Customers page does.
- **Changed:** `Pages/Shared/_SidebarNav.cshtml`: the Users link is removed from the admin sidebar. The `/Admin/Users` page itself is unchanged and still reachable by its address.
- **Not changed:** `DineBook.API`, `DineBook.Tests`. The "improve menu" and breadcrumb items from the request are not done yet (see Open).
- **Schema:** none.
- **Open:** "improve menu" was not specified and is not changed. The breadcrumb text "Admin · Spice Route · DineBook" linking to `/Admin/Restaurants/Details/1` was not added: its placement was unclear. `docs/api.md` (new Staff route) and `docs/testing.md` (manual tests) are not updated.

## Location list pills and Add button; Cashfree removed from restaurant details; customer toggle icons and redirect fix (2026-12-22)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Restaurants/Details.cshtml`: removed the "Payment gateway (Cashfree)" section (sandbox and production app IDs). The page's Locations list still shows Tables counts.
- **Changed:** `Pages/Admin/Restaurants/Locations.cshtml`: removed the Tables column; Open and Closed are `dbk-pill` pills (green and red); the "Add location" button sits above the table; the empty-state text says "above". The Add location modal is unchanged.
- **Changed:** `Pages/Admin/Restaurants/Customers.cshtml` and `.cshtml.cs`: Activate and Deactivate are icon-only buttons (power icon, with title and aria-label). The handler redirected with `RedirectToPage(new { id, Page = PageNumber })`. "Page" is a reserved Razor Pages route value, so the redirect failed with "No page named ''". It now redirects to `Url.Page("/Admin/Restaurants/Customers", new { id })` with `?Page=` in the query string. The form sends the current page as a hidden `Page` field so paging is kept. The belongs-to-restaurant check is unchanged.
- **Changed:** `Pages/Admin/Customers.cshtml`: Activate and Deactivate are icon-only buttons, the same as above. Its handler already redirected with `RedirectToPage()`, so it is unchanged.
- **Changed:** `Helpers/Icons.cs` (shared helper, outside the Admin folder): added `power` and `power-off` icons. No other page outside Admin uses activate/deactivate or the Tables column for locations, so no change was made outside Admin.
- **Changed:** `Pages/Admin/Customers.cshtml.cs` and `.cshtml`: the list now projects into a `CustomerRow` record (Id, names, email, phone, IsActive) in the query, so the password hash and other unused account fields are no longer read from the database. The counts (total and active) are unchanged; inactive is still total minus active. The view reads `IsActive` in place of `Status`.
- **Not found:** no customer list exists outside the Admin folder (`Pages/Customer` is the signed-in customer's own area), so nothing outside Admin was changed for customers.
- **Schema:** none.
- **Open:** `Pages/Admin/Users/Index.cshtml.cs` redirects with `RedirectToPage(new { Search, Page, PageSize })`, which has the same reserved `Page` key. It was not changed because it was not in the request and has not been reproduced. `Pages/Staff/Details.cshtml` shows a location's status as plain text ("Open" / "Closed for staff and new bookings"); it was not changed. `Pages/Admin/Customers.cshtml` has a stray `<div><` line in the summary cards that was left as it is.

## Restaurant customers: status and activate/deactivate; contact colours; icon details link (2026-12-21)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `Pages/Admin/Restaurants/Customers.cshtml` and `.cshtml.cs`: Status pill (green Active, red Inactive), Activate/Deactivate per row, email shown in blue and phone in green with icons. The handler `OnPostSetActiveAsync` checks the account belongs to this restaurant before it calls `IRegistrationService.SetUserActiveAsync`, so the page cannot change another restaurant's customers.
- **Changed:** `Pages/Admin/Restaurants/Index.cshtml`: "View Details →" is now an eye icon button (title and aria-label set).
- **Changed:** `wwwroot/css/admin-theme.css`: style for the icon-only details button.
- **Schema:** none.

## Admin login spacing; customer activate/deactivate and status pills (2026-12-21)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `wwwroot/css/auth.css`: the login form fields are spaced evenly (grid gap) and field error lines sit closer to their field.
- **Changed:** `Pages/Admin/Customers.cshtml`: new Action column with Activate or Deactivate buttons (POST, anti-forgery form per row). Status pills are green for Active and red for Inactive.
- **Changed:** `Pages/Admin/Customers.cshtml.cs`: injects `IRegistrationService`; new `OnPostSetActiveAsync` calls `SetUserActiveAsync`, the same service the Users page uses.
- **Schema:** none.
- **Open:** the Customers page does not guard against deactivating the signed-in account. Customers are not administrators, so this cannot happen from this page.

## Portal icons for add, edit, details and remove; Tables add form above the list (2026-12-21)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** restaurant list "View Details →" is now an eye icon button (with a title and aria-label). Edit, Add and Remove buttons on the admin and manager pages now carry icons from the `Icons` helper. Icons helper gained `edit`, `trash` and `more`.
- **Changed:** Manager Tables: the "Add a table" block sits above the table list. The empty-state text says "above".
- **Not found in this source:** the admin Locations tab in the screenshots (`/Admin/Restaurants/Locations/{id}`, with "+ Add location" below the table). This source has only a read-only location table in `Admin/Restaurants/Details.cshtml`. The running app seems to be built from newer files, so those changes need those files.
- **Schema:** none.

## Payment.SetAmount added to the Domain (2026-12-17)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Verified by code reading only.
- **Changed:** `DineBook.Domain/Entities/Payment.cs`: new `SetAmount(Money amount)`. It rejects a null amount and allows the change only while the payment is Pending. This is the only Domain change in this entry. It was requested because the constructors do not take an amount.
- **Schema:** none.
- **Open:** the Payment constructors still do not take `ReservationId` or `CustomerId`, and no method sets them. The service layer must set them some other way, or the Domain needs the same kind of change.

## Fresh-install schema aligned with the current Domain and EF mapping (2026-12-17)

- **Built:** No (current time is after 19:00 IST, so no build was run). **Tested:** No. Checked by reading the SQL against the Domain entities and the EF configurations.
- **Changed:** `DB-Schema/ddd-domain-migration.sql`.
  - Restaurant: `Cuisine` and `Amenity` (NVARCHAR(255), enum lists) replace `Cuisines` and `Amenities`. The Cashfree columns and their checks are replaced by `SandboxEnvironment`, `SandboxAppId`, `SandboxSecretKeyEncrypted`, `ProductionEnvironment`, `ProductionAppId` and `ProductionSecretKeyEncrypted`.
  - Table: `Location`, `IsDeleted` and `DeletedAt` removed. Label is unique per location (no filter).
  - MenuItem: `RestaurantId`, `Category` and `DeletedAt` removed. `MenuCategoryId` is required.
  - OrderItem: `ItemName`, `CategoryName` and `ImageUrl` removed. The quantity check is now at least 1, because the Domain limit is `MaxQuantityPerItem` (30).
  - Payment: `CustomerId` added (required, FK to ApplicationUser). `ReservationId` required. `CustomerEmail` removed. The target check is removed, since ReservationId is always set.
  - Orders: `Pending` added to the status check (the Domain has it).
  - LocationTableSize: `MinimumFoodOrder` moved before the table constraints. It was after them, which is a syntax error.
  - Header notes and table count (19) updated.
- **Changed:** `docs/database.md` to match the script.
- **Schema:** fresh-install only. An existing database needs an upgrade script, which is not written yet. It must drop or migrate the removed columns and add a NOT NULL `CustomerId`. Check existing rows before adding constraints.
- **Open:** the service layer still uses members the Domain removed (see below). `OutboxMessage` is kept, but no Domain entity or EF configuration maps it.

**Code and documentation discrepancies**
- Services and Web still use removed members: Cashfree properties (`RestaurantAdminService`, `PaymentService`, Restaurant admin pages), `MenuItem.DeletedAt` and `Category`, `Payment.CustomerEmail`, `OrderItem` name fields. About 27 references in Application, Infrastructure and Web.
- `Restaurant.Update` parameter `pandboxSecretKeyEncrypted` is misspelled in the Domain. It compiles, and the Domain was not changed in this task.
- EF `LocationConfiguration` cascades Location from Restaurant. The SQL does not.
- `MenuCategory` keeps `RestaurantId` in SQL, because the Domain has a `Restaurant` navigation. EF maps it through that navigation.
- `docs/database.md` said "11 tables" and listed Cashfree columns on Restaurant, both out of date before this change.

## Admin theme matched to the Super Admin showcase (2026-12-14)

- **Built:** No. **Tested:** No. Dashboard layout previewed with a static page and sample data.
- **Changed:** admin colours, sidebar (stacked brand, new order, Logout link), KPI tiles (Reservations, Orders, Revenue, Customers) and dashboard cards. New hero image `img/restaurant/admin-hero.svg`.
- **Removed:** the three "Latest activity" lists at the bottom of the Admin dashboard.
- **Changed:** `admin-charts.js` disposes the amCharts logo (Admin, Manager and Staff charts). amCharts requires a paid licence for this.
- **Schema:** none.

## Admin and operations classes renamed from `ad-` to `dbk-` (2026-12-14)

- **Built:** No. **Tested:** No. Checked against EasyList: `.ad-panel`, `.ad-list-item`, `.ad-hero`, `.ad-code`, `.ad-table`, `.ad-tabs` and `.ad-title` are hidden by common ad blockers.
- **Changed:** every `ad-` class, keyframe and CSS variable in pages, CSS and scripts is now `dbk-`.
- **Removed:** the `display`, `position` and `width` overrides in `admin-dashboard.css`. This replaces the open item in the chart entry below.
- **Schema:** none.

## Dashboard revenue chart collapsed to zero width (2026-12-14)

- **Built:** No. **Tested:** No. Confirmed in the browser: `section.ad-revenue` had `position: absolute`, width 1.6px, inside a 746px grid column, so the chart drew into a 0px box.
- **Changed:** `admin-dashboard.css` sets `position: static` and `width: auto` on `.ad-overview > .ad-panel`. This is a workaround. The rule that sets `position: absolute` on these panels has not been found yet.
- **Open:** find and remove the rule that sets `position: absolute`, then delete the override.
- **Schema:** none.

## Admin charts and paging across pages (2026-12-14)

- **Built:** No. **Tested:** No. Verified by reading the code. Not yet confirmed in a browser: the chart still did not show in the developer's run after these changes.
- **Fixed:** Admin Payments trend chart summed only the rows on the current page, so later pages showed no graph. It now uses `IPlatformMonitorService.GetDailyRevenueAsync(7)` (all payments, last 7 days). The KPI tiles still count the current page and say so.
- **Fixed:** Admin Orders showed only the first 100 orders with no pager. It now uses `ToPagedAsync` and `_Pager`, filtered by status. The status tiles use database counts for the whole platform.
- **Changed:** `wwwroot/js/admin-charts.js` binds page-wide listeners once (guard flag) and waits up to 5 seconds for amCharts before giving up.
- **Changed:** `_Layout.cshtml` loads amCharts and `admin-charts.js` once for the Admin and operations shells, outside `<main>`. The per-page copies were removed from Admin Dashboard, Reports, Payments and Orders, and from the Manager and Staff dashboards. Admin Payments keeps `admin-refund.js`.
- **Open:** The chart still did not render in the developer's run. Next step: browser console output (`[admin-charts]` messages) and whether the Payments page has paid payments in the last 7 days.
- **Schema:** none.

## Restaurant entity cleanup (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Added:** `Restaurant.Update(...)`, with the same parameters as the constructor. It holds the editable rules: name, hours, owner, contact, tax type, charges, cuisines and amenities, the open flag and the Cashfree keys. A blank secret key keeps the stored one. The URL (Slug) is not changed.
- **Changed:** the constructor sets the slug and calls `Update`, so creating and updating use the same rules.
- **Removed:** `SetFeatures` and `SetTaxType`, which had no callers outside the constructor. Their logic is in `Update`.
- **Not yet:** the Edit page is not a replica of Add, and `UpdateRestaurantAsync` is not added to the service. Other public methods are unchanged, because the admin service still calls them.
- **Schema:** none.

## Reports graph restored (2026-12-13)

- **Built:** No. **Tested:** No.
- **Fixed:** `Admin/Reports` lost its `Scripts` section when the page was rewritten, so Chart.js and `admin-charts.js` did not load and the revenue trend graph was blank. The section is restored.
- **Schema:** none.

## Restaurant entity: one Update method (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Removed from `Restaurant`:** `SetOwnerName`, `UpdateDetails` and `UpdateCharges`. Their checks and assignments are now inside `Restaurant.Update`, which the constructor and the edit page both use.
- **Changed:** `RestaurantAdminService.SetOwnerNameAsync`, `UpdateDetailsAsync` and `UpdateChargesAsync` keep their signatures. They call a private `Reapply` helper, which calls `Restaurant.Update` with the stored values for every other field. Cashfree secrets are passed as null, so they are kept.
- **Schema:** none.

## Restaurant pages renamed Add and Edit (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Renamed files:** `Admin/Restaurants/New.cshtml(.cs)` is now `Add.cshtml(.cs)` (class `AddModel`), and `Manage.cshtml(.cs)` is now `Edit.cshtml(.cs)` (class `EditModel`).
- **Routes:** `/Admin/Restaurants/Add` and `/Admin/Restaurants/Edit/{id}` (were `/New` and `/Manage/{id}`).
- **Links updated:** Admin dashboard, Restaurants list, Details, the Add redirect to Edit, and the Edit page's own location tabs. Buttons read "Add restaurant" and "Edit".
- **Docs updated:** `docs/api.md` and `docs/testing.md` route lists. Older changelog entries keep the old names.
- **Schema:** none.

## Restaurant Add and Edit pages (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Changed:** `Admin/Restaurants/New`: "New" is now "Add" (title, breadcrumb and heading).
- **Changed:** `Admin/Restaurants/Manage`: now "Edit" (title, breadcrumb and heading). It uses the wizard stylesheet and wrapper, the wizard's card style, and a section bar that jumps to Restaurant, Bill charges, Locations, Tables and Menu. Forms and handlers are unchanged.
- **Improved:** Tables are a table with seat-count pills. Menu uses the admin table style with Available and Hidden pills.
- **Schema:** none.

## Charts and dashboard image restored (2026-12-13)

- **Built:** No. **Tested:** No.
- **Fixed:** `wwwroot/lib/chartjs/` was empty in the uploaded project, so every Chart.js graph failed. Restored `chart.umd.min.js` (Chart.js 4.4.7, MIT) and its licence.
- **Fixed:** the dashboard banner used `/img/restaurant/hero.webp`, which does not exist (404). It now uses `wizard-dining.webp`.
- **Schema:** none.

## Order payment concurrency error fixed (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Fixed:** `PaymentService.MarkOrderPaymentPaidAsync` had the same stale-entity problem as the booking deposit path: the claim updated the row in bulk, then `MarkAsPaid()` saved the old entity and threw `DbUpdateConcurrencyException`. It now reloads the payment after the claim and raises the event with `RaisePaidEvent()`. The refund branch (`MarkRefundPending`) runs on the reloaded Paid payment.
- **Schema:** none.

## Reservation detail link fixed (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Fixed:** `Restaurant.LocationSlugFor` matched the reservation's table by object reference, which failed when the table and the locations came from separate queries. The slug came back empty, so `/Reservations/Details` links on `/Customer/Reservations` threw "No page named '/Reservations/Details' matches the supplied values". It now matches `Table.LocationId` to the location's Id.
- **Schema:** none.

## Payment concurrency error fixed (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Fixed:** `PaymentService.TryClaimPaidAsync` marks a payment Paid with a bulk update, which left the tracked entity with the old status and row version. `MarkAsPaid()` then saved the entity, matched no row and threw `DbUpdateConcurrencyException`. The success path now reloads the payment and raises the event with the new `Payment.RaisePaidEvent()`.
- **Schema:** none.

## Booking slots shown again (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code.
- **Fixed:** `ReservationService.GetRestaurantBySlugAsync` did not load each location's tables, so `GetAvailableSlotsAsync` found no table for any time and the booking page showed "No tables free". Added `.Include(r => r.Locations).ThenInclude(l => l.Tables)`.
- **Schema:** none.

## All Super Admin pages matched to the showcase (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code and `node --check` only.
- **Changed:** Restaurants (cards with status tags, KPI strip, search form kept), Reservations, Orders, Customers, Payments (trend chart, recent transactions, refund modal kept), Reports (revenue trend, bookings by status), Settings (side menu, read-only monitoring values), Security (KPIs, risky addresses with Unblock kept, recent events table). Every page uses the shared classes in `admin-theme.css`.
- **Fixed:** `Admin/Monitoring/Index.cshtml` printed a stray `}` after its pager.
- **Not shown (data not in the models):** Orders totals (the query does not load order items), Customers' total orders, Restaurants' per-restaurant photos (a shared placeholder image is used), Reports' top-restaurants list, and Settings fields for application name, time zone and currency (not in configuration).
- **Schema:** none.

## Dashboard matched to the Super Admin showcase (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code and `node --check`.
- **Changed:** `Admin/Dashboard`: welcome banner, four KPI cards, a Revenue overview line chart (last 7 days, paid money per day) beside a Recent activity feed (bookings, orders and payments merged, newest first). The quick-link tiles and the status donut and order bars were removed; the three latest lists stay below.
- **Added:** `IPlatformMonitorService.GetDailyRevenueAsync(days)` and the `DailyRevenue` record. The Dashboard model reads them; the page does not query the database.
- **Changed:** `admin-charts.js` draws `line` charts with a filled area and a short draw animation.
- **Schema:** none.

## Admin charts with Chart.js (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code and `node --check` only.
- **Added:** `wwwroot/lib/chartjs/chart.umd.min.js` (Chart.js 4.4.7, MIT, served locally because the CSP allows scripts from 'self' only) and its `LICENSE.md`.
- **Added:** `wwwroot/js/admin-charts.js`, which draws every `canvas[data-chart]` from a JSON config on the canvas. No inline script.
- **Changed:** `Admin/Dashboard`: the payment donut and the order states bars are Chart.js charts. Legends and counts are unchanged.
- **Changed:** `Admin/Reports`: the last 7 days of money received is a Chart.js bar chart.
- **Changed:** `admin-theme.css` sizes the chart canvases.
- **Added:** chart animation in `admin-charts.js`: the donut sweeps in, bars grow one after another (90 ms apart), with a short hover transition.
- **Schema:** none.

## Build timing rule and .NET SDK (2026-12-13)

- **Built:** No. **Tested:** No. Docs only.
- **Changed:** `docs/agents.md` adds "Build timing": builds use IST; an agent builds when the time is before 19:00 IST and not at or after it. The build bullet now points to that section.
- **Note:** the .NET 11 SDK (conda-forge `dotnet-sdk` 11.0.100) is installed in the agent sandbox. Restore failed because `api.nuget.org` and `globalcdn.nuget.org` are blocked, so no build has run.

## Super Admin visual theme (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** the Super Admin area (`/Admin/*`) follows the Super Admin Panel showcase: terracotta sidebar with white icons and a white pill for the active item, peach page background, white top bar with a search field, rounded cards, white KPI cards with tinted icon chips, light table headers with pill status badges, and underline tabs.
- **Fixed:** the sidebar stayed dark because `site.css` paints `.sidebar-panel` #292521. `admin-theme.css` makes that panel transparent so the terracotta gradient shows.
- **Added:** `wwwroot/css/admin-theme.css`, loaded only when `body.admin-shell` is set (from `_Layout.cshtml`, after `chrome.css`).
- **Added:** a search field in the admin top bar (`_Layout.cshtml`). It is visual only and does not search yet.
- **Not changed:** markup, class names, handlers, routes and the sidebar's menu items. Manager, Staff and customer pages are not affected.
- **Schema:** none.

## New restaurant wizard layout (2026-12-13)

- **Built:** No. **Tested:** No. The markup was previewed in a browser with the real CSS and JavaScript, not through Razor.
- **Changed:** `/Admin/Restaurants/New` has a line stepper, section headers with icons, a three-column step 1, an open switch, a description counter, and a photo with a Restaurant Features panel that lists what is ticked. Tax type is a list (GST, VAT).
- **Fixed:** selectors in `chrome.css` applied sidebar colours and padding to the whole Admin page body (white default text). The Admin sidebar looks as before.
- **Added:** `wwwroot/img/restaurant/wizard-dining.webp`, a `star` icon.
- **Changed:** both phone fields use the country code picker from Registration. Numbers are saved with the code (`+919876543210`), and a wrong digit count is shown under its field.
- **Changed:** `phone-field.js` also sets up pickers after in-app navigation.
- **Removed:** the restaurant and location web address (slug) fields from the wizard. The backend makes both from the names and adds `-2`, `-3` when taken. An admin can no longer choose one here.
- **Schema:** none.

## Payments, infrastructure and email review fixes (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Fixed:** the webhook checks the order currency as well as the amount.
- **Fixed:** a webhook payment that cannot be recorded returns an error, so Cashfree sends it again. It returned success before, so the payment was lost until a status check.
- **Fixed:** deposit refunds that Cashfree leaves pending are asked again by the retry job, through the booking path.
- **Fixed:** a second deposit paid on a booking that already holds one is refunded in full. Before, its money was kept and only one deposit was refunded on cancellation.
- **Changed (policy):** a deposit is refunded minus the cancellation charge even when food was paid from it, since that food is cancelled with the booking. The code comment already said this; the code blocked it.
- **Fixed:** an expired payment attempt for a food order still blocks adding food, because its Cashfree session stays payable. Paying the order again ends the old session.
- **Fixed:** an order whose Cashfree session is only TERMINATION_REQUESTED is not marked failed.
- **Fixed:** menu prices must have at most 2 decimal places, so order totals never need rounding the bill does not show.
- **Fixed:** the payment return page checks the payment belongs to the signed-in account before it reads or ends the payment.
- **Fixed:** the bill shows a deposit net of its refund, and no longer fails when a restaurant has no location.
- **Fixed:** the cart computes tax and total in whole paise, rounded half up, so the total shown matches the charge.
- **Fixed:** staff bookings and orders are no longer dropped for removed tables (soft-delete filter on the Table join).
- **Fixed:** a fresh database starts without production Cashfree keys, using the placeholder as sandbox does.
- **Fixed:** email is off: queued mail stays queued, not marked sent.
- **Fixed:** an email that runs out of attempts is logged as an error.
- **Fixed:** the email length limit is 254 characters, as the database column.
- **Fixed:** `drop-schema.sql` refuses to run outside the DineBook database. It is still destructive and is not run.
- **Not changed (decide or confirm):**
  - Refund webhooks are still ignored. The retry job covers pending refunds.
  - `Orders.IsPaid` still means "any payment paid". Blocking food changes removes the case that needed it.
  - `PaymentPaidEmailHandler` is unregistered dead code. Not deleted, because deletion needs your confirmation.
  - Booking confirmation renders its email when it is queued, so a view error rolls back the booking. Moving the render into the sender needs a design decision.
  - `booking-summary.js` hard-codes the party-size labels (5 and 10).
  - EF delete behaviour (Cascade) differs from SQL (NO ACTION) on five tables. No code deletes those rows.
  - Deposit as a percentage per person by party size: not changed (see the earlier entry).
- **Schema:** none.

## Bug fixes: bookings, accounts, payments, sign-in (2026-12-13)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Fixed:** a party above the online limit (`LargeParty`) waits for the restaurant to confirm it. It was confirmed at once before, so the manager's Confirm and Decline never ran.
- **Fixed:** the overlap look-back uses the maximum booking length (300 minutes), not the current default duration.
- **Fixed:** a repeated booking attempt that matches a cancelled booking is refused with a clear message, not reported as booked.
- **Fixed:** the webhook reads its body in chunks and stops at 64 KB.
- **Fixed:** `manager`, `monitoring`, `payments`, `performance` and `telemetry` are reserved restaurant slugs.
- **Fixed:** editing a table's seats or private-room flag checks the bookings still to come on that table (and the last two days). A change that would strand a party is refused, and the message names the booking.
- **Fixed:** a no-show can be recorded only after the booking's start time.
- **Changed:** seating refuses a table while another party is seated at it, whatever the booking times. The table is freed when that party is completed, or 3 hours after that party's booking ends (`ReservationRules.StaleSeatingGrace`), so a party never completed cannot block its table all day.
- **Fixed:** the change-booking form no longer hard-codes 1 to 10 guests. The location's online limit decides.
- **Fixed:** Admin > Users has Turn on / Turn off. An admin cannot turn off their own account. Each signed-in request re-reads the account, so a turned-off account, or one whose role or restaurant changed, is signed out at once. This adds one query per signed-in request.
- **Fixed:** the payment result page shows the booking code only to the signed-in account that made the booking.
- **Fixed:** an admin refund of a payment already partly refunded is refused. Concurrent refund requests store one refund id.
- **Fixed:** the live email check is limited to 60 requests a minute per address (`emailcheck`).
- **Unchanged:** sign-in lockout stays as it was: 5 failed sign-ins lock an account for 15 minutes from any address. This means one person can lock out another account. Chosen by the developer.
- **Fixed:** signing in to an unknown email does the same hashing work as a real account.
- **Changed:** new password hashes use 600,000 PBKDF2 iterations. The count is stored in each hash, so existing hashes still verify and need no schema change.
- **Open:** deposit as a percentage per person by party size. The current model has a flat amount per guest band, so a per-person percentage needs a new per-person field and a conversion of existing rules. Not changed. Large parties still take no deposit.
- **Not checked by rendering:** the Admin > Users turn on / off button was checked by reading the markup only. The project was not built.
- **Schema:** none.

## My dining: shorter booking cards (2026-12-12)
- The bill summary on each booking is collapsed by default. Its total shows in the header row, and Show/Hide expands the rows.
- Built: No. Tested: No.

## Customer header: My dining link on pages without a restaurant (2026-12-12)
- Signed-in customers on pages with no restaurant (for example My dining) now see a My dining link in the header, and the DineBook logo goes to My dining.
- Built: No. Tested: No.

## Admin and staff layout: sidebar runs full height (2026-12-12)
- The footer for admin, manager and staff pages moved inside the content column, so it no longer sits below the sidebar and the dark sidebar reaches the bottom of the page.
- Customer and anonymous pages keep their footer unchanged.
- Built: No. Tested: No.

## Seeder: both Cashfree key pairs for sample restaurants (2026-12-12)
- Sample restaurants now always get a sandbox and a production app id and secret key, because the four key columns are NOT NULL. Without user-secrets a placeholder is used, as for sandbox.
- Set Cashfree:Production:AppId and Cashfree:Production:SecretKey in user-secrets (and the Sandbox pair) to take real test payments locally.
- Built: No. Tested: No.

## Database: Cashfree key columns NOT NULL (2026-12-12)
- dbo.Restaurant: CashfreeSandboxAppId, CashfreeSandboxSecretKeyEncrypted, CashfreeProductionAppId and CashfreeProductionSecretKeyEncrypted are NOT NULL in ddd-domain-migration.sql (fresh create) and in RestaurantConfiguration (EF IsRequired).
- New upgrade script DB-Schema/restaurant-cashfree-keys-notnull.sql. It stops, changing nothing, if any restaurant has a blank or missing key. It has not been run against any database.
- restaurant-payment-account-notnull.sql is out of date (it names columns that no longer exist); not changed, do not run it.
- Built: No. Tested: No.

## Restaurant create: both Cashfree key pairs required (2026-12-12)
- Creating a restaurant now needs the sandbox and the production app ID and secret key. Editing keeps the saved keys when a field is left blank.
- Service (RestaurantAdminService): a new restaurant with a blank key pair fails with "Enter the {environment} app id and secret key."
- wizard.js: all four Cashfree key fields are required in the browser. node --check passed.
- Built: No. Tested: No.

## Restaurant wizard: Cashfree secret keys in review (2026-12-12)
- Review step now lists the sandbox and production secret keys as "Entered (hidden)" or "Not entered". The secret values are never shown.
- wizard.js passes node --check.
- Built: No. Tested: No.

## Display text in bill, email and pages: wording (2026-12-12)
- Bill PDF and web pages: clearer labels ("Payments received so far", "Paid from booking advance", "Transaction reference", "Not yet received from the payment gateway", "Not yet assigned", empty-state lines).
- Emails: subjects reworded ("Your refund for order ... has been issued", "We have received your payment for order ...").
- Left unchanged on purpose: payment-status strings compared in code, stored values (booking advance label, restaurant feature names), refund reason sent to Cashfree, URLs, SQL, headers, format strings, identifiers.
- Built: No. Tested: No.

## Backend and UI messages: full wording sweep (2026-12-12)
- Removed informal "Sorry, ..." wording from booking, table and private-dining messages (Application, Web and Payments).
- Reworded booking party-type, unknown booking type, customer-details and pending-payment messages.
- Swept the Application, Domain, Infrastructure, Payments, Pdf, Email, Common and Web projects for remaining messages; no "Sorry" wording is left in product code.
- DineBook.Tests and DineBook.API not changed (per instruction). No test references these strings.
- Built: No. Tested: No.

## Staff, manager and customer page text: professional wording (2026-12-12)
- Staff and manager pages: tidied hints and empty-state lines (for example "Choose a date, party size and a time", "Select a location, then add or change its dishes").
- Customer pages: reworded booking and payment text ("Choose a date, party size and a free time", "Changes are no longer available", "Payment breakdown", "We never see or store your card details", "Place order and pay").
- Messages, keys and logic unchanged.
- Built: No. Tested: No.

## Staff and manager pages: figure rows (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** Staff Bookings, Staff Food orders, Manager Bookings and Manager Orders: the status pills above the list are now a row of figure cards (one per status), with "Counts for this page only" under them. Staff Food orders gets a figure row for to serve, served and cancelled. Tables, action buttons, order cards and paging are unchanged.
- **Not changed:** Staff Details (read-only information, no matching screen in the sheet), Manager Tables and Manager Menu (form-based setup pages, no matching screen in the sheet).
- **Manual tests:** sign in as staff and manager; check the figure counts on each page against the list; check the Seat, Complete, Served and Confirm buttons still work.

## Staff and manager dashboards: sheet layout (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Manager Dashboard:** the five figures are now the dashboard's figure cards (open locations, bookings today, orders to serve, tables, dishes). The four Operations and Setup link panels are replaced by one row of quick-action tiles (Bookings, Orders and payments, Tables, Menu). The bookings-by-hour chart is unchanged.
- **Staff Dashboard:** bookings today and orders to serve are figure cards linking to their pages, with a row of quick tiles (Bookings, Orders, Details). The location switch, address and seat plan are unchanged.
- **Not changed:** the Staff and Manager Reservations, Orders, Details, Tables and Menu pages.
- **Manual tests:** sign in as staff and as manager; check the figures against the database, the quick tiles, the hours chart and the location switch.

## Professional wording in admin page text (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** admin page text in `Pages/Admin`: the dashboard greeting, the restaurant wizard and closed-restaurant text, the refund confirmation, the administrator field notes, the monitoring and performance descriptions, and the field labels "Sandbox app ID" and "Production app ID". Button labels, headings and field names are unchanged.
- **Not done yet:** staff, manager and customer page text.
- **Manual tests:** open the admin dashboard, the restaurant creation page, the refund dialog and the performance page; check the new wording reads correctly.

## Professional wording in frontend scripts (2026-12-12)

- **Built:** No. **Tested:** No. `node --check` passed on the changed scripts: `address-select.js`, `booking-summary.js`, `form-validation.js`, `pay-deposit.js`, `wizard.js`.
- **Changed:** user-facing messages in `wwwroot/js`: address loading and error messages (address-select.js), booking and checkout messages (booking-summary.js, pay-deposit.js), a validation message (form-validation.js), and two field labels (wizard.js: "Sandbox app ID", "Production app ID").
- **Not changed:** functional keys such as form field names, header names and technical error text (rum.js "Script error.").
- **Not done:** the page text in the `.cshtml` files beyond the messages already updated (headings, field labels, placeholders, button text). This is a separate pass.
- **Manual tests:** on the booking page, trigger a missing date or time, a failed checkout, and the address lists; check the new wording shows.

## Professional wording in the UI (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** success, warning and error messages (toasts and domain errors), empty-state lines and hints across the admin, staff and manager, and customer pages. Wording only; no logic, routes or amounts changed. Examples: "That payment was not found." is now "The payment could not be found."; "Please try again in a moment." is now "Try again shortly."; "Nothing here yet" is now "No reservations yet".
- **Not changed:** the customer bill and checkout amounts, and any message that is part of a payment or security flow beyond wording.
- **Manual tests:** trigger a few messages (wrong password, a refund, a booking, an empty list) and check the wording reads correctly on a phone width.

## Remove "Remaining balance" and "Amount due" from the web pages (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Customer/Reservations.cshtml`: the "Remaining balance" row is removed from the bill. `Pages/Restaurants/OrderDetails.cshtml`: the "Remaining balance" row is removed, and the pay button reads "Pay now · amount". `Pages/Checkout.cshtml`: the "Amount due" heading reads "Payment".
- **Not changed:** the amounts and payment logic. The same values are still calculated and charged. The PDF bill was changed in an earlier entry.
- **Manual tests:** open a customer's reservation bill and an order's details; check neither shows balance wording, and that the Pay now button still starts a payment with the right amount. Check the checkout page heading.

## Admin Payments: data table with rows-per-page (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Admin/Payments.cshtml`: the payments list is a data table again (date, restaurant, order, customer email, amount, status, refund action). A "Rows per page" picker offers 20, 50 or 100 and uses the existing paging, so the page still loads from the database in pages. The refund dialog is unchanged.
- **Not changed:** search and sorting on this page; these would need server-side changes to the payments query.
- **Manual tests:** open Payments; check the 50 and 100 options show more rows; check pager links keep the chosen size; check the refund dialog still opens.

## Admin Security, Performance, Payments and Users: list layout (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** the tables on Security (risky addresses and recent events), Performance (daily trend, slowest and fastest pages, page rows, API requests, recent page views, recent script errors), Payments and Users are now list panels in the dashboard style. The values, the Unblock button, the refund dialog (data attributes kept), the user search and the Add user dialog are unchanged. Pagers are kept.
- **Moved:** the dashboard card and figure styles (`ad-kpi`, `rs-*`, hero) moved from `admin-dashboard.css` to `chrome.css`, so they load on every page.
- **Not changed:** the Performance page's own figure cards and trend styles (`performance.css`).
- **Manual tests:** open Security, Performance, Payments and Users; check the lists show the same values as before, the Unblock and Refund buttons work, the search and Add user dialog still work, and the pagers move between pages.

## Admin existing pages: new layout (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Restaurants:** the table is now a card grid (initial, name and slug, owner, open or closed and payment badges, locations and hours, Details and Edit buttons), with four summary figures for the page. Search, Add restaurant and the pager are unchanged.
- **Payments:** four summary figures for the page (received, pending, failed, refunded) above the table. The table and refund dialog are unchanged.
- **Users:** three summary figures for the page (on this page, active, inactive) above the search. The table and Add user dialog are unchanged.
- **Changed:** `Pages/Admin/Restaurants/Index.cshtml`, `Pages/Admin/Payments.cshtml`, `Pages/Admin/Users/Index.cshtml`, `wwwroot/css/admin-dashboard.css` (card grid styles).
- **Not changed:** Monitoring (Security) and Performance layouts. The summary figures count only the rows on the current page, not the whole database.
- **Manual tests:** Restaurants on desktop and phone widths; the Edit and Details buttons; Payments refund dialog still opens; Users Add dialog and search still work.

## Admin pages: Reservations, Orders, Customers, Reports, Settings (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Added:** `Pages/Admin/Reservations` (all bookings, status filter, latest 100), `Pages/Admin/Orders` (orders with status filter and to-serve, served and cancelled counts), `Pages/Admin/Customers` (customer accounts, totals, active and inactive), `Pages/Admin/Reports` (money received and paid payments for 30 days, last 7 days chart, bookings by status), `Pages/Admin/Settings` (read-only monitoring settings from configuration).
- **Queries:** each page reads `ApplicationDbContext` directly with `AsNoTracking`. Lists are capped at 100 rows. The Reports page groups by UTC day.
- **Changed:** `Pages/Shared/_SidebarNav.cshtml`: admin sidebar links for the new pages. Users is kept.
- **Not included:** Settings cannot be edited in the page; a refund or a status change is not offered on the new pages. Reports show no growth percentages and no top restaurants.
- **Manual tests:** sign in as admin and open each new page; check the status filters, the counts against the database, the empty states, and the 7-day bars.

## Admin sidebar: icon-only rail when collapsed (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Shared/_SidebarNav.cshtml`: each link label is in a `side-label` span, so it can be hidden. `wwwroot/css/chrome.css`: when the admin sidebar is collapsed it becomes a 76px icon-only rail (labels and user details hidden) instead of disappearing. The "Show sidebar" button still opens it.
- **Not changed:** the admin page layouts (Reservations, Orders, Customers, Reports and Settings are still not built; Restaurants, Payments and other pages keep their current layout).
- **Manual tests:** on a desktop width, collapse the admin sidebar and check that icons stay visible, that the link title shows the page name on hover, and that the expand button works.

## Shared admin and staff/manager page look (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Shared/_Layout.cshtml`: the staff and manager top bar shows the signed-in user, as the admin one does. `wwwroot/css/chrome.css`: the terracotta sidebar and the page look (headings, cards, table headers, buttons and badges) now apply to admin, manager and staff pages through `body.admin-shell` and `body.ops-shell`. The admin pages' markup is unchanged.
- **Not changed:** the admin Reservations, Orders, Customers, Reports and Settings pages do not exist yet and need new pages and queries. The Security page is the existing Monitoring page. Per-page layouts (cards and tables) are not rebuilt to match the reference.
- **Manual tests:** sign in as admin, manager and staff; check Restaurants, Payments, Users, Monitoring and Performance pages for the new colours; check the phone layout.

## Admin top bar: signed-in user and bell (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Shared/_Layout.cshtml`: on admin pages the top bar shows a notification button (no count yet), the signed-in user's initials and name, in place of "DineBook workspace" and "Secure workspace". `wwwroot/css/chrome.css`: styles for the new top-bar block.
- **Not changed:** the other admin pages in the reference (Restaurants, Reservations, Orders, Payments, Customers, Reports, Settings, Security and the collapsed icon sidebar). These need page-by-page work.
- **Manual tests:** sign in as admin; check the name and initials on a narrow phone width (name hidden under 576px).

## Admin dashboard and sidebar redesign (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `Pages/Admin/Dashboard.cshtml`: welcome hero with the restaurant photo, four KPI cards (restaurants and active count, today's bookings, orders to serve, customers and accounts), a quick-action row, the existing payment and order charts, and three lists (recent bookings, latest orders, latest payments). Only figures the platform already tracks are shown. Revenue and growth percentages from the reference design are not included because no data exists for them.
- **Changed:** `wwwroot/css/admin-dashboard.css` (new styles) and `wwwroot/css/chrome.css` (terracotta admin sidebar, scoped to `body.admin-shell`).
- **Not changed:** the top bar, notifications bell, restaurant status list (not in the dashboard model), and the staff and manager sidebars.
- **Manual tests:** sign in as admin; check the four KPI values against the database, the sidebar collapse button, the active link, and the layout at tablet and phone widths.

## Bill PDF: Inter font and restaurant-style totals (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `DineBook.Pdf/BillFonts.cs` sets the bill family to `Inter` (was `Arial`). `DineBook.Pdf/BillDocument.cs`: restaurant name larger, "Total paid" shown as a solid brown band with white figures, and a centred thank-you line.
- **Font files:** the bill needs `Inter-Regular.ttf` and `Inter-Bold.ttf` in `DineBook.Pdf/Fonts`. These were not in the project, so the bill falls back to QuestPDF's default font until they are added. The website already uses Inter through `wwwroot/fonts/*.woff2`.
- **Not changed:** the web bill views still show "Remaining balance" and "Amount due". These need a product decision first, because the values are still used for online payments.
- **Manual tests:** generate a bill and check the font and the centred thank-you line. Check the header and footer on a second page.

## Bill PDF: no balance due, stronger colours (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `DineBook.Pdf/BillDocument.cs` only. The bill no longer shows "Balance due", "Amount due", "Remaining balance" or a "BALANCE DUE" badge. The header shows a "PAID" badge only when the bill is paid in full. The highlight tiles are Total bill, Booking advance, Payments received and Total paid. The bill summary ends with a "Paid" section and "Total paid". Colours: amber accent bar and tints, brown header, green for paid, zebra-free summary box with a light tint.
- **Not changed:** the web bill views (`Customer/Reservations`, `Restaurants/OrderDetails`, `Reservations/Details`, `Checkout`) still show "Remaining balance" and "Amount due". The data model is unchanged.
- **Manual tests:** generate a bill for an unpaid, a part-paid and a fully paid visit; check the PAID badge appears only when paid and no balance wording is printed.

## Target framework .NET 10 to .NET 11 (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** `TargetFramework` is `net11.0` in all 9 projects. `Microsoft.*` package references in `DineBook.Web`, `DineBook.Payments` and `DineBook.Infrastructure` moved from `10.0.x` to `11.0.0`. `QuestPDF` (2024.12.3) and `Microsoft.VisualStudio.Threading.Analyzers` (17.14.15) were not changed. `docs/codingrules.md` and `docs/testing.md` name .NET 11.
- **Manual tests:** build the solution with the .NET 11 SDK; run the site; confirm the Cashfree and RUM tests in `docs/testing.md`.
- **Unverified:** exact 11.0.0 package availability; QuestPDF compatibility with .NET 11.

## Sandbox and production keys side by side (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Changed:** each restaurant saves both sandbox and production keys and chooses which takes payments. Each payment records its environment. A blank secret on Edit keeps the saved one. The Development seeder reads `Cashfree:Sandbox` and `Cashfree:Production` from user-secrets. New restaurant starts on Sandbox again.
- **Schema:** breaking, `ddd-domain-migration.sql` only. Drop and recreate the database; the earlier payment-account upgrade scripts do not apply to it.

## Admin restaurant table, New restaurant crash, sandbox or production (2026-12-12)

- **Built:** No. **Tested:** No. Verified by reading the code only.
- **Fixed:** `Admin/Restaurants/New` threw `ArgumentNullException` on first load: `Cuisines`, `Amenities` and `PaymentMethods` were null. `Settings` was also null and would have failed next. All four now start empty or with defaults.
- **Fixed:** `Admin/Restaurants` listed only open restaurants, so closed ones could not be reached from it.
- **Fixed:** the payment form on `Manage` always showed Sandbox, so saving new keys could switch a live restaurant to testing. It now shows the saved environment and app id.
- **Fixed:** `DiningSeeder` did not set the NOT NULL feature and Cashfree columns, so seeding an empty database would fail. Samples now get features and a sandbox placeholder account that cannot take payments.
- **Changed:**
  - `Admin/Restaurants` is a table with search, sorting, paging, Add restaurant, Details and Edit. It shows each restaurant's payment environment.
  - New read-only page `Admin/Restaurants/Details/{id}`.
  - `New` has no default environment: the admin must choose sandbox or production.
  - `CashfreeCredentials` refuses any other environment value instead of using sandbox.
- **Schema:** none.

## New restaurant wizard: review with Edit links (2026-12-12)

- **Built:** No. **Tested:** No. `wizard.js` passes `node --check`.
- **Change:**
  - The review step lists every section (Restaurant, First location, Booking settings, Tables and menu) with an Edit link on each row that opens its step.
  - Finished steps can be opened from the progress list. Later steps cannot be skipped to.
  - Counts in the review use the same wording everywhere (for example "1 table", "2 tables").
  - Cashfree app id and environment are listed. The secret key is never listed.
- **Not changed:** the form fields, the server, and the database. Values typed on a step stay when you go back.
- **Schema:** none.

## Deleted: unused and duplicate files (2026-12-12)

- **Built:** No.
- **Confirmed by the developer:** "yes delete" after the list was shown.
- **Removed:**
  - `DineBook.Web/Dtos/RestaurantDetailsDto.cs` and `DineBook.Web/Dtos/BookingPhoneDto.cs`: no references.
  - `DineBook.Web/Pages/Manager/Restaurant.cshtml` and `.cs`: duplicate of the shared `Staff/Details` page. The manager's read-only version of this page is removed with it; managers use `Staff/Details`.
  - `DineBook.Web/Pages/Manager/Restaurant/Charges.cshtml` and `.cs`: unreachable (closed, and no link).
  - `DineBook.Web/Infrastructure/RestrictedPages.cs`, and the `NoAccess` policy and convention in `Startup.cs`, which only served the closed pages.
- **Impact:** no user-visible change beyond `/Manager/Restaurant` and `/Manager/Restaurant/Charges` now returning not found. Managers and staff use `Staff/Details`. Admin pricing and details are on `Admin > Restaurants > Manage`.
- **Schema:** none.

## Deleted: CashfreeOptions.cs (2026-12-12)

- **Built:** No.
- **Confirmed by the developer:** "delete CashfreeOptions.cs".
- **Impact:** the file held the old Cashfree settings class, which nothing used after the per-restaurant change (no references found). Only the file was removed. No other file, setting or database change.
- **Schema:** none.

## Shared restaurant details for managers and staff (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading.
- **Change:** `Pages/Staff/Details` (Staff and Manager, read only) shows the restaurant essentials (status, hours, owner, phone, email, about, cuisines, amenities, payment methods) and the assigned location (name, status, address, phone, email). Charges, the Cashfree account and keys are not shown.
- **Links:** the manager's sidebar and dashboard "Restaurant details" and the staff sidebar now point to this one page. `Manager/Restaurant` stays closed (see the admin-only entry).
- **Schema:** none.

## Restaurant details and charges: admin only (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading.
- **Change:** restaurant details (phone, description) and charges (tax, access fee) are changed only by the admin, on `Admin > Restaurants > Manage` (Admin role, `/Admin` folder policy). The manager's `Manager/Restaurant` and `Manager/Restaurant/Charges` pages are closed to all roles (`RestrictedPages.CloseToEveryone`, policy `NoAccess`), and their links are removed from the manager sidebar and dashboard.
- **Admin Manage:** new "Restaurant details" form (phone, description, saved by `OnPostSaveDetailsAsync` through `UpdateDetailsAsync`).
- **Not deleted:** the two closed manager pages still exist in the project. Deleting them needs your confirmation.
- **Not changed:** the customer's own profile (`Restaurants/Profile`).
- **Schema:** none.

## Per-restaurant Cashfree accounts, steps 2 and 3: payments use the restaurant's account (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading. The payment path has NOT been run against Cashfree sandbox. Test it before relying on it.
- **Step 2:**
  - `DineBook.Payments/Configuration/CashfreeCredentials.cs` (new): app id, secret key and environment, with the base URL and API version.
  - `IPaymentGateway` and `CashfreeGateway`: every call takes `CashfreeCredentials` as its first argument. The gateway no longer reads configuration.
  - `PaymentService`: each gateway call gets the account of the restaurant that owns the payment (from the gateway order id, through the order or the reservation). Refund and order-creation calls fetch the account before their `try` blocks, so a lookup error is not mistaken for "already refunded".
  - Webhook: the order id is read from the body first, its restaurant's secret verifies the signature, and only then is anything acted on. Unknown order ids and bodies without an order id are refused (the handler returns false, so Cashfree retries). A malformed body is refused too.
  - The reconcile and refund-retry jobs call `PaymentService`, so they use each restaurant's account through the same path.
  - Book, Checkout and Customer Reservations: the SDK mode comes from the restaurant (`EnvironmentForRestaurantAsync`, `EnvironmentForGatewayOrderAsync`), not from configuration.
- **Step 3:** the `Cashfree` section (`Environment`, `ApiVersion`) is removed from `appsettings.json`. `AddCashfreePayments()` no longer binds options or checks for keys. The API version is a constant in `CashfreeCredentials`.
- **Not deleted:** `DineBook.Payments/Configuration/CashfreeOptions.cs` is no longer used. Deleting it needs your confirmation. The keys in user-secrets (`Cashfree:AppId`, `Cashfree:SecretKey`) are no longer read and can be removed there.
- **Schema:** none (done in step 1).

## Per-restaurant Cashfree account, step 1 of 3: storage and entry (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading against the SQL script. No SQL was run.
- **Decision:** each restaurant has its own Cashfree account (app id, secret key, sandbox or production). Keys live in the database, encrypted with ASP.NET Data Protection.
- **Schema:** `CashfreeAppId NVARCHAR(100) NOT NULL`, `CashfreeSecretKeyEncrypted NVARCHAR(500) NOT NULL`, `CashfreeEnvironment NVARCHAR(20) NOT NULL` (CHECK sandbox or production). CREATE script. Existing databases use two scripts: `restaurant-payment-account-upgrade.sql` (phase 1, adds the columns as NULL) and `restaurant-payment-account-notnull.sql` (phase 2, makes them NOT NULL and stops if any restaurant still has no account).
- **Entry:** the New restaurant wizard requires the app id, secret key (password field, not sent back to the page) and environment. Admin > Restaurant > Manage has a form for existing restaurants; it shows only "Configured", the app id and the environment.
- **Code:** `IPaymentSecretProtector` (Application), `PaymentSecretProtector` (Web, Data Protection, registered in Startup), `RestaurantAdminService.SetPaymentAccountAsync` and the create path encrypt the secret before `Restaurant.ConfigurePaymentAccount` stores it.
- **Not yet changed (steps 2 and 3):** payments still use the one set of keys from user-secrets (`Cashfree:AppId`, `Cashfree:SecretKey`). Step 2: the 14 gateway calls in `PaymentService` take the restaurant's account; the webhook finds the restaurant from the order before it checks the signature; the reconcile and refund jobs use each restaurant's account; the Customer, Book and Checkout pages read the restaurant's environment instead of `Cashfree:Environment`. Step 3: remove the `Cashfree` settings and the startup check that requires them.

## Restaurant cuisines, amenities and payment methods (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading against the SQL script.
- **Decision:** each restaurant has its own Cashfree account (app id, secret key, sandbox or production). Keys live in the database, encrypted by the application.
- **Schema:** `CashfreeAppId NVARCHAR(100) NULL`, `CashfreeSecretKeyEncrypted NVARCHAR(500) NULL`, `CashfreeEnvironment NVARCHAR(20) NULL` (CHECK sandbox or production). NULL until configured. CREATE script and `DB-Schema/restaurant-payment-account-upgrade.sql` (ALTER, idempotent).
- **Domain:** `Restaurant.ConfigurePaymentAccount` and `HasPaymentAccount`.
- **Not yet changed (steps 2 and 3):** the gateway still uses the one set of keys from user-secrets (`Cashfree:AppId`, `Cashfree:SecretKey`). Steps still to do: the encryption service and an admin screen that accepts the keys and never shows them again; then `IPaymentGateway` calls take the restaurant's account (14 call sites in `PaymentService`), the webhook finds the restaurant from the order before checking its signature, and the reconcile and refund jobs use each restaurant's account. Only then the global Cashfree keys and their startup check are removed.

## Restaurant cuisines, amenities and payment methods (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading against `ddd-domain-migration.sql`. The upgrade script was not run.
- **Schema:** three NOT NULL columns on `Restaurant`: `Cuisines NVARCHAR(300)`, `Amenities NVARCHAR(500)`, `PaymentMethods NVARCHAR(200)`. Added to the CREATE script, and to `DB-Schema/restaurant-features-upgrade.sql` (ALTER, one transaction, idempotent). Existing restaurants get an empty value, so their cuisines, amenities and payment methods are blank until set; no screen edits them yet.
- **Change:**
  - `DineBook.Domain/ValueObjects/RestaurantFeatures.cs` (new): the allowed lists and the join/check rule.
  - `Restaurant.SetFeatures`: at least one cuisine and one payment method; amenities optional; values outside the lists are refused.
  - The wizard (restaurant step) shows tick boxes for the three lists, with the rules above, and the review lists the ticks.
  - `RestaurantConfiguration`: the three columns, required, with lengths.
- **Not changed:** the manager's profile page does not show or edit these values yet.

## New restaurant form follows the NOT NULL columns (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading against `ddd-domain-migration.sql`.
- **Change:** on `Admin/Restaurants/New`, restaurant phone, restaurant email, the "About the restaurant" text and location phone are required, because their columns are NOT NULL. The labels no longer say "(optional)". `RestaurantCreateDto` has `[Required]` on the same fields, so the server checks them too.
- **Checked:** the length limits of the wizard fields match the script (for example Name 100, Slug 60, Phone 15, Description 500, Category 50, Table label 20, Dish name 100, Dish description 300, ImageUrl 100). The domain fills no NOT NULL column with null.
- **Schema:** none.

## New restaurant: state and city lists, dish image default (2026-12-12)

- **Built:** No. **Tested:** No. `address-select.js` passes `node --check`. The public API calls were not run (no network in the agent environment), and the endpoint shapes are from the countriesnow.space documentation as remembered, so verify them on the developer's machine.
- **Cause:** `MenuItem.ImageUrl` is `NOT NULL` in `ddd-domain-migration.sql` and EF, but the add form has no photo field, and `MenuItem.NormalizeImage` returned `null` for an empty value. Every dish saved from the New restaurant wizard failed at INSERT.
- **Change:**
  - `MenuItem`: an empty image becomes the placeholder `/img/dishes/default.webp` (`MenuItem.PlaceholderImageUrl`). This also applies to `ChangeImage` and to dishes added on the manager's menu.
  - `Admin/Restaurants/New`: State and City are selects, not text. State comes first; the city list loads for the chosen state. Country stays a text field: changing it reloads the states.
  - `wwwroot/js/address-select.js` (new): loads states with `POST https://countriesnow.space/api/v0.1/countries/states` and cities with `POST .../countries/state/cities`. Values the server already has (after a failed post) are kept and selected again. If the service is unreachable, the step shows a message.
  - `SecurityHeaders`: `connect-src` allows `https://countriesnow.space`.
- **Not changed:** the Manage page's add-location form still uses text for city and state. The server does not check the posted state or city against the API list.
- **Schema:** none (the column stays `NOT NULL`; only the domain value changed). Existing rows are not touched.

## Deposit shown in the food cart (2026-12-12)

- **Built:** No. **Tested:** No; `menu-cart.js` passes `node --check`.
- **Change:** the cart on the booking page shows the unused booking deposit and the amount to pay now. The figure comes from the reservation bill (`AdvanceRemaining`); the server still calculates the charge.
- **Schema:** none.

## Fewer database calls on restaurant pages (2026-12-12)

- **Built:** No. **Tested:** No. Checked by code reading; query counts not measured.
- **Change:**
  - `GetRestaurantBySlugAsync` reuses its result for the rest of the request (page and header location picker).
  - The Book and Location pages take the booking policy from the restaurant already loaded. `GetAvailableSlotsAsync` now takes that restaurant instead of its id.
  - `GetRestaurantAsync` uses split queries, so tables, table sizes and deposit rules no longer multiply the rows.
- **Schema:** none.

## Pay buttons showed another page before Cashfree (2026-12-12)

- **Built:** No. **Tested:** the double submit was reproduced in Chromium with `htmx.min.js`, and the new `pay-deposit.js` run there with stubbed server and SDK. The pages were not run.
- **Cause:** HTMX boosted the forms that a payment script also handled (book and confirm, pay deposit), so each click posted twice: one request moved to another page while the other opened Cashfree. This also cancelled that page's queries (`OperationCanceledException`). A food order went through the checkout page before Cashfree.
- **Change:** those forms have `hx-boost="false"`. All Pay buttons and "Place order & pay" open Cashfree from the current page (`pay-deposit.js`, now loaded by `_Layout`; new `Checkout` handler `Start`). The checkout page remains as the fallback.
- **Schema:** none.

## Deposit stayed Pending after paying from the Book page (2026-12-12)

- **Built:** No. **Tested:** No.
- **Cause:** Cashfree returns a Book page payment to the booking page with `?order_id=`, which ignored it. On localhost no webhook arrives, so the payment stayed Pending until the reconcile job or a visit to My dining.
- **Change:** `Reservations/Details` sends a request with `order_id` to the payment return handler of My dining, which confirms the status and returns to the booking.
- **Schema:** none.

## Form errors shown under every field on submit (2026-12-12)

- **Built:** No. **Tested:** `form-validation.js` checked in Chromium with sample markup only; the changed JavaScript passes `node --check`. The pages were not run.
- **Cause:** the browser's own check stopped a submit at the first field with `required` (on registration, only Phone), so the other fields showed nothing. Several Admin forms had no field message spans.
- **Change:**
  - `wwwroot/js/form-validation.js` (new, loaded by `_Layout.cshtml`): every POST form shows all errors under the fields on submit, using the `data-val-*` and HTML rules. Server validation is unchanged.
  - Field message spans added to the Admin add-location, add-table and add-dish forms and to `_LocationSettingsFields`. `_PhoneField` now owns the single phone message.
  - Server errors are also highlighted after a boosted post (`ux.js`). The create-user form loads in full, so its popup reopens with the errors.
  - The wizard shows inline messages and opens the step with the first error.
  - Admin charges are no longer saved when `ModelState` is invalid.
- **Schema:** none.

## Admin sidebar, required marks, schema NOT NULL and 2026-12 scripts removed (2026-12-11)

- **Built:** No (no .NET SDK in the agent environment). **Tested:** No. The two new scripts pass `node --check`; the SQL was not run against SQL Server.
- **Change:**
  - Admin sidebar: fixed to the window height on desktop with its own scroll (`site.css` / `chrome.css`, `body.admin-shell`). A new button hides it and the topbar button shows it again; the choice is kept in the browser (`wwwroot/js/sidebar-toggle.js`). Phones keep the offcanvas menu.
  - "New restaurant" removed from the admin dashboard (`Admin/Dashboard.cshtml`). It stays on the restaurant list pages (`Admin/Index.cshtml` and `Admin/Restaurants/Index.cshtml`).
  - Required fields: a red `*` on the label of every field with the `required` attribute, `aria-required`, or a server `[Required]` rule (`wwwroot/js/required-marks.js`, runs on every page and after navigation).
  - Schema (`DB-Schema/ddd-domain-migration.sql`): text the domain always fills is `NOT NULL` (restaurant phone, email, description, owner name; location phone; menu and order text; special requests) and so are `CreatedBy` and `UpdatedBy`. `Restaurant.Email` and `OwnerName` and the Cashfree raw-response columns on `Payment` are added. The domain constructor sets these fields to an empty string, and the EF configurations mark them required.
  - The eight `2026-12-*.sql` upgrade scripts are deleted. Their changes are in the domain script.
- **Upgrade:** the domain script is for a new database only. An existing database must be rebuilt, or its rows backfilled, before the `NOT NULL` columns can be added. Restaurants without an owner name or email will need one.
- **Schema:** yes, see above.

## Booking page: UI class renames and UI notes (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Checked in Chromium with sample markup (not the live server): no horizontal scroll at 390/768/1280 px, cart rows do not overlap, Place order stays visible while scrolling, no console errors.
- **Change:**
  - `Pages/Reservations/Details.cshtml` and `wwwroot/css/booking-detail.css`: renamed `.booking-hero` to `.next-step` and `.preorder-head` to `.preorder-intro`. `site.css` already defines both names for other components (a dark venue hero, and a top border on the pre-order header), which caused a dark hero box and a doubled divider.
  - `docs/booking-page-ui.md` (new): layout, rules for future UI changes, the `data-*` hooks used by `menu-cart.js` and `menu-chips.js`, and the verification checklist.
- **Docs:** `testing.md` (manual booking page UI checks) and `agents.md` (task table row).
- **Schema:** none.

## Unused shared partials removed (2026-12-10)

- **Built:** No. **Tested:** No. Verified by code reading only.
- **Deleted (confirmed by the developer):** `DineBook.Web/Pages/Shared/_LocationPill.cshtml` (replaced by the `LocationPill` view component) and `DineBook.Web/Pages/Shared/_RoleNav.cshtml` (no references).
- **Schema:** none.

## Deposit page removed (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Verified by code reading only.
- **Deleted:** `DineBook.Web/Pages/Reservations/Deposit.cshtml` and `Deposit.cshtml.cs` (confirmed by the developer). The `PendingDeposit` record went with them.
- **Replaced by:** `PayDeposit` on `Pages/Customer/Reservations.cshtml.cs`, used by My dining and the booking details page.
- **Docs:** the Deposit route is removed from `api.md`, and so is its rate-limit entry.
- **Schema:** none.

## Your booking page redesign (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Verified by code reading only.
- **Change:**
  - `Pages/Reservations/Details.cshtml`: new layout. Status badge and "Next step" banner, a booking summary card with the time as the headline and a dashed tear line above the facts, and a two-column layout (summary, deposit, orders and change form on the left and right). All form fields, handlers and the pre-order block are unchanged.
  - "Pay ₹X" on the details page now posts to `Customer/Reservations?handler=PayDeposit` (the same path as My dining). It loads the Cashfree SDK and `pay-deposit.js`. The old Deposit page is no longer linked from this page.
  - `wwwroot/css/booking-detail.css`: new rules under `.booking-page`, plus cart row rules under `.menu-order`. These fix the overlap of the quantity controls and line total in the pre-order cart. The deposit page's rules are unchanged.
- **Schema:** none.

## Your booking page redesign (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Verified by code reading only.
- **Change:**
  - `Pages/Reservations/Details.cshtml`: the page opens with the next step in one card, with its button beside it (pay the deposit, waiting for the restaurant, or booked). Date and time are the headline of the booking ticket. Food orders show the amount to pay and one payment button per order. Change guests and cancel are under "Manage your booking": the change form sits in a collapsible section, and cancel opens the same confirmation as before. The menu and cart markup and their JavaScript are unchanged.
  - `wwwroot/css/booking-detail.css`: the "Your booking page" section is replaced. The deposit page's rules and the pre-order cart rules are unchanged.
  - Form fields, handler names and data attributes are unchanged, so no handler or script changed.
- **Schema:** none.

## My dining pays deposits directly (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Verified by code reading only.
- **Change:**
  - `Pages/Customer/Reservations.cshtml.cs`: new `PayDeposit` handler (`?handler=PayDeposit`, field `code`). It checks that the booking belongs to the signed-in customer, has a deposit, and is not already paid, then starts the Cashfree payment and answers JSON `{ sessionId, mode }`, or `{ error }`.
  - `Pages/Customer/Reservations.cshtml`: "Pay deposit" and "Try deposit again" are buttons in a form that posts to `PayDeposit`. Loads the Cashfree SDK and `pay-deposit.js`.
  - `wwwroot/js/pay-deposit.js`: new. Opens Cashfree's checkout for the session from `PayDeposit`.
  - `Pages/Reservations/Deposit.cshtml(.cs)`: still present. Still linked from the booking details page. Deletion is pending confirmation.
- **Schema:** none.

## Book and pay in one step (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev. Verified by code reading only.
- **Before:** Booking a table with a deposit showed three steps (Time, Review, Deposit). Confirm redirected to the Deposit page, which had a second Pay button before Cashfree opened. The review step looked like the deposit page.
- **Change:**
  - `Pages/Restaurants/Book.cshtml.cs`: new `Confirm` handler. It books the table and creates the deposit session on the server, then answers JSON for the page to open Cashfree. If nothing is due, or the payment cannot start, it answers with a redirect to the booking's My dining page. The no-JavaScript post now sends a deposit booking to its details page.
  - `Pages/Restaurants/Book.cshtml`: two steps, Time and Review and pay. The review step has a payment summary (amount, deducted from the bill, cancellation terms). The button reads "Confirm and pay ₹X". The Cashfree SDK script is loaded on this page.
  - `Pages/Shared/_BookingSteps.cshtml`: two steps.
  - `wwwroot/js/booking-summary.js`: Confirm on a deposit booking posts to `Confirm` and opens Cashfree's checkout. Errors show under the button and as a toast.
  - `wwwroot/css/booking.css`: styles for the review heading and payment summary.
  - `Pages/Reservations/Deposit.cshtml`: the booking steps are removed. The page is kept only as the pay-later route. It is no longer part of the booking flow. Delete it only after confirmation.
  - `Pages/Customer/Reservations.cshtml`: "Book a table" button in the empty My dining state (links to the Home page, where the restaurant is chosen).
- **Schema:** none.
- **Open:** when the Cashfree checkout closes without a payment, the page goes to the booking's details page, where the deposit can be paid. Confirm this on the test server.

## Customer portal width (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev.
- **Before:** The customer header, main column and footer were capped at 1200px, which left large empty bands on wide screens. My dining had its own 1180px cap.
- **Change:** `wwwroot/css/site.css` (end of file): one width for all customer pages, 1440px, with side gutters that scale with the screen. The header, main column and footer share it. `wwwroot/css/dining.css`: the My dining-only width cap is removed, so it follows the shared width.
- **Schema:** none.

## My dining layout density (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev.
- **Before:** The My dining column used the full container width, and dish photos in the expanded order tables rendered at their natural size. Order tables cut off the action buttons.
- **Change:** `wwwroot/css/dining.css` only. `main.customer-main:has(.dining-card)` is capped at 1180px. Dish photos in dining cards are forced to 56px thumbnails. Order-table cells are tighter and the table scrolls horizontally. Other pages are not affected.
- **Schema:** none.
- **Not changed:** the header and the other customer pages still use the wider container. Check that the header and the page edge still line up on a wide screen.

## Fresh-install schema brought up to date (2026-12-10)

- **Built:** No. **Tested:** No. The script was not run.
- **Before:** `ddd-domain-migration.sql` (fresh install) lacked the 2026-12 changes: the booking-policy columns on `LocationSetting` and `Reservation`, the `RefundPending` payment status, the payment status index, and the `OutboxMessage` table.
- **Change:** `DineBook.Infrastructure/Database/DB-Schema/ddd-domain-migration.sql` now creates those, matching the EF configurations and the 2026-12 upgrade scripts. The table count in the header is 17.
- **Pending confirmation, not done:** the three `2026-12-*.sql` upgrade scripts are still in `DB-Schema/`. They are no longer needed for a fresh install, but nothing has been deleted yet. Deletion waits for the developer's explicit confirmation.
- **Schema:** the fresh-install script changes. Existing databases still need the upgrade scripts.

## Bill PDF download and the DineBook.Pdf project (2026-12-10)

- **Built:** No. **Tested:** No, run on local dev.
- **Before:** `DineBook.Pdf` existed with the bill layout (QuestPDF) and `BillPdfService`, but was not in `DineBook.slnx`, was not referenced by the web app, had no logo provider, and had no download link.
- **Change:**
  - `DineBook.slnx` lists `DineBook.Pdf`. `DineBook.Web` references it, and `Startup` calls `AddDineBookPdf()` and registers `WebRootBillLogoProvider`.
  - Logo: `wwwroot/img/restaurant/<slug>-logo.png` (or `.jpg`). No file is included. Without one, the bill prints without a logo.
  - Fonts: the web project copies `DineBook.Pdf/Fonts/*.ttf` next to the app (the rupee sign needs a TTF; see `Fonts/README.txt`).
  - Download: `/Customer/Reservations?handler=Bill&code=...` returns `Bill-<code>.pdf`. The button shows on a booking that has food orders. `BillPdfService` checks that the booking belongs to the signed-in customer and returns 404 otherwise.
  - The figures come from `IPaymentService.GetReservationBillAsync`, the same calculation as My dining.
- **Schema:** none.
- **Known gaps:** no logo file is shipped. The rupee glyph depends on the TTF being present. The download button also shows when all food orders are cancelled, and then returns 404.
- **Code and documentation discrepancies:** none found in the bill code.

## Party sizes, table sizes and family party rules (2026-12-08)

- **Built:** No. **Tested:** No, run on local dev.
- **Before:** Standard parties up to 10 guests. Parties of 11 to 19 (LargeParty) and 20 and up (FamilyParty) waited for manager confirmation. A family party could combine tables. The overlap look-back was a fixed 5 hours. Table sizes were 2, 4, 6, 8, 10 in the seed data. Deposits could only be on Standard bookings.
- **Change:**
  - Labels (display only, never stored): 1 Solo, 2 Duo, 3 Trio, 4 Quad, 5 to 9 Group, 10 and up Family (`Web/Helpers/PartyLabel.cs`, and the booking page).
  - Kinds: Standard is 1 to `MaxGuestsPerBooking` (9 by default). FamilyParty is `FamilyPartyMinGuests` (10 by default) and up. LargeParty is unused for new bookings, but its enum value and CHECK stay.
  - Table choice (`ReservationRules.PickTables`): Standard takes the smallest free, in-service, shared table that seats the party, with no combining. Family takes the smallest free, in-service private room that seats the party. Shared tables and combined rooms are never used for a family party. If none fits, the booking is refused and nothing is held.
  - Confirmation: a new booking is confirmed at once when its table or room is free. The manager-confirmation branch is removed from `BookAsync`. `AwaitingManagerConfirmation` stays, so existing rows still load, can be confirmed, and can be cancelled.
  - Deposits: apply to Standard and Family. The rule in the Reservation constructor that refused a deposit for non-Standard kinds is removed. The other money rules are kept.
  - Look-back: `ReservationRules.LookBackFor(policy.DurationMinutes)` replaces the fixed 5 hours.
  - Family slots: `GetAvailableSlotsAsync` offers Family times only while a private room is free.
  - Booking page: the "Large party" type is removed. The Family note now says a private room is used. The label shows next to the guest count and updates as the count changes. The deposit box shows the deposit per guest.
  - Manager Tables page: notes that a family party needs a free private room, and that tables are never combined.
  - Seed data (new installs): limits 9 and 10, a 3-seat table added, Standard deposit band 1 to 9, Family deposit band 10 to 40. The LargeParty band is removed.
- **Not changed:** the Serializable transaction, the double-booking re-check, the minimum food order calculation, refund and cancellation, payment idempotency, `MaxCombinedTables` (still stored, but no longer used by any booking), and the deposit amount formula.
- **Schema:** no table or column changes. Fresh install: `DB-Schema/ddd-domain-migration.sql` (comment only). Existing databases: `DB-Schema/upgrade-party-sizes.sql`.
- **Upgrade order:** 1) Back up the database. 2) Run `upgrade-party-sizes.sql` once. Its preflight stops with no change if a rule is broken. It stops while LargeParty deposit rows exist. After the manual flush, it passes. 3) Deploy the new code. Do not run the new code before the upgrade: the old deposit bands would make the policy fail to load.
- **Open questions (not decided, not implemented):**
  - Deposit formula: decided as the existing rule. Base amount x advance % / 100, then cancellation % of the advance. Code unchanged.
  - Per-guest deposit line on the booking page: "About ₹X per guest" (deposit / guests, display only).
  - Existing LargeParty deposit rows (11 to 19 guests): the developer will flush the database by hand. The upgrade's preflight stops until those rows are gone.
  - The FamilyParty deposit band for existing locations (10 to 19 guests) is not added by the upgrade. Fresh installs get 10 to 40 from the seed.
  - Minimum food orders for the new 3-seat row (the upgrade uses the seed value 500, and 8 and 10 use 1000 and 1200). Check each location.
- **Code and documentation discrepancies:** `testing.md` and `database.md` referred to `party-bookings-upgrade.sql` and `location-settings-upgrade.sql`. Neither file is in `DB-Schema/` in this snapshot. Not changed. Please confirm which scripts exist on your machine.

## Booking page: Show times updates only the times (2026-12-08)

- **Built:** No. **Tested:** the .NET app was not run. `node --check` passed. The scripts were checked in a headless browser against a stand-in page.
- **Before:** the shell navigation replaced all of `<main>` for Show times, with the skeleton screen and a scroll to the top, so it looked like a page reload.
- **Change:** Show times replaces only `#booking-results` and the day chips (`#booking-days`). The server still renders the whole page; HTMX picks those parts. `booking-summary.js` binds the new time list after each swap.
- **Back and Forward:** a cached copy of the booking page is loaded again, so its script works.
- **Not changed:** the day chips and the "Try next day" link still use shell navigation.

## Build fix: navigation attributes moved off the body tag (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. Reported by the developer's build: "The tag helper 'body' must not have C# in the element's attribute declaration area."
- **Cause:** `_Layout.cshtml` put a C# call (`@Html.Raw(...)`) in the `<body>` tag's attribute area. Razor does not allow that there. A second C# call sat in the `<main>` tag of the workspace shell.
- **Change:** the navigation attributes now sit on a wrapper `<div id="shell-root">` placed just inside `<body>`. It holds the page, and closes before the toast host, so the page scripts and the sign-out dialog stay outside it. Its values are quoted expressions, the form the layout already uses for the body class. The `<main>` tabindex is a quoted expression too (a null value omits the attribute). The no-boost marker moved from `<body>` to `#shell-root`, and `shell-nav.js` reads it there.
- **Effect:** the sign-out dialog is outside the boosted area, so its form posts as a normal full page. The result is the same as before.

## Skeleton screens for page loads (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** while a page loads inside a shell, its content is hidden and a shimmer block shows in its place. The block appears after 0.15 s, so quick navigations do not flicker. It covers the three shells: customer (`.customer-main`), Admin and operations (`.workspace-main`). Reduced motion shows a static block.
- **Scope:** `wwwroot/css/site.css` only. No markup or script changed.
- **Not yet:** the page redesigns themselves. They are listed in `redesign-checklist.md` in the order proposed there.

## Pending items: restaurant help text, soft navigation in RUM (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. `node --check` passed on `rum.js` and `shell-nav.js`.
- **Manager Restaurant details:** the phone and description fields have help text. It was checked against `Restaurants/Location`: the venue page shows the location's phone and falls back to the restaurant's; the description shows at the top, with a default line when it is empty.
- **RUM soft navigation:** before, a page moved inside the shell was not timed. Now `shell-nav.js` times each swap and calls `window.dineRumSoftNavigation(route, ms)`, which `rum.js` defines only for sampled page views. It sends one sample with `navigation: "soft"`. The server stores unknown types as "other", so these are kept apart from real page loads. `NavigationMs` is the time from click to new content.
- **Not changed, with reasons:** Manager Menu and Tables layouts (large forms; a layout change needs a browser). Performance and Monitoring layouts (charts and tables need a visual check). Restaurants Index and New, Users and Login (scan found no clear issue).

## Admin: Performance and Monitoring labels (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Performance:** the "Slowest pages" and "Fastest pages" tables name the unit in the header: "LCP (ms)", "CLS (score)". Before, only the short name was shown. Layout and charts are unchanged.
- **Monitoring:** the "Score" column is "Risk score", with a tooltip that says higher means riskier.
- **Limit:** the layout and chart review still needs a browser. Nothing else on these pages was changed.

## Admin: remaining pages, confirms and readable labels (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Restaurants/Manage:** "Close location" asks first ("Close X? You can reopen it later."). Reopen does not ask. Dish show/hide is reversible, so it does not ask.
- **Monitoring:** "Unblock" asks first. Security event kinds show readable labels (for example "Failed sign-in" instead of `LoginFailed`). The raw names are still shown for unknown kinds.
- **Scanned, no change:** Restaurants Index and New, Users (roles already read well), Login, Performance and Monitoring layout. The scan found no raw enum or destructive action in them. A full visual review of Performance (314 lines) and Monitoring still needs a browser.

## Admin: dashboard status colours (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Review:** the only destructive action in Admin is the refund on Payments. It already asks for confirmation in a dialog, so it is unchanged. Payments status colours were done earlier.
- **Change:** Admin Dashboard shows order status and payment status with colours (order: Served green, Cancelled red, otherwise amber; payment: Paid green, Failed red, Pending amber). `site.css` gets an `ad-badge--danger` variant, scoped to `body.admin-shell`.
- **Not reviewed in this pass:** Restaurants (Index, Manage, New), Monitoring, Performance, Login and Users beyond their actions. These are the rest of Admin.

## Manager: confirm before removing, clearer tax help (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. `node --check` passed on `ux.js`.
- **Gap:** "Remove dish" (Menu) and "Remove" (Tables) deleted at once, with no question.
- **Change:** `ux.js` has one shared rule: a form with `data-confirm-message` asks the user to confirm before it is sent. It runs in the capture phase, so cancelling also stops HTMX from sending the form. Used on Menu (remove dish) and Tables (remove table). The rule is opt-in, so no other form changes.
- **Charges:** the tax field has help text ("A percentage from 0 to 100, added to each food order."), and the tax type says it is set by DineBook.
- **Reviewed, no change:** Dashboard (already clear). Restaurant details: its helper text would need facts I have not checked, so it is left as it is.

## Manager: status colours and deposit help text (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Manager/Reservations` and `Manager/Orders` use the shared `StatusBadge` colours. `Manager/Locations` shows Open green and Closed grey (was grey for both). `Manager/Tables` deposit help text is in plain words, and the formula is the same as before.
- **Reviewed, no change:** Dashboard, Menu, Restaurant and Restaurant/Charges. No raw enum or unclear text was found that could be fixed safely without a browser test.

## Staff: food orders status colours (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Staff/Orders` order status badge uses the shared `StatusBadge` colours (Placed yellow, Served green, Cancelled red). The Paid and Unpaid badges and the Mark served and Cancel actions are unchanged.
- **Remaining for Staff:** nothing else on the list. `Staff/Index` only shows the location, and `Dashboard` was completed earlier.

## Venue page redesign: hero and featured dishes (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Hero:** stronger shadow, a divider above the facts, clearer spacing, and on phones the two action buttons sit side by side at full width.
- **Featured dishes:** on phones they form a swipeable row (one card per swipe, snap to start). On wider screens the grid is unchanged. Prices are bolder.
- **Scope:** `Restaurants/Location` (one class on the dish grid) and `site.css` (`body.customer-shell` selectors only).
- **Registration:** checked. It already uses the auth layout, so it is marked done without changes.

## Booking sticky summary and cart announcements (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. `node --check` passed on both scripts.
- **Default chosen:** the product decision was not made, so the default is: on desktop (992 px and up), the time-slot form has a summary panel beside it (restaurant, date, guests, time, deposit). The panel is sticky. The time updates when the guest chooses one. On phones the page is unchanged, the panel is hidden, and the page does not get wider.
- **Booking page:** `Restaurants/Book` wraps the slot form in `.booking-layout` and adds `aside.booking-aside`. Steps, the review step, the deposit and the server rules are unchanged.
- **Cart:** the mobile bar link reads "Review order" once there are items, and "View cart" when empty. The item count and the cart count are live regions, so screen readers announce changes.

## Admin: payments status colours (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Admin/Payments` status badges use the shared `StatusBadge` colours (Paid green, Pending yellow, Failed red). They were plain grey before. The refund action, its confirmation dialog and the data are unchanged.
- **Not done in this slice:** the other Admin pages (Users, Restaurants, Monitoring, Performance, Login). Restaurants/Manage and Performance are the largest.

## Staff: bookings status colours (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Staff/Reservations` status badges use the same `StatusBadge` colours as the customer pages (they were plain grey before). Buttons, data and actions are unchanged.
- **Not done in this slice:** the Staff Orders page, and the sticky summary on the booking page (item 2), which needs a layout change on the booking card and a product decision first.

## Booking cart: hint matches the state (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. `node --check` passed on `menu-cart.js`.
- **Gap:** the hint under Place order always said "Add a dish", even when dishes were chosen but the minimum food order was not yet reached.
- **Change:** `menu-cart.js` writes the hint text (`data-cart-hint`) on each change: "Add a dish..." with an empty cart; "Place order unlocks once the minimum food order is reached." below the minimum; hidden by CSS once Place order is enabled. The enable/disable logic, quantities, totals and the minimum amount are unchanged.

## Batch 3 (order flow), complete (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Order progress:** `Restaurants/OrderDetails` shows a timeline: Placed, Served, Paid. For a cancelled order it shows Cancelled. The steps come from `Order.Status` and `Order.IsPaid`. Styles are in `site.css` (`.order-timeline`, customer shell only).
- **Cart bar:** the mobile bar on the booking details page says "View cart and order".
- **Orders page:** `Restaurants/Orders` is only a redirect to My dining (`Customer/Reservations`), which already lists the orders. It has no view, so nothing was redesigned there.
- **Not changed:** the order logic, `menu-cart.js` (quantities and totals), and payment.

## Batch 3 (order flow), booking cart hint (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Gap:** the "Place order" button is disabled until a dish is added, but nothing said why.
- **Change:** `Reservations/Details` shows a line under the button: "Add a dish to place your order. Nothing is charged until you place it." `site.css` hides it with `:has()` when the button is enabled, so no script is needed.
- **Not changed:** `menu-cart.js` (quantities, totals, minimum order), the server order handler and the payment flow. The cart logic is the part that needs a browser test before any larger change.

## Batch 4 (account), profile layout (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Restaurants/Profile` has a header with one line on what the details are for. The form is split into Account, Personal details and Contact sections. The email help text says it cannot be changed here. The phone help text says why the number is needed. The save button is full width on phones.
- **Kept:** every field, validation message, the phone field and the post handler.
- **Checked:** `Customer/Index` is a route only (`@page "/customer"`) with no view, so it has no UI to redesign. `LocationLogin` already uses the auth layout, so it was not changed.

## Batch 4 (account), payment history labels (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Customer/Payments` shows customer words for each status: Paid, Processing (Pending), Not paid (Failed), Refunded. Before, the raw enum names were shown. A refund shows its reference with a label. The empty state explains when refunds appear.
- **Kept:** the table, the amounts and the data. No payment logic changed.

## Batch 1 (booking), second slice: next-step banner (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Reservations/Details` shows one line under the heading that says the next step: pay the deposit, wait for the restaurant to confirm, or pre-order food for a confirmed table. The deposit callout and all actions are unchanged.
- **Default chosen:** the product decision on the sticky summary is not made yet, so the Book page layout is unchanged. The summary can still be made sticky later.

## Menu: book CTA and how ordering works (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Gap:** the public menu had no way to book or order, and did not say that ordering is part of a booking.
- **Change:** `Restaurants/Menu` (batch 3, order flow) shows one line for guests: ordering is done with the table booking. On phones it also shows the same bottom bar as the venue page ("Book a table", "Venue details"). Staff, managers and admins see neither, as on the venue page. The menu itself is unchanged.
- **Reused:** the `venue-dock` styles from the venue page.
- **Still open for batch 3:** the cart on the booking details page, the order status timeline, and Orders/OrderDetails.

## Deposit retries: clear button, limit of 2 (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Rule:** after a failed deposit, the customer can retry up to 2 times. That is 3 attempts in total: the first attempt plus 2 retries. `ReservationRules.MaxDepositRetries = 2` in Domain is the single source of this number.
- **Server:** `PaymentService.CreateDepositUnderLockAsync` counts the Failed deposit payments of the booking and refuses a new attempt once the limit is reached. The check runs under the booking lock, so two quick requests cannot bypass it.
- **Customer:** the bill carries `FailedDepositAttempts`. My dining shows "Try deposit again (N left)" while retries are left, and "No deposit retries left. Please contact the restaurant." after that. The "Deposit due" badge and the failure reason are unchanged.
- **Assumption:** "max 2 retry" was read as 2 retries after the first failed attempt. If it should mean 2 attempts in total, change `MaxDepositRetries` to 1.

## My dining: retry a failed deposit (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Gap:** a deposit that failed showed "Deposit not paid: <reason>", but no button to pay it again. The deposit page already allows a retry, so the customer was stuck.
- **Change:** `Customer/Reservations` shows a "Try deposit again" button for an upcoming booking whose deposit failed. The "Deposit due" badge and the failure reason are unchanged. The button still goes to the deposit page, where the server checks the booking again.

## Checkout: pay first on phones (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `Checkout` (batch 2, payment). On phones the payment card now comes before the bill, so the guest does not scroll the whole bill to find the pay button. On desktop the layout is unchanged (bill on the right). The payment card now says what the amount is for.
- **Kept:** the Cashfree SDK, the `NoBoost` setting (full page load), the payment logic and all amounts.
- **Still open for batch 2:** the payment result and retry message on My dining. Not changed in this slice.

## Booking flow: clearer review step (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** on `Restaurants/Book`, the review step says "Step 2 of 2" and that nothing is booked until the guest confirms. The Back button is now "Change time", so its job is clear. Its behaviour is unchanged: `booking-summary.js` finds it by `data-back`, not by its text.
- **Kept on purpose:** the two-step flow, the deposit rule and the redirect to the deposit screen after confirm. These were not changed in this slice.
- **Still open for batch 1:** a sticky summary for desktop, and a next-step banner on the booking details page. Waiting on the product decisions asked earlier.

## Venue page: phone action bar (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** on phones, the venue page (`Restaurants/Location`) shows a bar fixed to the bottom with "Book a table" and "View menu". The hero buttons scroll away, so this keeps the booking action in reach while guests browse the dishes. Hidden on wider screens. The page bottom gets extra padding so the bar does not cover content. Styles are scoped to `body.customer-shell`.
- **Scope:** `Restaurants/Location.cshtml` (new `nav.venue-dock` only) and `wwwroot/css/site.css`. The uncommitted change that removes the Location details section is not touched.
- **Still open for this page:** the checklist lists the hero and featured dishes as redesigned in this slice only in part. Menu is next.

## Deposit rules were not loaded with the restaurant (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Cause:** the rules are in `LocationDepositRule` and map into the booking policy (`LocationSetting.ToPolicy`). But every query that loads a restaurant included `Locations.Setting.TableSizes` and not `Locations.Setting.DepositRules`. So the rules were empty in memory, `DepositFor` returned no deposit, and a booking confirmed without the payment screen. Introduced with the deposit rules change (commit `ec15906`, Task 14). The database rows were correct.
- **Change:** `DepositRules` is included next to `TableSizes` in `ReservationService` (4 queries), `StaffLocationService` (1) and `RestaurantAdminService` (3). Nothing else changes.
- **Check:** with the Spice Route sample data (Standard 1 to 10 guests, advance 100%), a 2-guest booking should now go to the deposit screen and take the advance.

## Navigation for Manager and Staff (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** signed-in Manager and Staff pages (`body.ops-shell`) use the same HTMX navigation as the other shells. Links and forms swap `<main>`, the sidebar (active link) and the page's scripts. Back and Forward work. Toasts and dialogs behave as on Admin pages. The workspace `<main>` on Admin, Manager and Staff pages gets `tabindex="-1"`.
- **Scope:** `_Layout.cshtml` enables the navigation for three shells: customer, Admin and operations. Permissions are unchanged, and the server still checks every request. A Manager or Staff user following a link to a page they may not use gets the normal server response, which loads in full when it is outside the shell.
- **Checks:** the Manager and Staff pages were reviewed before the change. None has a file upload, polling, or a page-level script that depends on a full load, so no page needed `NoBoost`.
- **Known limits:** the real-user monitoring script (`rum.js`) records a page load only once per full load, so navigations inside a shell are not timed yet. Manager and Staff pages are not redesigned. Skeleton screens are not built.

## Admin navigation and the shell-nav rename (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** signed-in Admin pages (`body.admin-shell`) use the same HTMX navigation as customer pages. Links and forms swap `<main>`, the sidebar (so the active link updates) and the page's scripts. Back and Forward work. Toasts and celebration come from the response. Open dialogs and the mobile menu close on navigation.
- **Rename:** `wwwroot/js/customer-nav.js` is now `wwwroot/js/shell-nav.js`, because it serves two shells. The rule is unchanged: a response that is not in the same shell (for example, sign-out to the public page), or a page marked `data-no-boost`, loads in full.
- **Scope:** `_Layout.cshtml` enables the navigation for the Admin shell only. Manager and Staff pages get no change. The Admin `<main>` gets `tabindex="-1"` so focus moves to the new page, as on customer pages. The `/Admin/Login` sign-in page stays a full page.
- **Styles:** `body.admin-shell .workspace-main` gets the same loading dim and transition as the customer shell.
- **Known limits:** Admin pages are not redesigned yet, and their tables and forms still post as full pages except where a form is boosted. Skeleton screens are not built.

## Customer navigation layer: HTMX and Alpine.js (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** Customer pages (the customer shell: public and customer pages, not `/Admin/*`) navigate without full page reloads. HTMX boosts internal links and forms and swaps `<main>`. The header and the page's scripts are swapped out of band. Back and Forward use HTMX history. Alpine.js (CSP build) is loaded for the interactive components that come next; no page uses it yet.
- **Vendored:** htmx 2.0.4 (`wwwroot/lib/htmx/htmx.min.js`, BSD-2-Clause) and Alpine.js 3.14.9 CSP build (`wwwroot/lib/alpine/cdn.min.js`, MIT). Both are served from this site, so the Content-Security-Policy is unchanged.
- **Scope:** `_Layout.cshtml` adds the navigation attributes and scripts only in the customer branch. Manager, Staff and Admin pages never load them. `Checkout` and `Reservations/Deposit` set `ViewData["NoBoost"]`, so they always load as full pages (Cashfree SDK and redirects). A link into them is a full load too.
- **Behaviour:** a response that is not a customer page (another shell, or a page marked `data-no-boost`) is loaded as a full page, so the right layout and scripts run (for example, staff sign-in redirects to the staff workspace). Toasts and the celebration effect come from the response. Network or server failures show an error toast. Open modals close on navigation. Page scripts run again for each page and bind to its new elements.
- **Known limits:** the page dims while it loads, but there are no skeleton screens yet. AJAX search, filters, pagination and the cart are not converted yet; they come in later slices.

## Signed-in users skip the admin sign-in (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** `/Admin/Login` sends a signed-in user to their own page, the same rule as after sign-in: administrator to the admin dashboard, customer to their restaurant's home page, staff and manager to the staff dashboard. It used to send only administrators away.

## Sign-out redirect by role (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Cause:** the header and sidebar sign-out modal posts to `/Logout` with no `?slug=`, so no restaurant was found and the user went to `/`, which redirects to `/Admin/Login`.
- **Change:** `Logout` uses the restaurant of the page when there is one, and otherwise the signed-in account's own restaurant (`CurrentUserRestaurantId`). Then: customer goes to their restaurant's home page, staff and manager to their restaurant's default location sign-in, and administrator to `/Admin/Login`.

## Current user id name (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK.
- **Change:** the `UserId` alias in `AppPageModel` is removed. Pages use `CurrentUserId` (the signed-in user's id, set from the sign-in claims) everywhere. Behaviour is unchanged.

## Deposit rules by reservation kind (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. Needs an EF migration before running (see below).
- **Rule:** the advance is `BaseAmount x AdvancePercent / 100`, and the cancellation charge is `Advance x CancellationPercent / 100` (rounded to paise). The base amount is the location's minimum booking value for that kind and party size. Advance is taken at booking time, before any food order, so it never depends on the food bill.
- **Settings:** `LocationSetting` no longer has `AdvanceAmount` and `CancellationCharge`. Its child rows `LocationDepositRule` hold one band per kind: `Kind` (Standard, LargeParty, FamilyParty), `MinGuests`, `MaxGuests`, `BaseAmount`, `AdvancePercent`, `CancellationPercent`. Bands of one kind must not overlap, and a band must sit inside its kind's party range. The manager's settings page edits them as one line per rule (`Standard, 1, 10, 1500, 40, 20`).
- **Snapshot:** `ReservationService` calculates the quote with `LocationBookingPolicy.DepositFor(guests)` when the booking is made and saves it on the reservation. Later rule changes do not change existing bookings.
- **Booking flow:** a Standard booking with an advance waits for payment (as before). A LargeParty or FamilyParty booking keeps its manager confirmation, and its deposit is saved but not collected yet. This is the open point; a decision is needed on how a large party pays its deposit.
- **Pages:** the booking page shows the deposit for the chosen party size. The location page shows the deposit for a party of one.
- **Migration needed:** drop `AdvanceAmount` and `CancellationCharge` from `LocationSetting`, and create `LocationDepositRule` (unique index on `LocationSettingId, Kind, MinGuests`). For example `dotnet ef migrations add ReplaceDepositWithDepositRules`. To keep existing locations' deposits, copy each row's old amounts into one Standard rule in the same migration (base = old advance amount, advance 100%, cancellation percent = old charge / old advance x 100). Otherwise, set the rules on the manager settings page after migrating.

## Deposit failure reason (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. Needs an EF migration before running (see below).
- **Stored reason:** `Payment` has `FailureReason` (`PaymentFailureReason`: `Declined`, `Abandoned`, `GatewayError`, `Cancelled`) and `FailedDateTime`. Set when a payment is marked `Failed`.
  - Declined: Cashfree attempts are `FAILED` or `VOID` and nothing is in progress; the order is terminated.
  - Abandoned: attempt `USER_DROPPED` (existing rule).
  - GatewayError: Cashfree could not be reached while the order was being closed (`HttpRequestException`).
  - Cancelled: order `EXPIRED` or `TERMINATED` at the gateway, or the order closed by the system.
- **My dining:** a cancelled booking shows "Deposit refunded" only when its deposit payment was refunded (`ReservationBill.DepositRefunded`). A cancelled booking whose deposit failed shows "Deposit not paid: <reason>". Otherwise it shows "Not paid" or nothing.
- **Migration needed:** add `FailureReason` (string, max 20, nullable) and `FailedDateTime` (datetimeoffset, nullable) to the `Payment` table, for example `dotnet ef migrations add AddPaymentFailureReason`. Existing failed rows keep a null reason and show "payment was not completed".

## Booking page, payment return and root URL (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK. The change was checked by reading the code only. Run the manual tests in [testing.md](testing.md) before release.
- **Booking page:** reservation type choice (Standard, Large party, Family party). Each type's guest range comes from `LocationBookingPolicy` (`MaxGuestsPerBooking`, `FamilyPartyMinGuests`, `MaxPartyGuests`). The −/+ buttons stay inside the chosen type's range. Changing the day or guests only marks the times as out of date until **Show times** is pressed.
- **Cashfree status:** `EXPIRED` and `TERMINATED` count as cancelled. A customer who leaves the payment page keeps the order `ACTIVE` with an attempt `USER_DROPPED`; when nothing is in progress, the order is terminated (`PATCH /orders/{id}`). Attempts and terminate use the GUID `cf_order_id`. Statuses are enums (`CashfreeStatus`, parsed once in the gateway). See [gateway.md](gateway.md).
- **Payment return:** the `/Payment/Result` page is deleted. Cashfree returns to `/Customer/Reservations?order_id=...` (My dining), which only redirects. A paid payment goes to the booking or My dining. An unpaid payment ends the Cashfree order and frees an unpaid deposit's booking, and the customer goes back to the booking page. Retry for deposits is removed.
- **Root `/`:** `Pages/Directory.cshtml` and `.cshtml.cs` are deleted. `Startup.cs` maps `/` to `/Admin/Login`. This supersedes the entry below.
- **Not found:** `RestaurantNotFound`, `LocationNotFound` and `TenantNotFound`, their partials and `TenantNotFoundResult` are removed. Callers use `NotFoundWithToast(message)`, which shows a toast and returns a plain 404.
- **Toast icons:** use icon classes (`ki-filled ki-check-circle` and so on). The icon files are not in `wwwroot/lib` yet, so the icon is blank until they are added.

## Platform root URL and tenant not-found pages (2026-12-06)

- **Built:** No. **Tested:** No. The agent environment had no .NET SDK and no network, and `agents.md` forbids agent builds. The change was checked by reading the code and the diff only. Run the manual tests in [testing.md](testing.md) ("Root URL and tenant routes").
- **Root `/`:** was the "We couldn't find a restaurant" page (404). It is now the platform entry point. `Pages/Directory.cshtml.cs` redirects through the existing `AppPageModel.RedirectAfterSignIn`: administrator to `/Admin/Dashboard`, staff and manager to `/Staff/Dashboard`, customer to their own restaurant (as before), anyone else to `/Admin/Login`. `Directory.cshtml` keeps `@page "/"` and has no markup. There is no `SuperAdmin` role in this code: the platform administrator is `UserRole.Admin` under policy `AdminOnly`, and that is what "SuperAdmin" maps to.
- **Restaurant not found:** the explanation moved to `Pages/Shared/_RestaurantNotFound.cshtml` (its example address no longer names a restaurant). `AppPageModel.RestaurantNotFound()` returns it with status 404 at the requested address.
- **Location not found (new):** `Pages/Shared/_LocationNotFound.cshtml`, returned by `AppPageModel.LocationNotFound(restaurant)` with status 404, when the restaurant exists but the location slug is not one of its open locations. It names the restaurant and links back to it (values from the resolved restaurant, nothing hard-coded). `TenantNotFound(restaurant)` picks between the two for pages whose `LoadAsync` covers both steps.
- `OnPageHandlerExecuted` no longer remembers the slug in the `DineBook.Restaurant` cookie when the result is a not-found page (`TenantNotFoundResult`), so an unknown restaurant is not remembered.
- **Pages changed to use the helpers:** `Restaurants/Index`, `Location`, `Menu`, `Book`, `LocationLogin`, `Registration`, `Profile`, `Bookings`, and `Reservations/Details` and `Deposit` (restaurant only). `Checkout` is unchanged: its service call returns null for an unknown restaurant, order or owner alike, and it still answers a plain 404. Restaurant and location resolution still happens in each page as before (no shared resolver exists); only the answer for "not resolved" is shared.
- **Ownership fix (`Reservations/Deposit`):** the page loaded a booking by code and checked only that the booking belongs to the restaurant, so a signed-in customer of the same restaurant who knew another customer's booking code could open that booking's deposit page and start a payment session for it. `LoadAsync` now refuses (404) when the signed-in customer is not the booking's owner. `Details` and `Checkout` already checked the owner.
- **Layout:** the header brand link goes to the restaurant when a restaurant is known; the "Restaurants" header link (which would now lead to the admin sign-in) was removed. There is still no public restaurant list.
- No database, policy, role, route-template or EF change. `docs/agents.md` rule "check git status first": the tree was clean before this change.
- Code and documentation discrepancies: `security.md` says no page serves `/{slug}/login`, but `Startup.cs` maps `{slug}/login` to `Restaurants/LocationLogin`. Not changed here; verify at runtime.

## Image sourcing utility (2026-12-05)

- **Built:** No (the script has not been run; the build sandbox has no internet access).
- Added `tools/image-sourcing/Get-DineBookImages.ps1` and `README.md`. A Windows PowerShell utility that finds Pexels photos for each restaurant slug, dish photo seed, and the sign-in, registration and admin sign-in pages, validates each download, converts it to WebP, and writes `docs/image-credits.md`.
- Requires the `PEXELS_API_KEY` environment variable and a WebP encoder (`cwebp` or ImageMagick). No key is stored in the project.
- No application code or image references were changed by this entry.

## Image removal (2026-12-05)

- **Built:** No.
- Deleted permanently, on the developer's explicit confirmation: all 50 WebP images under `DineBook.Web/wwwroot/img/` (dishes, restaurant, auth). No replacement images were added yet.
- Kept: the SVG flag icons in `img/flags/` (used by the phone country picker).
- Effect: pages that show these images will show broken images until new photos are added.

## Build fixes: deposit contract and table size analyzer (2026-12-05)

- **Built:** No (no .NET SDK or NuGet access in the agent environment; checked by reading the code).
- Fixed CS1061: `IPaymentService.DepositHeldAsync` is restored and implemented in `PaymentService`. It returns the paid booking deposit not yet refunded (same filters as the bill's deposit). The callers in `Reservations/Deposit` and `Reservations/Details` are unchanged.
- Restored the double-deposit guard in `CreateDepositAsync` ("The booking deposit is already paid."), which an earlier uncommitted edit had commented out. Its interface doc already said it throws in this case.
- Fixed CA1859 on `Manager/Tables` `ParseTableSizes`: the method keeps its `IReadOnlyList<TableSizeOption>` return type, and the analyzer is suppressed on that method only, with a justification.
- Manual tests: open a booking with no deposit paid and check the deposit button is shown; pay the deposit and check the button is gone and that a second deposit request is refused; save Manager Tables booking settings with valid and invalid table size lines.

## Food minimums per table size (2026-12-05)

- **Built:** No.
- Minimum food per food order is set per location and per table size (`LocationTableSize.MinimumFoodOrder`) and for private dining rooms (`LocationSetting.PrivateDiningMinimumFoodOrder`). Default 0 means no minimum. Manager Tables page: "Booking settings" (one "seats: minimum" per line).
- Each booking takes its minimum from its held tables when they are held (`Reservation.MinimumFoodOrder`). Combined tables add their minimums. Later changes to a location's settings do not change existing bookings.
- The food order amount is the items subtotal, before GST and the access fee. Enforced when the order is placed, on checkout and before payment. Shown in the cart (remaining amount, live) and on checkout.
- Removed: the rule that a food order must exceed the booking deposit (`EnsureFoodBillCanUseDeposit`, `UnusedDepositAsync`).
- Fixed: a food order fully covered by the deposit used to fail at save, because `CK_Payment_Amount` required an amount above zero. A zero gateway amount is now allowed only with a deposit credit (`AdvanceApplied`). Such a payment is recorded as paid and does not call the gateway.
- Keep separate: booking deposit (paid to hold the table), food minimum (per order), cancellation charge (kept on cancellation).
- Upgrade: `DB-Schema/location-settings-upgrade.sql` (new columns, payment check, default 0).

## Location deposits, typed settings, sign-in links and food order validation (2026-12-05)

- **Built:** No.
- `LocationSetting` is one row per location with typed columns (no name/value rows). Table sizes move to `LocationTableSize`. New per-location columns: `AdvanceAmount` (deposit) and `CancellationCharge`. The deposit (default 600) and cancellation charge (default 100) were in `Dining` configuration. They are removed from `Dining` and read from the location's settings only.
- Upgrade: `DB-Schema/location-settings-upgrade.sql`, after `party-bookings-upgrade.sql`. Existing values are copied. The old table is kept as `LocationSetting_Legacy` for checking; drop it by hand afterwards.
- A food order must cost more than the location's booking deposit. Rejected when the order is placed, again before any payment request, and shown on checkout and the booking page. Invalid payment requests no longer reach the gateway.
- Food order quantities: whole numbers from 1 to `OrderItem.MaxQuantityPerItem` (20). Rejected orders keep the customer's selections and show the message.
- Sign-in links: `/{slug}/{locationSlug}/login` links point to `Restaurants/LocationLogin` (the old `/Restaurants/Login` page was removed). `/{slug}/login` now resolves to the default location's login page. A location with the slug `login` would clash with this route.
- Each booking stores its own deposit (`Reservation.DepositAmount`) and cancellation charge (`Reservation.CancellationCharge`), fixed when it is made. Later changes to a location's settings do not change existing bookings. Existing bookings were backfilled from their paid deposit, or from the location's values when none was paid.
- The food rule is scoped: while a standard booking's deposit is unused, each food order must total more than the deposit, because the deposit is credited to the first order in full. Once it is used, later orders are not limited. Enforced when the order is placed, on checkout and before any payment request. Tradeoff to confirm: a customer cannot pay a small order out of the deposit and keep the rest for later; the existing partial-credit code could do that if the business prefers it.
- Known edge: a pending payment that expires frees its deposit again, so an earlier small order can then fail the rule at payment with a message. Customers place a new order in that case.
- Manual tests: open `/{slug}/{loc}/login` signed out and use "Sign in" in the header; open `/{slug}/login`; sign in from Bookings or Profile and come back; save a deposit of 250 on Manager Tables and check a 250 order is refused with a message; place a 600 order and check it is refused; a valid order above the deposit pays online; cancel a booking and check the refund is deposit minus the location's cancellation charge.

## Party bookings, table sizes and private dining rooms (2026-12-05)

- **Built:** No.
- Party sizes are set per location: the online limit, the family party minimum and the largest party (`LocationSetting`). Guests above the online limit need manager confirmation (status `AwaitingManagerConfirmation`); from the family party minimum the party is a family party. Their tables are held, no deposit is taken, and the manager confirms or declines on `/Manager/Reservations`. Confirm emails the guest; decline releases the tables.
- The most tables a large or family party may combine is set per location (`MaxCombinedTables`, default 4 for migrated locations). It was a code constant before.
- Table sizes and private room seats are set per location in `LocationSetting` (one row per size, plus the private range). Manager Tables page: "Booking settings" form. Nothing is hardcoded in code or in `Dining`; a location with no saved settings takes no bookings until its manager saves them.
- Private dining rooms (`Table.IsPrivateDining`) seat the location's private range (`PrivateDiningMinSeats` to `PrivateDiningMaxSeats`) and are offered first to family parties. They are not limited to the table sizes.
- A party can hold combined tables (up to 4) when no single table fits. `ReservationTable` holds every table of a booking; `Reservation.TableId` is the main table. Blocking checks, seating and completion use all held tables.
- Schema: new `LocationSetting` and `ReservationTable`; new `Reservation.Kind`, `Table.IsPrivateDining`, status `AwaitingManagerConfirmation`. CHECK rules are general only: seats at least 1, guests at least 1, known kinds. Existing databases: run `DineBook.Infrastructure/Database/DB-Schema/party-bookings-upgrade.sql` once. It copies the old `Location.TableCapacities` sizes into `LocationSetting`, gives each location the limits that were in force (10 / 20 / 40 / 20-40), then drops that column. It stops with no change if an existing row breaks a general rule.
- Not automated yet: no test project exists in this tree. Required tests are listed in testing.md (two locations with different limits and sizes).
- Not done: a confirmed large party cannot change its size online (the customer is told to call); a party is not split across two locations; the guest gets no email until the manager confirms.
- Manual test: see `testing.md` (Booking rows).

## Admin menu management; booking for customers only (2026-12-05)

- **Built:** No.
- Admin restaurant page: add and rename menu categories; edit a dish's name, description, price and category.
- Admin, manager and staff accounts see no "Book a table" links and are redirected from the booking page. Staff and manager booking management is unchanged.
- Admin dashboard no longer shows bookings.
- Manual test: as admin add a restaurant, location, category and dish, change its price, rename and move it; open a booking address as admin, manager and staff; book as a customer.

## Booking and payment flow fixes (2026-12-05)

- **Built:** No. Found by reading the code.
- Deposit page: a pending payment session is now tied to its booking, so it can no longer show on another booking's page. A booking whose deposit is paid goes to its details page.
- Checkout: a refused business rule shows its own message instead of the generic payment error.
- Booking details: a booking awaiting its deposit can be cancelled.
- Manual test: start a deposit for booking A, open booking B's deposit page (no pay button for A); cancel an unpaid booking; open the deposit address of a paid booking.

## Seeder: tables for larger parties (2026-12-05)

- **Built:** No.
- Sample locations had too few large tables (largest: 4 or 6 seats), so bigger parties found no free table. The development seeder now adds G1-G5 (4, 4, 6, 8, 10 seats) to each sample location, on new and existing databases.
- Manual test: restart in Development, then check free times for 4, 6, 8 and 10 guests at each location.

## Booking page redesign and real photos (2026-12-05)

- **Built:** No. `node --check` on `booking-summary.js` only.
- Booking page: photo header, restyled day chips, sticky action bar, free times reload automatically after a day or party-size change.
- Real Wikimedia Commons photos for 11 sample dishes and the restaurant pictures, with the old artwork as fallback ([image-credits.md](image-credits.md)). No database change.
- Manual test: open a booking page, change guests and date, check times reload; book through to deposit; check photos load and credits.

## Exception handling and validation: one place for unhandled errors, business rules on a shared filter (2026-12-05)

- **Built:** No. Not compiled in the agent environment. The developer builds on their own machine and runs the steps in testing.md, "Errors and validation (manual)".
- **Tests:** none executed. The repository has no automated test project (owner decision, testing.md), so the checks are manual. Static checks done: every new type's namespace is imported, brace and parenthesis counts balance in all changed files, and every page that lost a catch derives from `AppPageModel`.
- **Behaviour:**
  - A refused business rule on a form post now shows its message as a toast and redirects to the same page (without the `handler=` parameter). Before, 15 pages did this with their own `catch`; the page now looks the same, and the address bar no longer shows `handler=`.
  - An unhandled error on a JSON request returns ProblemDetails with a `traceId`, not an HTML page. An unhandled error on a page still shows the error page.
  - Telemetry errors (400, 403, 404, 413) are ProblemDetails with a `traceId`.
  - Each unhandled exception is logged once, with the trace id, method and path. Before, `UseExceptionHandler` logged nothing for JSON requests.
- **Changed:**
  1. **`Infrastructure/GlobalExceptionHandler.cs` (new).** `IExceptionHandler`. Logs once; JSON requests get ProblemDetails (422 for `DomainException`, 409 for `DbUpdateConcurrencyException`, 500 otherwise, with fixed text); other requests return false to the error page. An aborted request is not reported.
  2. **`Infrastructure/DomainErrorPageFilter.cs` (new).** `IPageFilter`, registered with `AddMvcOptions`. Handles a `DomainException` that escapes a POST handler: toast, redirect to the same page. GET is never handled, so no redirect loop.
  3. **`Infrastructure/AppPageModel.cs`.** `ReportBusinessRule(message)`, used by the filter.
  4. **`Startup.cs`.** `AddMvcOptions(... DomainErrorPageFilter)`, `AddProblemDetails()`, `AddExceptionHandler<GlobalExceptionHandler>()`, and the `Microsoft.AspNetCore.Diagnostics` using.
  5. **15 redundant `catch (DomainException ex) { ToastError(ex.Message); }` blocks removed**, in `Pages/Staff/Index`, `Staff/Orders`, `Staff/Dashboard`, `Staff/Reservations`, `Customer/Reservations` (2), `Admin/Restaurants/Manage` (5), `Reservations/Details` (3) and `Restaurants/Bookings` (1). The handler bodies are unchanged apart from the indentation.
  6. **`Pages/Telemetry/Collect.cshtml.cs`.** Error answers use `ProblemAnswer(status, title)` with a `traceId`.
  7. **Docs:** api.md (responses and errors, ProblemDetails table), architecture.md (errors and validation, four layers), security.md (what is logged and shown), codingrules.md (catch policy), testing.md (manual checks), projectstructure.md.
- **Intentional catches kept (39 `catch` sites in the code, reviewed):**
  - _Pages that show the form again (`Page()`) or set field errors:_ `Restaurants/Registration`, `Restaurants/Profile`, `Restaurants/Book` (2), `Admin/Restaurants/New`, `Reservations/Deposit`, `Admin/Users/Index`. These keep the typed values, which a filter cannot do.
  - _Pages that show a toast and reload data:_ `Manager/ManagerPageModel.RunAsync` (shared helper with a computed return route), `Admin/Restaurants/Manage` (reload after a failed add), `Admin/Payments` (refund, two catches).
  - _Recovery from the payment gateway:_ `Reservations/Details` (refund retry), `Admin/Payments` (refund unreachable, safe to retry), `Deposit` and `Checkout` (log, show a message), `Application/PaymentService` (8: refund id reused on a repeat, Cashfree unreachable, status read after a failure, webhook change that cannot be applied, deposit refund after an unconfirmed booking, email best-effort), `Payments/CashfreeGateway` (retry on a network blip).
  - _Best-effort side effects, so a saved change is never undone:_ `ReservationService` and `PaymentService` (email), `PaymentPaidEmailHandler` (receipt), `DomainEventDispatcher` (one subscriber's failure does not stop the others).
  - _Translation of a unique-key violation into a domain message:_ `RegistrationService`, `RestaurantAdminService`, `CustomerService` (`DbUpdateException`).
  - _Security and telemetry, which must not block the page:_ `SecurityMiddleware` (2), `Telemetry/Collect` (413 and 400 mapping; a failed save is logged, answered 204), `SecurityLogCleanupService` (retry each run).
  - _Parsing:_ `Application/Security/PasswordHasher` (`FormatException` means a wrong hash).
  - _Customer order list:_ `Reservations/Details` returns an empty list when a `DomainException` is thrown while reading orders.
- **Not changed, and why:**
  - _No controllers exist._ The app is Razor Pages. The JSON endpoints are page handlers, and the scripts in `wwwroot/js` expect 200 responses from them, so they keep their contracts. Changing `IsEmailAvailable` or `Search` to 400 ValidationProblemDetails would need changes to `email-availability.js` and `user-search.js` first.
  - _No generic `ModelState` filter._ Several handlers load page data after the check and before `Page()`, so a filter that returns early would show an empty page. The explicit checks stay.
  - _Development keeps the developer exception page_, by design, so ProblemDetails appear in production and staging only.
- **Measured:** nothing. No server, database or browser in the agent environment.
- **Not verified:** the C# build and the analyzer rules (`TreatWarningsAsErrors`, `latest-all`); whether `DomainErrorPageFilter` runs for page handlers (the Razor Pages `IPageFilter` path, to be confirmed in testing step 1); the ProblemDetails shape on a real 500; the trace id format behind a proxy.
- **Open items:** an automated test project (xUnit) would cover the filter, the handler and the validation rules. It needs an owner decision and a package, so it is not added here.
- **Files:** `DineBook.Web/Infrastructure/GlobalExceptionHandler.cs` (new), `DineBook.Web/Infrastructure/DomainErrorPageFilter.cs` (new), `DineBook.Web/Infrastructure/AppPageModel.cs`, `DineBook.Web/Startup.cs`, `DineBook.Web/Pages/Telemetry/Collect.cshtml.cs`, `DineBook.Web/Pages/Staff/Index.cshtml.cs`, `DineBook.Web/Pages/Staff/Orders.cshtml.cs`, `DineBook.Web/Pages/Staff/Dashboard.cshtml.cs`, `DineBook.Web/Pages/Staff/Reservations.cshtml.cs`, `DineBook.Web/Pages/Customer/Reservations.cshtml.cs`, `DineBook.Web/Pages/Admin/Restaurants/Manage.cshtml.cs`, `DineBook.Web/Pages/Reservations/Details.cshtml.cs`, `DineBook.Web/Pages/Restaurants/Bookings.cshtml.cs`, `docs/api.md`, `docs/architecture.md`, `docs/codingrules.md`, `docs/security.md`, `docs/testing.md`, `docs/projectstructure.md`, `docs/changelog.md`.

---

## Pictures: WebP, named by dish and restaurant, own sign-in pictures (2026-12-05)

- **Built:** No. Not compiled in the agent environment. The developer builds on their own machine and runs the steps in testing.md, "Pictures (local)".
- **Behaviour:** dish, restaurant, sign-in, register and administrator sign-in pictures are WebP. Each dish picture is named after its dish (`img/dishes/<photo name>.webp`), each restaurant's Location page uses `img/restaurant/<slug>.webp` when it exists and the shared `hero.webp` otherwise. Login, register and administrator sign-in each have their own picture. The administrator sign-in page now has a picture panel, like the other sign-in pages.
- **Changed:**
  1. **SVG removed from pictures.** 47 SVG picture files were deleted, after a WebP was made for each: 44 dish files (including `default`), `auth/signin`, `auth/register` and `restaurant/hero`. The SVG favicon (`favicon.svg`) was deleted and its link removed from the shared layout; `favicon.ico` remains. The `image/svg+xml` compression addition in `Startup.cs` was removed.
  2. **New WebP files.** Created by `DineBook.Web/tools/make-images.py`: 44 dish files (names taken from `DiningSeeder.cs`, list in `tools/dish-list.json`), 3 auth files (`signin`, `register`, `admin-login`, new), 3 restaurant files (`hero`, `spice-route`, `chai-co`).
  3. **References updated.** `DiningSeeder` builds `.webp` paths for new databases. `site.css` uses WebP for the auth and hero backgrounds, adds `.auth-media--admin`, and reads a per-restaurant hero through `--venue-image`. `Location.cshtml` chooses the restaurant's picture by slug (checked in the web root). The default dish image is `default.webp` in `_MenuGrid`, `Details` and `Location`. `Admin/Login.cshtml` now uses the auth split layout with the admin picture.
  4. **Database.** `DB-Schema/image-update.sql` changes `MenuItem.ImageUrl` and `OrderItem.ImageUrl` from `.svg` to `.webp` for `/img/dishes/` paths only. Idempotent, in a transaction.
- **Not done, and why:**
  - **Real photographs are not included.** The pictures are generated placeholders (colour, shape and the dish or restaurant name). No photographs were available in the agent environment and none were downloaded. To use real photos, follow testing.md, "Pictures (local)". The name is the link, so the same file names work.
  - **Flag icons are still SVG** (24 files, `img/flags/`). They use large path sets, and no SVG renderer is available in the agent environment, so they could not be converted. The conversion command and the one-line change are in testing.md.
  - **Inline icons are not picture files** (`Icons.Svg`, drawn inline in the HTML). They are unchanged.
- **Tests run:**
  - `python3 tools/make-images.py`: ran, wrote 50 WebP files. Two samples viewed at full size (a dish card and the administrator sign-in picture). Not yet checked at the size they are shown on the pages.
  - Text search of the project's own files: no remaining references to the removed SVG pictures, except the flag icons above.
  - Not run: the .NET build, the SQL script, the pages in a browser, and the layout on a phone.
- **Not verified:** the pages and the sign-in, register and administrator sign-in layouts in a browser; the per-restaurant hero (it only changes when a file named after a restaurant's slug exists); the database script on a real database.
- **Files:** `DineBook.Web/tools/make-images.py`, `DineBook.Web/tools/dish-list.json`, `DineBook.Web/wwwroot/img/dishes/*.webp`, `DineBook.Web/wwwroot/img/auth/*.webp`, `DineBook.Web/wwwroot/img/restaurant/*.webp`, `DineBook.Web/wwwroot/css/site.css`, `DineBook.Web/Pages/Admin/Login.cshtml`, `DineBook.Web/Pages/Restaurants/Location.cshtml`, `DineBook.Web/Pages/Shared/_MenuGrid.cshtml`, `DineBook.Web/Pages/Reservations/Details.cshtml`, `DineBook.Web/Pages/Shared/_Layout.cshtml`, `DineBook.Web/Startup.cs`, `DineBook.Infrastructure/Database/DiningSeeder.cs`, `DineBook.Infrastructure/Database/DB-Schema/image-update.sql`, `docs/architecture.md`, `docs/database.md`, `docs/projectstructure.md`, `docs/testing.md`, `docs/changelog.md`.

---

## Real user monitoring and performance dashboard (2026-12-05)

- **Built:** No. The .NET SDK, SQL Server and a browser are not in the agent environment, so nothing was compiled, migrated, or run in a browser. What was run: the browser script with Node (see Tests). What was checked by reading: the C# and Razor code (usings, types, DTO names against the JSON the script sends). The developer runs `dotnet build`, the SQL script, and the steps in testing.md, "Real user monitoring (local)".
- **Behaviour:** new. Browser performance samples are collected for each sampled page view, stored, and shown to administrators. No existing page, route, or payment flow changed. The layout adds two data attributes to `<body>` and one deferred script, only when monitoring is on.
- **Changed:**
  1. **Browser collector (`wwwroot/js/rum.js`).** Observers for LCP, FCP, CLS and INP (`PerformanceObserver`), navigation timing for TTFB and page load, a wrapper around `fetch` that times same-site requests and records their status (the wrapper does not read response bodies), and listeners for uncaught errors and unhandled rejections. One batch per page view, sent with `sendBeacon` when the page is first hidden or closed. API timings and errors are buffered and sent every 60 seconds. Sampling is decided once per page view (`Monitoring:SampleRate`). Nothing is sent with Do Not Track on. Duplicate errors are not sent twice.
  2. **Telemetry endpoint (`Pages/Telemetry/Collect`).** `POST` only, anonymous, `[IgnoreAntiforgeryToken]`, with the checks in security.md: JSON only, same-site `Origin`, 16 KB cap, field checks, and a `telemetry` rate limit of 300 per minute per address. Returns 204 for a well-formed batch, even when the write fails. Logs the exception type only.
  3. **Validation (`PerformanceService.RecordAsync`).** Each value is checked on its own: routes and paths against a pattern, handlers against letters and digits, methods against GET and POST, status 0 to 599, timings 0 to 120000 ms, CLS 0 to 10, and error text cut to 300 characters with web and e-mail addresses removed. Batch lists are capped at 25 API calls and 10 errors.
  4. **Storage.** Three tables: `PageViewMetric`, `ApiCallMetric`, `ClientScriptError`. Entities, EF configurations, DbSets, and `DB-Schema/performance-monitoring.sql` (idempotent). No EF migration, as the project does not use them.
  5. **Dashboard (`/Admin/Performance`).** Overview averages, daily trend, slowest and fastest pages by a chosen metric, a page table, an API table (slowest endpoints, failure rate), paged recent page views, and the 20 latest script errors. Date range (default 7 days, up to 90) and route filter. Averages only: the 75th-percentile values that Core Web Vitals assessments use are not computed.
  6. **Retention.** `SecurityLogCleanupService` also deletes samples older than `Monitoring:RetentionDays` (default 30), every six hours.
  7. **Options (`Monitoring` section).** `Enabled`, `SampleRate` (0 to 1), `RetentionDays` (1 to 365), validated at startup.
- **Tests run:**
  - `node --check DineBook.Web/wwwroot/js/rum.js`: syntax OK.
  - `node DineBook.Web/tools/test-rum.js`: 14 tests passed (Node 22, stub browser, real script). Covers: no run without the attribute; no run with Do Not Track on, or with sampling at 0; one page payload per view; route only; masking of ids and of query values; cross-site and telemetry requests not timed; a failed request recorded as status 0 with the error still reaching the caller; LCP after input ignored; FCP; CLS session windows and input exclusion; INP slowest interaction; duplicate and opaque script errors dropped; errors sent without addresses.
  - Not run: the .NET build, unit or integration tests, the SQL script, the endpoint, the dashboard, the rate limit, and any browser test.
- **Measured:** no server or database figures, because neither runs here. `rum.js` is 12,072 bytes raw, 3,781 bytes gzip and 3,213 bytes Brotli at maximum quality (zlib). The server compresses static files at Brotli's Fastest level, so the served size is a little larger than the Brotli figure. Per page view the script sends one `sendBeacon` when the page is hidden. A 60-second timer sends only when there is data.
- **Not verified:** the C# build and the analyzer rules (`TreatWarningsAsErrors` with `latest-all`). Only a build can show warnings. Real browser behaviour of the observers. Dashboard results on real data. The rate limit. Whether the production proxy forwards `Origin` and `Host` unchanged (the endpoint compares them).
- **Known limits:**
  - A page that stays open without being hidden is not reported until it is hidden or closed.
  - The values are the browser's own, not the Chrome User Experience Report, so they will not match Google's field data.
  - Server-side database query counts and times are not collected in this step. Only the browser's view of API response time is.
  - `database-creation.sql` does not list `SecurityEvent`, so it is already behind the incremental scripts. This step does not change it: the performance tables are in `performance-monitoring.sql`.
- **Files:** `DineBook.Web/wwwroot/js/rum.js`, `DineBook.Web/tools/test-rum.js`, `DineBook.Web/Pages/Telemetry/Collect.cshtml`, `DineBook.Web/Pages/Telemetry/Collect.cshtml.cs`, `DineBook.Web/Pages/Admin/Performance/Index.cshtml`, `DineBook.Web/Pages/Admin/Performance/Index.cshtml.cs`, `DineBook.Web/Dtos/TelemetryBatchDto.cs`, `DineBook.Web/Dtos/PerformanceQuery.cs`, `DineBook.Web/Pages/Shared/_Layout.cshtml`, `DineBook.Web/Pages/Shared/_SidebarNav.cshtml`, `DineBook.Web/Startup.cs`, `DineBook.Web/Infrastructure/SecurityLogCleanupService.cs`, `DineBook.Web/appsettings.json`, `DineBook.Application/Services/PerformanceService.cs`, `DineBook.Application/Services/Interface/IPerformanceService.cs`, `DineBook.Application/Configuration/MonitoringOptions.cs`, `DineBook.Application/Configuration/MonitoringOptionsRegistration.cs`, `DineBook.Application/DependencyInjection/IServiceCollectionExtensions.cs`, `DineBook.Domain/Entities/PageViewMetric.cs`, `DineBook.Domain/Entities/ApiCallMetric.cs`, `DineBook.Domain/Entities/ClientScriptError.cs`, `DineBook.Infrastructure/Database/ApplicationDbContext.cs`, `DineBook.Infrastructure/Database/Configurations/PageViewMetricConfiguration.cs`, `DineBook.Infrastructure/Database/Configurations/ApiCallMetricConfiguration.cs`, `DineBook.Infrastructure/Database/Configurations/ClientScriptErrorConfiguration.cs`, `DineBook.Infrastructure/Database/DB-Schema/performance-monitoring.sql`, and the docs `api.md`, `database.md`, `security.md`, `architecture.md`, `projectstructure.md`, `prd.md`, `testing.md`.

---

## Network and infrastructure performance: compression, cache headers, dependencies (2026-12-05)

- **Built:** No. The .NET SDK is not in the agent environment, so nothing was compiled. The developer runs `dotnet build` on the Mac, then the Network checks in testing.md on the server.
- **Behaviour:** SVG responses are now compressed. Signed-in pages and anonymous pages now get a default `Cache-Control` where they had none. No page, route, form or payment flow changed.
- **Changed:**
  1. **SVG compression (`Startup.cs`).** The framework's default compressible types do not include `image/svg+xml`. It is added, so the 72 SVG files (dish artwork, icons, favicon) are compressed. Measured with zlib: 257,979 bytes raw, 68,237 bytes Brotli, 68,646 bytes Gzip.
  2. **Default Cache-Control for dynamic pages (`SecurityHeaders.cs`).** A response that sets no `Cache-Control` gets `no-store` when the visitor is signed in (shared restaurant terminals keep no copy) and `private, no-cache` otherwise. Responses that set their own header (`/Admin/Users`, `/Restaurants/Registration`) are unchanged, and static files keep the headers from `Startup.CacheControlFor`.
  3. **Unused package removed (`DineBook.Infrastructure.csproj`).** `SixLabors.ImageSharp` 3.1.12 had no references in any `.cs` or `.cshtml` file. Nothing else depended on it. Removed.
- **Checked, no change needed:**
  - Brotli and Gzip are already registered, Brotli first, and run before static files. Fonts (`woff2`) and images are not in the compressible list.
  - Versioned CSS and JavaScript (`asp-append-version`) are cached for a year, `/img/` and `/fonts/` for a day, the rest for an hour.
  - Every local JavaScript file is referenced by at least one page. Every NuGet package other than ImageSharp is used (`Microsoft.Extensions.Http`, `Options.ConfigurationExtensions`, `Configuration.Abstractions`, `EntityFrameworkCore.SqlServer`, `RuntimeCompilation` for development, the analyzers).
  - There are no npm packages (no `package.json`), so there is nothing to prune on that side.
  - Third-party scripts: only the Cashfree SDK (`sdk.cashfree.com`) is loaded, and only on the checkout and deposit pages, with `defer`. It is payment-critical and stays where it is. Nothing else is loaded from another origin.
  - Local scripts are `defer` except `boot.js` (346 bytes, sync in the head on purpose so the page class is set before first paint).
  - Pages are server-rendered Razor Pages. No framework is involved, so no SSR or SSG change is needed.
- **Measured (zlib, not the server):** The JavaScript and CSS files were not changed, so their sizes are the same as before. For reference, `site.css` 66,738 bytes raw, 12,738 gzip, 14,082 Brotli. `bootstrap.min.css` 232,803 raw, 30,665 gzip, 33,206 Brotli. `bootstrap.bundle.min.js` 80,721 raw, 23,799 gzip, 24,464 Brotli.
- **Not done, and why:** no minification or bundling. The project has no build pipeline for it, and adding one would be a new architecture. No tree-shaking of `site.css` or Bootstrap: no tool is in the repo, and removing rules without a visual check is risky. No SRI on the Cashfree SDK: the SDK version changes on the vendor's side, so a fixed hash would break payments. No CDN: the site is not behind one in the repo, and authenticated pages must not be cached at the edge.
- **Files:** `DineBook.Web/Startup.cs`, `DineBook.Web/Infrastructure/SecurityHeaders.cs`, `DineBook.Infrastructure/DineBook.Infrastructure.csproj`, `docs/architecture.md`, `docs/security.md`, `docs/testing.md`, `docs/changelog.md`.
- **Not verified:** the .NET build, the `Content-Encoding` and `Cache-Control` headers on a running server, and the pages' behaviour with the new headers. Hosting and proxy settings are not in this repo, so a proxy that compresses on its own would double-compress; the Network checks in testing.md are how to see that.

---

## Remaining bottlenecks: cart totals, admin dashboard queries (2026-12-05)

- **Built:** No. Not built in the agent environment. The developer builds the solution and the frontend on their localhost Mac (`dotnet build`) and runs the manual tests Pre-order cart and Admin dashboard in testing.md before release. Backend code was checked by reading it, not compiled. The JavaScript was run in headless Chromium (see Measured).
- **Behaviour:** unchanged. Same counts, same recent lists (the newest 10 of each), same cart totals and limits.
- **Changed:**
  1. **Cart totals (`menu-cart.js`).** The count and subtotal are now running totals, updated by each quantity change, instead of a loop over every chosen dish on each change. Money is kept in whole paise, so repeated additions and removals cannot drift from the rupee amounts the server calculates.
  2. **Admin dashboard counts (`PlatformMonitorService.GetStatsAsync`).** Six sequential counts became four queries: restaurants (total and active) and users (total and customers) each come from one grouped query. Bookings today and placed orders are still single counts.
  3. **Admin dashboard lists (`PlatformMonitorService`, `IPlatformMonitorService`, `Admin/Dashboard`).** The dashboard loaded 50 rows per list (with restaurants, items and payments) and kept 10 in C#. The query now takes exactly the rows shown (`take` = 10), capped at `MaxRows` (50) by the service, so each list loads 10 rows.
- **Measured:**
  - Cart: the same 35 browser steps as the original `menu-cart.js` (git HEAD) gave identical DOM after every step (0 differences), including the 99.99 and 180.50 prices. Final cart: subtotal 2,399.81 + tax 431.97 + fee 10.00 = 2,841.78.
  - Search: loaded, failed and cached states were rechecked after the change, with the same results as before.
  - Backend: not measured (no build, no database in the agent environment). Expected effect: 6 to 4 count queries on the dashboard; 50 to 10 rows loaded for each recent list.
- **Files:** `DineBook.Web/wwwroot/js/menu-cart.js`, `DineBook.Application/Services/PlatformMonitorService.cs`, `DineBook.Application/Services/Interface/IPlatformMonitorService.cs`, `DineBook.Web/Pages/Admin/Dashboard.cshtml.cs`, `docs/testing.md`, `docs/changelog.md`.
- **Not verified:** the .NET build, and the dashboard against a real database.
- **Still open:** other full-entity loads on customer and staff pages (for example `PaymentService` and `CustomerService` list queries) were not reviewed in this step.

## Front-end rendering: pre-order cart and admin user search (2026-12-05)

- **Built:** No. The .NET solution was not built in the agent environment. The developer builds on their localhost Mac (`dotnet build`) and runs the manual tests Pre-order cart and Admin user search in testing.md before release. The JavaScript was checked with `node --check` and run in headless Chromium (see Measured).
- **Behaviour:** unchanged for guests and staff. Same totals, same limit of 1 to 20 per dish, same default-image fallback, same search rules (2 characters, 300 ms wait, 8 per page). Nothing is shown before the server answers, so there are no optimistic updates.
- **Changed:**
  1. **Pre-order cart (`menu-cart.js`).** Before, every change emptied the cart list and rebuilt every row, with new elements, image, error listener and buttons, and each change searched the page for the dish card. Now a dish's row is built once, when the dish is first chosen. Later changes update only that row's quantity and line total. A row is removed when its quantity reaches 0, and a new row is put in the order the dishes were chosen. The card controls are looked up once at start-up. Cart thumbnails also use `decoding="async"`.
  2. **Admin user search (`user-search.js`, `site.css`).** While the first page loads, three placeholder rows (`.suggest-skel`, hidden from assistive technology) keep the panel's size, and the panel is `aria-busy` until the reply arrives. A page already answered for the same term is shown at once, without placeholders. A failed request empties the panel, so no placeholder or old row is left. The status line still says "Searching…" for screen readers. The placeholders pulse; the animation stops under `prefers-reduced-motion`.
  3. **Menu chips (`menu-chips.js`).** The chip for the section under the sticky bar was found by measuring every section on each scroll frame. Now the section positions are read once and again only when the layout changes (resize, or a size change seen by a `ResizeObserver`); each scroll frame compares the cached positions with the scroll position. Chip clicks, the bottom-of-page rule and the highlight in gaps between sections are unchanged.
- **Measured (headless Chromium, harness pages that copy the real markup; the harness is not kept in the repo):**
  - Cart: the original `menu-cart.js` (git HEAD) and the new one were run through the same 35 steps (adds, +, −, Remove, the cap at 20, re-adding a dish, changing order). The DOM matched after every step (0 differences). Totals were checked by hand (for example, the final cart in the test: subtotal 2,399.81 + 18% tax 431.97 + 10.00 fee = 2,841.78).
  - Row identity: after two other dishes changed, the existing rows were the same elements, so they were updated, not rebuilt.
  - Search: loading (3 placeholders, panel busy, "Searching…"), loaded (results, placeholders removed, busy cleared), failed (no rows, "Suggestions are unavailable right now."), an older reply ignored while a newer term loads, and a cached term shown without placeholders (checked after the reply, not during the flash).
  - Thumbnails: a photo that cannot load falls back to the default image.
  - Menu chips: the original and new scripts were compared at 111 scroll positions (forward and back sweeps, gaps between sections, the short last section, a chip click, a resize). The highlighted chip matched at every position. Layout reads during 60 scroll steps: 318 before, 6 after.
- **Images:** no change beyond `decoding="async"` on the cart thumbnails. These were already in place and were checked in the code: AVIF/WebP `<picture>` with srcset, explicit width and height, the first dish eager with high fetch priority, the others `loading="lazy"`, deferred scripts.
- **Not changed, and why:** list virtualization (the server already pages long lists to 200 rows or fewer, and the cart holds only the dishes chosen); optimistic updates for orders, payments, bookings and staff actions (a wrong temporary state there could show a price, table or status that the server then rejects).
- **Files:** `DineBook.Web/wwwroot/js/menu-cart.js`, `DineBook.Web/wwwroot/js/user-search.js`, `DineBook.Web/wwwroot/js/menu-chips.js`, `DineBook.Web/wwwroot/css/site.css`, `docs/architecture.md`, `docs/testing.md`, `docs/changelog.md`.
- **Not verified:** the .NET build, and the real pages on a server with Bootstrap and the real data (the harness reproduced the markup, not the full page).
- **Remaining bottlenecks (front end):** none open after the 2026-12-05 cart and dashboard entry above.

## A booking is confirmed only when its deposit is paid (2026-12-05)

- **Built:** No. Not built or run in the agent environment. The developer builds on their localhost Mac (`dotnet build`) and runs the new manual tests in testing.md before release.
- **Behaviour before:** a booking was confirmed and emailed at once, and held the table, even if the deposit was never paid.
- **Behaviour now:** when a deposit is required (`Dining:BookingAdvance` above 0), a new booking is saved as `PendingPayment`. It holds no table, sends no confirmation email, cannot take food orders and cannot be seated.
  1. **Paid:** the deposit is marked paid (Result page, webhook or status check). Under the booking lock, `PaymentService.ConfirmPaidDepositAsync` checks that the table is still free. If it is, the booking is confirmed and the confirmation email is sent.
  2. **Not paid:** the customer leaves the payment screen, or the payment fails. The booking stays `Awaiting deposit` and the customer can pay again or cancel it from My dining. The Result page warns that the table is not booked yet.
  3. **Table taken meanwhile:** if another booking took the table, or the customer cancelled while paying, the booking is released and the deposit is refunded in full (`RefundAsync`, refund email). A cancellation fee is not charged in this case.
  4. **Late payment:** after 30 minutes (`ReservationRules.DepositWindow`) the deposit page refuses the payment, and a pending booking no longer blocks that guest's other bookings at the same time.
  5. **Cancel while pending:** no refund and no cancellation email, because nothing was paid or confirmed.
- **Files:** `DineBook.Domain` (`ReservationStatus.PendingPayment`, `Reservation.AwaitDeposit/ConfirmDeposit/ReleaseUnpaid/CanCustomerCancel`, `ReservationRules.DepositWindow`), `ReservationService` (`BookAsync`, `CancelAndNotifyAsync`), `PaymentService` (`MarkPaidAsync`, `GetOrderStatusAsync`, `CreateDepositUnderLockAsync`, `ConfirmPaidDepositAsync`, `DecideDepositAsync`, `TableTakenAsync`), Web pages (My dining, booking details, Result page) and `StatusBadge`. The SQL check constraint `CK_Reservation_Status` now allows `PendingPayment`.
- **Existing databases:** the check constraint is changed in the create script only. Run this once on a database created before this change:
  ```sql
  ALTER TABLE dbo.Reservation DROP CONSTRAINT CK_Reservation_Status;
  ALTER TABLE dbo.Reservation ADD CONSTRAINT CK_Reservation_Status CHECK (Status IN (N'Confirmed', N'Seated', N'Completed', N'Cancelled', N'NoShow', N'PendingPayment'));
  ```
- **Known limits:** two customers can both book the same free table while both bookings wait for their deposits. The first deposit to be paid takes the table; the second is refunded. The availability list does not show a waiting booking as taken.
- **Not verified:** the build, the manual tests in testing.md, and the Cashfree sandbox flow end to end.

## Backend and database performance (2026-12-05)

- **Built:** No. This change was not built or run in the agent environment. The developer builds the solution on their localhost Mac (`dotnet build`) and runs the manual tests in testing.md (My dining bills, Security summary) before release.
- **Behaviour:** unchanged. Routes, pages, amounts, the advance rule (`PaymentService.AllocateAdvance`) and the security rules are the same. Only the number of queries, the indexes and the retry policy changed.
- **Changed:**
  1. **N+1 on My dining.** `Customer/Reservations` called `GetReservationBillAsync` once per booking, about five queries each. New `IPaymentService.GetReservationBillsAsync` loads the orders and deposit sums for all bookings in a fixed number of queries. The single-booking bill uses the same code (`BuildBill`).
  2. **Missing indexes.** SQL Server does not index foreign keys, and these columns are filtered on by the customer, bill, advance and refund queries without an index: `Reservation.ApplicationUserId`, `Orders.ReservationId`, `Orders.(RestaurantId, CreatedDateTime)`, `OrderItem.OrderId`, `Payment.OrderId`, `Payment.ReservationId`. Added to `ddd-domain-migration.sql` and to the EF configurations (`ReservationConfiguration`, `OrdersConfiguration`, `OrderItemsConfiguration`, `PaymentConfiguration`).
  3. **Security summary.** `SecurityService.GetSummaryAsync` read the last 24 hours twice (total and blocked). It now makes one query.
  4. **Retry policy.** `EnableRetryOnFailure` was 10 tries with a 30 s delay cap, so a database outage could hold one web request for minutes. It is now 3 tries with a 5 s cap. Every transaction already runs inside `CreateExecutionStrategy`, so retries stay safe.
- **Existing databases:** the new indexes are in the create script only. A database created before this change needs them added once, by hand:
  ```sql
  CREATE INDEX IX_Reservation_ApplicationUserId ON dbo.Reservation (ApplicationUserId);
  CREATE INDEX IX_Orders_ReservationId ON dbo.Orders (ReservationId);
  CREATE INDEX IX_Orders_Restaurant_CreatedDateTime ON dbo.Orders (RestaurantId, CreatedDateTime);
  CREATE INDEX IX_OrderItem_OrderId ON dbo.OrderItem (OrderId);
  CREATE INDEX IX_Payment_OrderId ON dbo.Payment (OrderId);
  CREATE INDEX IX_Payment_ReservationId ON dbo.Payment (ReservationId);
  ```
- **Checked, not changed:**
  - Cashfree (20 s) and Brevo (15 s) clients already have timeouts and use `IHttpClientFactory`. Only status reads retry (3 attempts). Order creation and refunds are not retried, to avoid duplicate charges.
  - `DbContext` is scoped, and SQL connection pooling is the ADO.NET default. `AddDbContextPool` was not adopted: it needs a review of the context's constructor and state.
  - One `DbContext` cannot run queries in parallel (`Task.WhenAll` on it is not allowed). The admin dashboard counts therefore stay sequential.
  - Staff and admin lists still load whole entities, including `ApplicationUser.PasswordHash` through `Include(r => r.Customer)`. Moving them to DTO projections changes page models, so it is left for a later change.
  - `FoodOrderService.PlaceOrderAsync` reads the table's location in a separate query. Merging it would change a query that ignores the soft-delete filter, so it is left as is.
- **Not verified:** the build, the manual tests in testing.md, the runtime query counts, and whether SQL Server uses the new indexes (check the execution plans after the change).

## Documentation audit against the code (2026-12-05)

- **Method:** every documentation file was compared with the source (routes and handlers, `Startup`, security code, services, entities, EF configuration, SQL script, options, project files). No .NET SDK was available, so nothing was built or run.
- **Corrected:**
  - `/Admin/Restaurants/{id}` is `/Admin/Restaurants/Manage/{id}`.
  - `/{slug}` redirects to the default location (it is not a restaurant page); `/` redirects a signed-in customer.
  - `/customer` and `/{slug}/Orders` only redirect.
  - The webhook returns 200 for ignored events and amount mismatches, and has no timestamp window (the old "Webhook timestamp window." line in `prd.md` was an unfinished note).
  - Rate limits apply to specific pages (list in `api.md`), not to all booking and payment pages.
  - Audit, cascade and soft-delete wording in `database.md` (only `Table` and `MenuItem` are soft-deleted; EF cascade settings differ from the SQL script).
  - Project descriptions: `Domain` references `Common`; `Common.IDomainEvent` is unused; project build rules differ per project.
  - The sign-in entry below said `/{slug}/Login` forwards and that both sign-in pages share one `LoginModel`. Neither is true now (see the next list).
- **Added:** startup validation and fail-fast settings, `Compression:CompressHtmlOverHttps`, cookies (`DineBook.Location`, `DineBook.Restaurant`), CSP and header details, honeypot form list, Cashfree URLs and timeout, a status table in `prd.md`, a dependency list, `tools/optimize-images.sh`, the image helper and static-file caching, agents routing improvements.
- **Code and documentation discrepancies found (code was not changed):**
  1. **`/Restaurants/Login` does not exist.** `Restaurants/Login.cshtml(.cs)` was deleted in commit `8c7a349`, but `SignInRedirect` (`/{slug}/login`), `_Layout.cshtml`, `_RoleNav.cshtml`, `Registration.cshtml`, `Restaurants/Bookings`, `Profile`, `OrderDetails` still link or redirect to it. By static analysis a signed-out visit to `/Customer`, `/{slug}/Bookings` and similar will not reach a sign-in page. Not confirmed at runtime.
  2. `DiningOptions.FreshBookingAdvanceMustExceed` (500) is declared with a comment saying it is validated, but nothing uses it.
  3. `SixLabors.ImageSharp` is referenced by `DineBook.Infrastructure` but no code uses it.
  4. `DineBook.Common/Domain/IDomainEvent` is unused; the live interface is `DineBook.Domain/Abstractions/IDomainEvent`.
  5. `DineBook.Email/README.txt` and comments in `EmailServiceCollectionExtensions.cs` and `DineBook.Web.csproj` still mention `DineBook.API`, which does not exist; the README also names an `Admin:ApiKey` no code reads.
  6. `/Admin/Login.OnGet` is synchronous and `Webhook`, `Admin/Logout` and `Error` do not derive from `AppPageModel`, against `codingrules.md` (kept as the rule; exceptions listed there).
  7. A comment in `PaymentService.GetOrderStatusAsync` mentions a "reaper"; no such job exists.
  8. `.githooks` in the repository root is a text file that holds a shell command which would write `.githooks/pre-push`; it is not a hook folder, and `core.hooksPath` is not set by the repository.
  9. `PaymentService` is registered under the comment "Legacy single-product payment flow" although it is the only payment service.
  10. `Payment.IdempotencyKey` is NOT NULL but its unique index is filtered on NOT NULL.
- No source code changed.

## Documentation corrected and tidied

- Fixed: script sources in the security policy, internet requirements, the `/{slug}/Orders` redirect, which entities are audited.
- Added column types, form fields and responses. Removed repeated text. Older entries moved to `changelog-archive.md`.
- No source code changed.

## Documentation updated with owner notes

- Admin password reported changed; the long rotation steps in `security.md` are replaced by a short note.
- Recorded: new database, so no old migration scripts; no automated tests for now; API project planned later.
- No source code changed.

## Documentation moved to `docs/`

- Added `docs/`: prd, architecture, database, projectstructure, api, codingrules, security, testing, changelog, agents. Root `AGENTS.md` points to `docs/agents.md`.
- Moved: `architecture.md` (security and authorization parts to `security.md`), `CHANGES.md` (now this file), `PHASE-0-SECRETS.md` (into `security.md`), and `README.md` details into the files above.
- No source code changed.

## Sticky menu navigation

- **Navbar and chip bar stick together:** the customer header is `position: sticky; top: 0`, and the chip bar (`menu-chips-sticky`) sticks just below it (`--menu-top`, set by `menu-chips.js` from the header's height). Section scroll offsets include both bars (`--menu-nav-h`).
- **Click a chip:** smooth scroll to its section, stopping just below the bar. The URL is never changed: no `#menu-section-N` hash is written, and the page does not scroll on load.
- **Scrolling:** the chip of the section under the bar is highlighted and kept in view in the chip row (only the row scrolls sideways). The highlight pauses while a chip-click scroll runs, so it does not flicker through the chips in between. The last chip is highlighted at the page bottom.
- **Offset:** `menu-chips.js` writes the bar's height to `--menu-nav-h` (also on resize); `.menu-section` uses it for `scroll-margin-top`. The fixed 8rem/1rem margins are removed.
- **Pre-order ids** changed from `cat-N` to `menu-section-N`, same as the menu page. Reduced-motion users get an instant scroll.
- **Not compiled or run in the app.** Checked in a browser on static markup at 1000px and 390px wide. Check on the real pages: chip click, scroll up and down, hash link, the cart still sticky beside the menu.
- Files: `wwwroot/js/menu-chips.js`, `wwwroot/css/site.css`, `Pages/Shared/_MenuGrid.cshtml`, `Pages/Reservations/Details.cshtml`.

## Menu and pre-order card layout

- **Menu page and pre-order section** now share one look: round category chips on top, an accent-coloured heading per category, and a card grid. The pre-order cards have a round **+** on the photo that becomes a − / count / + stepper once a dish is added. The cart is unchanged.
- **No search box.** It is removed from the pre-order section (and its code from `menu-cart.js`); the old pill-style category bar is replaced by the chips, which use `menu-chips.js` (highlights the section on screen). On the pre-order page the chip row stays at the top while scrolling.
- **Default image:** a dish or category with no photo, or whose photo fails to load, shows `wwwroot/img/dishes/default.svg` (menu, pre-order, chips, cart thumbnails, location page). `img-fallback.js` swaps a failed `img[data-fallback]` to that image; the letter tile is only a last resort if the default also fails.
- **Not changed:** services, entities, DineBook.API, DineBook.Tests. No migration.
- **Not compiled or tested here** (no .NET SDK). The card, chip and + button layout was checked in a browser on static markup with `site.css`. Check: menu and pre-order pages with a dish that has no image, one with a broken image URL, adding and removing dishes, the cart totals, chip highlight on scroll, narrow phone width.
- Files: `Pages/Shared/_MenuGrid.cshtml`, `Pages/Restaurants/Menu.cshtml`, `Pages/Restaurants/Location.cshtml`, `Pages/Reservations/Details.cshtml`, `wwwroot/js/menu-cart.js`, `img-fallback.js`, `wwwroot/css/site.css`.

## Booking and payment UI/UX

- **Fixed:** Book page showed the buttons of both steps at once (`d-flex` overrode `hidden`). Changing guests or date now hides the old times until Show times is selected. Booking details showed an empty Name (`FindOwnBookingAsync` now includes the customer). The payment result header uses the payment's restaurant.
- **Redesigned:** Book, Deposit, Payment result (deposit and food wording differ), Booking details, and My dining (upcoming first, then past and cancelled; Pay deposit button).
- **Not compiled or tested here** (no .NET SDK, no database).

## Sign-in addresses

- **Customers, staff and managers sign in at `/{restaurantSlug}/{locationSlug}/login`** (page `Restaurants/LocationLogin`). The restaurant must be active and the location must be one of its open locations, otherwise "not found". A customer returns to that location after signing in (or to `ReturnUrl`).
- **Administrators sign in at `/admin/login`** (page `Admin/Login`, now the real page instead of a redirect). The shared `/Login` page is removed. Both pages use the same `LoginModel`: with no restaurant in the address it signs in administrators only; with one it signs in that restaurant's accounts only.
- **Old `/{slug}/Login`** (superseded: the forwarder page no longer exists, see the 2026-12-05 audit above) was meant to forward to the restaurant's default location sign-in, with `ReturnUrl` and `Denied` kept. Pages that only know the restaurant (profile, bookings, header links) use it; pages that know the location (book, booking details, deposit) link straight to the location sign-in.
- **Not signed in / access denied:** the cookie handler no longer uses one `LoginPath`. `SignInRedirect` sends `/Admin/...` to `/admin/login`, other pages to the account's or last-opened restaurant's sign-in, and a visitor with no known restaurant to `/`. Sign-out sends staff and managers to their restaurant's sign-in and administrators to `/admin/login`.
- **Lowercase addresses:** the three sign-in routes are declared in lowercase (`/admin/login`, `/{slug}/{locationSlug}/login`, `/{slug}/login`), so links and redirects the app generates show the lowercase form. Matching is case-insensitive, so `/Admin/Login` still works.
- **Not changed:** `/{slug}/Registration` stays at the restaurant address. Accounts still belong to a restaurant, not a location.
- **Not compiled or tested here.** Check: `/admin/login` signs in an admin and refuses a customer; `/{slug}/{location}/login` signs in a customer, staff and manager, and refuses an admin; `/{slug}/login` forwards; opening `/Staff` or `/Customer` signed out lands on a sign-in; a wrong location slug gives "not found".
- Files: `Pages/Login.cshtml(.cs)` (view removed, model kept), `Pages/Admin/Login.cshtml` (stub removed), `Pages/Restaurants/LocationLogin.cshtml` (new address), `Pages/Restaurants/Login.cshtml(.cs)` (now the forwarder), `Infrastructure/SignInRedirect.cs` (new), `Infrastructure/AppPageModel.cs`, `Startup.cs`, `Pages/Logout.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml`, `Pages/Reservations/Details.cshtml.cs`, `Deposit.cshtml.cs`, `Pages/Restaurants/Book.cshtml(.cs)`, `README.md`, `architecture.md`.

Older entries: [changelog-archive.md](changelog-archive.md).

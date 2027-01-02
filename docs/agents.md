# DineBook - Rules for AI Agents

Work like a disciplined developer: read little, change little, verify, report honestly.
Documentation lives in `docs/` (this folder). The root `AGENTS.md` only points here.

## Reading order

1. This file.
2. Only the docs for your task (table below). In long docs, search the headings and read the section you need.
3. Only the source files for that task.
4. Never read the whole repository or zip for a small task.

Skip `bin/`, `obj/`, `.git/`, `.vs/`, `wwwroot/lib`, `wwwroot/img`, `wwwroot/fonts`, and `changelog-archive.md` unless the task is about them.

| Task | Read first |
|------|-----------|
| New feature or business rule | prd.md, architecture.md, projectstructure.md, codingrules.md |
| Page, route, form, JSON, webhook | api.md, codingrules.md, security.md |
| Booking page layout or styling | booking-page-ui.md, testing.md |
| Page layout, popup, page script or styling on a staff or manager page | designing.md, codingrules.md |
| Table, column, constraint, query | database.md, architecture.md |
| Sign-in, roles, secrets, rate limits | security.md, api.md |
| Payment, refund, booking money | architecture.md, security.md, api.md |
| Email | architecture.md, testing.md |
| Bug fix | projectstructure.md, then the doc for that area |
| Run, setup, test | testing.md |
| Docs-only change | The doc being changed, plus the source it describes |

## Domain-driven design rules

- Domain is the single source of truth for business rules.
- Domain entities hold rules and invariants. Do not add a property or method to an entity only to read a related row or to avoid an `Include`. Load the relation in the query with `Include` / `ThenInclude`.
- Never add a fallback value to a computed property to hide a relation that was not loaded. A missing load must show up as a missing value, not a plausible default.
- Never duplicate business rules in Razor Pages, controllers, or infrastructure.
- Keep Domain independent of EF Core, ASP.NET Core, and external services.
- Application orchestrates use cases; Infrastructure implements interfaces.
- Never bypass entity methods to modify domain state directly.
- Keep EF Core configurations aligned with Domain constructors, properties, relationships, and invariants.

## Dependency injection

- Inject services through the constructor of the class that uses them, into `private readonly` fields. Example: `private readonly IRestaurantAdminService _admin;` set in `public AddModel(IRestaurantAdminService admin) { _admin = admin; }`.
- Never pass services through a base class constructor (`public EditModel(...) : base(staffLocations, admin)`). Base classes such as `ManagerPageModel` take no services. Shared helpers take the service they need as a parameter (for example `MenuChecks.EnsureOnMenuAsync(admin, ...)`).
- Do not use the service locator (`HttpContext.RequestServices`, `GetService`) in pages.

## Lists and dropdowns in Razor

- Do not use `foreach` in Razor to draw a list or a dropdown. Lists use DataTables with a JSON `IndexData` handler; dropdowns use `IEnumerable<SelectListItem>` built in the page model with `asp-items`.
- Popups are Bootstrap modals that load a popup page with jQuery, as in `Pages/Staff/Menu`.

## Database access and server-side lists

- Staff and manager list pages query the database in the page model handler: `OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)` builds an `IQueryable<dynamic>` projection from the injected `ApplicationDbContext`, then calls `DataTablesPageAsync` (in `ManagerPageModel`, which applies `ApplySorting`, `ApplySearch` and `ApplyPaging`).
- No API controllers and no list service for these pages. The page script posts to the page's own handler with the `RequestVerificationToken` header.
- Row actions (status, delete, availability) and popup saves still go through `IRestaurantAdminService` in the page model, as the rest of the staff area does.


## Deletion and removal

- When the developer asks to delete, remove, or clear any file, folder, image, or data, first state exactly what will be removed and the impact.
- Ask for final confirmation. Do not delete anything yet.
- Delete only after the developer replies with an explicit confirmation such as "ok" or "yes, delete". A question, a general instruction, or silence is not confirmation.
- Prefer moving files to an archive folder (for example `wwwroot/img-archive/`) when the developer has not asked for permanent removal.
- Record each confirmed deletion in `changelog.md`.

## Changelog and API docs (required for every change)

- After every code, script, style or docs change, add an entry at the top of `changelog.md` (newest first). Each entry has a date, a **Changed** list naming the files, an **Open** line for anything left undone, and a **Built** line saying whether it was compiled or run.
- If the change adds, removes or changes a page, route, handler, form field or JSON shape, update `api.md` in the same change: the row in its table, or a note under it. Do not leave `api.md` describing the old behaviour.
- If the change adds or changes a business rule, update the doc that owns it (see the table above). Do not describe the same rule in two places; link to the owner.
- Do not mark anything Built unless it was compiled or run. Say "No, the .NET SDK is not installed here" when that is the case.
- Whenever a change is made, also update every related `.md` file in `docs/` that describes the changed page, script or rule, in the same change. `changelog.md` is not the only file to update.

## Data access rules

- Load the related rows a query needs with `Include` and `ThenInclude`, in the query that uses them. Do not load them in a second query per row.
- When one query includes two or more collections, add `AsSplitQuery()` to avoid one large join.
- Load only the members the use case shows. For lists, read-only pages and reports, use `Select` into a DTO or an anonymous type with the members you need. Do not load whole entity graphs to show a few fields.
- Filter, sort and page in the database (`Where`, `OrderBy`, `Skip`, `Take`), not in memory after loading everything.
- Read-only queries use `AsNoTracking()`.
- Do not include data the page does not use. Each `Include` costs a join or a query.
- When you add or change an `Include` for a page, check the page reads only the members it loads, and that every member it reads is loaded.

## Database safety

- Never execute destructive SQL scripts or modify existing production data.
- Never assume a CREATE-ONLY script is an update script.
- Check SQL constraints, indexes, foreign keys, nullability, and EF mappings together.
- Preserve existing data when proposing schema changes. Upgrade scripts check existing rows before adding a constraint, and stop if any row would break it.
- Provide separate CREATE and ALTER scripts when appropriate.
- Never introduce EF migrations; this project uses SQL scripts.
- Never hardcode a limit in SQL that the `Dining` configuration can change. Check the limit in Domain, and keep SQL checks to invariants that never change.

## Error handling

- Use centralized exception-handling middleware for unexpected exceptions.
- Never add repetitive try-catch blocks without a specific recovery requirement.
- Use ModelState validation consistently for Razor Pages.
- Business rule failures are `DomainException`s, shown by `DomainErrorPageFilter` (see codingrules.md).
- Never swallow exceptions or return success after a failed operation.
- Log unexpected exceptions with appropriate context, without sensitive data.

## Security

- Validate authorization on the server for every protected operation.
- Never trust RestaurantId, LocationId, UserId, prices, or payment amounts supplied by clients.
- Enforce restaurant and location ownership at the application/domain boundary.
- Protect against IDOR, CSRF, SQL injection, and over-posting.
- Never expose passwords, tokens, payment secrets, or internal exception details.

## Task workflow

1. Restate the task in one line.
2. If requirements are unclear, ask one focused question before implementation.
3. If the task involves destructive or irreversible operations, explain the impact and obtain explicit approval.
4. Never assume permission to delete, overwrite, or migrate existing data.
5. Check `git status` and `git diff --stat` first. Existing uncommitted changes belong to the user.
6. Name the files you will change before changing them.
7. Make the smallest change. No unrelated renames, reformatting, or line-ending changes.
8. After each change, add an entry at the top of `docs/changelog.md` (newest first): date, what changed, what was verified and how, what is still open, and schema impact. Say plainly when something is not built or tested.
8. Verify (see below), then update the docs the change affects.

## Build rule

- Agents run `dotnet build` only as set out in "Build timing" below. Other compile steps (npm builds) are not run by agents.
- The developer builds on their own machine as well.
- Check JavaScript with `node --check`, and check backend code by reading it.
- Put "Built: No" in every changelog entry and list the manual tests in `testing.md`.

## Build timing

- Build timing uses Indian Standard Time (Asia/Kolkata, IST).
- If the current IST time is before 19:00 (7 PM), a build must be made. At or after 19:00 IST, no build is made.
- An agent build uses the .NET 11 SDK (`dotnet build` on the solution). Record the result as "Built: Yes" or "Built: No", with the reason.
- Package restore needs `api.nuget.org` and `globalcdn.nuget.org`. If they are unreachable, report the build as not run. Never claim it passed.

## Docs to update after a change

| You changed | Update |
|-------------|--------|
| Feature, rule, default | prd.md (architecture.md if a flow changes) |
| Flow, pattern, layer | architecture.md |
| Table, column, key, check constraint | database.md |
| Folder, project, file responsibility | projectstructure.md |
| Route, handler, form field, JSON, rate limit | api.md |
| Naming, convention | codingrules.md |
| Sign-in, roles, secrets, limits | security.md |
| Setup, setting key, script, manual test | testing.md |
| Anything above | changelog.md (new entry at the top, newest first) |

## Do not

- Change, rename, or delete files unrelated to the task.
- Discard uncommitted work, rewrite git history, run `drop-schema.sql`, or push without being asked.
- Push without being asked. Committing is required (see "Delivering changed files"); commit only the task's own files.
- Add secrets to any file.
- Weaken security checks, payment amount checks, or build rules to make something pass.
- Mark a feature Implemented in the docs unless you saw it in the code.

## Final report

Every task ends with this report, concise and factual:

1. Task summary
2. Files changed
3. Changes implemented
4. Verification performed
5. Manual tests required
6. Build status: Built: No
7. Known issues or unverified assumptions

Rules for the report:
- Never claim tests passed unless they were actually executed.
- Never claim a build passed.
- Mention existing user modifications only when relevant.

## When docs and code disagree

The code is what runs. Investigate, report the difference, and ask before changing code to match a doc. Record real defects in changelog.md under the date, as "Code and documentation discrepancies".

## Delivering changed files

- Do not create a zip of the project unless the developer asks for one.
- Commit each task's changes directly to git on the current branch, as a local commit. Do not push unless the developer asks.
- Commit with the developer's own identity from the repo-local git config. Do not add Claude co-author lines, Claude session links, or any other Claude attribution to the commit message.
- Include the changed `.md` files and `baseline.txt` in the commit.
- Update `baseline.txt` with the task's changes.

## Naming and comments

- Do not name another project, product, or reference codebase in code comments, Razor comments, or markdown documents. Describe the behaviour and the rule itself. For example, write "server-side DataTables with the query in the page handler", not "as the other project does".
- This applies to the docs in `docs/` and to `baseline.txt`. Do not add such a reference when you update them.

## Admin page structure

- Before you build or change a manager, staff, or admin list page with a popup, read `docs/admin-page-structure.md` and follow it. If a user uploads reference code for a page, use the structure in that guide, and copy the structure, not the names.
- The user may upload a reference project with a new page. Treat it as the structure to follow, without naming it anywhere in code or documents.

## Code style for Razor pages and client code (applies to every page, admin included)

- Razor markup (`.cshtml`): do not write `var` in `@{ }` blocks. Write the explicit type, for example `string name = ...;`, `List<Restaurant> rows = ...;`.
- Page models (`.cshtml.cs`): always use `var` for local variables. The build's analyzer rule IDE0007 requires it (`.editorconfig` sets the `var` preferences to error).
- Client code: JavaScript `var` inside `<script>` tags is allowed, but use `const`/`let` only where the surrounding page already does.
- Class names follow the same pattern as the reference admin pages: Metronic and Bootstrap 4 classes (`card`, `card-custom`, `btn btn-primary`, `font-weight-bolder`, `mr-1`, `datatable-bordered`). Do not invent prefixed classes (`mgr-*`, `st-*`, `ops-*`, `dbk-*`).
- Notifications: `toastr.success(...)` and `toastr.error(...)` only. Do not use SweetAlert (`Swal`) for a notification, and do not use `window.showToast`. SweetAlert is allowed only for a confirmation question, as on the reference pages.
- Page layout: the header is `@page`, `@model`, and `ViewData["Title"]`. Page structure, scripts and popups follow `docs/admin-page-structure.md`.
- Never write the name of a reference project (for example Phoenix) in code, in code comments, or in commit messages (subject and body), including new ones. Do not write a comment that says a change matches another project. Describe what the code does instead.


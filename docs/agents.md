# DineBook - Rules for AI Agents

Work like a disciplined developer: read little, change little, verify, report honestly.
Documentation lives in `docs/` (this folder). The root `AGENTS.md` only points here.

## Reading order (save tokens)
1. This file.
2. Only the docs listed for your task below. In a long doc, search the headings and read just the section needed. **Never read every doc, and never read the whole repository or zip, for a small task.**
3. Only the source files for that task (folders in the table below).
4. Not in the docs: search for the name (class, route, column) and open only matching files.
5. Zip or archive: list it, then extract single files. Widen only when steps 1-4 failed, and say why.

Skip `bin/`, `obj/`, `.git/`, `.vs/`, `wwwroot/lib`, `wwwroot/img`, `wwwroot/fonts`, and `changelog-archive.md` unless the task is about them. Do not re-read a file you already have.

## Task to documents and folders
| Task | Read first | Then inspect (source) |
|------|-----------|-----------------------|
| New feature or behaviour change | prd.md, architecture.md, projectstructure.md, codingrules.md | The service and entity involved (`Application/Services`, `Domain/Entities`), then the page |
| Page, route, form, JSON, webhook | api.md, codingrules.md, security.md | `DineBook.Web/Pages/<Area>`, the matching `Dtos/` class |
| UI, CSS, JavaScript | projectstructure.md, codingrules.md | `Pages/Shared`, `wwwroot/css/site.css`, `wwwroot/js` (no inline scripts: CSP) |
| Table, column, query | database.md, architecture.md | `Domain/Entities`, `Infrastructure/Database/Configurations`, `DB-Schema/ddd-domain-migration.sql` |
| Sign-in, roles, secrets, rate limits | security.md, api.md | `Web/Startup.cs`, `Web/Infrastructure`, the page's `[Authorize]`/`[EnableRateLimiting]` |
| Payment, refund, booking money | architecture.md (Main flows), security.md, api.md | `Application/Services/PaymentService.cs`, `DineBook.Payments` |
| Email | architecture.md, testing.md (Configuration) | `DineBook.Email`, `Application/Events` |
| Bug fix | projectstructure.md, then the doc for that area; testing.md | The failing page, its service, the entity |
| Run, setup, test | testing.md | `appsettings.json`, `Properties/launchSettings.json` |
| "Where is X?" | projectstructure.md | Only the folder it names |
| History, why something is so | changelog.md, then search changelog-archive.md | `git log -- <path>` |
| Docs-only task | The doc being changed, plus the source it describes | Nothing else |

## When to go to the source code
- Always, before you change code: open the file you will edit, and the interface it implements.
- Always, before you state a fact in a doc: confirm it in the source (route in `@page`, handler names `OnPost*Async`, constants, `Startup.cs`, SQL script). Never document an assumption, a plan or an old changelog line as current.
- When a doc and the code disagree: see the last section.

## When the database doc is required
Read database.md (and the SQL script plus the entity's EF configuration) when the task adds or changes a table, column, key, index, check constraint, enum value, money field, or a query that depends on them. A schema change needs the SQL script **and** the EF configuration; there are no EF migrations. Not needed for text, CSS, or page-only changes.

## When the API doc is required
Read api.md when the task adds, renames or removes a page route, a `?handler=`, a form field, a JSON response, a status code, a rate limit, or the Cashfree callbacks. This project has no REST API project; "API" means Razor Pages and JSON handlers in `DineBook.Web`.

## Build rule (standing)

- **Agents do not run `dotnet build`, `npm` builds or any other compile step, in any task.** Only the developer builds, on their own localhost Mac or Windows machine, the solution and the frontend with it.
- Still test what changed: run JavaScript with `node --check` (and in a browser where it helps), and check the backend by reading the code.
- Put "Built: No" in every change record (`changelog.md`), and list the manual tests in `testing.md` that the developer runs after their build.
- Report that the build was not run. Never say a build passed unless the developer says so.

## Work steps
1. Restate the task in one line. Ask if it is unclear or could destroy data.
2. Check `git status` and `git diff --stat` first. Note existing uncommitted changes; they are the user's.
3. Read the docs above.
4. Name the files you will change before changing them.
5. Make the smallest change.
6. Verify (see below).
7. Update the docs the change affects (table below) and add a changelog.md entry at the top.
8. Report briefly: files changed, what was checked, what was not. State each fact in one doc only; link elsewhere.

## Docs to update after a change
| You changed | Update |
|-------------|--------|
| Feature, rule, default, status of a feature | prd.md (and architecture.md if a flow changes) |
| Flow, pattern, layer, background job, pipeline order | architecture.md |
| Table, column, key, check, delete behaviour | database.md |
| Folder, project, file responsibility, project reference | projectstructure.md |
| Route, handler, form field, JSON, status code, rate limit | api.md |
| Naming, build rule, convention | codingrules.md |
| Sign-in, roles, cookies, headers, secrets, limits | security.md |
| Setup step, setting key, script, manual test | testing.md |
| Anything above | changelog.md (new entry at the top, newest first) |
| Reading rules or doc names | this file and the table in `../README.md` |

## Avoid unrelated modifications
- Touch only files named in your plan. No drive-by renames, reformatting, line-ending or encoding changes, and no "tidying" of neighbouring code.
- In a docs task, change only `docs/`, `README.md` and `AGENTS.md`. Do not change source code to match a doc.
- Keep each file's line endings and encoding. Do not stage or commit files you did not change.
- Do not edit generated or ignored files (`bin/`, `obj/`, `.vs/`, `*.user`).

## Verify before you finish
1. Code change: the developer runs `dotnet build` on their localhost Mac (warnings are errors in most projects; see testing.md Step 1). The build rule above applies: agents never run the build, and the report says it was not run. Then do the matching manual test in testing.md, or say it was not run. There is no automated test project. Never claim an unbuilt or untested change works.
2. Doc change: check that every file, folder, class, route and setting you wrote exists (`grep` or open it); check relative links resolve; check you did not state the same fact in two docs.
3. Run `git diff --stat` and read `git diff`. Every changed file must belong to the task. Remove accidental changes yourself only if you made them.
4. Report what was not verified.

## Do not
- Change, reformat, rename or delete files unrelated to the task.
- Discard uncommitted work, rewrite git history, run `drop-schema.sql` or push without being asked.
- Commit or push without being asked.
- Add secrets to any file.
- Weaken security checks, payment amount checks or build rules to make something pass.
- Mark something Implemented in the docs unless you saw it in the code.

## When docs and code disagree
The code is what runs. Do not guess: investigate, report the difference, fix the doc if it is part of your task, and ask before changing code to match a doc. Record real defects in changelog.md under the date, as "Code and documentation discrepancies".

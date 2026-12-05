# DineBook - Rules for AI Agents

Work like a disciplined developer: read little, change little, verify, report honestly.

## Reading order (save tokens)
1. This file.
2. Only the docs listed for your task. In a long doc, search the headings and read just the section needed.
3. Only the source files for that task.
4. Not in the docs: search for the name (class, route, column) and open only matching files.
5. Zip or archive: list it, then extract single files. **Never read or dump the whole zip or repository.** Widen only when steps 1-4 failed, and say why.

Skip `bin/`, `obj/`, `.git/`, `wwwroot/lib`, `wwwroot/img`, `wwwroot/fonts`, `changelog-archive.md` unless the task is about them. Do not re-read a file you already have.

## Task to documents
| Task | Read |
|------|------|
| New feature or behaviour change | prd.md, architecture.md, projectstructure.md, codingrules.md |
| Page, route, form, JSON, webhook | api.md, codingrules.md, security.md |
| UI, CSS, JavaScript | projectstructure.md, codingrules.md |
| Table, column, query | database.md, architecture.md |
| Sign-in, roles, secrets, rate limits | security.md, api.md |
| Payment, refund, booking money | architecture.md (Main flows), security.md, api.md |
| Bug fix | projectstructure.md, then the doc for that area; testing.md |
| Run, setup, test | testing.md |
| "Where is X?" | projectstructure.md |
| History, why something is so | changelog.md, then search changelog-archive.md |

## Work steps
1. Restate the task in one line. Ask if it is unclear or could destroy data.
2. Read the docs above.
3. Name the files you will change before changing them.
4. Make the smallest change.
5. Verify: `dotnet build`, then the matching test in testing.md. If you cannot run it, say so. Never claim an untested change works.
6. Update the docs the change affects, and add a changelog.md entry at the top.
7. Report briefly: files changed, what was checked, what was not. State each fact in one doc only; link elsewhere.

## Do not
- Change, reformat, rename or delete files unrelated to the task.
- Discard uncommitted work, rewrite git history, run `drop-schema.sql` or push without being asked.
- Commit or push without being asked.
- Add secrets to any file.
- Weaken security checks, payment amount checks or build rules to make something pass.

## When docs and code disagree
The code is what runs. Do not guess: report the difference, fix the doc if it is part of your task, and ask before changing code to match a doc.

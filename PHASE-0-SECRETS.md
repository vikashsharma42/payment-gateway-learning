# Phase 0: Move the admin secret out of source control

The `Admin` section in `DineBook.Web/appsettings.json` is now blank. The app reads `Admin:Email` and
`Admin:Password` from user-secrets instead (the project already has a `UserSecretsId`).

## 1. Set the new values in user-secrets

Run these in the `DineBook.Web` folder. Choose a **new** password of at least 12 characters. Do not reuse the old one.

```bash
cd DineBook.Web
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-new-password-of-12-plus-characters"
dotnet user-secrets list
```

User-secrets are loaded only when `ASPNETCORE_ENVIRONMENT=Development`. On a server, set them as
environment variables instead: `Admin__Email` and `Admin__Password`.

## 2. Rotate the password on the existing admin account

`AdminAccountSeeder` creates the admin **only when no admin exists**. If your database already has the admin,
changing user-secrets does **not** change that account's password. The code has no change-password page
(`ApplicationUser.ChangePasswordHash` has no caller), so pick one of these:

- **Local development database (simplest):** delete the admin row, then restart the app. The seeder creates it
  again from user-secrets.

  ```sql
  DELETE FROM [ApplicationUser] WHERE [Role] = 'Admin';
  ```

  This fails if other rows (for example audit or security records) reference the admin. In that case use the next option.
- **Any database:** add a small "change password" action for the admin (a separate change, not part of this phase).

Anywhere the old password was also used (the Outlook account, other sites), change it there too. Assume it is public.

## 3. Remove the old value from git history

The old password is in commit `70ed12a` ("Align database schema and admin seeding") and the repo has a GitHub remote
(`origin`). Rewriting history does not undo the exposure, so step 2 matters more. Rewrite only if you can force-push
and every clone is re-cloned afterwards.

```bash
pip install git-filter-repo

# Work on a fresh mirror clone
git clone --mirror https://github.com/vikashsharma42/payment-gateway-learning.git
cd payment-gateway-learning.git

# replacements.txt holds one line per secret: old==>replacement
# Create it by hand OUTSIDE the repo, with the real old password and email, for example:
#   OLD_PASSWORD==>***REMOVED***
#   OLD_ADMIN_EMAIL==>***REMOVED***
# Never commit this file.
git filter-repo --replace-text ../replacements.txt

git push --force --mirror
```

Then delete `replacements.txt`, re-clone everywhere, and if the repo was ever public, ask GitHub support to clear cached views.

## 4. Checks

- `git grep -n "OLD_PASSWORD"` (with the real old value) returns nothing in the working tree (and `git log -S "OLD_PASSWORD" --all` returns nothing after step 3).
- The app starts, and you can sign in as admin with the **new** password.
- The old password no longer signs in.

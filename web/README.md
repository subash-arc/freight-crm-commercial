# Trident CRM: React UI

Vite + React 19 + TypeScript, react-router and TanStack Query. All data comes from the .NET API over `/api`.

```bash
npm install
cp .env.example .env.local   # optional; defaults point at http://localhost:5114
npm run dev                  # http://localhost:5173, proxies /api to the API
npm run build                # type-check and build to dist/
```

Start the API first (see `../dotnet/README.md`).

## Signing in

`/login` is the only page that opens without a sign-in. There are two ways in:

- **Microsoft work account** (Entra ID app registration "Trident CRM"). The tenant and client IDs are in `src/auth/auth.ts` and under `Auth` in
  the API's `appsettings.json`; both must name the same registration.
- **Test user**, only under `npm run dev`. Pick clerk, supervisor, HOD, GM or admin; the app sends the `X-Dev-User` header, so you can
  walk a quote through approval. A production build never offers this.

After either one the user chooses the legal entity to work in, from those they have a role in. It goes with every request (`X-Legal-Entity`), and
*Switch legal entity* in the menu returns to that step. Each browser tab keeps its own. Times arrive in the entity's local time, so show them as they are
(`fmt.dateTime`); use `todayIn(me.timeZone)` for today, never the computer's date.

A Microsoft user gets in only with an active `CRM_APP_USER` row whose `LOGIN_NAME` is their Microsoft user name (normally the work e-mail
address; capitals do not matter). For the first administrator run `db/tools/add_administrator.sql`; that person adds everyone else under
Master data > User.

The app registration needs:

1. The platform *Single-page application* (not *Web*) with the redirect URIs `http://localhost:5173/login` and, before going live, `https://<site>/login`.
2. *Expose an API*: the ID `api://<client id>` with a scope named `access_as_user`.
3. Consent for that scope. If people see "Need admin approval", an Entra administrator grants it once under *API permissions*.

The web server must return `index.html` for unknown paths such as `/login`.

## Screens

Left menu: Suppliers (rate sheet upload, buy contracts), Customer quotation (quotations,
templates, approvals), Sales (leads, a placeholder for a later phase) and Setup (master data, a generic editor for every master table, and the table of what each role can do, for administrators).
The menu and the buttons leave out what the user's roles do not allow (`src/meta/permissions.ts`); the API has the final say.

The brand blue is `--brand` in `src/styles.css` (Pantone 19-4052 Classic Blue); the login picture takes its colours from it.

`src/api/types.ts` and `src/meta/entityMeta.json` are generated from the database table definitions; screens for master
data and version parts are driven by that metadata, so a new column shows up without hand-written form code.

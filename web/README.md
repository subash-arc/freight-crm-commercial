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

- **Microsoft work account** (Entra ID). Set `VITE_ENTRA_TENANT_ID` and `VITE_ENTRA_CLIENT_ID` (see `.env.example`), then rebuild.
- **Test user**, only under `npm run dev`. Pick executive (`clerk.dxb`), manager (`sup.dxb`), HOD, GM or admin; the app sends the `X-Dev-User` header, so you can
  walk a quote through approval. A production build never offers this.

Entra ID app registration, done once by IT:

1. Register a single-tenant app. Add the platform *Single-page application* with redirect URIs `http://localhost:5173/login` and
   `https://<site>/login`.
2. *Expose an API*: keep the ID `api://<client id>` and add a scope named `access_as_user`.
3. In the manifest set `api.requestedAccessTokenVersion` to `2`.
4. In the API settings, set `Auth:Authority` to `https://login.microsoftonline.com/<tenant id>/v2.0` and `Auth:Audience` to the client ID.
5. Each person needs a `CRM_APP_USER` row whose `LOGIN_NAME` is their Microsoft user name (normally the work e-mail address).

The web server must return `index.html` for unknown paths such as `/login`.

## Screens

Left menu: Suppliers (rate sheet upload, buy contracts), Customer quotation (quotations,
templates, approvals), Sales (leads, a placeholder for a later phase) and Setup (master data, a generic editor for every master table, and the table of what each role can do, for administrators).
The menu and the buttons leave out what the user's roles do not allow (`src/meta/permissions.ts`); the API has the final say.

The brand blue is `--brand` in `src/styles.css` (Pantone 19-4052 Classic Blue); the login picture takes its colours from it.

`src/api/types.ts` and `src/meta/entityMeta.json` are generated from the database table definitions; screens for master
data and version parts are driven by that metadata, so a new column shows up without hand-written form code.

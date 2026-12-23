# Trident CRM: React UI

Vite + React 19 + TypeScript, react-router and TanStack Query. All data comes from the .NET API over `/api`.

```bash
npm install
cp .env.example .env.local   # optional; defaults point at http://localhost:5114
npm run dev                  # http://localhost:5173, proxies /api to the API
npm run build                # type-check and build to dist/
```

Start the API first (see `../dotnet/README.md`). In development the user switcher in the top bar sends the
`X-Dev-User` header, so you can act as executive (`clerk.dxb`), manager (`sup.dxb`), HOD or GM to walk a quote through approval.

Screens: Quotes (search, new quote, quote and version editor with legs, cargo, charges, terms, totals and lifecycle
actions), Templates (standard and customized quotation templates), Approvals inbox, Rates (Excel upload, review and publish, rate search) and Master data (generic editor for
every master table, and the permission table for administrators).

`src/api/types.ts` and `src/meta/entityMeta.json` are generated from the database table definitions; screens for master
data and version parts are driven by that metadata, so a new column shows up without hand-written form code.

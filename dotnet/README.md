# Trident CRM: .NET 10 back end

Layers, top to bottom:

| Project | What it holds |
|---|---|
| `Trident.Crm.Api` | ASP.NET Core controllers, auth, ProblemDetails error mapping, background jobs (webhook dispatcher, daily expiry per legal entity). |
| `Trident.Crm.Business` | Business rules: pricing (chargeable weight, FX, tax, margin), approval engine, quote lifecycle, rate intake, webhook events. |
| `Trident.Crm.DataAccess` | DAL. Calls the `CRM_*_PKG` stored procedures through ODP.NET; never builds SQL. Uses the ODP.NET Core 21c line (`3.21.x`), which can connect to Oracle 12c; the 23.x line needs a 19c or newer server, so do not upgrade it until the database is 19c or newer. |
| `Trident.Crm.Models` | Entities (one per `CRM_` table), status constants, DTOs. |
| `tests/Trident.Crm.Business.Tests` | Unit tests for the pure business rules (no database). |

The database only guards what must never break (constraints, frozen versions, optimistic locking via `ROW_VERSION`).
Margins, approvals and lifecycle rules live in `Trident.Crm.Business`.

## Run it locally

1. Install the database: see [`../db/README.md`](../db/README.md).
2. Create `src/Trident.Crm.Api/appsettings.Local.json` (gitignored, never commit it):

   ```json
   {
     "Oracle": { "ConnectionString": "User Id=crm;Password=<password>;Data Source=//localhost:1521/FREEPDB1" },
     "Webhooks": { "Inbound": { "carrier-portal": { "Secret": "<shared secret>" } } }
   }
   ```

   Any setting can also come from environment variables, e.g. `Oracle__ConnectionString`.
   For a database reached by SID rather than service name (FRTERP uses SID `frterpdb`), use a descriptor:
   `User Id=FRTERP;Password=<password>;Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=<host>)(PORT=1528))(CONNECT_DATA=(SID=frterpdb)))`
3. `dotnet run --project src/Trident.Crm.Api` (listens on http://localhost:5114).
4. API docs: http://localhost:5114/scalar (Development only).
5. Tests: `dotnet test`.

## Authentication

The API accepts access tokens from Microsoft Entra ID for the app registration in `Auth:TenantId` and `Auth:ClientId`, with the scope
`access_as_user`. The user name in the token (`preferred_username`, `upn` or `unique_name`) is matched to `CRM_APP_USER.LOGIN_NAME`. In Development you can instead send `X-Dev-User: <login>` (seeded logins: `admin`,
`gm.dxb`, `hod.dxb`, `sup.dxb`, `clerk.dxb`). The React login page offers these test users under `npm run dev`. Setting up Microsoft sign-in is described in `../web/README.md`.

## Legal entity and time

Every request names the legal entity in the header `X-Legal-Entity: <id>` (only `GET /api/me/entities`, which lists the choices, works without it). The user needs a role in it, and
works in that entity only: records of another one are refused, also for administrators. `CurrentUserAccessor` puts `IEntityClock` and the Oracle session on
the entity's time zone. Use `clock.Now` and `clock.Today`, never `DateTime.Now`, `UtcNow` or `Today`. Times in the JSON are the entity's local time without an offset; webhook payloads carry
`occurredAt` with its offset. `DailyJob` runs every hour, so quotes expire soon after midnight in their own entity. Work outside an entity uses `Oracle:DefaultTimeZone` (Asia/Dubai).

## Permissions

`CurrentUser.Can(function, action, legalEntityId)` answers from `CRM_ROLE_PERMISSION`, read once per request. Services call `user.Require(...)`, or
`QuoteAccess` for anything on a quote, which also checks whose quote it is. The screens hide what is not allowed, but the API decides.
Who may decide an approval step is worked out in `Approval/ApproverDirectory.cs` from the department members, roles, delegations and rules; see "Department approvals" in `../db/README.md`.

## Main endpoints

| Area | Routes |
|---|---|
| Quotes | `GET/POST /api/quotes`, `GET /api/quotes/{id}`, `POST /api/quotes/{id}/lost|cancel|reopen|handover` |
| Versions | `GET/PUT /api/quote-versions/{id}`, `POST/DELETE /api/quote-versions/{id}/{part}` (options, cargo, legs, air, ocean, road, rail, customs, customs-lines, courier, equipment, charges, terms), `POST .../recalculate|refresh-fx|submit|reopen|send|respond|revise|withdraw|discard` |
| Templates | `GET/POST /api/quote-templates`, `GET/PUT /api/quote-templates/{id}`, `POST /api/quote-templates/from-version/{versionId}`, `POST /api/quote-templates/{id}/copy|active`. To use one, send `quoteTemplateId` to `POST /api/quotes`; lines that could not be copied come back in `warnings`. |
| Quotation types | Send `quotationTypeId` to `POST /api/quotes` (empty = the template's type, else Freight and customs); filter with `GET /api/quotes?quotationTypeId=`. Setup is master data: `/api/entities/quotation-type`, `quotation-type-service`, `quotation-type-charge`. |
| Approvals | `GET /api/approvals/inbox`, `POST /api/approvals/{id}/decision` (APPROVED, RETURNED, REJECTED, FORWARDED), `GET /api/approvals/{id}/delegates`, `POST /api/approvals/{id}/delegate`. In place of the people below: `GET/POST /api/approvals/direct` (approving needs `reviewed: true`). |
| Delegations | `GET/POST /api/delegations`, `GET /api/delegations/options`, `POST /api/delegations/{id}/end` |
| Rates | `POST /api/rates/batches/upload` (Excel), `GET /api/rates/upload-columns`, `POST /api/rates/batches/{id}/publish`, `POST /api/rates/search` |
| Master data | `GET /api/entities` (list), `GET/POST /api/entities/{table}`, `GET/DELETE /api/entities/{table}/{id}`, e.g. `/api/entities/charge-code` |
| Permissions | `GET/PUT /api/permissions` (administrators) |
| Me | `GET /api/me`, `GET /api/me/entities`, `GET /api/calc/chargeable` |

## Webhooks

**Outbound.** Business events (`quote.created`, `quote.version.sent`, `quote.accepted`, `quote.handover.requested`,
`rate.batch.published`, ...) are written to the `CRM_WEBHOOK_EVENT` outbox in the same transaction as the change. A
background job delivers them every 10 seconds to the subscriptions in `CRM_WEBHOOK_SUBSCRIPTION`, retrying with backoff.
Each request carries:

- `X-Crm-Event`, `X-Crm-Delivery` (de-duplicate on this), `X-Crm-Timestamp` (unix seconds)
- `X-Crm-Signature: sha256=<hex HMAC-SHA256(secret, "{timestamp}.{body}")>`

Receivers should verify the signature and reject timestamps older than 5 minutes.
Failed deliveries can be retried with `POST /api/webhooks/deliveries/{id}/retry`.

**Inbound.** `POST /api/webhooks/inbound/{source}` (e.g. `carrier-portal`), signed the same way with that source's
secret. `X-Crm-Message-Type: rate-sheet` turns the body into a rate batch for review; `X-Crm-Message-Id` makes retries
idempotent.

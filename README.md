# Freight CRM: Commercial & Quotation module

Phase 1 of the freight forwarding ERP: quotations for Air, Sea (FCL/LCL), Road, Rail, Courier and Customs Clearance,
with revisions, role-based margin approval, buy/sell contracts and rate intake. UAE and KSA entities first.

| Layer | Technology | Folder |
|---|---|---|
| Database | Oracle 19c or later, all objects prefixed `CRM_` | `db/` |
| Data access (DAL) | ODP.NET (Oracle.ManagedDataAccess.Core), stored-procedure calls only | `dotnet/src/Trident.Crm.DataAccess` |
| Business layer | .NET 10 services, pricing, approval and lifecycle rules | `dotnet/src/Trident.Crm.Business` |
| API | ASP.NET Core 10 controllers, JWT auth, webhooks | `dotnet/src/Trident.Crm.Api` |
| UI | React + TypeScript (Vite), talks to the API only | `web/` |

## Database

See [db/README.md](db/README.md).

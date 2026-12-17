# Oracle schema (CRM_)

All tables, packages and constraints are prefixed `CRM_`. Scripts target Oracle 12c (12.1) or later, because the FRTERP development database is 12c. They were tested on Oracle Database Free.

## Install

```sql
-- as the schema owner, from this folder
@00_install.sql    -- tables, constraints, packages; ends by listing invalid objects (expect none)
@03_seed.sql       -- UAE and KSA reference data, roles, approval rules, sample users and parties
@90_smoke_test.sql -- optional: creates a quote, sends it, revises it, then rolls back
```

`99_drop_all.sql` drops every CRM_ table and package. Development schemas only.

## Files

| File | Contents |
|---|---|
| `01_tables.sql` | 59 tables with primary keys, unique keys, NOT NULL, CHECK constraints and column defaults |
| `02_constraints.sql` | Foreign keys (cascade only where a child cannot live without its parent) and an index per foreign key |
| `packages/CRM_UTIL_PKG.sql` | Shared error helpers |
| `packages/CRM_<AREA>_PKG.pks/.pkb` | Save / get / list / delete procedures per area |
| `03_seed.sql` | Reference data (starting values; finance and pricing to confirm) |

## Table groups

| Area | Package | Tables |
|---|---|---|
| Master data | `CRM_MASTER_PKG` | COUNTRY, CURRENCY, LEGAL_ENTITY, ENTITY_CURRENCY, BRANCH, LOCATION, SERVICE_TYPE (activity), EQUIPMENT_TYPE, PACKAGE_TYPE, INCOTERM, TAX_CODE, TAX_RULE, CHARGE_CODE, HS_CODE, FX_RATE, TERM_TEMPLATE, MARGIN_POLICY, ROLE, APPROVAL_RULE, DOC_SEQUENCE |
| Security | `CRM_SECURITY_PKG` | APP_USER, USER_ROLE |
| Parties and CRM hooks | `CRM_PARTY_PKG` | PARTY, CONTACT, LEAD, OPPORTUNITY, ACTIVITY (CRM tables are thin stubs so the foreign keys exist now) |
| Quotes | `CRM_QUOTE_PKG` | QUOTE_HEADER, QUOTE_VERSION, QUOTE_OPTION, QUOTE_CARGO_LINE, QUOTE_LEG, LEG_AIR, LEG_OCEAN, LEG_ROAD, LEG_RAIL, LEG_CUSTOMS, LEG_CUSTOMS_LINE, LEG_COURIER, LEG_EQUIPMENT, QUOTE_CHARGE, QUOTE_TERM, FX_SNAPSHOT, FX_SNAPSHOT_RATE, QUOTE_STATUS_HISTORY, QUOTE_APPROVAL, QUOTE_DOCUMENT, QUOTE_ACCEPTANCE |
| Rates and contracts | `CRM_RATE_PKG` | CONTRACT (buy and sell), CONTRACT_RATE, RATE_MAPPING_TEMPLATE, RATE_IMPORT_BATCH, RATE_IMPORT_ROW, VENDOR_RFQ, VENDOR_RFQ_REPLY |
| Integration | `CRM_INTEGRATION_PKG` | WEBHOOK_SUBSCRIPTION, WEBHOOK_EVENT (outbox), WEBHOOK_DELIVERY, INBOUND_MESSAGE |

Every table has a `<TABLE>_ID` identity key and the audit columns `CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION`.

## Procedure conventions

| Procedure | Purpose |
|---|---|
| `SAVE_<TABLE>(p_<table>_id IN OUT, p_row_version IN OUT, p_<column>..., p_user_id)` | Insert when the id is NULL, otherwise update. The update only succeeds if `p_row_version` still matches (optimistic locking). |
| `GET_<TABLE>(p_id, p_cur OUT)` | One row as a REF CURSOR |
| `LIST_<TABLE>(...)` | By parent id for child tables; `p_active_only` for master tables |
| `DELETE_<TABLE>(p_id, p_row_version, p_user_id)` | Child rows only; master data is deactivated with `IS_ACTIVE = 0` |

Status, pointer and total columns on QUOTE_HEADER and QUOTE_VERSION are not written by SAVE_; they change only through
`SET_HEADER_STATUS`, `SET_VERSION_STATUS` and `UPDATE_VERSION_TOTALS`.

## What the database validates (and what it leaves to .NET)

The database keeps only the rules that protect data integrity whichever program writes to it:

- NOT NULL, CHECK (allowed values, date ranges, positive quantities), UNIQUE and FOREIGN KEY constraints.
- Optimistic locking through `ROW_VERSION`.
- A version that has been sent is frozen: any change to it, its legs or its charges raises ORA-20004, and it can never go back to DRAFT. Revisions go through `CLONE_VERSION`, which copies the whole version including attached-service links.
- Document numbers (`NEXT_DOC_NO`) are issued under a row lock, per entity, document type and year.

Pricing, FX conversion, margin and approval routing, the status lifecycle and webhooks live in the .NET business layer.

| Error | Meaning | HTTP in the API |
|---|---|---|
| ORA-20001 | Row not found | 404 |
| ORA-20002 | Changed by another user | 409 |
| ORA-20003 | Business rule in the database refused the change | 422 |
| ORA-20004 | Quote version is frozen | 409 |
| ORA-00001 / 02291 / 02292 / 02290 / 01400 | Unique, foreign key, check, not null | 409 / 422 |

## Seed values to confirm

Margin target 5% and floor 0% for every activity, default validity per activity (air 7 days, ocean 14, customs 30),
the HOD and GM approval split, VAT treatment per charge code, and the FX placeholders other than the AED/USD peg.

## Staying 12c-compatible

The target database is Oracle 12c, so new scripts must follow these rules:

- Every name is 30 characters or fewer. That covers tables, columns, constraints, indexes, packages, procedures, parameters and variables. The 128-character limit only arrives with 12.2 and COMPATIBLE=12.2. Note that `p_` plus a 29-character column name is already too long.
- Allowed: identity columns, `DEFAULT ON NULL` and `FETCH FIRST n ROWS ONLY`. These came in with 12.1.
- Not allowed: `JSON_OBJECT`/`JSON_ARRAYAGG` (12.2), `LISTAGG ... ON OVERFLOW` (12.2), `CAST ... DEFAULT ... ON CONVERSION ERROR` and `VALIDATE_CONVERSION` (12.2), PL/SQL qualified expressions (18c), SQL macros (21c), the SQL `BOOLEAN` type, `IF [NOT] EXISTS` and annotations (23ai).
- JSON payloads are stored as plain CLOBs. The .NET layer parses them, so no `IS JSON` check is needed.
- Creating the schema needs CREATE TABLE, CREATE SEQUENCE (for identity columns) and CREATE PROCEDURE.

Quick name-length check: `grep -ohE "\b[A-Za-z_][A-Za-z0-9_$#]{30,}\b" *.sql packages/*` must print nothing.

# Oracle schema (CRM_)

All tables, packages and constraints are prefixed `CRM_`. Scripts target Oracle 12c (12.1) or later, because the FRTERP development database is 12c. They were tested on Oracle Database Free.

## Install (run these three files)

Run as the schema owner (FRTERP on the development server). In SQL Developer open the file and press F5 (Run Script);
in SQL*Plus or SQLcl use `@CRM_01_install.sql`. Each file is self-contained.

| Order | File | What it does |
|---|---|---|
| 1 | `CRM_01_install.sql` | Pre-checks, then 75 tables, foreign keys with indexes, and 9 packages. Ends by listing counts (75 tables, 9 packages, 9 bodies) and any invalid objects (expect none). |
| 2 | `CRM_02_seed.sql` | Reference data: UAE and KSA entities, currencies, services, charge codes, tax, FX, roles, approval rules, margin policies, terms, quotation types, nine standard quotation templates. Also sample users and parties for testing. |
| Upgrade | `CRM_03_upgrade_charge_codes.sql` | Only for a database installed before the short charge code list: adds the new columns, moves existing lines to the new codes, retires the old codes and replaces three packages. No row is deleted and no price changes. Safe to run again. |
| Upgrade | `CRM_04_upgrade_quote_templates.sql` | Only for a database installed before quotation templates: adds five tables and `CRM_TEMPLATE_PKG`, then the six standard templates. Run it after `CRM_03`; it stops before changing anything if 03 is missing. Touches no existing data. Safe to run again. |
| Upgrade | `CRM_05_upgrade_quotation_types.sql` | Only for a database installed before quotation types: adds three tables, the quotation type on quotes, templates, margin policies and terms, six units and the code HDL, then replaces three packages. Existing quotes become Freight and customs. Run it after `CRM_04`; it stops before changing anything if 04 is missing. No row is deleted and no price changes. Safe to run again. |
| Upgrade | `CRM_06_upgrade_warehousing.sql` | Only for a database installed before warehousing quotations: adds `CRM_LEG_WAREHOUSE`, the contract term and the rate period, the type Warehousing (3PL) with its terms and one template, then replaces three packages. Run it after `CRM_05`; it stops before changing anything if 05 is missing. Existing quotes are not touched and no price changes. Safe to run again. |
| Upgrade | `CRM_07_upgrade_role_permissions.sql` | Only for a database installed before role permissions: adds `CRM_APP_FUNCTION` and `CRM_ROLE_PERMISSION` with starting permissions, renames the role Clerk to Executive, retires Supervisor (its users become Executive) and replaces `CRM_SECURITY_PKG`. Needs `CRM_05`; `CRM_06` may run before or after it. No quote or price changes. Safe to run again: permissions changed on the screen are kept. |
| Upgrade | `CRM_08_upgrade_ecommerce.sql` | Only for a database installed before e-commerce quotations: adds four delivery columns to `CRM_LEG_COURIER`, the type Local e-commerce with its terms and one template, then replaces `CRM_QUOTE_PKG`. Run it after `CRM_06`; it stops before changing anything if 06 is missing. Existing quotes are not touched and no price changes. Safe to run again. |
| Upgrade | `CRM_09_upgrade_departments.sql` | Only for a database installed before department approvals: adds five department and delegation tables and the columns that go with them, `CRM_APPROVAL_PKG`, the seven departments and the new approval steps, then replaces `CRM_QUOTE_PKG`. The line manager step is switched off, not deleted. Run it after `CRM_07` and `CRM_08`, with the API stopped; safe to run twice. |
| Upgrade | `CRM_10_upgrade_managed_logistics.sql` | Only for a database installed before managed logistics quotations: adds the price model and scope of management to quotes and templates, marks provider costs per quotation type, adds the type Managed logistics (4PL) with its terms, departments and one template, then replaces `CRM_MASTER_PKG`, `CRM_QUOTE_PKG` and `CRM_TEMPLATE_PKG`. Run it after `CRM_09`, with the API stopped; it stops before changing anything if 09 is missing. Existing quotes are not touched and no price changes. Safe to run again. |
| Upgrade | `CRM_11_upgrade_entity_time.sql` | Only for a database installed before time per legal entity: adds `TIME_ZONE` to `CRM_LEGAL_ENTITY` (Saudi companies Asia/Riyadh, others Asia/Dubai), makes new rows take their time from the session, then replaces eight packages. Run it after `CRM_10`, with the API stopped; it stops before changing anything if 10 is missing. Rows that are already there keep the time they were recorded with. Safe to run again. |
| Upgrade | `CRM_12_upgrade_status_flow.sql` | Only for a database installed before the full quote status flow: adds `CANCEL_REASON` to `CRM_QUOTE_HEADER` and the permission `QUOTE_REOPEN` (Manager, HOD, GM), then replaces `CRM_QUOTE_PKG`. Run it after `CRM_11`, with the API stopped; it stops before changing anything if 11 is missing. Existing quotes are not touched. Safe to run again. |
| Users | `tools/add_administrator.sql` | Asks for a Microsoft user name and gives it the role ADMIN in every active legal entity, adding the user when missing. Changes nobody else. Safe to run again. |
| Undo | `CRM_99_rollback.sql` | Drops only the 75 tables and 9 packages above, by exact name. Their data is lost (no recycle bin). Safe to run twice. |
| Optional | `90_smoke_test.sql` | Creates a quote, sends it, revises it, then rolls back. |

The pre-checks stop the install before anything changes when the database is older than 12c, the schema lacks
CREATE TABLE, CREATE SEQUENCE (identity columns need it) or CREATE PROCEDURE, or any object with one of these names
already exists. The scripts create no users, grants, synonyms or triggers and never touch other objects in the schema.

## Changing the schema

Edit the source files, then rebuild the run scripts and commit sources and outputs together:

```bash
python db/tools/build_install.py
```

| Source file | Contents |
|---|---|
| `01_tables.sql` | 75 tables with primary keys, unique keys, NOT NULL, CHECK constraints and column defaults |
| `02_constraints.sql` | Foreign keys (cascade only where a child cannot live without its parent) and an index per foreign key |
| `packages/CRM_UTIL_PKG.sql` | Shared error helpers |
| `packages/CRM_<AREA>_PKG.pks/.pkb` | Save / get / list / delete procedures per area |
| `upgrades/*.sql` | Changes for a database that is already installed (`CRM_12`). `CRM_03` to `CRM_11` are kept as released and no longer generated; they stop on a database that is already past them |
| `seed/reference_data.sql` | Reference data (starting values; finance and pricing to confirm) |
| `seed/role_permissions.sql` | The functions a role can be given, and the starting permissions per role |
| `seed/departments.sql` | Departments, the services they answer for, approval steps and delegation rules |
| `seed/quotation_types.sql` | Quotation types with their services, charge names and terms |
| `seed/quote_templates.sql` | Six standard quotation templates, without prices |
| `seed/warehousing_template.sql` | The standard template of a 12-month warehousing contract, without prices |
| `seed/ecommerce_template.sql` | The standard template of a 12-month e-commerce contract, without prices |
| `seed/managed_logistics.sql` | The departments of managed logistics services, and its standard 12-month template, without prices |

The build fails if any name is longer than 30 characters (the 12c limit). The schema is already deployed, so a change to
an existing table needs its own ALTER script rather than a re-run of the install.

## Table groups

| Area | Package | Tables |
|---|---|---|
| Master data | `CRM_MASTER_PKG` | COUNTRY, CURRENCY, LEGAL_ENTITY, ENTITY_CURRENCY, BRANCH, LOCATION, SERVICE_TYPE (activity), EQUIPMENT_TYPE, PACKAGE_TYPE, INCOTERM, TAX_CODE, TAX_RULE, CHARGE_CODE, QUOTATION_TYPE, QUOTATION_TYPE_SERVICE, QUOTATION_TYPE_CHARGE, HS_CODE, FX_RATE, TERM_TEMPLATE, MARGIN_POLICY, ROLE, APPROVAL_RULE, DOC_SEQUENCE |
| Security | `CRM_SECURITY_PKG` | APP_USER, USER_ROLE, APP_FUNCTION, ROLE_PERMISSION |
| Parties and CRM hooks | `CRM_PARTY_PKG` | PARTY, CONTACT, LEAD, OPPORTUNITY, ACTIVITY (CRM tables are thin stubs so the foreign keys exist now) |
| Quotes | `CRM_QUOTE_PKG` | QUOTE_HEADER, QUOTE_VERSION, QUOTE_OPTION, QUOTE_CARGO_LINE, QUOTE_LEG, LEG_AIR, LEG_OCEAN, LEG_ROAD, LEG_RAIL, LEG_CUSTOMS, LEG_CUSTOMS_LINE, LEG_COURIER, LEG_WAREHOUSE, LEG_EQUIPMENT, QUOTE_CHARGE, QUOTE_TERM, FX_SNAPSHOT, FX_SNAPSHOT_RATE, QUOTE_STATUS_HISTORY, QUOTE_APPROVAL, QUOTE_DOCUMENT, QUOTE_ACCEPTANCE |
| Department approvals | `CRM_APPROVAL_PKG` | DEPARTMENT, DEPARTMENT_SERVICE, DEPARTMENT_MEMBER, DELEGATION_RULE, APPROVAL_DELEGATION |
| Quotation templates | `CRM_TEMPLATE_PKG` | QUOTE_TEMPLATE, TEMPLATE_LEG, TEMPLATE_EQUIPMENT, TEMPLATE_CHARGE, TEMPLATE_TERM |
| Rates and contracts | `CRM_RATE_PKG` | CONTRACT (buy and sell), CONTRACT_RATE, RATE_MAPPING_TEMPLATE, RATE_IMPORT_BATCH, RATE_IMPORT_ROW, VENDOR_RFQ, VENDOR_RFQ_REPLY |
| Integration | `CRM_INTEGRATION_PKG` | WEBHOOK_SUBSCRIPTION, WEBHOOK_EVENT (outbox), WEBHOOK_DELIVERY, INBOUND_MESSAGE |

Every table has a `<TABLE>_ID` identity key and the audit columns `CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION`.

## Time per legal entity

Every recorded time is the local time of the legal entity the user signed in to: Riyadh time in KSA, Dubai time in the UAE. "Today" (validity, expiry, delegations, roles, rates, document number year) is that entity's date too.

- The zone is `CRM_LEGAL_ENTITY.TIME_ZONE`, a region name. A new company needs only that.
- The API sets the Oracle session to the zone of the entity (`ALTER SESSION SET TIME_ZONE`). Packages and column defaults use `LOCALTIMESTAMP` and `CURRENT_DATE`. **Never use `SYSTIMESTAMP` or `SYSDATE`**: they give the time of the database server.
- Columns stay `TIMESTAMP` without a zone. For a quote, its legal entity says which zone. Shared rows (customers, charge codes) carry the time of the entity the person was working in; webhook deliveries carry Dubai time.
- Scripts run by hand use the time zone of the computer they run from.

## Charge codes

A charge code says only what the money is for. Everything else is a parameter on the line, so new sizes or modes need no new code:

| Question | Where it is held |
|---|---|
| Which mode? | The leg's service (air, FCL, LCL, road, rail, courier) |
| Which size or unit? | UOM: `BASIS`, plus `EQUIPMENT_TYPE_ID` for a container or truck size (40HC = `PER_CONTAINER` + 40HC) |
| Origin or destination? | `CHARGE_SIDE`; required when the code has `IS_SIDE_REQUIRED = 1` |
| Which exact fee? | `DESCRIPTION` (for example "Telex release" on `DOC`) |

When the unit is left empty, the quotation type's unit for the code applies, then the code's `DEFAULT_BASIS`, then the service's `DEFAULT_BASIS`.

| Code | Name | Replaces |
|---|---|---|
| FRT | Freight | OFRT, LCLFRT, AFRT, TRUCK, RAILFRT, CRFRT |
| FUEL | Fuel / bunker surcharge | FSC, BAF |
| SEC | Security surcharge | SSC, ISPS |
| SURCH | Other surcharge | CAF, PSS, BORDER |
| THC | Terminal handling | THC-O, THC-D |
| PORT | Port and gate charges | PORT-HDL, TOKEN |
| DOC | Documentation fee | DOC, BL-FEE, AWB-FEE, BL-AMEND, TELEX-REL |
| CLR | Customs clearance fee | CLR-FEE, CLR-HSL |
| GOV | Customs and authority fees | BOE, PERMIT |
| STOR | Storage | WH-STOR |
| HDL | Handling | new: loading, unloading and other handling work |
| ADMIN | Admin / service fee | renamed from Admin / handling fee |
| DO, INSP, DUTY, IMP-VAT, INS | unchanged | |

## Quotation types

`CRM_QUOTATION_TYPE` says what kind of work a quote is for. `QUOTE_TYPE` (SPOT, CONTRACT, TENDER) is separate and shown as "Pricing basis".

- `IS_FREIGHT = 0` hides the freight fields on the screens; the API keeps such a quote DOMESTIC, without Incoterm, shipper, consignee or notify party.
- `QUOTATION_TYPE_SERVICE` and `QUOTATION_TYPE_CHARGE` list what the type offers, the name it is shown under and its usual unit. A type with no rows offers everything under its standard name (Freight and customs).
- A new type is set up as data, on the Master data screen. It reuses the charge codes above: only the displayed name differs.
- Home delivery on Local e-commerce is the courier service: `LEG_COURIER` holds the delivery speed, zone, weight and attempts included, and cash on delivery.
- `QUOTATION_TYPE_ID` on `MARGIN_POLICY` and `TERM_TEMPLATE` is optional; empty applies to every type, and a policy for the type wins over a general one.
- The type is fixed once the quote is created.

## Roles and permissions

`CRM_ROLE_PERMISSION` says, per role and function, whether the role may view, create, edit and approve. No row means nothing is allowed. Administrators change it under Master data > What each role can do.

- A role counts only in the legal entity it is given for (`USER_ROLE.LEGAL_ENTITY_ID`). Several roles add up.
- `QUOTE` covers a user's own quotations and those of everyone below them in the line of authority (`APP_USER.LINE_MANAGER_ID`); `QUOTE_ALL` extends it to the whole entity.
- `ADMIN` has no rows: it may do everything except approve quotations. Users, roles, permissions and webhooks are for administrators only.
- `CAN_APPROVE` and `CAN_SEE_BUY_RATES` on `CRM_ROLE` follow `QUOTE_APPROVAL` and `QUOTE_COST`; do not set them by hand.
- A new role (for example Finance Manager or CFO) is data: add it, then tick its permissions. A new function needs a row in `seed/role_permissions.sql` and a check in the API.

## Quote status flow

The version says what happened to an offer, the quote header where the deal stands. The rules are in .NET (`Lifecycle/QuoteLifecycle.cs`, `QuoteService`).

| Action | From | Version | Quote header | Permission |
|---|---|---|---|---|
| Send | released version | `SENT`, the offer before it `SUPERSEDED` | `QUOTED`, or stays `NEGOTIATING` | `QUOTE_SEND` |
| Customer countered / accepted / declined | offer with the customer | `COUNTERED` / `ACCEPTED` / `DECLINED` | `NEGOTIATING` / `WON` / `LOST` | `QUOTE_ANSWER` |
| Validity ends (hourly job) | offer with the customer | `EXPIRED` | `EXPIRED`, unless a revision is in preparation | |
| Revise | any version that is not in preparation or accepted, while the quote is open | new `DRAFT` | `NEGOTIATING` with an offer still running, else `IN_PREPARATION` | `QUOTE` |
| Discard | version never sent, with an earlier offer | `WITHDRAWN` | back to the status of that offer | `QUOTE` |
| Withdraw the offer | offer with the customer | `WITHDRAWN`, new `DRAFT` | `IN_PREPARATION` | `QUOTE_REOPEN` |
| Mark as lost / cancel | any open quote, also an expired one | offer `DECLINED` / `WITHDRAWN` | `LOST` (`LOST_REASON`) / `CANCELLED` (`CANCEL_REASON`) | `QUOTE_CLOSE` |
| Reopen | `LOST` or `CANCELLED`, within 90 days | new `DRAFT` | `IN_PREPARATION`, reasons cleared | `QUOTE_REOPEN` |
| Hand over | `WON` | | `HANDED_OVER` | `QUOTE_HANDOVER` |

- One version is in preparation at a time. Accepting, declining, cancelling or losing a quote withdraws it and cancels its open approvals.
- A draft copied from an offer that is no longer running is valid from today for the same number of days, at today's exchange rates. Buy rates are copied as they are.
- Every new version needs approval again. Whoever starts it counts as its preparer and cannot approve it.
- Customer, pricing basis and direction are fixed once a version was sent. Contact, branch, salesperson, reference and enquiry details stay editable until the quote is won or closed.

## Department approvals

Each leg of a quote goes to its department. The departments work side by side; steps for the whole quote wait for all of them. All of this is data, under Master data.

- `DEPARTMENT_SERVICE` says which department answers for a service; a row for the quotation type wins over a general one. `QUOTE_LEG.DEPARTMENT_ID` overrides it for one leg. A service without a department (insurance, general) follows the main leg.
- `DEPARTMENT_MEMBER` names the people: user and role, per department and legal entity.
- `APPROVAL_RULE` holds the steps. `APPROVER_TYPE = 'DEPARTMENT'` makes one step per department in the quote, `ROLE` one step for the whole quote. A new role in the chain is a new rule. `GM_ALWAYS` is there but inactive: switch it on for a GM approval on every quote.
- Without a Manager in the department the step goes to its HOD, without an HOD to the GM. Submitting stops with a message when nobody is left.
- Nobody approves a quote they own or prepared, also not through a delegate.
- A higher role in the department, and the role that approves whole quotes (the lowest role a `ROLE` rule names above the department roles), may decide a lower step directly after confirming the review. The low margin and credit limit steps stay with their own role.
- `FORWARDED` closes the department's last step and asks that higher role to decide; it joins the role's open step when there is one.
- `DELEGATION_RULE` says which role may delegate to which, and whether within the same department only. `APPROVAL_DELEGATION` holds the delegations for a period; one step can also be handed over (`QUOTE_APPROVAL.ASSIGNED_TO_ID`, `ON_BEHALF_OF_ID`).
- Returning or rejecting one step puts the version back to draft. All approvals start again after it is submitted.

## Contracts billed by the month

A quote with `TERM_MONTHS` (on the version, and on a template) is a contract; without it the quote is a single job. Freight has neither a term nor rate periods; the API clears them.

`RATE_PERIOD` on `QUOTE_CHARGE`, `TEMPLATE_CHARGE` and `CONTRACT_RATE` says how often the rate is charged. The amount on a line is the amount of one month:

| `RATE_PERIOD` | Amount on the line | Counts in the totals |
|---|---|---|
| empty | rate × quantity expected per month | every month |
| `DAY` | rate × quantity × 30 | every month |
| `WEEK` | rate × quantity × 52 / 12 | every month |
| `MONTH` | rate × quantity | every month |
| `ONCE` | rate × quantity | once |

- Leg, option and version totals, tax and margin are over the whole term. `MONTHLY_SELL_QUOTE_CCY` and `ONE_OFF_SELL_QUOTE_CCY` on the version hold the two parts, before tax.
- `DAY`, `WEEK` and `MONTH` need a term; the calculation refuses them without one.
- On a contract the quantities are typed in and never replaced from the cargo or vehicle lines.
- `LEG_WAREHOUSE.MIN_MONTHLY_AMOUNT` is in the quote currency and is shown only: the totals use the estimate.
- The credit check uses the one-off part plus the running month and the months within the credit period, never more than the whole contract.

## Managed logistics (4PL)

`IS_PROVIDER_COST` on `QUOTATION_TYPE_CHARGE` marks the charges that are the costs of other companies: provider storage, handling and transport on Managed logistics (4PL). A type with such charges has a `PRICE_MODEL` and a `MANAGEMENT_SCOPE` on the version and on a template; on every other type the API clears both.

| `PRICE_MODEL` | Provider costs | Margin |
|---|---|---|
| `OPEN_BOOK` (the default) | Sold at the buy rate, in the buy currency. The API sets the sell side, `AT_COST` and `IS_PASS_THROUGH` each time a line is saved or the quote is calculated | On the management fee only |
| `FIXED_PRICE` | Ordinary lines with their own sell rate | On every line |

- A fee with the unit `PCT_OF_FREIGHT` (shown as "% of provider costs") gets its quantity from the included provider costs of the same option: the monthly costs, or the one-off costs for a fee charged once. It is refused at a fixed price, where the customer does not see the costs.
- Open-book provider costs are in `TOTAL_PASS_THROUGH_BASE` and out of the margin %, but the credit check counts them, because the customer owes them to us. Duties and import VAT stay out of the credit check.
- An approver reads the amount passed on at cost in the text of the approval step.

## Quotation templates

A template pre-fills a new quote. The quote gets its own copy, so changing or archiving a template never changes a quote.

- `TEMPLATE_SCOPE`: `STANDARD` (no owner; roles with the Standard templates permission maintain it) or `CUSTOM` (belongs to `OWNER_USER_ID`). An empty `LEGAL_ENTITY_ID` means every entity.
- Everything except the name is optional. Direction, incoterm, currency and customer may stay empty and any mix of services is allowed, including none that is freight.
- `TEMPLATE_LEG.DETAIL_JSON` holds the mode details (port, carrier, free days, customs mode and so on) under the API's field names, so a new column on a `LEG_` table needs no template column.
- `TEMPLATE_TERM.TERM_TEXT` empty means the current wording of the linked library term.
- An empty charge unit means the usual unit, by the same rule as on a quote.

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

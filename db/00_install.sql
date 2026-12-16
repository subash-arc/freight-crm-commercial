-- Install the CRM_ schema objects into the current schema. Run from the db/ folder:
--   sqlplus crm_owner/<password>@//host:1521/service @00_install.sql
-- Then load reference data with @03_seed.sql.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
SET DEFINE OFF
PROMPT === tables
@@01_tables.sql
PROMPT === constraints
@@02_constraints.sql
PROMPT === packages
@@packages/CRM_UTIL_PKG.sql
@@packages/CRM_MASTER_PKG.pks
@@packages/CRM_SECURITY_PKG.pks
@@packages/CRM_PARTY_PKG.pks
@@packages/CRM_QUOTE_PKG.pks
@@packages/CRM_RATE_PKG.pks
@@packages/CRM_INTEGRATION_PKG.pks
@@packages/CRM_MASTER_PKG.pkb
@@packages/CRM_SECURITY_PKG.pkb
@@packages/CRM_PARTY_PKG.pkb
@@packages/CRM_QUOTE_PKG.pkb
@@packages/CRM_RATE_PKG.pkb
@@packages/CRM_INTEGRATION_PKG.pkb
PROMPT === invalid objects (expect none)
SELECT object_name, object_type, status FROM user_objects WHERE status <> 'VALID';
SELECT name, type, line, position, text FROM user_errors ORDER BY name, type, sequence;

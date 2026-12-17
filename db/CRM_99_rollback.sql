-- =====================================================================================
-- Trident CRM Commercial module: rollback
-- Drops ONLY the 7 packages and 59 tables that CRM_01_install.sql creates, by exact
-- name. Any other object in the schema, including other CRM_ objects, is left alone.
-- Data in these tables is lost (PURGE: no recycle bin). Take an export first if needed.
-- Constraints and indexes go with their tables. Objects that do not exist are skipped.
-- =====================================================================================
SET SERVEROUTPUT ON
SELECT USER AS schema_name, SYS_CONTEXT('USERENV','DB_NAME') AS db_name FROM dual;
DECLARE
  TYPE t_names IS TABLE OF VARCHAR2(128);
  v_pkgs   t_names := t_names('CRM_INTEGRATION_PKG', 'CRM_RATE_PKG', 'CRM_QUOTE_PKG', 'CRM_PARTY_PKG', 'CRM_SECURITY_PKG',
        'CRM_MASTER_PKG', 'CRM_UTIL_PKG');
  v_tables t_names := t_names('CRM_COUNTRY', 'CRM_CURRENCY', 'CRM_LEGAL_ENTITY', 'CRM_ENTITY_CURRENCY', 'CRM_BRANCH',
        'CRM_LOCATION', 'CRM_SERVICE_TYPE', 'CRM_EQUIPMENT_TYPE', 'CRM_PACKAGE_TYPE', 'CRM_INCOTERM',
        'CRM_TAX_CODE', 'CRM_TAX_RULE', 'CRM_CHARGE_CODE', 'CRM_HS_CODE', 'CRM_FX_RATE',
        'CRM_TERM_TEMPLATE', 'CRM_MARGIN_POLICY', 'CRM_ROLE', 'CRM_APPROVAL_RULE', 'CRM_DOC_SEQUENCE',
        'CRM_APP_USER', 'CRM_USER_ROLE', 'CRM_PARTY', 'CRM_CONTACT', 'CRM_LEAD', 'CRM_OPPORTUNITY',
        'CRM_ACTIVITY', 'CRM_FX_SNAPSHOT', 'CRM_FX_SNAPSHOT_RATE', 'CRM_QUOTE_HEADER',
        'CRM_QUOTE_VERSION', 'CRM_QUOTE_OPTION', 'CRM_QUOTE_CARGO_LINE', 'CRM_QUOTE_LEG', 'CRM_LEG_AIR',
        'CRM_LEG_OCEAN', 'CRM_LEG_ROAD', 'CRM_LEG_RAIL', 'CRM_LEG_CUSTOMS', 'CRM_LEG_CUSTOMS_LINE',
        'CRM_LEG_COURIER', 'CRM_LEG_EQUIPMENT', 'CRM_QUOTE_CHARGE', 'CRM_QUOTE_TERM',
        'CRM_QUOTE_STATUS_HISTORY', 'CRM_QUOTE_APPROVAL', 'CRM_QUOTE_DOCUMENT', 'CRM_QUOTE_ACCEPTANCE',
        'CRM_CONTRACT', 'CRM_RATE_MAPPING_TEMPLATE', 'CRM_RATE_IMPORT_BATCH', 'CRM_RATE_IMPORT_ROW',
        'CRM_CONTRACT_RATE', 'CRM_VENDOR_RFQ', 'CRM_VENDOR_RFQ_REPLY', 'CRM_WEBHOOK_SUBSCRIPTION',
        'CRM_WEBHOOK_EVENT', 'CRM_WEBHOOK_DELIVERY', 'CRM_INBOUND_MESSAGE');
  PROCEDURE drop_if_exists(p_type VARCHAR2, p_name VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_objects WHERE object_name = p_name AND object_type = p_type;
    IF v_cnt = 0 THEN
      DBMS_OUTPUT.PUT_LINE('skip (not found) ' || p_type || ' ' || p_name);
      RETURN;
    END IF;
    IF p_type = 'TABLE' THEN
      EXECUTE IMMEDIATE 'DROP TABLE ' || p_name || ' CASCADE CONSTRAINTS PURGE';
    ELSE
      EXECUTE IMMEDIATE 'DROP PACKAGE ' || p_name;
    END IF;
    DBMS_OUTPUT.PUT_LINE('dropped ' || p_type || ' ' || p_name);
  END;
BEGIN
  FOR i IN 1 .. v_pkgs.COUNT LOOP drop_if_exists('PACKAGE', v_pkgs(i)); END LOOP;
  FOR i IN 1 .. v_tables.COUNT LOOP drop_if_exists('TABLE', v_tables(i)); END LOOP;
END;
/
PROMPT === Remaining objects from this module (expect none)
SELECT object_name, object_type FROM user_objects
 WHERE object_name IN ('CRM_COUNTRY', 'CRM_CURRENCY', 'CRM_LEGAL_ENTITY', 'CRM_ENTITY_CURRENCY', 'CRM_BRANCH',
        'CRM_LOCATION', 'CRM_SERVICE_TYPE', 'CRM_EQUIPMENT_TYPE', 'CRM_PACKAGE_TYPE', 'CRM_INCOTERM',
        'CRM_TAX_CODE', 'CRM_TAX_RULE', 'CRM_CHARGE_CODE', 'CRM_HS_CODE', 'CRM_FX_RATE',
        'CRM_TERM_TEMPLATE', 'CRM_MARGIN_POLICY', 'CRM_ROLE', 'CRM_APPROVAL_RULE', 'CRM_DOC_SEQUENCE',
        'CRM_APP_USER', 'CRM_USER_ROLE', 'CRM_PARTY', 'CRM_CONTACT', 'CRM_LEAD', 'CRM_OPPORTUNITY',
        'CRM_ACTIVITY', 'CRM_FX_SNAPSHOT', 'CRM_FX_SNAPSHOT_RATE', 'CRM_QUOTE_HEADER',
        'CRM_QUOTE_VERSION', 'CRM_QUOTE_OPTION', 'CRM_QUOTE_CARGO_LINE', 'CRM_QUOTE_LEG', 'CRM_LEG_AIR',
        'CRM_LEG_OCEAN', 'CRM_LEG_ROAD', 'CRM_LEG_RAIL', 'CRM_LEG_CUSTOMS', 'CRM_LEG_CUSTOMS_LINE',
        'CRM_LEG_COURIER', 'CRM_LEG_EQUIPMENT', 'CRM_QUOTE_CHARGE', 'CRM_QUOTE_TERM',
        'CRM_QUOTE_STATUS_HISTORY', 'CRM_QUOTE_APPROVAL', 'CRM_QUOTE_DOCUMENT', 'CRM_QUOTE_ACCEPTANCE',
        'CRM_CONTRACT', 'CRM_RATE_MAPPING_TEMPLATE', 'CRM_RATE_IMPORT_BATCH', 'CRM_RATE_IMPORT_ROW',
        'CRM_CONTRACT_RATE', 'CRM_VENDOR_RFQ', 'CRM_VENDOR_RFQ_REPLY', 'CRM_WEBHOOK_SUBSCRIPTION',
        'CRM_WEBHOOK_EVENT', 'CRM_WEBHOOK_DELIVERY', 'CRM_INBOUND_MESSAGE')
    OR object_name IN ('CRM_INTEGRATION_PKG', 'CRM_RATE_PKG', 'CRM_QUOTE_PKG', 'CRM_PARTY_PKG', 'CRM_SECURITY_PKG',
        'CRM_MASTER_PKG', 'CRM_UTIL_PKG');

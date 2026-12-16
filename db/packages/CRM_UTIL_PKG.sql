CREATE OR REPLACE PACKAGE CRM_UTIL_PKG AS
  -- Shared error helpers. The .NET DAL maps these codes to HTTP responses:
  --   -20001 not found (404), -20002 stale row version (409), -20003 rule violation (422), -20004 frozen (409).
  c_not_found CONSTANT PLS_INTEGER := -20001;
  c_stale     CONSTANT PLS_INTEGER := -20002;
  c_rule      CONSTANT PLS_INTEGER := -20003;
  c_frozen    CONSTANT PLS_INTEGER := -20004;

  PROCEDURE RAISE_NOT_FOUND_OR_STALE(p_table IN VARCHAR2, p_pk_col IN VARCHAR2, p_id IN NUMBER);
  PROCEDURE RAISE_RULE(p_message IN VARCHAR2);
END CRM_UTIL_PKG;
/

CREATE OR REPLACE PACKAGE BODY CRM_UTIL_PKG AS
  PROCEDURE RAISE_NOT_FOUND_OR_STALE(p_table IN VARCHAR2, p_pk_col IN VARCHAR2, p_id IN NUMBER) IS
    v_count NUMBER;
  BEGIN
    EXECUTE IMMEDIATE 'SELECT COUNT(*) FROM ' || DBMS_ASSERT.SIMPLE_SQL_NAME(p_table)
                      || ' WHERE ' || DBMS_ASSERT.SIMPLE_SQL_NAME(p_pk_col) || ' = :id'
      INTO v_count USING p_id;
    IF v_count = 0 THEN
      RAISE_APPLICATION_ERROR(c_not_found, p_table || ' ' || p_id || ' was not found.');
    END IF;
    RAISE_APPLICATION_ERROR(c_stale, p_table || ' ' || p_id || ' was changed by another user. Reload and try again.');
  END RAISE_NOT_FOUND_OR_STALE;

  PROCEDURE RAISE_RULE(p_message IN VARCHAR2) IS
  BEGIN
    RAISE_APPLICATION_ERROR(c_rule, p_message);
  END RAISE_RULE;
END CRM_UTIL_PKG;
/

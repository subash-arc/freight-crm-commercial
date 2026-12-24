PROMPT === Step 2: columns on quote services and approval steps
DECLARE
  PROCEDURE run_ddl(p_sql VARCHAR2) IS
  BEGIN
    EXECUTE IMMEDIATE p_sql;
  EXCEPTION WHEN OTHERS THEN IF SQLCODE NOT IN (-955, -1430, -2275) THEN RAISE; END IF;  -- already there
  END;
  PROCEDURE add_ref(p_table VARCHAR2, p_abbr VARCHAR2, p_column VARCHAR2, p_target VARCHAR2, p_key VARCHAR2) IS
  BEGIN
    run_ddl('ALTER TABLE ' || p_table || ' ADD (' || p_column || ' NUMBER(19))');
    run_ddl('ALTER TABLE ' || p_table || ' ADD CONSTRAINT FK_' || p_abbr || '_' || p_column || ' FOREIGN KEY (' || p_column || ') REFERENCES ' || p_target || ' (' || p_key || ')');
    run_ddl('CREATE INDEX IX_' || p_abbr || '_' || p_column || ' ON ' || p_table || ' (' || p_column || ')');
  END;
BEGIN
  add_ref('CRM_QUOTE_LEG', 'QUOLEG', 'DEPARTMENT_ID', 'CRM_DEPARTMENT', 'DEPARTMENT_ID');
  add_ref('CRM_QUOTE_APPROVAL', 'QUOAPP', 'DEPARTMENT_ID', 'CRM_DEPARTMENT', 'DEPARTMENT_ID');
  add_ref('CRM_QUOTE_APPROVAL', 'QUOAPP', 'ON_BEHALF_OF_ID', 'CRM_APP_USER', 'APP_USER_ID');
  run_ddl('ALTER TABLE CRM_QUOTE_APPROVAL ADD (SCOPE_TEXT VARCHAR2(500 CHAR))');
  run_ddl('ALTER TABLE CRM_QUOTE_APPROVAL ADD (SCOPE_SELL_BASE NUMBER(18,4))');
  run_ddl('ALTER TABLE CRM_QUOTE_APPROVAL ADD (SCOPE_MARGIN_BASE NUMBER(18,4))');
END;
/

PROMPT === Step 3: approval rules may name a department, and an approver may forward a step
DECLARE
  PROCEDURE replace_check(p_table VARCHAR2, p_name VARCHAR2, p_condition VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_constraints WHERE constraint_name = p_name;
    IF v_cnt > 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' DROP CONSTRAINT ' || p_name;
    END IF;
    EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' ADD CONSTRAINT ' || p_name || ' CHECK (' || p_condition || ')';
  END;
BEGIN
  replace_check('CRM_APPROVAL_RULE', 'CK_APPRUL_APPROVER_TYPE', q'[APPROVER_TYPE IN ('LINE_MANAGER', 'ROLE', 'DEPARTMENT')]');
  replace_check('CRM_QUOTE_APPROVAL', 'CK_QUOAPP_DECISION', q'[DECISION IN ('PENDING', 'APPROVED', 'REJECTED', 'RETURNED', 'FORWARDED', 'CANCELLED')]');
END;
/


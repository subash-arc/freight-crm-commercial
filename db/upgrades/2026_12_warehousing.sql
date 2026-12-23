PROMPT === Step 2: contract term, rate period and monthly totals
DECLARE
  PROCEDURE add_column(p_table VARCHAR2, p_column VARCHAR2, p_type VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_tab_columns WHERE table_name = p_table AND column_name = p_column;
    IF v_cnt = 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' ADD (' || p_column || ' ' || p_type || ')';
      DBMS_OUTPUT.PUT_LINE('added ' || p_table || '.' || p_column);
    ELSE
      DBMS_OUTPUT.PUT_LINE('skip (exists) ' || p_table || '.' || p_column);
    END IF;
  END;
  PROCEDURE add_check(p_table VARCHAR2, p_name VARCHAR2, p_condition VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_constraints WHERE constraint_name = p_name;
    IF v_cnt = 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' ADD CONSTRAINT ' || p_name || ' CHECK (' || p_condition || ')';
    END IF;
  END;
  PROCEDURE add_rate_period(p_table VARCHAR2, p_check VARCHAR2) IS
  BEGIN
    add_column(p_table, 'RATE_PERIOD', 'VARCHAR2(10 CHAR)');
    add_check(p_table, p_check, q'[RATE_PERIOD IN ('DAY', 'WEEK', 'MONTH', 'ONCE')]');
  END;
BEGIN
  add_column('CRM_QUOTE_VERSION', 'TERM_MONTHS', 'NUMBER(10)');
  add_column('CRM_QUOTE_VERSION', 'MONTHLY_SELL_QUOTE_CCY', 'NUMBER(18,4)');
  add_column('CRM_QUOTE_VERSION', 'ONE_OFF_SELL_QUOTE_CCY', 'NUMBER(18,4)');
  add_check('CRM_QUOTE_VERSION', 'CK_QUOTE_VERSION_R2', 'TERM_MONTHS IS NULL OR TERM_MONTHS > 0');
  add_column('CRM_QUOTE_TEMPLATE', 'TERM_MONTHS', 'NUMBER(10)');
  add_check('CRM_QUOTE_TEMPLATE', 'CK_QUOTE_TEMPLATE_R3', 'TERM_MONTHS IS NULL OR TERM_MONTHS > 0');
  add_rate_period('CRM_QUOTE_CHARGE', 'CK_QUOCHA_RATE_PERIOD');
  add_rate_period('CRM_TEMPLATE_CHARGE', 'CK_TEMCHA_RATE_PERIOD');
  add_rate_period('CRM_CONTRACT_RATE', 'CK_CONRAT_RATE_PERIOD');
END;
/

PROMPT === Step 3: warehouse details for warehousing services on draft quotes (sent quotes stay as they were)
INSERT INTO CRM_LEG_WAREHOUSE (QUOTE_LEG_ID, QUOTE_VERSION_ID, CREATED_BY_ID)
SELECT l.QUOTE_LEG_ID, l.QUOTE_VERSION_ID, 0
  FROM CRM_QUOTE_LEG l
  JOIN CRM_SERVICE_TYPE s ON s.SERVICE_TYPE_ID = l.SERVICE_TYPE_ID AND s.MODE_GROUP = 'WAREHOUSE'
  JOIN CRM_QUOTE_VERSION v ON v.QUOTE_VERSION_ID = l.QUOTE_VERSION_ID AND v.VERSION_STATUS = 'DRAFT'
 WHERE NOT EXISTS (SELECT 1 FROM CRM_LEG_WAREHOUSE w WHERE w.QUOTE_LEG_ID = l.QUOTE_LEG_ID);


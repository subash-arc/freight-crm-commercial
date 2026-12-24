PROMPT === Step 1: delivery details
DECLARE
  PROCEDURE add_column(p_column VARCHAR2, p_type VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_tab_columns WHERE table_name = 'CRM_LEG_COURIER' AND column_name = p_column;
    IF v_cnt = 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE CRM_LEG_COURIER ADD (' || p_column || ' ' || p_type || ')';
      DBMS_OUTPUT.PUT_LINE('added CRM_LEG_COURIER.' || p_column);
    ELSE
      DBMS_OUTPUT.PUT_LINE('skip (exists) CRM_LEG_COURIER.' || p_column);
    END IF;
  END;
  PROCEDURE add_check(p_name VARCHAR2, p_condition VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_constraints WHERE constraint_name = p_name;
    IF v_cnt = 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE CRM_LEG_COURIER ADD CONSTRAINT ' || p_name || ' CHECK (' || p_condition || ')';
    END IF;
  END;
BEGIN
  add_column('DELIVERY_SPEED', 'VARCHAR2(20 CHAR)');
  add_column('INCLUDED_WEIGHT_KG', 'NUMBER(18,4)');
  add_column('ATTEMPTS_INCLUDED', 'NUMBER(10)');
  add_column('CASH_ON_DELIVERY', 'NUMBER(1) DEFAULT 0 NOT NULL');
  add_check('CK_LEGCOU_DELIVERY_SPEED', q'[DELIVERY_SPEED IN ('SAME_DAY', 'NEXT_DAY', 'STANDARD')]');
  add_check('CK_LEGCOU_CASH_ON_DELIVERY', 'CASH_ON_DELIVERY IN (0, 1)');
END;
/


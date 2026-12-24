PROMPT === Step 1: why a quotation was cancelled
DECLARE
  v_cnt NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_cnt FROM user_tab_columns WHERE table_name = 'CRM_QUOTE_HEADER' AND column_name = 'CANCEL_REASON';
  IF v_cnt = 0 THEN
    EXECUTE IMMEDIATE q'[ALTER TABLE CRM_QUOTE_HEADER ADD (CANCEL_REASON VARCHAR2(30 CHAR) CONSTRAINT CK_QUOHEA_CANCEL_REASON CHECK (CANCEL_REASON IN ('CUSTOMER_WITHDREW', 'NO_CAPACITY', 'COMPLIANCE', 'CREDIT', 'DUPLICATE', 'OTHER')))]';
  END IF;
END;
/

PROMPT === Step 2: permission to withdraw an offer or reopen a quotation (Manager, HOD and GM)
DECLARE
  v_new NUMBER;
BEGIN
  INSERT INTO CRM_APP_FUNCTION (FUNCTION_CODE, FUNCTION_NAME, FUNCTION_GROUP, DESCRIPTION, HAS_VIEW, HAS_CREATE, HAS_EDIT, HAS_APPROVE, SORT_NO, CREATED_BY_ID)
  SELECT 'QUOTE_REOPEN', 'Withdraw an offer or reopen a quotation', 'Quotations',
         'Take back an offer the customer has not answered, and reopen a lost or cancelled quotation within 90 days.', 0, 0, 1, 0, 75, 0 FROM dual
   WHERE NOT EXISTS (SELECT 1 FROM CRM_APP_FUNCTION WHERE FUNCTION_CODE = 'QUOTE_REOPEN');
  v_new := SQL%ROWCOUNT;
  -- only together with the function, so a later run keeps what was changed on the screen
  IF v_new = 1 THEN
    INSERT INTO CRM_ROLE_PERMISSION (ROLE_ID, APP_FUNCTION_ID, CAN_VIEW, CAN_CREATE, CAN_EDIT, CAN_APPROVE, CREATED_BY_ID)
    SELECT r.ROLE_ID, f.APP_FUNCTION_ID, 0, 0, 1, 0, 0
      FROM CRM_ROLE r CROSS JOIN CRM_APP_FUNCTION f
     WHERE r.ROLE_CODE IN ('MANAGER', 'HOD', 'GM') AND f.FUNCTION_CODE = 'QUOTE_REOPEN';
  END IF;
  COMMIT;
END;
/


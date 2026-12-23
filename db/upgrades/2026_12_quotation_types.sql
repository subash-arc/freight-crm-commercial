PROMPT === Step 2: quotation type on quotes, templates, margin policies and terms; new units
DECLARE
  PROCEDURE run_if_missing(p_count NUMBER, p_what VARCHAR2, p_sql VARCHAR2) IS
  BEGIN
    IF p_count = 0 THEN
      EXECUTE IMMEDIATE p_sql;
      DBMS_OUTPUT.PUT_LINE('added ' || p_what);
    ELSE
      DBMS_OUTPUT.PUT_LINE('skip (exists) ' || p_what);
    END IF;
  END;
  PROCEDURE add_column(p_table VARCHAR2, p_column VARCHAR2, p_type VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_tab_columns WHERE table_name = p_table AND column_name = p_column;
    run_if_missing(v_cnt, p_table || '.' || p_column, 'ALTER TABLE ' || p_table || ' ADD (' || p_column || ' ' || p_type || ')');
  END;
  PROCEDURE add_constraint(p_table VARCHAR2, p_name VARCHAR2, p_def VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_constraints WHERE constraint_name = p_name;
    run_if_missing(v_cnt, p_name, 'ALTER TABLE ' || p_table || ' ADD CONSTRAINT ' || p_name || ' ' || p_def);
  END;
  PROCEDURE add_index(p_name VARCHAR2, p_table VARCHAR2, p_column VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_indexes WHERE index_name = p_name;
    run_if_missing(v_cnt, p_name, 'CREATE INDEX ' || p_name || ' ON ' || p_table || ' (' || p_column || ')');
  END;
  -- the unit list grew, so its check is replaced
  PROCEDURE replace_unit_check(p_table VARCHAR2, p_name VARCHAR2, p_column VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM user_constraints WHERE constraint_name = p_name;
    IF v_cnt > 0 THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' DROP CONSTRAINT ' || p_name;
    END IF;
    EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' ADD CONSTRAINT ' || p_name || ' CHECK (' || p_column || q'[ IN ('PER_SHIPMENT', 'PER_CONTAINER', 'PER_KG', 'PER_CHARGEABLE_KG', 'PER_CBM', 'PER_WM', 'PER_BL', 'PER_AWB', 'PER_TRUCK', 'PER_HS_LINE', 'PER_BOE', 'PER_PALLET', 'PER_ORDER', 'PER_PIECE', 'PER_CARTON', 'PER_SQM', 'PER_HOUR', 'PER_DROP', 'PER_DAY', 'PCT_OF_VALUE', 'PCT_OF_FREIGHT', 'LUMPSUM'))]';
    DBMS_OUTPUT.PUT_LINE('new units allowed on ' || p_table);
  END;
BEGIN
  add_column('CRM_QUOTE_HEADER', 'QUOTATION_TYPE_ID', 'NUMBER(19)');
  add_column('CRM_QUOTE_TEMPLATE', 'QUOTATION_TYPE_ID', 'NUMBER(19)');
  add_column('CRM_MARGIN_POLICY', 'QUOTATION_TYPE_ID', 'NUMBER(19)');
  add_column('CRM_TERM_TEMPLATE', 'QUOTATION_TYPE_ID', 'NUMBER(19)');
  add_constraint('CRM_QUOTE_HEADER', 'FK_QUOHEA_QUOTATION_TYPE_ID', 'FOREIGN KEY (QUOTATION_TYPE_ID) REFERENCES CRM_QUOTATION_TYPE (QUOTATION_TYPE_ID)');
  add_index('IX_QUOHEA_QUOTATION_TYPE_ID', 'CRM_QUOTE_HEADER', 'QUOTATION_TYPE_ID');
  add_constraint('CRM_QUOTE_TEMPLATE', 'FK_QUOTEM_QUOTATION_TYPE_ID', 'FOREIGN KEY (QUOTATION_TYPE_ID) REFERENCES CRM_QUOTATION_TYPE (QUOTATION_TYPE_ID)');
  add_index('IX_QUOTEM_QUOTATION_TYPE_ID', 'CRM_QUOTE_TEMPLATE', 'QUOTATION_TYPE_ID');
  add_constraint('CRM_MARGIN_POLICY', 'FK_MARPOL_QUOTATION_TYPE_ID', 'FOREIGN KEY (QUOTATION_TYPE_ID) REFERENCES CRM_QUOTATION_TYPE (QUOTATION_TYPE_ID)');
  add_index('IX_MARPOL_QUOTATION_TYPE_ID', 'CRM_MARGIN_POLICY', 'QUOTATION_TYPE_ID');
  add_constraint('CRM_TERM_TEMPLATE', 'FK_TERTEM_QUOTATION_TYPE_ID', 'FOREIGN KEY (QUOTATION_TYPE_ID) REFERENCES CRM_QUOTATION_TYPE (QUOTATION_TYPE_ID)');
  add_index('IX_TERTEM_QUOTATION_TYPE_ID', 'CRM_TERM_TEMPLATE', 'QUOTATION_TYPE_ID');
  replace_unit_check('CRM_SERVICE_TYPE', 'CK_SERTYP_DEFAULT_BASIS', 'DEFAULT_BASIS');
  replace_unit_check('CRM_CHARGE_CODE', 'CK_CHACOD_DEFAULT_BASIS', 'DEFAULT_BASIS');
  replace_unit_check('CRM_QUOTE_CHARGE', 'CK_QUOCHA_BASIS', 'BASIS');
  replace_unit_check('CRM_TEMPLATE_CHARGE', 'CK_TEMCHA_BASIS', 'BASIS');
  replace_unit_check('CRM_CONTRACT_RATE', 'CK_CONRAT_BASIS', 'BASIS');
  replace_unit_check('CRM_VENDOR_RFQ_REPLY', 'CK_VENRFQREP_BASIS', 'BASIS');
END;
/

PROMPT === Step 3: Handling charge code
DECLARE
  v_cnt NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_cnt FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = 'HDL';
  IF v_cnt = 0 THEN
    INSERT INTO CRM_CHARGE_CODE (CHARGE_CODE, CHARGE_NAME, DEFAULT_BASIS, IS_SIDE_REQUIRED, CHARGE_CATEGORY, DEFAULT_BILLING, IS_PASS_THROUGH, APPLICABLE_SERVICES, CREATED_BY_ID)
    VALUES ('HDL', 'Handling', NULL, 0, 'OTHER', 'MARGIN', 0, 'ROAD_FTL,ROAD_LTL,COURIER,WAREHOUSE', 0);
  END IF;
  UPDATE CRM_CHARGE_CODE SET CHARGE_NAME = 'Admin / service fee', UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
   WHERE CHARGE_CODE = 'ADMIN' AND CHARGE_NAME = 'Admin / handling fee';
END;
/


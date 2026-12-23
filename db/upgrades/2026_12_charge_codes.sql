PROMPT === Step 1: new columns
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
  -- some codes take their unit from the service, so DEFAULT_BASIS may be empty
  PROCEDURE make_nullable(p_table VARCHAR2, p_column VARCHAR2) IS
    v_nullable VARCHAR2(1);
  BEGIN
    SELECT nullable INTO v_nullable FROM user_tab_columns WHERE table_name = p_table AND column_name = p_column;
    IF v_nullable = 'N' THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || p_table || ' MODIFY (' || p_column || ' NULL)';
    END IF;
  END;
BEGIN
  make_nullable('CRM_CHARGE_CODE', 'DEFAULT_BASIS');
  add_column('CRM_SERVICE_TYPE', 'DEFAULT_BASIS', 'VARCHAR2(30 CHAR)');
  add_constraint('CRM_SERVICE_TYPE', 'CK_SERTYP_DEFAULT_BASIS', q'[CHECK (DEFAULT_BASIS IN ('PER_SHIPMENT', 'PER_CONTAINER', 'PER_KG', 'PER_CHARGEABLE_KG', 'PER_CBM', 'PER_WM', 'PER_BL', 'PER_AWB', 'PER_TRUCK', 'PER_HS_LINE', 'PER_BOE', 'PER_PALLET', 'PER_DAY', 'PCT_OF_VALUE', 'PCT_OF_FREIGHT', 'LUMPSUM'))]');
  add_column('CRM_CHARGE_CODE', 'IS_SIDE_REQUIRED', 'NUMBER(1) DEFAULT 0 NOT NULL');
  add_constraint('CRM_CHARGE_CODE', 'CK_CHACOD_IS_SIDE_REQUIRED', q'[CHECK (IS_SIDE_REQUIRED IN (0, 1))]');
  add_column('CRM_QUOTE_CHARGE', 'CHARGE_SIDE', 'VARCHAR2(20 CHAR)');
  add_constraint('CRM_QUOTE_CHARGE', 'CK_QUOCHA_CHARGE_SIDE', q'[CHECK (CHARGE_SIDE IN ('ORIGIN', 'DESTINATION'))]');
  add_column('CRM_QUOTE_CHARGE', 'EQUIPMENT_TYPE_ID', 'NUMBER(19)');
  add_constraint('CRM_QUOTE_CHARGE', 'FK_QUOCHA_EQUIPMENT_TYPE_ID', q'[FOREIGN KEY (EQUIPMENT_TYPE_ID) REFERENCES CRM_EQUIPMENT_TYPE (EQUIPMENT_TYPE_ID)]');
  add_index('IX_QUOCHA_EQUIPMENT_TYPE_ID', 'CRM_QUOTE_CHARGE', 'EQUIPMENT_TYPE_ID');
  add_column('CRM_VENDOR_RFQ_REPLY', 'CHARGE_SIDE', 'VARCHAR2(20 CHAR)');
  add_constraint('CRM_VENDOR_RFQ_REPLY', 'CK_VENRFQREP_CHARGE_SIDE', q'[CHECK (CHARGE_SIDE IN ('ORIGIN', 'DESTINATION'))]');
  add_column('CRM_VENDOR_RFQ_REPLY', 'EQUIPMENT_TYPE_ID', 'NUMBER(19)');
  add_constraint('CRM_VENDOR_RFQ_REPLY', 'FK_VENRFQREP_EQUIPMENT_TYPE_ID', q'[FOREIGN KEY (EQUIPMENT_TYPE_ID) REFERENCES CRM_EQUIPMENT_TYPE (EQUIPMENT_TYPE_ID)]');
  add_index('IX_VENRFQREP_EQUIPMENT_TYPE_ID', 'CRM_VENDOR_RFQ_REPLY', 'EQUIPMENT_TYPE_ID');
  add_column('CRM_CONTRACT_RATE', 'CHARGE_SIDE', 'VARCHAR2(20 CHAR)');
  add_constraint('CRM_CONTRACT_RATE', 'CK_CONRAT_CHARGE_SIDE', q'[CHECK (CHARGE_SIDE IN ('ORIGIN', 'DESTINATION'))]');
  add_column('CRM_CONTRACT_RATE', 'DESCRIPTION', 'VARCHAR2(300 CHAR)');
  add_column('CRM_RATE_IMPORT_ROW', 'CHARGE_SIDE', 'VARCHAR2(20 CHAR)');
  add_column('CRM_RATE_IMPORT_ROW', 'DESCRIPTION', 'VARCHAR2(300 CHAR)');
END;
/

PROMPT === Step 2: default unit per service
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_CHARGEABLE_KG' WHERE SERVICE_CODE = 'AIR' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_CONTAINER' WHERE SERVICE_CODE = 'OCEAN_FCL' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_WM' WHERE SERVICE_CODE = 'OCEAN_LCL' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_TRUCK' WHERE SERVICE_CODE = 'ROAD_FTL' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_CHARGEABLE_KG' WHERE SERVICE_CODE = 'ROAD_LTL' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_CONTAINER' WHERE SERVICE_CODE = 'RAIL' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_BOE' WHERE SERVICE_CODE = 'CUSTOMS' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_CHARGEABLE_KG' WHERE SERVICE_CODE = 'COURIER' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_DAY' WHERE SERVICE_CODE = 'WAREHOUSE' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PCT_OF_VALUE' WHERE SERVICE_CODE = 'INSURANCE' AND DEFAULT_BASIS IS NULL;
UPDATE CRM_SERVICE_TYPE SET DEFAULT_BASIS = 'PER_SHIPMENT' WHERE SERVICE_CODE = 'GENERAL' AND DEFAULT_BASIS IS NULL;

PROMPT === Step 3: move everything to the short charge code list
DECLARE
  PROCEDURE add_code(p_code VARCHAR2, p_name VARCHAR2, p_basis VARCHAR2, p_side NUMBER, p_category VARCHAR2,
                     p_billing VARCHAR2, p_pass NUMBER, p_services VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_code;
    IF v_cnt = 0 THEN
      INSERT INTO CRM_CHARGE_CODE (CHARGE_CODE, CHARGE_NAME, DEFAULT_BASIS, IS_SIDE_REQUIRED, CHARGE_CATEGORY,
                                   DEFAULT_BILLING, IS_PASS_THROUGH, APPLICABLE_SERVICES, CREATED_BY_ID)
      VALUES (p_code, p_name, p_basis, p_side, p_category, p_billing, p_pass, p_services, 0);
    END IF;
  END;

  -- Repoints every line from the old code to the new one, keeps the old name as the description where there was none
  -- (so quotes already sent still read the same), and retires the old code. Prices, units and totals are not touched.
  PROCEDURE move(p_old VARCHAR2, p_new VARCHAR2, p_side VARCHAR2 DEFAULT NULL) IS
    v_old NUMBER; v_new NUMBER; v_name VARCHAR2(150 CHAR); v_basis VARCHAR2(30 CHAR); v_cnt NUMBER := 0;
  BEGIN
    SELECT MAX(CHARGE_CODE_ID), MAX(CHARGE_NAME), MAX(DEFAULT_BASIS) INTO v_old, v_name, v_basis
      FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_old AND IS_ACTIVE = 1;
    IF v_old IS NULL THEN RETURN; END IF;
    SELECT CHARGE_CODE_ID INTO v_new FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_new;

    UPDATE CRM_QUOTE_CHARGE SET CHARGE_CODE_ID = v_new, CHARGE_SIDE = NVL(CHARGE_SIDE, p_side), DESCRIPTION = NVL(DESCRIPTION, v_name),
           UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1 WHERE CHARGE_CODE_ID = v_old;
    v_cnt := v_cnt + SQL%ROWCOUNT;
    UPDATE CRM_CONTRACT_RATE SET CHARGE_CODE_ID = v_new, CHARGE_SIDE = NVL(CHARGE_SIDE, p_side), DESCRIPTION = NVL(DESCRIPTION, v_name),
           UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1 WHERE CHARGE_CODE_ID = v_old;
    v_cnt := v_cnt + SQL%ROWCOUNT;
    UPDATE CRM_VENDOR_RFQ_REPLY SET CHARGE_CODE_ID = v_new, CHARGE_SIDE = NVL(CHARGE_SIDE, p_side), REMARKS = NVL(REMARKS, v_name),
           UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1 WHERE CHARGE_CODE_ID = v_old;
    v_cnt := v_cnt + SQL%ROWCOUNT;
    UPDATE CRM_RATE_IMPORT_ROW SET CHARGE_CODE = p_new, CHARGE_SIDE = NVL(CHARGE_SIDE, p_side), DESCRIPTION = NVL(DESCRIPTION, v_name),
           BASIS = NVL(BASIS, v_basis),
           UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1 WHERE CHARGE_CODE = p_old;
    v_cnt := v_cnt + SQL%ROWCOUNT;
    UPDATE CRM_CHARGE_CODE SET IS_ACTIVE = 0, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1 WHERE CHARGE_CODE_ID = v_old;
    DBMS_OUTPUT.PUT_LINE(RPAD(p_old, 10) || ' -> ' || RPAD(p_new || ' ' || p_side, 16) || v_cnt || ' line(s) moved');
  END;
BEGIN
  -- code, name, unit (NULL = the service's usual unit), needs origin/destination, category, billing, pass-through, services
  add_code('FRT', 'Freight', NULL, 0, 'FREIGHT', 'MARGIN', 0, 'AIR,OCEAN_FCL,OCEAN_LCL,ROAD_FTL,ROAD_LTL,RAIL,COURIER');
  add_code('FUEL', 'Fuel / bunker surcharge', NULL, 0, 'SURCHARGE', 'MARGIN', 0, 'AIR,OCEAN_FCL,OCEAN_LCL,ROAD_FTL,ROAD_LTL,RAIL,COURIER');
  add_code('SEC', 'Security surcharge', NULL, 0, 'SURCHARGE', 'MARGIN', 0, 'AIR,OCEAN_FCL,OCEAN_LCL');
  add_code('SURCH', 'Other surcharge', NULL, 0, 'SURCHARGE', 'MARGIN', 0, 'AIR,OCEAN_FCL,OCEAN_LCL,ROAD_FTL,ROAD_LTL,RAIL,COURIER');
  add_code('THC', 'Terminal handling', NULL, 1, 'DESTINATION', 'MARGIN', 0, 'AIR,OCEAN_FCL,OCEAN_LCL,RAIL');
  add_code('PORT', 'Port and gate charges', 'PER_CONTAINER', 0, 'DESTINATION', 'DISBURSEMENT', 0, 'CUSTOMS,ROAD_FTL,ROAD_LTL,OCEAN_FCL,OCEAN_LCL');
  add_code('CLR', 'Customs clearance fee', 'PER_BOE', 0, 'CUSTOMS', 'MARGIN', 0, 'CUSTOMS');
  add_code('GOV', 'Customs and authority fees', 'PER_BOE', 0, 'CUSTOMS', 'DISBURSEMENT', 0, 'CUSTOMS');
  add_code('STOR', 'Storage', 'PER_DAY', 0, 'OTHER', 'MARGIN', 0, 'WAREHOUSE');

  move('OFRT', 'FRT');
  move('LCLFRT', 'FRT');
  move('AFRT', 'FRT');
  move('TRUCK', 'FRT');
  move('RAILFRT', 'FRT');
  move('CRFRT', 'FRT');
  move('FSC', 'FUEL');
  move('BAF', 'FUEL');
  move('SSC', 'SEC');
  move('ISPS', 'SEC');
  move('CAF', 'SURCH');
  move('PSS', 'SURCH');
  move('BORDER', 'SURCH');
  move('THC-O', 'THC', 'ORIGIN');
  move('THC-D', 'THC', 'DESTINATION');
  move('PORT-HDL', 'PORT');
  move('TOKEN', 'PORT');
  move('BL-FEE', 'DOC');
  move('AWB-FEE', 'DOC');
  move('BL-AMEND', 'DOC');
  move('TELEX-REL', 'DOC');
  move('CLR-FEE', 'CLR');
  move('CLR-HSL', 'CLR');
  move('BOE', 'GOV');
  move('PERMIT', 'GOV');
  move('WH-STOR', 'STOR');

  UPDATE CRM_CHARGE_CODE SET APPLICABLE_SERVICES = 'AIR,OCEAN_FCL,OCEAN_LCL,ROAD_FTL,ROAD_LTL,RAIL,COURIER,GENERAL'
   WHERE CHARGE_CODE = 'DOC' AND APPLICABLE_SERVICES = 'GENERAL';
END;
/
COMMIT;

PROMPT Retired codes that carried a GL account or a tax code (copy these to the new code by hand; expect none)
SELECT CHARGE_CODE, GL_REVENUE_ACCOUNT, GL_COST_ACCOUNT, DEFAULT_TAX_CODE_ID FROM CRM_CHARGE_CODE
 WHERE IS_ACTIVE = 0 AND (GL_REVENUE_ACCOUNT IS NOT NULL OR GL_COST_ACCOUNT IS NOT NULL OR DEFAULT_TAX_CODE_ID IS NOT NULL);


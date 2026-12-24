-- =====================================================================================
-- Trident CRM Commercial module: upgrade that adds local e-commerce quotations
-- For a database installed BEFORE this change. A new install does not need it.
-- Run CRM_03, CRM_04, CRM_05 and CRM_06 first.
--   Step 1 adds the delivery speed, included weight, delivery attempts and cash on delivery to the courier details
--   Step 2 adds the quotation type Local e-commerce with its terms, and one standard template without prices
--   Step 3 replaces the package that reads and writes those columns
-- No row is deleted and no price or total changes. Safe to run again if it stops part-way.
-- Stop the API first, and start the matching API version afterwards.
-- Run in SQL Developer with F5 as the schema owner, or in SQL*Plus: @CRM_08_upgrade_ecommerce.sql
-- Kept as released: a later change gets its own script, so this file is no longer generated.
-- =====================================================================================
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
SET DEFINE OFF
SET SERVEROUTPUT ON
SELECT USER AS schema_name, SYS_CONTEXT('USERENV','DB_NAME') AS db_name FROM dual;
DECLARE
  v_cnt NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_cnt FROM user_tab_columns WHERE table_name = 'CRM_QUOTE_LEG' AND column_name = 'DEPARTMENT_ID';
  IF v_cnt > 0 THEN
    RAISE_APPLICATION_ERROR(-20904, 'This database already has department approvals, so it is past this upgrade. Nothing was changed.');
  END IF;
END;
/
DECLARE
  v_cnt NUMBER;
BEGIN
  -- CRM_06 replaces packages after its data steps, so this procedure is only there when those are done
  SELECT COUNT(*) INTO v_cnt FROM user_procedures WHERE object_name = 'CRM_QUOTE_PKG' AND procedure_name = 'SAVE_LEG_WAREHOUSE';
  IF v_cnt = 0 THEN
    RAISE_APPLICATION_ERROR(-20903, 'Run CRM_06_upgrade_warehousing.sql first. Nothing was changed.');
  END IF;
END;
/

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

PROMPT === Step 2: quotation type and template
PROMPT quotation types (what is offered on each type and the name it is shown under)
DECLARE
  v_new  BOOLEAN;
  v_type NUMBER; -- the type added last

  -- v_new tells the caller whether the type was added now; a type that is already there keeps its own setup
  PROCEDURE add_type(p_code VARCHAR2, p_name VARCHAR2, p_description VARCHAR2, p_freight NUMBER, p_sort NUMBER) IS
  BEGIN
    SELECT MAX(QUOTATION_TYPE_ID) INTO v_type FROM CRM_QUOTATION_TYPE WHERE TYPE_CODE = p_code;
    v_new := v_type IS NULL;
    IF v_new THEN
      INSERT INTO CRM_QUOTATION_TYPE (TYPE_CODE, TYPE_NAME, DESCRIPTION, IS_FREIGHT, SORT_NO, CREATED_BY_ID)
      VALUES (p_code, p_name, p_description, p_freight, p_sort, 0) RETURNING QUOTATION_TYPE_ID INTO v_type;
    END IF;
  END;

  PROCEDURE service(p_service VARCHAR2, p_name VARCHAR2, p_sort NUMBER) IS
  BEGIN
    INSERT INTO CRM_QUOTATION_TYPE_SERVICE (QUOTATION_TYPE_ID, SERVICE_TYPE_ID, DISPLAY_NAME, SORT_NO, CREATED_BY_ID)
    VALUES (v_type, (SELECT SERVICE_TYPE_ID FROM CRM_SERVICE_TYPE WHERE SERVICE_CODE = p_service), p_name, p_sort, 0);
  END;

  -- no unit = the usual unit of the charge code or service
  PROCEDURE charge(p_code VARCHAR2, p_name VARCHAR2, p_basis VARCHAR2, p_sort NUMBER) IS
  BEGIN
    INSERT INTO CRM_QUOTATION_TYPE_CHARGE (QUOTATION_TYPE_ID, CHARGE_CODE_ID, DISPLAY_NAME, DEFAULT_BASIS, SORT_NO, CREATED_BY_ID)
    VALUES (v_type, (SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_code), p_name, p_basis, p_sort, 0);
  END;

  PROCEDURE term(p_code VARCHAR2, p_category VARCHAR2, p_text VARCHAR2) IS
    v_cnt NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_cnt FROM CRM_TERM_TEMPLATE WHERE TERM_CODE = p_code;
    IF v_cnt = 0 THEN
      INSERT INTO CRM_TERM_TEMPLATE (TERM_CODE, TERM_CATEGORY, QUOTATION_TYPE_ID, TERM_TEXT, IS_DEFAULT, CREATED_BY_ID)
      VALUES (p_code, p_category, v_type, p_text, 1, 0);
    END IF;
  END;
BEGIN
  -- nothing listed under a type = every service and charge code, under its standard name
  add_type('FREIGHT', 'Freight and customs', 'Air, sea, land and rail freight, customs clearance and door delivery.', 1, 10);
  IF v_new THEN
    UPDATE CRM_TERM_TEMPLATE SET QUOTATION_TYPE_ID = v_type, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE TERM_CODE IN ('VAL-STD', 'EXC-DUTY', 'EXC-INSP') AND QUOTATION_TYPE_ID IS NULL;
  END IF;

  add_type('LOCAL_TRANSPORT', 'Local transport', 'Trucking within the country, priced per trip, hour or drop.', 0, 20);
  IF v_new THEN
    service('ROAD_FTL', 'Full vehicle', 10);
    service('ROAD_LTL', 'Shared vehicle', 20);
    charge('FRT', 'Transport', NULL, 10);
    charge('HDL', 'Loading and unloading', 'PER_HOUR', 20);
    charge('SURCH', 'Waiting time and extras', 'PER_HOUR', 30);
    charge('FUEL', 'Fuel surcharge', NULL, 40);
    charge('PORT', 'Tolls and gate passes', 'PER_TRUCK', 50);
    charge('ADMIN', 'Service fee', NULL, 60);
    term('VAL-LOCAL', 'VALIDITY', 'Rates are valid until the date shown and subject to vehicle availability at the time of booking.');
    term('EXC-LOCAL', 'EXCLUSION', 'Waiting time, tolls, gate passes, parking and permits are excluded unless shown, and billed at actuals.');
  END IF;

  add_type('WAREHOUSE_3PL', 'Warehousing (3PL)', 'Storage and handling of the customer''s goods, priced per month over a contract term.', 0, 30);
  IF v_new THEN
    service('WAREHOUSE', 'Warehousing', 10);
    service('ROAD_FTL', 'Delivery, full vehicle', 20);
    service('ROAD_LTL', 'Delivery, shared vehicle', 30);
    service('INSURANCE', 'Goods insurance', 40);
    charge('STOR', 'Storage', 'PER_PALLET', 10);
    charge('HDL', 'Handling (receiving, picking, packing)', 'PER_PALLET', 20);
    charge('FRT', 'Delivery', NULL, 30);
    charge('ADMIN', 'Setup and system fees', 'LUMPSUM', 40);
    charge('INS', 'Goods insurance', NULL, 50);
    term('VAL-3PL', 'VALIDITY', 'Rates are valid until the date shown and subject to warehouse space being available when the contract is signed.');
    term('CON-3PL', 'CONDITION', 'Monthly amounts are estimates based on the quantities shown. Invoices follow the actual quantities, and the minimum monthly bill applies where one is agreed.');
    term('EXC-3PL', 'EXCLUSION', 'Insurance of the goods, special packing material and work outside operating hours are excluded unless shown.');
  END IF;

  add_type('LOCAL_ECOMMERCE', 'Local e-commerce', 'Order handling and home delivery within the country, priced per order and estimated per month.', 0, 40);
  IF v_new THEN
    service('WAREHOUSE', 'Storage and order handling', 10);
    service('COURIER', 'Home delivery', 20);
    charge('FRT', 'Delivery', 'PER_ORDER', 10);
    charge('HDL', 'Order handling', 'PER_ORDER', 20);
    charge('STOR', 'Storage', 'PER_PALLET', 30);
    charge('FUEL', 'Fuel surcharge', 'PER_ORDER', 40);
    charge('ADMIN', 'Setup and cash-on-delivery fees', 'PER_ORDER', 50);
    term('VAL-ECOM', 'VALIDITY', 'Rates are valid until the date shown and are based on the number of orders per month shown.');
    term('CON-ECOM', 'CONDITION', 'Monthly amounts are estimates. Invoices follow the actual orders, weights and storage.');
    term('EXC-ECOM', 'EXCLUSION', 'Extra delivery attempts, returns, weight above the included weight and deliveries outside the agreed zone are excluded unless shown.');
  END IF;
END;
/

PROMPT quotation template for local e-commerce (no prices; edit or archive it on the Templates screen)
DECLARE
  v_type NUMBER;
  v_cnt  NUMBER;
  v_tpl  NUMBER;
  v_leg  NUMBER;

  PROCEDURE service(p_seq NUMBER, p_service VARCHAR2, p_detail VARCHAR2) IS
  BEGIN
    INSERT INTO CRM_TEMPLATE_LEG (QUOTE_TEMPLATE_ID, SEQ_NO, SERVICE_TYPE_ID, DETAIL_JSON, CREATED_BY_ID)
    VALUES (v_tpl, p_seq, (SELECT SERVICE_TYPE_ID FROM CRM_SERVICE_TYPE WHERE SERVICE_CODE = p_service), p_detail, 0)
    RETURNING TEMPLATE_LEG_ID INTO v_leg;
  END;

  PROCEDURE charge(p_code VARCHAR2, p_description VARCHAR2, p_basis VARCHAR2, p_period VARCHAR2) IS
  BEGIN
    INSERT INTO CRM_TEMPLATE_CHARGE (TEMPLATE_LEG_ID, QUOTE_TEMPLATE_ID, SEQ_NO, CHARGE_CODE_ID, DESCRIPTION, BASIS, RATE_PERIOD, CREATED_BY_ID)
    VALUES (v_leg, v_tpl, (SELECT COUNT(*) + 1 FROM CRM_TEMPLATE_CHARGE WHERE TEMPLATE_LEG_ID = v_leg),
            (SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_code), p_description, p_basis, p_period, 0);
  END;
BEGIN
  SELECT QUOTATION_TYPE_ID INTO v_type FROM CRM_QUOTATION_TYPE WHERE TYPE_CODE = 'LOCAL_ECOMMERCE';
  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_TEMPLATE WHERE QUOTATION_TYPE_ID = v_type AND TEMPLATE_SCOPE = 'STANDARD';
  IF v_cnt > 0 THEN
    DBMS_OUTPUT.PUT_LINE('skip: there is a standard e-commerce template already');
    RETURN;
  END IF;

  INSERT INTO CRM_QUOTE_TEMPLATE (TEMPLATE_NAME, DESCRIPTION, TEMPLATE_SCOPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, TERM_MONTHS, CREATED_BY_ID)
  VALUES ('E-commerce, 12 months', 'Storage, pick and pack, and home delivery per order. Remove the storage service when the seller keeps the stock.',
          'STANDARD', v_type, 'DOMESTIC', 'WAREHOUSE+COURIER', 12, 0)
  RETURNING QUOTE_TEMPLATE_ID INTO v_tpl;
  service(1, 'WAREHOUSE', NULL);
  charge('STOR', 'Storage', 'PER_PALLET', 'MONTH');
  charge('HDL', 'Pick and pack', 'PER_ORDER', NULL);
  charge('HDL', 'Extra piece', 'PER_PIECE', NULL);
  charge('ADMIN', 'Setup', 'LUMPSUM', 'ONCE');
  service(2, 'COURIER', '{"deliverySpeed":"NEXT_DAY"}');
  charge('FRT', 'Delivery', 'PER_ORDER', NULL);
  charge('FRT', 'Extra weight', 'PER_KG', NULL);
  charge('FRT', 'Return delivery', 'PER_ORDER', NULL);
  charge('ADMIN', 'Cash-on-delivery fee', 'PER_ORDER', NULL);
END;
/
COMMIT;

PROMPT === Step 3: package
CREATE OR REPLACE PACKAGE CRM_QUOTE_PKG AS
  -- Save / get / list procedures for the quote tables.
  -- SAVE_*: pass a NULL id to insert; pass id + row_version to update (optimistic locking).
  -- Errors: ORA-20001 not found, ORA-20002 changed by another user, ORA-20003 rule violation,
  --         ORA-20004 version is frozen. Constraint errors (FK, CHECK, UNIQUE) pass through.

  PROCEDURE ASSERT_VERSION_EDITABLE(p_quote_version_id IN NUMBER);

  -- CRM_FX_SNAPSHOT
  PROCEDURE SAVE_FX_SNAPSHOT(
    p_fx_snapshot_id IN OUT CRM_FX_SNAPSHOT.FX_SNAPSHOT_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT.ROW_VERSION%TYPE,
    p_base_currency_id IN CRM_FX_SNAPSHOT.BASE_CURRENCY_ID%TYPE,
    p_rate_source IN CRM_FX_SNAPSHOT.RATE_SOURCE%TYPE,
    p_taken_at IN CRM_FX_SNAPSHOT.TAKEN_AT%TYPE,
    p_remarks IN CRM_FX_SNAPSHOT.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_FX_SNAPSHOT(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_FX_SNAPSHOT(p_cur OUT SYS_REFCURSOR);

  -- CRM_FX_SNAPSHOT_RATE
  PROCEDURE SAVE_FX_SNAPSHOT_RATE(
    p_fx_snapshot_rate_id IN OUT CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_RATE_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT_RATE.ROW_VERSION%TYPE,
    p_fx_snapshot_id IN CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_ID%TYPE,
    p_currency_id IN CRM_FX_SNAPSHOT_RATE.CURRENCY_ID%TYPE,
    p_rate_to_base IN CRM_FX_SNAPSHOT_RATE.RATE_TO_BASE%TYPE,
    p_buffer_pct IN CRM_FX_SNAPSHOT_RATE.BUFFER_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_FX_SNAPSHOT_RATE(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_HEADER
  PROCEDURE SAVE_QUOTE_HEADER(
    p_quote_header_id IN OUT CRM_QUOTE_HEADER.QUOTE_HEADER_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_HEADER.ROW_VERSION%TYPE,
    p_quote_no IN CRM_QUOTE_HEADER.QUOTE_NO%TYPE,
    p_legal_entity_id IN CRM_QUOTE_HEADER.LEGAL_ENTITY_ID%TYPE,
    p_branch_id IN CRM_QUOTE_HEADER.BRANCH_ID%TYPE,
    p_opportunity_id IN CRM_QUOTE_HEADER.OPPORTUNITY_ID%TYPE,
    p_customer_id IN CRM_QUOTE_HEADER.CUSTOMER_ID%TYPE,
    p_contact_id IN CRM_QUOTE_HEADER.CONTACT_ID%TYPE,
    p_salesperson_id IN CRM_QUOTE_HEADER.SALESPERSON_ID%TYPE,
    p_owner_user_id IN CRM_QUOTE_HEADER.OWNER_USER_ID%TYPE,
    p_quote_type IN CRM_QUOTE_HEADER.QUOTE_TYPE%TYPE,
    p_quotation_type_id IN CRM_QUOTE_HEADER.QUOTATION_TYPE_ID%TYPE,
    p_direction IN CRM_QUOTE_HEADER.DIRECTION%TYPE,
    p_service_scope IN CRM_QUOTE_HEADER.SERVICE_SCOPE%TYPE,
    p_customer_ref IN CRM_QUOTE_HEADER.CUSTOMER_REF%TYPE,
    p_enquiry_channel IN CRM_QUOTE_HEADER.ENQUIRY_CHANNEL%TYPE,
    p_enquiry_received_at IN CRM_QUOTE_HEADER.ENQUIRY_RECEIVED_AT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_HEADER(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_HEADER(p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_VERSION
  PROCEDURE SAVE_QUOTE_VERSION(
    p_quote_version_id IN OUT CRM_QUOTE_VERSION.QUOTE_VERSION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_VERSION.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_VERSION.QUOTE_HEADER_ID%TYPE,
    p_version_no IN CRM_QUOTE_VERSION.VERSION_NO%TYPE,
    p_parent_version_id IN CRM_QUOTE_VERSION.PARENT_VERSION_ID%TYPE,
    p_revision_reason IN CRM_QUOTE_VERSION.REVISION_REASON%TYPE,
    p_incoterm_id IN CRM_QUOTE_VERSION.INCOTERM_ID%TYPE,
    p_incoterm_place IN CRM_QUOTE_VERSION.INCOTERM_PLACE%TYPE,
    p_quote_currency_id IN CRM_QUOTE_VERSION.QUOTE_CURRENCY_ID%TYPE,
    p_valid_from IN CRM_QUOTE_VERSION.VALID_FROM%TYPE,
    p_valid_to IN CRM_QUOTE_VERSION.VALID_TO%TYPE,
    p_validity_basis IN CRM_QUOTE_VERSION.VALIDITY_BASIS%TYPE,
    p_cargo_ready_date IN CRM_QUOTE_VERSION.CARGO_READY_DATE%TYPE,
    p_payment_terms_days IN CRM_QUOTE_VERSION.PAYMENT_TERMS_DAYS%TYPE,
    p_term_months IN CRM_QUOTE_VERSION.TERM_MONTHS%TYPE,
    p_shipper_id IN CRM_QUOTE_VERSION.SHIPPER_ID%TYPE,
    p_consignee_id IN CRM_QUOTE_VERSION.CONSIGNEE_ID%TYPE,
    p_notify_party_id IN CRM_QUOTE_VERSION.NOTIFY_PARTY_ID%TYPE,
    p_fx_snapshot_id IN CRM_QUOTE_VERSION.FX_SNAPSHOT_ID%TYPE,
    p_remarks IN CRM_QUOTE_VERSION.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_VERSION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_VERSION(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_OPTION
  PROCEDURE SAVE_QUOTE_OPTION(
    p_quote_option_id IN OUT CRM_QUOTE_OPTION.QUOTE_OPTION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_OPTION.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_OPTION.QUOTE_VERSION_ID%TYPE,
    p_option_code IN CRM_QUOTE_OPTION.OPTION_CODE%TYPE,
    p_option_label IN CRM_QUOTE_OPTION.OPTION_LABEL%TYPE,
    p_transit_days IN CRM_QUOTE_OPTION.TRANSIT_DAYS%TYPE,
    p_routing_summary IN CRM_QUOTE_OPTION.ROUTING_SUMMARY%TYPE,
    p_is_selected IN CRM_QUOTE_OPTION.IS_SELECTED%TYPE,
    p_sort_no IN CRM_QUOTE_OPTION.SORT_NO%TYPE,
    p_total_buy_base IN CRM_QUOTE_OPTION.TOTAL_BUY_BASE%TYPE,
    p_total_sell_base IN CRM_QUOTE_OPTION.TOTAL_SELL_BASE%TYPE,
    p_margin_base IN CRM_QUOTE_OPTION.MARGIN_BASE%TYPE,
    p_margin_pct IN CRM_QUOTE_OPTION.MARGIN_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_OPTION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_CARGO_LINE
  PROCEDURE SAVE_QUOTE_CARGO_LINE(
    p_quote_cargo_line_id IN OUT CRM_QUOTE_CARGO_LINE.QUOTE_CARGO_LINE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CARGO_LINE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_CARGO_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_QUOTE_CARGO_LINE.LINE_NO%TYPE,
    p_commodity IN CRM_QUOTE_CARGO_LINE.COMMODITY%TYPE,
    p_hs_code_id IN CRM_QUOTE_CARGO_LINE.HS_CODE_ID%TYPE,
    p_package_count IN CRM_QUOTE_CARGO_LINE.PACKAGE_COUNT%TYPE,
    p_package_type_id IN CRM_QUOTE_CARGO_LINE.PACKAGE_TYPE_ID%TYPE,
    p_length_cm IN CRM_QUOTE_CARGO_LINE.LENGTH_CM%TYPE,
    p_width_cm IN CRM_QUOTE_CARGO_LINE.WIDTH_CM%TYPE,
    p_height_cm IN CRM_QUOTE_CARGO_LINE.HEIGHT_CM%TYPE,
    p_gross_weight_kg IN CRM_QUOTE_CARGO_LINE.GROSS_WEIGHT_KG%TYPE,
    p_volume_cbm IN CRM_QUOTE_CARGO_LINE.VOLUME_CBM%TYPE,
    p_is_stackable IN CRM_QUOTE_CARGO_LINE.IS_STACKABLE%TYPE,
    p_is_dg IN CRM_QUOTE_CARGO_LINE.IS_DG%TYPE,
    p_dg_class IN CRM_QUOTE_CARGO_LINE.DG_CLASS%TYPE,
    p_un_no IN CRM_QUOTE_CARGO_LINE.UN_NO%TYPE,
    p_temp_min_c IN CRM_QUOTE_CARGO_LINE.TEMP_MIN_C%TYPE,
    p_temp_max_c IN CRM_QUOTE_CARGO_LINE.TEMP_MAX_C%TYPE,
    p_cargo_value IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE%TYPE,
    p_cargo_value_currency_id IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE_CURRENCY_ID%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_CARGO_LINE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_LEG
  PROCEDURE SAVE_QUOTE_LEG(
    p_quote_leg_id IN OUT CRM_QUOTE_LEG.QUOTE_LEG_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_LEG.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_LEG.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_LEG.QUOTE_OPTION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_LEG.SEQ_NO%TYPE,
    p_service_type_id IN CRM_QUOTE_LEG.SERVICE_TYPE_ID%TYPE,
    p_parent_leg_id IN CRM_QUOTE_LEG.PARENT_LEG_ID%TYPE,
    p_origin_location_id IN CRM_QUOTE_LEG.ORIGIN_LOCATION_ID%TYPE,
    p_destination_location_id IN CRM_QUOTE_LEG.DESTINATION_LOCATION_ID%TYPE,
    p_pickup_address IN CRM_QUOTE_LEG.PICKUP_ADDRESS%TYPE,
    p_delivery_address IN CRM_QUOTE_LEG.DELIVERY_ADDRESS%TYPE,
    p_responsibility_side IN CRM_QUOTE_LEG.RESPONSIBILITY_SIDE%TYPE,
    p_leg_country_id IN CRM_QUOTE_LEG.LEG_COUNTRY_ID%TYPE,
    p_leg_branch_id IN CRM_QUOTE_LEG.LEG_BRANCH_ID%TYPE,
    p_est_transit_days IN CRM_QUOTE_LEG.EST_TRANSIT_DAYS%TYPE,
    p_preferred_vendor_id IN CRM_QUOTE_LEG.PREFERRED_VENDOR_ID%TYPE,
    p_chargeable_qty IN CRM_QUOTE_LEG.CHARGEABLE_QTY%TYPE,
    p_chargeable_uom IN CRM_QUOTE_LEG.CHARGEABLE_UOM%TYPE,
    p_issue_house_doc IN CRM_QUOTE_LEG.ISSUE_HOUSE_DOC%TYPE,
    p_house_doc_type IN CRM_QUOTE_LEG.HOUSE_DOC_TYPE%TYPE,
    p_master_doc_type IN CRM_QUOTE_LEG.MASTER_DOC_TYPE%TYPE,
    p_consolidation_type IN CRM_QUOTE_LEG.CONSOLIDATION_TYPE%TYPE,
    p_leg_buy_base IN CRM_QUOTE_LEG.LEG_BUY_BASE%TYPE,
    p_leg_sell_base IN CRM_QUOTE_LEG.LEG_SELL_BASE%TYPE,
    p_remarks IN CRM_QUOTE_LEG.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_LEG(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_AIR
  PROCEDURE SAVE_LEG_AIR(
    p_leg_air_id IN OUT CRM_LEG_AIR.LEG_AIR_ID%TYPE,
    p_row_version IN OUT CRM_LEG_AIR.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_AIR.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_AIR.QUOTE_VERSION_ID%TYPE,
    p_airline_id IN CRM_LEG_AIR.AIRLINE_ID%TYPE,
    p_routing IN CRM_LEG_AIR.ROUTING%TYPE,
    p_service_level IN CRM_LEG_AIR.SERVICE_LEVEL%TYPE,
    p_volumetric_divisor IN CRM_LEG_AIR.VOLUMETRIC_DIVISOR%TYPE,
    p_actual_weight_kg IN CRM_LEG_AIR.ACTUAL_WEIGHT_KG%TYPE,
    p_volume_weight_kg IN CRM_LEG_AIR.VOLUME_WEIGHT_KG%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_AIR.CHARGEABLE_WEIGHT_KG%TYPE,
    p_weight_break IN CRM_LEG_AIR.WEIGHT_BREAK%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_AIR(p_leg_air_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_AIR(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_AIR(p_leg_air_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_OCEAN
  PROCEDURE SAVE_LEG_OCEAN(
    p_leg_ocean_id IN OUT CRM_LEG_OCEAN.LEG_OCEAN_ID%TYPE,
    p_row_version IN OUT CRM_LEG_OCEAN.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_OCEAN.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_OCEAN.QUOTE_VERSION_ID%TYPE,
    p_carrier_id IN CRM_LEG_OCEAN.CARRIER_ID%TYPE,
    p_pol_id IN CRM_LEG_OCEAN.POL_ID%TYPE,
    p_pod_id IN CRM_LEG_OCEAN.POD_ID%TYPE,
    p_final_delivery_id IN CRM_LEG_OCEAN.FINAL_DELIVERY_ID%TYPE,
    p_transhipment_port_id IN CRM_LEG_OCEAN.TRANSHIPMENT_PORT_ID%TYPE,
    p_service_contract_no IN CRM_LEG_OCEAN.SERVICE_CONTRACT_NO%TYPE,
    p_free_days_detention IN CRM_LEG_OCEAN.FREE_DAYS_DETENTION%TYPE,
    p_free_days_demurrage IN CRM_LEG_OCEAN.FREE_DAYS_DEMURRAGE%TYPE,
    p_free_days_combined IN CRM_LEG_OCEAN.FREE_DAYS_COMBINED%TYPE,
    p_revenue_tons IN CRM_LEG_OCEAN.REVENUE_TONS%TYPE,
    p_sailing_frequency IN CRM_LEG_OCEAN.SAILING_FREQUENCY%TYPE,
    p_cutoff_note IN CRM_LEG_OCEAN.CUTOFF_NOTE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_OCEAN(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_ROAD
  PROCEDURE SAVE_LEG_ROAD(
    p_leg_road_id IN OUT CRM_LEG_ROAD.LEG_ROAD_ID%TYPE,
    p_row_version IN OUT CRM_LEG_ROAD.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_ROAD.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_ROAD.QUOTE_VERSION_ID%TYPE,
    p_truck_type_id IN CRM_LEG_ROAD.TRUCK_TYPE_ID%TYPE,
    p_border_crossings IN CRM_LEG_ROAD.BORDER_CROSSINGS%TYPE,
    p_transit_permit_required IN CRM_LEG_ROAD.TRANSIT_PERMIT_REQUIRED%TYPE,
    p_distance_km IN CRM_LEG_ROAD.DISTANCE_KM%TYPE,
    p_drop_count IN CRM_LEG_ROAD.DROP_COUNT%TYPE,
    p_is_groupage IN CRM_LEG_ROAD.IS_GROUPAGE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_ROAD(p_leg_road_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_ROAD(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_ROAD(p_leg_road_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_RAIL
  PROCEDURE SAVE_LEG_RAIL(
    p_leg_rail_id IN OUT CRM_LEG_RAIL.LEG_RAIL_ID%TYPE,
    p_row_version IN OUT CRM_LEG_RAIL.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_RAIL.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_RAIL.QUOTE_VERSION_ID%TYPE,
    p_rail_operator_id IN CRM_LEG_RAIL.RAIL_OPERATOR_ID%TYPE,
    p_origin_terminal_id IN CRM_LEG_RAIL.ORIGIN_TERMINAL_ID%TYPE,
    p_dest_terminal_id IN CRM_LEG_RAIL.DEST_TERMINAL_ID%TYPE,
    p_wagon_type IN CRM_LEG_RAIL.WAGON_TYPE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_RAIL(p_leg_rail_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_RAIL(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_RAIL(p_leg_rail_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_CUSTOMS
  PROCEDURE SAVE_LEG_CUSTOMS(
    p_leg_customs_id IN OUT CRM_LEG_CUSTOMS.LEG_CUSTOMS_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS.QUOTE_VERSION_ID%TYPE,
    p_declaration_type IN CRM_LEG_CUSTOMS.DECLARATION_TYPE%TYPE,
    p_customs_authority IN CRM_LEG_CUSTOMS.CUSTOMS_AUTHORITY%TYPE,
    p_customs_location_id IN CRM_LEG_CUSTOMS.CUSTOMS_LOCATION_ID%TYPE,
    p_clearing_mode IN CRM_LEG_CUSTOMS.CLEARING_MODE%TYPE,
    p_hs_line_count IN CRM_LEG_CUSTOMS.HS_LINE_COUNT%TYPE,
    p_inspection_expected IN CRM_LEG_CUSTOMS.INSPECTION_EXPECTED%TYPE,
    p_bond_required IN CRM_LEG_CUSTOMS.BOND_REQUIRED%TYPE,
    p_permits_required IN CRM_LEG_CUSTOMS.PERMITS_REQUIRED%TYPE,
    p_importer_of_record IN CRM_LEG_CUSTOMS.IMPORTER_OF_RECORD%TYPE,
    p_customer_importer_code IN CRM_LEG_CUSTOMS.CUSTOMER_IMPORTER_CODE%TYPE,
    p_broker_auth_ref IN CRM_LEG_CUSTOMS.BROKER_AUTH_REF%TYPE,
    p_duty_payer IN CRM_LEG_CUSTOMS.DUTY_PAYER%TYPE,
    p_duty_payment_method IN CRM_LEG_CUSTOMS.DUTY_PAYMENT_METHOD%TYPE,
    p_customs_value_basis IN CRM_LEG_CUSTOMS.CUSTOMS_VALUE_BASIS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_CUSTOMS(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_CUSTOMS_LINE
  PROCEDURE SAVE_LEG_CUSTOMS_LINE(
    p_leg_customs_line_id IN OUT CRM_LEG_CUSTOMS_LINE.LEG_CUSTOMS_LINE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS_LINE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_LEG_CUSTOMS_LINE.LINE_NO%TYPE,
    p_hs_code_id IN CRM_LEG_CUSTOMS_LINE.HS_CODE_ID%TYPE,
    p_hs_code_text IN CRM_LEG_CUSTOMS_LINE.HS_CODE_TEXT%TYPE,
    p_description IN CRM_LEG_CUSTOMS_LINE.DESCRIPTION%TYPE,
    p_origin_country_id IN CRM_LEG_CUSTOMS_LINE.ORIGIN_COUNTRY_ID%TYPE,
    p_customs_value IN CRM_LEG_CUSTOMS_LINE.CUSTOMS_VALUE%TYPE,
    p_value_currency_id IN CRM_LEG_CUSTOMS_LINE.VALUE_CURRENCY_ID%TYPE,
    p_duty_rate_pct IN CRM_LEG_CUSTOMS_LINE.DUTY_RATE_PCT%TYPE,
    p_est_duty IN CRM_LEG_CUSTOMS_LINE.EST_DUTY%TYPE,
    p_est_vat IN CRM_LEG_CUSTOMS_LINE.EST_VAT%TYPE,
    p_exemption_code IN CRM_LEG_CUSTOMS_LINE.EXEMPTION_CODE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_CUSTOMS_LINE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_COURIER
  PROCEDURE SAVE_LEG_COURIER(
    p_leg_courier_id IN OUT CRM_LEG_COURIER.LEG_COURIER_ID%TYPE,
    p_row_version IN OUT CRM_LEG_COURIER.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_COURIER.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_COURIER.QUOTE_VERSION_ID%TYPE,
    p_product_type IN CRM_LEG_COURIER.PRODUCT_TYPE%TYPE,
    p_courier_id IN CRM_LEG_COURIER.COURIER_ID%TYPE,
    p_zone_code IN CRM_LEG_COURIER.ZONE_CODE%TYPE,
    p_delivery_speed IN CRM_LEG_COURIER.DELIVERY_SPEED%TYPE,
    p_included_weight_kg IN CRM_LEG_COURIER.INCLUDED_WEIGHT_KG%TYPE,
    p_attempts_included IN CRM_LEG_COURIER.ATTEMPTS_INCLUDED%TYPE,
    p_cash_on_delivery IN CRM_LEG_COURIER.CASH_ON_DELIVERY%TYPE,
    p_volumetric_divisor IN CRM_LEG_COURIER.VOLUMETRIC_DIVISOR%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_COURIER.CHARGEABLE_WEIGHT_KG%TYPE,
    p_delivery_terms IN CRM_LEG_COURIER.DELIVERY_TERMS%TYPE,
    p_duty_risk_buffer_pct IN CRM_LEG_COURIER.DUTY_RISK_BUFFER_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_COURIER(p_leg_courier_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_COURIER(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_COURIER(p_leg_courier_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_WAREHOUSE
  PROCEDURE SAVE_LEG_WAREHOUSE(
    p_leg_warehouse_id IN OUT CRM_LEG_WAREHOUSE.LEG_WAREHOUSE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_WAREHOUSE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_WAREHOUSE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_WAREHOUSE.QUOTE_VERSION_ID%TYPE,
    p_location_id IN CRM_LEG_WAREHOUSE.LOCATION_ID%TYPE,
    p_storage_type IN CRM_LEG_WAREHOUSE.STORAGE_TYPE%TYPE,
    p_space_type IN CRM_LEG_WAREHOUSE.SPACE_TYPE%TYPE,
    p_area_sqm IN CRM_LEG_WAREHOUSE.AREA_SQM%TYPE,
    p_pallet_positions IN CRM_LEG_WAREHOUSE.PALLET_POSITIONS%TYPE,
    p_sku_count IN CRM_LEG_WAREHOUSE.SKU_COUNT%TYPE,
    p_operating_hours IN CRM_LEG_WAREHOUSE.OPERATING_HOURS%TYPE,
    p_integration_required IN CRM_LEG_WAREHOUSE.INTEGRATION_REQUIRED%TYPE,
    p_min_monthly_amount IN CRM_LEG_WAREHOUSE.MIN_MONTHLY_AMOUNT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_WAREHOUSE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_EQUIPMENT
  PROCEDURE SAVE_LEG_EQUIPMENT(
    p_leg_equipment_id IN OUT CRM_LEG_EQUIPMENT.LEG_EQUIPMENT_ID%TYPE,
    p_row_version IN OUT CRM_LEG_EQUIPMENT.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_EQUIPMENT.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_EQUIPMENT.QUOTE_VERSION_ID%TYPE,
    p_equipment_type_id IN CRM_LEG_EQUIPMENT.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_LEG_EQUIPMENT.QUANTITY%TYPE,
    p_ownership IN CRM_LEG_EQUIPMENT.OWNERSHIP%TYPE,
    p_is_overweight IN CRM_LEG_EQUIPMENT.IS_OVERWEIGHT%TYPE,
    p_is_oog IN CRM_LEG_EQUIPMENT.IS_OOG%TYPE,
    p_remarks IN CRM_LEG_EQUIPMENT.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_EQUIPMENT(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_CHARGE
  PROCEDURE SAVE_QUOTE_CHARGE(
    p_quote_charge_id IN OUT CRM_QUOTE_CHARGE.QUOTE_CHARGE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CHARGE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_QUOTE_CHARGE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_CHARGE.QUOTE_VERSION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_CHARGE.SEQ_NO%TYPE,
    p_charge_code_id IN CRM_QUOTE_CHARGE.CHARGE_CODE_ID%TYPE,
    p_charge_side IN CRM_QUOTE_CHARGE.CHARGE_SIDE%TYPE,
    p_description IN CRM_QUOTE_CHARGE.DESCRIPTION%TYPE,
    p_basis IN CRM_QUOTE_CHARGE.BASIS%TYPE,
    p_rate_period IN CRM_QUOTE_CHARGE.RATE_PERIOD%TYPE,
    p_equipment_type_id IN CRM_QUOTE_CHARGE.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_QUOTE_CHARGE.QUANTITY%TYPE,
    p_buy_rate IN CRM_QUOTE_CHARGE.BUY_RATE%TYPE,
    p_buy_currency_id IN CRM_QUOTE_CHARGE.BUY_CURRENCY_ID%TYPE,
    p_buy_min_amount IN CRM_QUOTE_CHARGE.BUY_MIN_AMOUNT%TYPE,
    p_vendor_id IN CRM_QUOTE_CHARGE.VENDOR_ID%TYPE,
    p_buy_source IN CRM_QUOTE_CHARGE.BUY_SOURCE%TYPE,
    p_buy_source_ref IN CRM_QUOTE_CHARGE.BUY_SOURCE_REF%TYPE,
    p_sell_rate IN CRM_QUOTE_CHARGE.SELL_RATE%TYPE,
    p_sell_currency_id IN CRM_QUOTE_CHARGE.SELL_CURRENCY_ID%TYPE,
    p_sell_min_amount IN CRM_QUOTE_CHARGE.SELL_MIN_AMOUNT%TYPE,
    p_sell_source IN CRM_QUOTE_CHARGE.SELL_SOURCE%TYPE,
    p_sell_source_ref IN CRM_QUOTE_CHARGE.SELL_SOURCE_REF%TYPE,
    p_tax_code_id IN CRM_QUOTE_CHARGE.TAX_CODE_ID%TYPE,
    p_charge_category IN CRM_QUOTE_CHARGE.CHARGE_CATEGORY%TYPE,
    p_billing_behaviour IN CRM_QUOTE_CHARGE.BILLING_BEHAVIOUR%TYPE,
    p_is_pass_through IN CRM_QUOTE_CHARGE.IS_PASS_THROUGH%TYPE,
    p_price_display IN CRM_QUOTE_CHARGE.PRICE_DISPLAY%TYPE,
    p_bundle_group IN CRM_QUOTE_CHARGE.BUNDLE_GROUP%TYPE,
    p_charge_status IN CRM_QUOTE_CHARGE.CHARGE_STATUS%TYPE,
    p_freight_terms IN CRM_QUOTE_CHARGE.FREIGHT_TERMS%TYPE,
    p_buy_amount IN CRM_QUOTE_CHARGE.BUY_AMOUNT%TYPE,
    p_sell_amount IN CRM_QUOTE_CHARGE.SELL_AMOUNT%TYPE,
    p_buy_amount_base IN CRM_QUOTE_CHARGE.BUY_AMOUNT_BASE%TYPE,
    p_sell_amount_base IN CRM_QUOTE_CHARGE.SELL_AMOUNT_BASE%TYPE,
    p_tax_amount IN CRM_QUOTE_CHARGE.TAX_AMOUNT%TYPE,
    p_margin_base IN CRM_QUOTE_CHARGE.MARGIN_BASE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_CHARGE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_TERM
  PROCEDURE SAVE_QUOTE_TERM(
    p_quote_term_id IN OUT CRM_QUOTE_TERM.QUOTE_TERM_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_TERM.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_TERM.QUOTE_VERSION_ID%TYPE,
    p_term_template_id IN CRM_QUOTE_TERM.TERM_TEMPLATE_ID%TYPE,
    p_term_category IN CRM_QUOTE_TERM.TERM_CATEGORY%TYPE,
    p_term_text IN CRM_QUOTE_TERM.TERM_TEXT%TYPE,
    p_sort_no IN CRM_QUOTE_TERM.SORT_NO%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_TERM(p_quote_term_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_TERM(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_TERM(p_quote_term_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_STATUS_HISTORY
  PROCEDURE SAVE_QUOTE_STATUS_HISTORY(
    p_quote_status_history_id IN OUT CRM_QUOTE_STATUS_HISTORY.QUOTE_STATUS_HISTORY_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_STATUS_HISTORY.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_HEADER_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_VERSION_ID%TYPE,
    p_status_level IN CRM_QUOTE_STATUS_HISTORY.STATUS_LEVEL%TYPE,
    p_from_status IN CRM_QUOTE_STATUS_HISTORY.FROM_STATUS%TYPE,
    p_to_status IN CRM_QUOTE_STATUS_HISTORY.TO_STATUS%TYPE,
    p_changed_at IN CRM_QUOTE_STATUS_HISTORY.CHANGED_AT%TYPE,
    p_remarks IN CRM_QUOTE_STATUS_HISTORY.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_STATUS_HISTORY(p_quote_status_history_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_STATUS_HISTORY(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_APPROVAL
  PROCEDURE SAVE_QUOTE_APPROVAL(
    p_quote_approval_id IN OUT CRM_QUOTE_APPROVAL.QUOTE_APPROVAL_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_APPROVAL.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_APPROVAL.QUOTE_VERSION_ID%TYPE,
    p_approval_rule_id IN CRM_QUOTE_APPROVAL.APPROVAL_RULE_ID%TYPE,
    p_step_no IN CRM_QUOTE_APPROVAL.STEP_NO%TYPE,
    p_required_role_id IN CRM_QUOTE_APPROVAL.REQUIRED_ROLE_ID%TYPE,
    p_assigned_to_id IN CRM_QUOTE_APPROVAL.ASSIGNED_TO_ID%TYPE,
    p_trigger_reason IN CRM_QUOTE_APPROVAL.TRIGGER_REASON%TYPE,
    p_decision IN CRM_QUOTE_APPROVAL.DECISION%TYPE,
    p_decided_by_id IN CRM_QUOTE_APPROVAL.DECIDED_BY_ID%TYPE,
    p_decided_at IN CRM_QUOTE_APPROVAL.DECIDED_AT%TYPE,
    p_decision_comment IN CRM_QUOTE_APPROVAL.DECISION_COMMENT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_APPROVAL(p_quote_approval_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_APPROVAL(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_DOCUMENT
  PROCEDURE SAVE_QUOTE_DOCUMENT(
    p_quote_document_id IN OUT CRM_QUOTE_DOCUMENT.QUOTE_DOCUMENT_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_DOCUMENT.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_DOCUMENT.QUOTE_VERSION_ID%TYPE,
    p_doc_type IN CRM_QUOTE_DOCUMENT.DOC_TYPE%TYPE,
    p_file_ref IN CRM_QUOTE_DOCUMENT.FILE_REF%TYPE,
    p_sent_to IN CRM_QUOTE_DOCUMENT.SENT_TO%TYPE,
    p_sent_at IN CRM_QUOTE_DOCUMENT.SENT_AT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_DOCUMENT(p_quote_document_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_DOCUMENT(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_ACCEPTANCE
  PROCEDURE SAVE_QUOTE_ACCEPTANCE(
    p_quote_acceptance_id IN OUT CRM_QUOTE_ACCEPTANCE.QUOTE_ACCEPTANCE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_ACCEPTANCE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_OPTION_ID%TYPE,
    p_accepted_by_name IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_BY_NAME%TYPE,
    p_acceptance_channel IN CRM_QUOTE_ACCEPTANCE.ACCEPTANCE_CHANNEL%TYPE,
    p_customer_po_ref IN CRM_QUOTE_ACCEPTANCE.CUSTOMER_PO_REF%TYPE,
    p_accepted_at IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_AT%TYPE,
    p_remarks IN CRM_QUOTE_ACCEPTANCE.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_ACCEPTANCE(p_quote_acceptance_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_ACCEPTANCE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- Whole version in one round trip: header row plus every child collection.
  PROCEDURE GET_VERSION_BUNDLE(
    p_quote_version_id IN NUMBER,
    p_version_cur OUT SYS_REFCURSOR,
    p_options_cur OUT SYS_REFCURSOR,
    p_cargo_cur OUT SYS_REFCURSOR,
    p_legs_cur OUT SYS_REFCURSOR,
    p_air_cur OUT SYS_REFCURSOR,
    p_ocean_cur OUT SYS_REFCURSOR,
    p_road_cur OUT SYS_REFCURSOR,
    p_rail_cur OUT SYS_REFCURSOR,
    p_customs_cur OUT SYS_REFCURSOR,
    p_customs_lines_cur OUT SYS_REFCURSOR,
    p_courier_cur OUT SYS_REFCURSOR,
    p_warehouse_cur OUT SYS_REFCURSOR,
    p_equipment_cur OUT SYS_REFCURSOR,
    p_charges_cur OUT SYS_REFCURSOR,
    p_terms_cur OUT SYS_REFCURSOR,
    p_approvals_cur OUT SYS_REFCURSOR);
  -- Copy a version with all options, legs, details and charges into a new DRAFT version.
  PROCEDURE CLONE_VERSION(
    p_source_version_id IN NUMBER,
    p_new_version_no    IN NUMBER,
    p_revision_reason   IN VARCHAR2,
    p_user_id           IN NUMBER,
    p_new_version_id    OUT NUMBER);

  -- Quote search for the list screen: header + customer + current version summary.
  PROCEDURE SEARCH_QUOTES(
    p_legal_entity_id IN NUMBER,
    p_customer_id     IN NUMBER,
    p_header_status   IN VARCHAR2,
    p_owner_user_id   IN NUMBER,
    p_text            IN VARCHAR2,
    p_from_date       IN DATE,
    p_to_date         IN DATE,
    p_quotation_type_id IN NUMBER,
    p_cur             OUT SYS_REFCURSOR);

  -- Lifecycle setters. The business layer decides which transition is allowed;
  -- the database only refuses to unfreeze a sent version and keeps the status history.
  PROCEDURE SET_VERSION_STATUS(
    p_quote_version_id IN NUMBER,
    p_version_status   IN VARCHAR2,
    p_approval_status  IN VARCHAR2,
    p_sent_to          IN VARCHAR2,
    p_remarks          IN VARCHAR2,
    p_user_id          IN NUMBER);

  PROCEDURE SET_HEADER_STATUS(
    p_quote_header_id     IN NUMBER,
    p_header_status       IN VARCHAR2,
    p_current_version_id  IN NUMBER,
    p_approved_version_id IN NUMBER,
    p_lost_reason         IN VARCHAR2,
    p_lost_remarks        IN VARCHAR2,
    p_competitor_name     IN VARCHAR2,
    p_handover_job_ref    IN VARCHAR2,
    p_remarks             IN VARCHAR2,
    p_user_id             IN NUMBER);

  -- Totals are calculated in the business layer and stored here (draft versions only).
  PROCEDURE UPDATE_VERSION_TOTALS(
    p_quote_version_id        IN NUMBER,
    p_total_buy_base          IN NUMBER,
    p_total_sell_base         IN NUMBER,
    p_total_pass_through_base IN NUMBER,
    p_margin_base             IN NUMBER,
    p_margin_pct              IN NUMBER,
    p_total_sell_quote_ccy    IN NUMBER,
    p_total_tax_quote_ccy     IN NUMBER,
    p_monthly_sell_quote_ccy  IN NUMBER,
    p_one_off_sell_quote_ccy  IN NUMBER,
    p_selected_option_id      IN NUMBER,
    p_user_id                 IN NUMBER);

  -- Approval inbox: pending steps this user may decide (assigned to them, or open to their role rank),
  -- showing only the lowest pending step of each version.
  PROCEDURE LIST_PENDING_APPROVALS(p_user_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- Sent or countered versions whose validity has ended (picked up by the nightly expiry job).
  PROCEDURE LIST_VERSIONS_TO_EXPIRE(p_as_of IN DATE, p_cur OUT SYS_REFCURSOR);

END CRM_QUOTE_PKG;
/

CREATE OR REPLACE PACKAGE BODY CRM_QUOTE_PKG AS

  PROCEDURE SAVE_FX_SNAPSHOT(
    p_fx_snapshot_id IN OUT CRM_FX_SNAPSHOT.FX_SNAPSHOT_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT.ROW_VERSION%TYPE,
    p_base_currency_id IN CRM_FX_SNAPSHOT.BASE_CURRENCY_ID%TYPE,
    p_rate_source IN CRM_FX_SNAPSHOT.RATE_SOURCE%TYPE,
    p_taken_at IN CRM_FX_SNAPSHOT.TAKEN_AT%TYPE,
    p_remarks IN CRM_FX_SNAPSHOT.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_fx_snapshot_id IS NULL THEN
      INSERT INTO CRM_FX_SNAPSHOT (BASE_CURRENCY_ID, RATE_SOURCE, TAKEN_AT, REMARKS, CREATED_BY_ID)
      VALUES (p_base_currency_id, p_rate_source, p_taken_at, p_remarks, p_user_id)
      RETURNING FX_SNAPSHOT_ID INTO p_fx_snapshot_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_FX_SNAPSHOT
           SET BASE_CURRENCY_ID = p_base_currency_id,
               RATE_SOURCE = p_rate_source,
               TAKEN_AT = p_taken_at,
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE FX_SNAPSHOT_ID = p_fx_snapshot_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_FX_SNAPSHOT', 'FX_SNAPSHOT_ID', p_fx_snapshot_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_FX_SNAPSHOT;

  PROCEDURE GET_FX_SNAPSHOT(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT FX_SNAPSHOT_ID, BASE_CURRENCY_ID, RATE_SOURCE, TAKEN_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_FX_SNAPSHOT WHERE FX_SNAPSHOT_ID = p_fx_snapshot_id;
  END GET_FX_SNAPSHOT;

  PROCEDURE LIST_FX_SNAPSHOT(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT FX_SNAPSHOT_ID, BASE_CURRENCY_ID, RATE_SOURCE, TAKEN_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_FX_SNAPSHOT ORDER BY FX_SNAPSHOT_ID DESC FETCH FIRST 200 ROWS ONLY;
  END LIST_FX_SNAPSHOT;

  PROCEDURE SAVE_FX_SNAPSHOT_RATE(
    p_fx_snapshot_rate_id IN OUT CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_RATE_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT_RATE.ROW_VERSION%TYPE,
    p_fx_snapshot_id IN CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_ID%TYPE,
    p_currency_id IN CRM_FX_SNAPSHOT_RATE.CURRENCY_ID%TYPE,
    p_rate_to_base IN CRM_FX_SNAPSHOT_RATE.RATE_TO_BASE%TYPE,
    p_buffer_pct IN CRM_FX_SNAPSHOT_RATE.BUFFER_PCT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_fx_snapshot_rate_id IS NULL THEN
      INSERT INTO CRM_FX_SNAPSHOT_RATE (FX_SNAPSHOT_ID, CURRENCY_ID, RATE_TO_BASE, BUFFER_PCT, CREATED_BY_ID)
      VALUES (p_fx_snapshot_id, p_currency_id, p_rate_to_base, NVL(p_buffer_pct, 0), p_user_id)
      RETURNING FX_SNAPSHOT_RATE_ID INTO p_fx_snapshot_rate_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_FX_SNAPSHOT_RATE
           SET FX_SNAPSHOT_ID = p_fx_snapshot_id,
               CURRENCY_ID = p_currency_id,
               RATE_TO_BASE = p_rate_to_base,
               BUFFER_PCT = NVL(p_buffer_pct, 0),
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE FX_SNAPSHOT_RATE_ID = p_fx_snapshot_rate_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_FX_SNAPSHOT_RATE', 'FX_SNAPSHOT_RATE_ID', p_fx_snapshot_rate_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_FX_SNAPSHOT_RATE;

  PROCEDURE GET_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT FX_SNAPSHOT_RATE_ID, FX_SNAPSHOT_ID, CURRENCY_ID, RATE_TO_BASE, BUFFER_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_FX_SNAPSHOT_RATE WHERE FX_SNAPSHOT_RATE_ID = p_fx_snapshot_rate_id;
  END GET_FX_SNAPSHOT_RATE;

  PROCEDURE LIST_FX_SNAPSHOT_RATE(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT FX_SNAPSHOT_RATE_ID, FX_SNAPSHOT_ID, CURRENCY_ID, RATE_TO_BASE, BUFFER_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_FX_SNAPSHOT_RATE
      WHERE FX_SNAPSHOT_ID = p_fx_snapshot_id ORDER BY FX_SNAPSHOT_RATE_ID;
  END LIST_FX_SNAPSHOT_RATE;

  PROCEDURE DELETE_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
  BEGIN
    DELETE FROM CRM_FX_SNAPSHOT_RATE WHERE FX_SNAPSHOT_RATE_ID = p_fx_snapshot_rate_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_FX_SNAPSHOT_RATE', 'FX_SNAPSHOT_RATE_ID', p_fx_snapshot_rate_id);
    END IF;
  END DELETE_FX_SNAPSHOT_RATE;

  PROCEDURE SAVE_QUOTE_HEADER(
    p_quote_header_id IN OUT CRM_QUOTE_HEADER.QUOTE_HEADER_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_HEADER.ROW_VERSION%TYPE,
    p_quote_no IN CRM_QUOTE_HEADER.QUOTE_NO%TYPE,
    p_legal_entity_id IN CRM_QUOTE_HEADER.LEGAL_ENTITY_ID%TYPE,
    p_branch_id IN CRM_QUOTE_HEADER.BRANCH_ID%TYPE,
    p_opportunity_id IN CRM_QUOTE_HEADER.OPPORTUNITY_ID%TYPE,
    p_customer_id IN CRM_QUOTE_HEADER.CUSTOMER_ID%TYPE,
    p_contact_id IN CRM_QUOTE_HEADER.CONTACT_ID%TYPE,
    p_salesperson_id IN CRM_QUOTE_HEADER.SALESPERSON_ID%TYPE,
    p_owner_user_id IN CRM_QUOTE_HEADER.OWNER_USER_ID%TYPE,
    p_quote_type IN CRM_QUOTE_HEADER.QUOTE_TYPE%TYPE,
    p_quotation_type_id IN CRM_QUOTE_HEADER.QUOTATION_TYPE_ID%TYPE,
    p_direction IN CRM_QUOTE_HEADER.DIRECTION%TYPE,
    p_service_scope IN CRM_QUOTE_HEADER.SERVICE_SCOPE%TYPE,
    p_customer_ref IN CRM_QUOTE_HEADER.CUSTOMER_REF%TYPE,
    p_enquiry_channel IN CRM_QUOTE_HEADER.ENQUIRY_CHANNEL%TYPE,
    p_enquiry_received_at IN CRM_QUOTE_HEADER.ENQUIRY_RECEIVED_AT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_header_id IS NULL THEN
      INSERT INTO CRM_QUOTE_HEADER (QUOTE_NO, LEGAL_ENTITY_ID, BRANCH_ID, OPPORTUNITY_ID, CUSTOMER_ID, CONTACT_ID, SALESPERSON_ID, OWNER_USER_ID, QUOTE_TYPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, CUSTOMER_REF, ENQUIRY_CHANNEL, ENQUIRY_RECEIVED_AT, CREATED_BY_ID)
      VALUES (p_quote_no, p_legal_entity_id, p_branch_id, p_opportunity_id, p_customer_id, p_contact_id, p_salesperson_id, p_owner_user_id, NVL(p_quote_type, 'SPOT'), p_quotation_type_id, p_direction, p_service_scope, p_customer_ref, p_enquiry_channel, p_enquiry_received_at, p_user_id)
      RETURNING QUOTE_HEADER_ID INTO p_quote_header_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_HEADER
           SET QUOTE_NO = p_quote_no,
               LEGAL_ENTITY_ID = p_legal_entity_id,
               BRANCH_ID = p_branch_id,
               OPPORTUNITY_ID = p_opportunity_id,
               CUSTOMER_ID = p_customer_id,
               CONTACT_ID = p_contact_id,
               SALESPERSON_ID = p_salesperson_id,
               OWNER_USER_ID = p_owner_user_id,
               QUOTE_TYPE = NVL(p_quote_type, 'SPOT'),
               QUOTATION_TYPE_ID = p_quotation_type_id,
               DIRECTION = p_direction,
               SERVICE_SCOPE = p_service_scope,
               CUSTOMER_REF = p_customer_ref,
               ENQUIRY_CHANNEL = p_enquiry_channel,
               ENQUIRY_RECEIVED_AT = p_enquiry_received_at,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_HEADER_ID = p_quote_header_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_HEADER', 'QUOTE_HEADER_ID', p_quote_header_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_HEADER;

  PROCEDURE GET_QUOTE_HEADER(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_HEADER_ID, QUOTE_NO, LEGAL_ENTITY_ID, BRANCH_ID, OPPORTUNITY_ID, CUSTOMER_ID, CONTACT_ID, SALESPERSON_ID, OWNER_USER_ID, QUOTE_TYPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, CUSTOMER_REF, ENQUIRY_CHANNEL, ENQUIRY_RECEIVED_AT, HEADER_STATUS, CURRENT_VERSION_ID, APPROVED_VERSION_ID, LOST_REASON, LOST_REMARKS, COMPETITOR_NAME, HANDOVER_JOB_REF, HANDED_OVER_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_HEADER WHERE QUOTE_HEADER_ID = p_quote_header_id;
  END GET_QUOTE_HEADER;

  PROCEDURE LIST_QUOTE_HEADER(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_HEADER_ID, QUOTE_NO, LEGAL_ENTITY_ID, BRANCH_ID, OPPORTUNITY_ID, CUSTOMER_ID, CONTACT_ID, SALESPERSON_ID, OWNER_USER_ID, QUOTE_TYPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, CUSTOMER_REF, ENQUIRY_CHANNEL, ENQUIRY_RECEIVED_AT, HEADER_STATUS, CURRENT_VERSION_ID, APPROVED_VERSION_ID, LOST_REASON, LOST_REMARKS, COMPETITOR_NAME, HANDOVER_JOB_REF, HANDED_OVER_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_HEADER ORDER BY QUOTE_HEADER_ID DESC FETCH FIRST 500 ROWS ONLY;
  END LIST_QUOTE_HEADER;

  PROCEDURE SAVE_QUOTE_VERSION(
    p_quote_version_id IN OUT CRM_QUOTE_VERSION.QUOTE_VERSION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_VERSION.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_VERSION.QUOTE_HEADER_ID%TYPE,
    p_version_no IN CRM_QUOTE_VERSION.VERSION_NO%TYPE,
    p_parent_version_id IN CRM_QUOTE_VERSION.PARENT_VERSION_ID%TYPE,
    p_revision_reason IN CRM_QUOTE_VERSION.REVISION_REASON%TYPE,
    p_incoterm_id IN CRM_QUOTE_VERSION.INCOTERM_ID%TYPE,
    p_incoterm_place IN CRM_QUOTE_VERSION.INCOTERM_PLACE%TYPE,
    p_quote_currency_id IN CRM_QUOTE_VERSION.QUOTE_CURRENCY_ID%TYPE,
    p_valid_from IN CRM_QUOTE_VERSION.VALID_FROM%TYPE,
    p_valid_to IN CRM_QUOTE_VERSION.VALID_TO%TYPE,
    p_validity_basis IN CRM_QUOTE_VERSION.VALIDITY_BASIS%TYPE,
    p_cargo_ready_date IN CRM_QUOTE_VERSION.CARGO_READY_DATE%TYPE,
    p_payment_terms_days IN CRM_QUOTE_VERSION.PAYMENT_TERMS_DAYS%TYPE,
    p_term_months IN CRM_QUOTE_VERSION.TERM_MONTHS%TYPE,
    p_shipper_id IN CRM_QUOTE_VERSION.SHIPPER_ID%TYPE,
    p_consignee_id IN CRM_QUOTE_VERSION.CONSIGNEE_ID%TYPE,
    p_notify_party_id IN CRM_QUOTE_VERSION.NOTIFY_PARTY_ID%TYPE,
    p_fx_snapshot_id IN CRM_QUOTE_VERSION.FX_SNAPSHOT_ID%TYPE,
    p_remarks IN CRM_QUOTE_VERSION.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(p_quote_version_id); END IF;
    IF p_quote_version_id IS NULL THEN
      INSERT INTO CRM_QUOTE_VERSION (QUOTE_HEADER_ID, VERSION_NO, PARENT_VERSION_ID, REVISION_REASON, INCOTERM_ID, INCOTERM_PLACE, QUOTE_CURRENCY_ID, VALID_FROM, VALID_TO, VALIDITY_BASIS, CARGO_READY_DATE, PAYMENT_TERMS_DAYS, TERM_MONTHS, SHIPPER_ID, CONSIGNEE_ID, NOTIFY_PARTY_ID, FX_SNAPSHOT_ID, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_header_id, p_version_no, p_parent_version_id, p_revision_reason, p_incoterm_id, p_incoterm_place, p_quote_currency_id, p_valid_from, p_valid_to, NVL(p_validity_basis, 'QUOTE_DATE'), p_cargo_ready_date, p_payment_terms_days, p_term_months, p_shipper_id, p_consignee_id, p_notify_party_id, p_fx_snapshot_id, p_remarks, p_user_id)
      RETURNING QUOTE_VERSION_ID INTO p_quote_version_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_VERSION
           SET QUOTE_HEADER_ID = p_quote_header_id,
               VERSION_NO = p_version_no,
               PARENT_VERSION_ID = p_parent_version_id,
               REVISION_REASON = p_revision_reason,
               INCOTERM_ID = p_incoterm_id,
               INCOTERM_PLACE = p_incoterm_place,
               QUOTE_CURRENCY_ID = p_quote_currency_id,
               VALID_FROM = p_valid_from,
               VALID_TO = p_valid_to,
               VALIDITY_BASIS = NVL(p_validity_basis, 'QUOTE_DATE'),
               CARGO_READY_DATE = p_cargo_ready_date,
               PAYMENT_TERMS_DAYS = p_payment_terms_days,
               TERM_MONTHS = p_term_months,
               SHIPPER_ID = p_shipper_id,
               CONSIGNEE_ID = p_consignee_id,
               NOTIFY_PARTY_ID = p_notify_party_id,
               FX_SNAPSHOT_ID = p_fx_snapshot_id,
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_VERSION_ID = p_quote_version_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_VERSION', 'QUOTE_VERSION_ID', p_quote_version_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_VERSION;

  PROCEDURE GET_QUOTE_VERSION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_VERSION_ID, QUOTE_HEADER_ID, VERSION_NO, PARENT_VERSION_ID, REVISION_REASON, INCOTERM_ID, INCOTERM_PLACE, QUOTE_CURRENCY_ID, VALID_FROM, VALID_TO, VALIDITY_BASIS, CARGO_READY_DATE, PAYMENT_TERMS_DAYS, TERM_MONTHS, SHIPPER_ID, CONSIGNEE_ID, NOTIFY_PARTY_ID, FX_SNAPSHOT_ID, REMARKS, TOTAL_BUY_BASE, TOTAL_SELL_BASE, TOTAL_PASS_THROUGH_BASE, MARGIN_BASE, MARGIN_PCT, TOTAL_SELL_QUOTE_CCY, TOTAL_TAX_QUOTE_CCY, MONTHLY_SELL_QUOTE_CCY, ONE_OFF_SELL_QUOTE_CCY, SELECTED_OPTION_ID, VERSION_STATUS, APPROVAL_STATUS, IS_FROZEN, SUBMITTED_AT, RELEASED_AT, SENT_AT, SENT_TO, CUSTOMER_RESPONSE_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_VERSION WHERE QUOTE_VERSION_ID = p_quote_version_id;
  END GET_QUOTE_VERSION;

  PROCEDURE LIST_QUOTE_VERSION(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_VERSION_ID, QUOTE_HEADER_ID, VERSION_NO, PARENT_VERSION_ID, REVISION_REASON, INCOTERM_ID, INCOTERM_PLACE, QUOTE_CURRENCY_ID, VALID_FROM, VALID_TO, VALIDITY_BASIS, CARGO_READY_DATE, PAYMENT_TERMS_DAYS, TERM_MONTHS, SHIPPER_ID, CONSIGNEE_ID, NOTIFY_PARTY_ID, FX_SNAPSHOT_ID, REMARKS, TOTAL_BUY_BASE, TOTAL_SELL_BASE, TOTAL_PASS_THROUGH_BASE, MARGIN_BASE, MARGIN_PCT, TOTAL_SELL_QUOTE_CCY, TOTAL_TAX_QUOTE_CCY, MONTHLY_SELL_QUOTE_CCY, ONE_OFF_SELL_QUOTE_CCY, SELECTED_OPTION_ID, VERSION_STATUS, APPROVAL_STATUS, IS_FROZEN, SUBMITTED_AT, RELEASED_AT, SENT_AT, SENT_TO, CUSTOMER_RESPONSE_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_VERSION
      WHERE QUOTE_HEADER_ID = p_quote_header_id ORDER BY VERSION_NO, QUOTE_VERSION_ID;
  END LIST_QUOTE_VERSION;

  PROCEDURE SAVE_QUOTE_OPTION(
    p_quote_option_id IN OUT CRM_QUOTE_OPTION.QUOTE_OPTION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_OPTION.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_OPTION.QUOTE_VERSION_ID%TYPE,
    p_option_code IN CRM_QUOTE_OPTION.OPTION_CODE%TYPE,
    p_option_label IN CRM_QUOTE_OPTION.OPTION_LABEL%TYPE,
    p_transit_days IN CRM_QUOTE_OPTION.TRANSIT_DAYS%TYPE,
    p_routing_summary IN CRM_QUOTE_OPTION.ROUTING_SUMMARY%TYPE,
    p_is_selected IN CRM_QUOTE_OPTION.IS_SELECTED%TYPE,
    p_sort_no IN CRM_QUOTE_OPTION.SORT_NO%TYPE,
    p_total_buy_base IN CRM_QUOTE_OPTION.TOTAL_BUY_BASE%TYPE,
    p_total_sell_base IN CRM_QUOTE_OPTION.TOTAL_SELL_BASE%TYPE,
    p_margin_base IN CRM_QUOTE_OPTION.MARGIN_BASE%TYPE,
    p_margin_pct IN CRM_QUOTE_OPTION.MARGIN_PCT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_quote_option_id IS NULL THEN
      INSERT INTO CRM_QUOTE_OPTION (QUOTE_VERSION_ID, OPTION_CODE, OPTION_LABEL, TRANSIT_DAYS, ROUTING_SUMMARY, IS_SELECTED, SORT_NO, TOTAL_BUY_BASE, TOTAL_SELL_BASE, MARGIN_BASE, MARGIN_PCT, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_option_code, p_option_label, p_transit_days, p_routing_summary, NVL(p_is_selected, 0), NVL(p_sort_no, 1), p_total_buy_base, p_total_sell_base, p_margin_base, p_margin_pct, p_user_id)
      RETURNING QUOTE_OPTION_ID INTO p_quote_option_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_OPTION
           SET QUOTE_VERSION_ID = p_quote_version_id,
               OPTION_CODE = p_option_code,
               OPTION_LABEL = p_option_label,
               TRANSIT_DAYS = p_transit_days,
               ROUTING_SUMMARY = p_routing_summary,
               IS_SELECTED = NVL(p_is_selected, 0),
               SORT_NO = NVL(p_sort_no, 1),
               TOTAL_BUY_BASE = p_total_buy_base,
               TOTAL_SELL_BASE = p_total_sell_base,
               MARGIN_BASE = p_margin_base,
               MARGIN_PCT = p_margin_pct,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_OPTION_ID = p_quote_option_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_OPTION', 'QUOTE_OPTION_ID', p_quote_option_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_OPTION;

  PROCEDURE GET_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_OPTION_ID, QUOTE_VERSION_ID, OPTION_CODE, OPTION_LABEL, TRANSIT_DAYS, ROUTING_SUMMARY, IS_SELECTED, SORT_NO, TOTAL_BUY_BASE, TOTAL_SELL_BASE, MARGIN_BASE, MARGIN_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_OPTION WHERE QUOTE_OPTION_ID = p_quote_option_id;
  END GET_QUOTE_OPTION;

  PROCEDURE LIST_QUOTE_OPTION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_OPTION_ID, QUOTE_VERSION_ID, OPTION_CODE, OPTION_LABEL, TRANSIT_DAYS, ROUTING_SUMMARY, IS_SELECTED, SORT_NO, TOTAL_BUY_BASE, TOTAL_SELL_BASE, MARGIN_BASE, MARGIN_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_OPTION
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SORT_NO, QUOTE_OPTION_ID;
  END LIST_QUOTE_OPTION;

  PROCEDURE DELETE_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_QUOTE_OPTION WHERE QUOTE_OPTION_ID = p_quote_option_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_QUOTE_OPTION WHERE QUOTE_OPTION_ID = p_quote_option_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_OPTION', 'QUOTE_OPTION_ID', p_quote_option_id);
    END IF;
  END DELETE_QUOTE_OPTION;

  PROCEDURE SAVE_QUOTE_CARGO_LINE(
    p_quote_cargo_line_id IN OUT CRM_QUOTE_CARGO_LINE.QUOTE_CARGO_LINE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CARGO_LINE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_CARGO_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_QUOTE_CARGO_LINE.LINE_NO%TYPE,
    p_commodity IN CRM_QUOTE_CARGO_LINE.COMMODITY%TYPE,
    p_hs_code_id IN CRM_QUOTE_CARGO_LINE.HS_CODE_ID%TYPE,
    p_package_count IN CRM_QUOTE_CARGO_LINE.PACKAGE_COUNT%TYPE,
    p_package_type_id IN CRM_QUOTE_CARGO_LINE.PACKAGE_TYPE_ID%TYPE,
    p_length_cm IN CRM_QUOTE_CARGO_LINE.LENGTH_CM%TYPE,
    p_width_cm IN CRM_QUOTE_CARGO_LINE.WIDTH_CM%TYPE,
    p_height_cm IN CRM_QUOTE_CARGO_LINE.HEIGHT_CM%TYPE,
    p_gross_weight_kg IN CRM_QUOTE_CARGO_LINE.GROSS_WEIGHT_KG%TYPE,
    p_volume_cbm IN CRM_QUOTE_CARGO_LINE.VOLUME_CBM%TYPE,
    p_is_stackable IN CRM_QUOTE_CARGO_LINE.IS_STACKABLE%TYPE,
    p_is_dg IN CRM_QUOTE_CARGO_LINE.IS_DG%TYPE,
    p_dg_class IN CRM_QUOTE_CARGO_LINE.DG_CLASS%TYPE,
    p_un_no IN CRM_QUOTE_CARGO_LINE.UN_NO%TYPE,
    p_temp_min_c IN CRM_QUOTE_CARGO_LINE.TEMP_MIN_C%TYPE,
    p_temp_max_c IN CRM_QUOTE_CARGO_LINE.TEMP_MAX_C%TYPE,
    p_cargo_value IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE%TYPE,
    p_cargo_value_currency_id IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE_CURRENCY_ID%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_quote_cargo_line_id IS NULL THEN
      INSERT INTO CRM_QUOTE_CARGO_LINE (QUOTE_VERSION_ID, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_line_no, p_commodity, p_hs_code_id, p_package_count, p_package_type_id, p_length_cm, p_width_cm, p_height_cm, p_gross_weight_kg, p_volume_cbm, NVL(p_is_stackable, 1), NVL(p_is_dg, 0), p_dg_class, p_un_no, p_temp_min_c, p_temp_max_c, p_cargo_value, p_cargo_value_currency_id, p_user_id)
      RETURNING QUOTE_CARGO_LINE_ID INTO p_quote_cargo_line_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_CARGO_LINE
           SET QUOTE_VERSION_ID = p_quote_version_id,
               LINE_NO = p_line_no,
               COMMODITY = p_commodity,
               HS_CODE_ID = p_hs_code_id,
               PACKAGE_COUNT = p_package_count,
               PACKAGE_TYPE_ID = p_package_type_id,
               LENGTH_CM = p_length_cm,
               WIDTH_CM = p_width_cm,
               HEIGHT_CM = p_height_cm,
               GROSS_WEIGHT_KG = p_gross_weight_kg,
               VOLUME_CBM = p_volume_cbm,
               IS_STACKABLE = NVL(p_is_stackable, 1),
               IS_DG = NVL(p_is_dg, 0),
               DG_CLASS = p_dg_class,
               UN_NO = p_un_no,
               TEMP_MIN_C = p_temp_min_c,
               TEMP_MAX_C = p_temp_max_c,
               CARGO_VALUE = p_cargo_value,
               CARGO_VALUE_CURRENCY_ID = p_cargo_value_currency_id,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_CARGO_LINE_ID = p_quote_cargo_line_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_CARGO_LINE', 'QUOTE_CARGO_LINE_ID', p_quote_cargo_line_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_CARGO_LINE;

  PROCEDURE GET_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_CARGO_LINE_ID, QUOTE_VERSION_ID, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CARGO_LINE WHERE QUOTE_CARGO_LINE_ID = p_quote_cargo_line_id;
  END GET_QUOTE_CARGO_LINE;

  PROCEDURE LIST_QUOTE_CARGO_LINE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_CARGO_LINE_ID, QUOTE_VERSION_ID, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CARGO_LINE
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LINE_NO, QUOTE_CARGO_LINE_ID;
  END LIST_QUOTE_CARGO_LINE;

  PROCEDURE DELETE_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_QUOTE_CARGO_LINE WHERE QUOTE_CARGO_LINE_ID = p_quote_cargo_line_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_QUOTE_CARGO_LINE WHERE QUOTE_CARGO_LINE_ID = p_quote_cargo_line_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_CARGO_LINE', 'QUOTE_CARGO_LINE_ID', p_quote_cargo_line_id);
    END IF;
  END DELETE_QUOTE_CARGO_LINE;

  PROCEDURE SAVE_QUOTE_LEG(
    p_quote_leg_id IN OUT CRM_QUOTE_LEG.QUOTE_LEG_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_LEG.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_LEG.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_LEG.QUOTE_OPTION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_LEG.SEQ_NO%TYPE,
    p_service_type_id IN CRM_QUOTE_LEG.SERVICE_TYPE_ID%TYPE,
    p_parent_leg_id IN CRM_QUOTE_LEG.PARENT_LEG_ID%TYPE,
    p_origin_location_id IN CRM_QUOTE_LEG.ORIGIN_LOCATION_ID%TYPE,
    p_destination_location_id IN CRM_QUOTE_LEG.DESTINATION_LOCATION_ID%TYPE,
    p_pickup_address IN CRM_QUOTE_LEG.PICKUP_ADDRESS%TYPE,
    p_delivery_address IN CRM_QUOTE_LEG.DELIVERY_ADDRESS%TYPE,
    p_responsibility_side IN CRM_QUOTE_LEG.RESPONSIBILITY_SIDE%TYPE,
    p_leg_country_id IN CRM_QUOTE_LEG.LEG_COUNTRY_ID%TYPE,
    p_leg_branch_id IN CRM_QUOTE_LEG.LEG_BRANCH_ID%TYPE,
    p_est_transit_days IN CRM_QUOTE_LEG.EST_TRANSIT_DAYS%TYPE,
    p_preferred_vendor_id IN CRM_QUOTE_LEG.PREFERRED_VENDOR_ID%TYPE,
    p_chargeable_qty IN CRM_QUOTE_LEG.CHARGEABLE_QTY%TYPE,
    p_chargeable_uom IN CRM_QUOTE_LEG.CHARGEABLE_UOM%TYPE,
    p_issue_house_doc IN CRM_QUOTE_LEG.ISSUE_HOUSE_DOC%TYPE,
    p_house_doc_type IN CRM_QUOTE_LEG.HOUSE_DOC_TYPE%TYPE,
    p_master_doc_type IN CRM_QUOTE_LEG.MASTER_DOC_TYPE%TYPE,
    p_consolidation_type IN CRM_QUOTE_LEG.CONSOLIDATION_TYPE%TYPE,
    p_leg_buy_base IN CRM_QUOTE_LEG.LEG_BUY_BASE%TYPE,
    p_leg_sell_base IN CRM_QUOTE_LEG.LEG_SELL_BASE%TYPE,
    p_remarks IN CRM_QUOTE_LEG.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_quote_leg_id IS NULL THEN
      INSERT INTO CRM_QUOTE_LEG (QUOTE_VERSION_ID, QUOTE_OPTION_ID, SEQ_NO, SERVICE_TYPE_ID, PARENT_LEG_ID, ORIGIN_LOCATION_ID, DESTINATION_LOCATION_ID, PICKUP_ADDRESS, DELIVERY_ADDRESS, RESPONSIBILITY_SIDE, LEG_COUNTRY_ID, LEG_BRANCH_ID, EST_TRANSIT_DAYS, PREFERRED_VENDOR_ID, CHARGEABLE_QTY, CHARGEABLE_UOM, ISSUE_HOUSE_DOC, HOUSE_DOC_TYPE, MASTER_DOC_TYPE, CONSOLIDATION_TYPE, LEG_BUY_BASE, LEG_SELL_BASE, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_quote_option_id, p_seq_no, p_service_type_id, p_parent_leg_id, p_origin_location_id, p_destination_location_id, p_pickup_address, p_delivery_address, p_responsibility_side, p_leg_country_id, p_leg_branch_id, p_est_transit_days, p_preferred_vendor_id, p_chargeable_qty, p_chargeable_uom, NVL(p_issue_house_doc, 0), p_house_doc_type, p_master_doc_type, p_consolidation_type, p_leg_buy_base, p_leg_sell_base, p_remarks, p_user_id)
      RETURNING QUOTE_LEG_ID INTO p_quote_leg_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_LEG
           SET QUOTE_VERSION_ID = p_quote_version_id,
               QUOTE_OPTION_ID = p_quote_option_id,
               SEQ_NO = p_seq_no,
               SERVICE_TYPE_ID = p_service_type_id,
               PARENT_LEG_ID = p_parent_leg_id,
               ORIGIN_LOCATION_ID = p_origin_location_id,
               DESTINATION_LOCATION_ID = p_destination_location_id,
               PICKUP_ADDRESS = p_pickup_address,
               DELIVERY_ADDRESS = p_delivery_address,
               RESPONSIBILITY_SIDE = p_responsibility_side,
               LEG_COUNTRY_ID = p_leg_country_id,
               LEG_BRANCH_ID = p_leg_branch_id,
               EST_TRANSIT_DAYS = p_est_transit_days,
               PREFERRED_VENDOR_ID = p_preferred_vendor_id,
               CHARGEABLE_QTY = p_chargeable_qty,
               CHARGEABLE_UOM = p_chargeable_uom,
               ISSUE_HOUSE_DOC = NVL(p_issue_house_doc, 0),
               HOUSE_DOC_TYPE = p_house_doc_type,
               MASTER_DOC_TYPE = p_master_doc_type,
               CONSOLIDATION_TYPE = p_consolidation_type,
               LEG_BUY_BASE = p_leg_buy_base,
               LEG_SELL_BASE = p_leg_sell_base,
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_LEG_ID = p_quote_leg_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_LEG', 'QUOTE_LEG_ID', p_quote_leg_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_LEG;

  PROCEDURE GET_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_LEG_ID, QUOTE_VERSION_ID, QUOTE_OPTION_ID, SEQ_NO, SERVICE_TYPE_ID, PARENT_LEG_ID, ORIGIN_LOCATION_ID, DESTINATION_LOCATION_ID, PICKUP_ADDRESS, DELIVERY_ADDRESS, RESPONSIBILITY_SIDE, LEG_COUNTRY_ID, LEG_BRANCH_ID, EST_TRANSIT_DAYS, PREFERRED_VENDOR_ID, CHARGEABLE_QTY, CHARGEABLE_UOM, ISSUE_HOUSE_DOC, HOUSE_DOC_TYPE, MASTER_DOC_TYPE, CONSOLIDATION_TYPE, LEG_BUY_BASE, LEG_SELL_BASE, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_LEG WHERE QUOTE_LEG_ID = p_quote_leg_id;
  END GET_QUOTE_LEG;

  PROCEDURE LIST_QUOTE_LEG(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_LEG_ID, QUOTE_VERSION_ID, QUOTE_OPTION_ID, SEQ_NO, SERVICE_TYPE_ID, PARENT_LEG_ID, ORIGIN_LOCATION_ID, DESTINATION_LOCATION_ID, PICKUP_ADDRESS, DELIVERY_ADDRESS, RESPONSIBILITY_SIDE, LEG_COUNTRY_ID, LEG_BRANCH_ID, EST_TRANSIT_DAYS, PREFERRED_VENDOR_ID, CHARGEABLE_QTY, CHARGEABLE_UOM, ISSUE_HOUSE_DOC, HOUSE_DOC_TYPE, MASTER_DOC_TYPE, CONSOLIDATION_TYPE, LEG_BUY_BASE, LEG_SELL_BASE, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_LEG
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SEQ_NO, QUOTE_LEG_ID;
  END LIST_QUOTE_LEG;

  PROCEDURE DELETE_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_QUOTE_LEG WHERE QUOTE_LEG_ID = p_quote_leg_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_QUOTE_LEG WHERE QUOTE_LEG_ID = p_quote_leg_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_LEG', 'QUOTE_LEG_ID', p_quote_leg_id);
    END IF;
  END DELETE_QUOTE_LEG;

  PROCEDURE SAVE_LEG_AIR(
    p_leg_air_id IN OUT CRM_LEG_AIR.LEG_AIR_ID%TYPE,
    p_row_version IN OUT CRM_LEG_AIR.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_AIR.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_AIR.QUOTE_VERSION_ID%TYPE,
    p_airline_id IN CRM_LEG_AIR.AIRLINE_ID%TYPE,
    p_routing IN CRM_LEG_AIR.ROUTING%TYPE,
    p_service_level IN CRM_LEG_AIR.SERVICE_LEVEL%TYPE,
    p_volumetric_divisor IN CRM_LEG_AIR.VOLUMETRIC_DIVISOR%TYPE,
    p_actual_weight_kg IN CRM_LEG_AIR.ACTUAL_WEIGHT_KG%TYPE,
    p_volume_weight_kg IN CRM_LEG_AIR.VOLUME_WEIGHT_KG%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_AIR.CHARGEABLE_WEIGHT_KG%TYPE,
    p_weight_break IN CRM_LEG_AIR.WEIGHT_BREAK%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_air_id IS NULL THEN
      INSERT INTO CRM_LEG_AIR (QUOTE_LEG_ID, QUOTE_VERSION_ID, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_airline_id, p_routing, p_service_level, NVL(p_volumetric_divisor, 6000), p_actual_weight_kg, p_volume_weight_kg, p_chargeable_weight_kg, p_weight_break, p_user_id)
      RETURNING LEG_AIR_ID INTO p_leg_air_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_AIR
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               AIRLINE_ID = p_airline_id,
               ROUTING = p_routing,
               SERVICE_LEVEL = p_service_level,
               VOLUMETRIC_DIVISOR = NVL(p_volumetric_divisor, 6000),
               ACTUAL_WEIGHT_KG = p_actual_weight_kg,
               VOLUME_WEIGHT_KG = p_volume_weight_kg,
               CHARGEABLE_WEIGHT_KG = p_chargeable_weight_kg,
               WEIGHT_BREAK = p_weight_break,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_AIR_ID = p_leg_air_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_AIR', 'LEG_AIR_ID', p_leg_air_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_AIR;

  PROCEDURE GET_LEG_AIR(p_leg_air_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_AIR_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_AIR WHERE LEG_AIR_ID = p_leg_air_id;
  END GET_LEG_AIR;

  PROCEDURE LIST_LEG_AIR(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_AIR_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_AIR
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_AIR_ID;
  END LIST_LEG_AIR;

  PROCEDURE DELETE_LEG_AIR(p_leg_air_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_AIR WHERE LEG_AIR_ID = p_leg_air_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_AIR WHERE LEG_AIR_ID = p_leg_air_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_AIR', 'LEG_AIR_ID', p_leg_air_id);
    END IF;
  END DELETE_LEG_AIR;

  PROCEDURE SAVE_LEG_OCEAN(
    p_leg_ocean_id IN OUT CRM_LEG_OCEAN.LEG_OCEAN_ID%TYPE,
    p_row_version IN OUT CRM_LEG_OCEAN.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_OCEAN.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_OCEAN.QUOTE_VERSION_ID%TYPE,
    p_carrier_id IN CRM_LEG_OCEAN.CARRIER_ID%TYPE,
    p_pol_id IN CRM_LEG_OCEAN.POL_ID%TYPE,
    p_pod_id IN CRM_LEG_OCEAN.POD_ID%TYPE,
    p_final_delivery_id IN CRM_LEG_OCEAN.FINAL_DELIVERY_ID%TYPE,
    p_transhipment_port_id IN CRM_LEG_OCEAN.TRANSHIPMENT_PORT_ID%TYPE,
    p_service_contract_no IN CRM_LEG_OCEAN.SERVICE_CONTRACT_NO%TYPE,
    p_free_days_detention IN CRM_LEG_OCEAN.FREE_DAYS_DETENTION%TYPE,
    p_free_days_demurrage IN CRM_LEG_OCEAN.FREE_DAYS_DEMURRAGE%TYPE,
    p_free_days_combined IN CRM_LEG_OCEAN.FREE_DAYS_COMBINED%TYPE,
    p_revenue_tons IN CRM_LEG_OCEAN.REVENUE_TONS%TYPE,
    p_sailing_frequency IN CRM_LEG_OCEAN.SAILING_FREQUENCY%TYPE,
    p_cutoff_note IN CRM_LEG_OCEAN.CUTOFF_NOTE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_ocean_id IS NULL THEN
      INSERT INTO CRM_LEG_OCEAN (QUOTE_LEG_ID, QUOTE_VERSION_ID, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_carrier_id, p_pol_id, p_pod_id, p_final_delivery_id, p_transhipment_port_id, p_service_contract_no, p_free_days_detention, p_free_days_demurrage, p_free_days_combined, p_revenue_tons, p_sailing_frequency, p_cutoff_note, p_user_id)
      RETURNING LEG_OCEAN_ID INTO p_leg_ocean_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_OCEAN
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               CARRIER_ID = p_carrier_id,
               POL_ID = p_pol_id,
               POD_ID = p_pod_id,
               FINAL_DELIVERY_ID = p_final_delivery_id,
               TRANSHIPMENT_PORT_ID = p_transhipment_port_id,
               SERVICE_CONTRACT_NO = p_service_contract_no,
               FREE_DAYS_DETENTION = p_free_days_detention,
               FREE_DAYS_DEMURRAGE = p_free_days_demurrage,
               FREE_DAYS_COMBINED = p_free_days_combined,
               REVENUE_TONS = p_revenue_tons,
               SAILING_FREQUENCY = p_sailing_frequency,
               CUTOFF_NOTE = p_cutoff_note,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_OCEAN_ID = p_leg_ocean_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_OCEAN', 'LEG_OCEAN_ID', p_leg_ocean_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_OCEAN;

  PROCEDURE GET_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_OCEAN_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_OCEAN WHERE LEG_OCEAN_ID = p_leg_ocean_id;
  END GET_LEG_OCEAN;

  PROCEDURE LIST_LEG_OCEAN(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_OCEAN_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_OCEAN
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_OCEAN_ID;
  END LIST_LEG_OCEAN;

  PROCEDURE DELETE_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_OCEAN WHERE LEG_OCEAN_ID = p_leg_ocean_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_OCEAN WHERE LEG_OCEAN_ID = p_leg_ocean_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_OCEAN', 'LEG_OCEAN_ID', p_leg_ocean_id);
    END IF;
  END DELETE_LEG_OCEAN;

  PROCEDURE SAVE_LEG_ROAD(
    p_leg_road_id IN OUT CRM_LEG_ROAD.LEG_ROAD_ID%TYPE,
    p_row_version IN OUT CRM_LEG_ROAD.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_ROAD.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_ROAD.QUOTE_VERSION_ID%TYPE,
    p_truck_type_id IN CRM_LEG_ROAD.TRUCK_TYPE_ID%TYPE,
    p_border_crossings IN CRM_LEG_ROAD.BORDER_CROSSINGS%TYPE,
    p_transit_permit_required IN CRM_LEG_ROAD.TRANSIT_PERMIT_REQUIRED%TYPE,
    p_distance_km IN CRM_LEG_ROAD.DISTANCE_KM%TYPE,
    p_drop_count IN CRM_LEG_ROAD.DROP_COUNT%TYPE,
    p_is_groupage IN CRM_LEG_ROAD.IS_GROUPAGE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_road_id IS NULL THEN
      INSERT INTO CRM_LEG_ROAD (QUOTE_LEG_ID, QUOTE_VERSION_ID, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_truck_type_id, p_border_crossings, NVL(p_transit_permit_required, 0), p_distance_km, NVL(p_drop_count, 1), NVL(p_is_groupage, 0), p_user_id)
      RETURNING LEG_ROAD_ID INTO p_leg_road_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_ROAD
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               TRUCK_TYPE_ID = p_truck_type_id,
               BORDER_CROSSINGS = p_border_crossings,
               TRANSIT_PERMIT_REQUIRED = NVL(p_transit_permit_required, 0),
               DISTANCE_KM = p_distance_km,
               DROP_COUNT = NVL(p_drop_count, 1),
               IS_GROUPAGE = NVL(p_is_groupage, 0),
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_ROAD_ID = p_leg_road_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_ROAD', 'LEG_ROAD_ID', p_leg_road_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_ROAD;

  PROCEDURE GET_LEG_ROAD(p_leg_road_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_ROAD_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_ROAD WHERE LEG_ROAD_ID = p_leg_road_id;
  END GET_LEG_ROAD;

  PROCEDURE LIST_LEG_ROAD(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_ROAD_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_ROAD
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_ROAD_ID;
  END LIST_LEG_ROAD;

  PROCEDURE DELETE_LEG_ROAD(p_leg_road_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_ROAD WHERE LEG_ROAD_ID = p_leg_road_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_ROAD WHERE LEG_ROAD_ID = p_leg_road_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_ROAD', 'LEG_ROAD_ID', p_leg_road_id);
    END IF;
  END DELETE_LEG_ROAD;

  PROCEDURE SAVE_LEG_RAIL(
    p_leg_rail_id IN OUT CRM_LEG_RAIL.LEG_RAIL_ID%TYPE,
    p_row_version IN OUT CRM_LEG_RAIL.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_RAIL.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_RAIL.QUOTE_VERSION_ID%TYPE,
    p_rail_operator_id IN CRM_LEG_RAIL.RAIL_OPERATOR_ID%TYPE,
    p_origin_terminal_id IN CRM_LEG_RAIL.ORIGIN_TERMINAL_ID%TYPE,
    p_dest_terminal_id IN CRM_LEG_RAIL.DEST_TERMINAL_ID%TYPE,
    p_wagon_type IN CRM_LEG_RAIL.WAGON_TYPE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_rail_id IS NULL THEN
      INSERT INTO CRM_LEG_RAIL (QUOTE_LEG_ID, QUOTE_VERSION_ID, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_rail_operator_id, p_origin_terminal_id, p_dest_terminal_id, p_wagon_type, p_user_id)
      RETURNING LEG_RAIL_ID INTO p_leg_rail_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_RAIL
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               RAIL_OPERATOR_ID = p_rail_operator_id,
               ORIGIN_TERMINAL_ID = p_origin_terminal_id,
               DEST_TERMINAL_ID = p_dest_terminal_id,
               WAGON_TYPE = p_wagon_type,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_RAIL_ID = p_leg_rail_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_RAIL', 'LEG_RAIL_ID', p_leg_rail_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_RAIL;

  PROCEDURE GET_LEG_RAIL(p_leg_rail_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_RAIL_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_RAIL WHERE LEG_RAIL_ID = p_leg_rail_id;
  END GET_LEG_RAIL;

  PROCEDURE LIST_LEG_RAIL(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_RAIL_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_RAIL
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_RAIL_ID;
  END LIST_LEG_RAIL;

  PROCEDURE DELETE_LEG_RAIL(p_leg_rail_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_RAIL WHERE LEG_RAIL_ID = p_leg_rail_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_RAIL WHERE LEG_RAIL_ID = p_leg_rail_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_RAIL', 'LEG_RAIL_ID', p_leg_rail_id);
    END IF;
  END DELETE_LEG_RAIL;

  PROCEDURE SAVE_LEG_CUSTOMS(
    p_leg_customs_id IN OUT CRM_LEG_CUSTOMS.LEG_CUSTOMS_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS.QUOTE_VERSION_ID%TYPE,
    p_declaration_type IN CRM_LEG_CUSTOMS.DECLARATION_TYPE%TYPE,
    p_customs_authority IN CRM_LEG_CUSTOMS.CUSTOMS_AUTHORITY%TYPE,
    p_customs_location_id IN CRM_LEG_CUSTOMS.CUSTOMS_LOCATION_ID%TYPE,
    p_clearing_mode IN CRM_LEG_CUSTOMS.CLEARING_MODE%TYPE,
    p_hs_line_count IN CRM_LEG_CUSTOMS.HS_LINE_COUNT%TYPE,
    p_inspection_expected IN CRM_LEG_CUSTOMS.INSPECTION_EXPECTED%TYPE,
    p_bond_required IN CRM_LEG_CUSTOMS.BOND_REQUIRED%TYPE,
    p_permits_required IN CRM_LEG_CUSTOMS.PERMITS_REQUIRED%TYPE,
    p_importer_of_record IN CRM_LEG_CUSTOMS.IMPORTER_OF_RECORD%TYPE,
    p_customer_importer_code IN CRM_LEG_CUSTOMS.CUSTOMER_IMPORTER_CODE%TYPE,
    p_broker_auth_ref IN CRM_LEG_CUSTOMS.BROKER_AUTH_REF%TYPE,
    p_duty_payer IN CRM_LEG_CUSTOMS.DUTY_PAYER%TYPE,
    p_duty_payment_method IN CRM_LEG_CUSTOMS.DUTY_PAYMENT_METHOD%TYPE,
    p_customs_value_basis IN CRM_LEG_CUSTOMS.CUSTOMS_VALUE_BASIS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_customs_id IS NULL THEN
      INSERT INTO CRM_LEG_CUSTOMS (QUOTE_LEG_ID, QUOTE_VERSION_ID, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_declaration_type, p_customs_authority, p_customs_location_id, p_clearing_mode, p_hs_line_count, NVL(p_inspection_expected, 0), NVL(p_bond_required, 0), p_permits_required, NVL(p_importer_of_record, 'CUSTOMER_CODE'), p_customer_importer_code, p_broker_auth_ref, p_duty_payer, p_duty_payment_method, p_customs_value_basis, p_user_id)
      RETURNING LEG_CUSTOMS_ID INTO p_leg_customs_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_CUSTOMS
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               DECLARATION_TYPE = p_declaration_type,
               CUSTOMS_AUTHORITY = p_customs_authority,
               CUSTOMS_LOCATION_ID = p_customs_location_id,
               CLEARING_MODE = p_clearing_mode,
               HS_LINE_COUNT = p_hs_line_count,
               INSPECTION_EXPECTED = NVL(p_inspection_expected, 0),
               BOND_REQUIRED = NVL(p_bond_required, 0),
               PERMITS_REQUIRED = p_permits_required,
               IMPORTER_OF_RECORD = NVL(p_importer_of_record, 'CUSTOMER_CODE'),
               CUSTOMER_IMPORTER_CODE = p_customer_importer_code,
               BROKER_AUTH_REF = p_broker_auth_ref,
               DUTY_PAYER = p_duty_payer,
               DUTY_PAYMENT_METHOD = p_duty_payment_method,
               CUSTOMS_VALUE_BASIS = p_customs_value_basis,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_CUSTOMS_ID = p_leg_customs_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_CUSTOMS', 'LEG_CUSTOMS_ID', p_leg_customs_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_CUSTOMS;

  PROCEDURE GET_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_CUSTOMS_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS WHERE LEG_CUSTOMS_ID = p_leg_customs_id;
  END GET_LEG_CUSTOMS;

  PROCEDURE LIST_LEG_CUSTOMS(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_CUSTOMS_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_CUSTOMS_ID;
  END LIST_LEG_CUSTOMS;

  PROCEDURE DELETE_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_CUSTOMS WHERE LEG_CUSTOMS_ID = p_leg_customs_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_CUSTOMS WHERE LEG_CUSTOMS_ID = p_leg_customs_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_CUSTOMS', 'LEG_CUSTOMS_ID', p_leg_customs_id);
    END IF;
  END DELETE_LEG_CUSTOMS;

  PROCEDURE SAVE_LEG_CUSTOMS_LINE(
    p_leg_customs_line_id IN OUT CRM_LEG_CUSTOMS_LINE.LEG_CUSTOMS_LINE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS_LINE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_LEG_CUSTOMS_LINE.LINE_NO%TYPE,
    p_hs_code_id IN CRM_LEG_CUSTOMS_LINE.HS_CODE_ID%TYPE,
    p_hs_code_text IN CRM_LEG_CUSTOMS_LINE.HS_CODE_TEXT%TYPE,
    p_description IN CRM_LEG_CUSTOMS_LINE.DESCRIPTION%TYPE,
    p_origin_country_id IN CRM_LEG_CUSTOMS_LINE.ORIGIN_COUNTRY_ID%TYPE,
    p_customs_value IN CRM_LEG_CUSTOMS_LINE.CUSTOMS_VALUE%TYPE,
    p_value_currency_id IN CRM_LEG_CUSTOMS_LINE.VALUE_CURRENCY_ID%TYPE,
    p_duty_rate_pct IN CRM_LEG_CUSTOMS_LINE.DUTY_RATE_PCT%TYPE,
    p_est_duty IN CRM_LEG_CUSTOMS_LINE.EST_DUTY%TYPE,
    p_est_vat IN CRM_LEG_CUSTOMS_LINE.EST_VAT%TYPE,
    p_exemption_code IN CRM_LEG_CUSTOMS_LINE.EXEMPTION_CODE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_customs_line_id IS NULL THEN
      INSERT INTO CRM_LEG_CUSTOMS_LINE (QUOTE_LEG_ID, QUOTE_VERSION_ID, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_line_no, p_hs_code_id, p_hs_code_text, p_description, p_origin_country_id, p_customs_value, p_value_currency_id, p_duty_rate_pct, p_est_duty, p_est_vat, p_exemption_code, p_user_id)
      RETURNING LEG_CUSTOMS_LINE_ID INTO p_leg_customs_line_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_CUSTOMS_LINE
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               LINE_NO = p_line_no,
               HS_CODE_ID = p_hs_code_id,
               HS_CODE_TEXT = p_hs_code_text,
               DESCRIPTION = p_description,
               ORIGIN_COUNTRY_ID = p_origin_country_id,
               CUSTOMS_VALUE = p_customs_value,
               VALUE_CURRENCY_ID = p_value_currency_id,
               DUTY_RATE_PCT = p_duty_rate_pct,
               EST_DUTY = p_est_duty,
               EST_VAT = p_est_vat,
               EXEMPTION_CODE = p_exemption_code,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_CUSTOMS_LINE_ID = p_leg_customs_line_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_CUSTOMS_LINE', 'LEG_CUSTOMS_LINE_ID', p_leg_customs_line_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_CUSTOMS_LINE;

  PROCEDURE GET_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_CUSTOMS_LINE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS_LINE WHERE LEG_CUSTOMS_LINE_ID = p_leg_customs_line_id;
  END GET_LEG_CUSTOMS_LINE;

  PROCEDURE LIST_LEG_CUSTOMS_LINE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_CUSTOMS_LINE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS_LINE
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LINE_NO, LEG_CUSTOMS_LINE_ID;
  END LIST_LEG_CUSTOMS_LINE;

  PROCEDURE DELETE_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_CUSTOMS_LINE WHERE LEG_CUSTOMS_LINE_ID = p_leg_customs_line_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_CUSTOMS_LINE WHERE LEG_CUSTOMS_LINE_ID = p_leg_customs_line_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_CUSTOMS_LINE', 'LEG_CUSTOMS_LINE_ID', p_leg_customs_line_id);
    END IF;
  END DELETE_LEG_CUSTOMS_LINE;

  PROCEDURE SAVE_LEG_COURIER(
    p_leg_courier_id IN OUT CRM_LEG_COURIER.LEG_COURIER_ID%TYPE,
    p_row_version IN OUT CRM_LEG_COURIER.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_COURIER.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_COURIER.QUOTE_VERSION_ID%TYPE,
    p_product_type IN CRM_LEG_COURIER.PRODUCT_TYPE%TYPE,
    p_courier_id IN CRM_LEG_COURIER.COURIER_ID%TYPE,
    p_zone_code IN CRM_LEG_COURIER.ZONE_CODE%TYPE,
    p_delivery_speed IN CRM_LEG_COURIER.DELIVERY_SPEED%TYPE,
    p_included_weight_kg IN CRM_LEG_COURIER.INCLUDED_WEIGHT_KG%TYPE,
    p_attempts_included IN CRM_LEG_COURIER.ATTEMPTS_INCLUDED%TYPE,
    p_cash_on_delivery IN CRM_LEG_COURIER.CASH_ON_DELIVERY%TYPE,
    p_volumetric_divisor IN CRM_LEG_COURIER.VOLUMETRIC_DIVISOR%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_COURIER.CHARGEABLE_WEIGHT_KG%TYPE,
    p_delivery_terms IN CRM_LEG_COURIER.DELIVERY_TERMS%TYPE,
    p_duty_risk_buffer_pct IN CRM_LEG_COURIER.DUTY_RISK_BUFFER_PCT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_courier_id IS NULL THEN
      INSERT INTO CRM_LEG_COURIER (QUOTE_LEG_ID, QUOTE_VERSION_ID, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_product_type, p_courier_id, p_zone_code, p_delivery_speed, p_included_weight_kg, p_attempts_included, NVL(p_cash_on_delivery, 0), NVL(p_volumetric_divisor, 5000), p_chargeable_weight_kg, NVL(p_delivery_terms, 'DAP'), p_duty_risk_buffer_pct, p_user_id)
      RETURNING LEG_COURIER_ID INTO p_leg_courier_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_COURIER
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               PRODUCT_TYPE = p_product_type,
               COURIER_ID = p_courier_id,
               ZONE_CODE = p_zone_code,
               DELIVERY_SPEED = p_delivery_speed,
               INCLUDED_WEIGHT_KG = p_included_weight_kg,
               ATTEMPTS_INCLUDED = p_attempts_included,
               CASH_ON_DELIVERY = NVL(p_cash_on_delivery, 0),
               VOLUMETRIC_DIVISOR = NVL(p_volumetric_divisor, 5000),
               CHARGEABLE_WEIGHT_KG = p_chargeable_weight_kg,
               DELIVERY_TERMS = NVL(p_delivery_terms, 'DAP'),
               DUTY_RISK_BUFFER_PCT = p_duty_risk_buffer_pct,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_COURIER_ID = p_leg_courier_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_COURIER', 'LEG_COURIER_ID', p_leg_courier_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_COURIER;

  PROCEDURE GET_LEG_COURIER(p_leg_courier_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_COURIER_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_COURIER WHERE LEG_COURIER_ID = p_leg_courier_id;
  END GET_LEG_COURIER;

  PROCEDURE LIST_LEG_COURIER(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_COURIER_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_COURIER
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_COURIER_ID;
  END LIST_LEG_COURIER;

  PROCEDURE DELETE_LEG_COURIER(p_leg_courier_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_COURIER WHERE LEG_COURIER_ID = p_leg_courier_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_COURIER WHERE LEG_COURIER_ID = p_leg_courier_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_COURIER', 'LEG_COURIER_ID', p_leg_courier_id);
    END IF;
  END DELETE_LEG_COURIER;

  PROCEDURE SAVE_LEG_WAREHOUSE(
    p_leg_warehouse_id IN OUT CRM_LEG_WAREHOUSE.LEG_WAREHOUSE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_WAREHOUSE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_WAREHOUSE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_WAREHOUSE.QUOTE_VERSION_ID%TYPE,
    p_location_id IN CRM_LEG_WAREHOUSE.LOCATION_ID%TYPE,
    p_storage_type IN CRM_LEG_WAREHOUSE.STORAGE_TYPE%TYPE,
    p_space_type IN CRM_LEG_WAREHOUSE.SPACE_TYPE%TYPE,
    p_area_sqm IN CRM_LEG_WAREHOUSE.AREA_SQM%TYPE,
    p_pallet_positions IN CRM_LEG_WAREHOUSE.PALLET_POSITIONS%TYPE,
    p_sku_count IN CRM_LEG_WAREHOUSE.SKU_COUNT%TYPE,
    p_operating_hours IN CRM_LEG_WAREHOUSE.OPERATING_HOURS%TYPE,
    p_integration_required IN CRM_LEG_WAREHOUSE.INTEGRATION_REQUIRED%TYPE,
    p_min_monthly_amount IN CRM_LEG_WAREHOUSE.MIN_MONTHLY_AMOUNT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_warehouse_id IS NULL THEN
      INSERT INTO CRM_LEG_WAREHOUSE (QUOTE_LEG_ID, QUOTE_VERSION_ID, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_location_id, NVL(p_storage_type, 'AMBIENT'), NVL(p_space_type, 'SHARED'), p_area_sqm, p_pallet_positions, p_sku_count, p_operating_hours, NVL(p_integration_required, 0), p_min_monthly_amount, p_user_id)
      RETURNING LEG_WAREHOUSE_ID INTO p_leg_warehouse_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_WAREHOUSE
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               LOCATION_ID = p_location_id,
               STORAGE_TYPE = NVL(p_storage_type, 'AMBIENT'),
               SPACE_TYPE = NVL(p_space_type, 'SHARED'),
               AREA_SQM = p_area_sqm,
               PALLET_POSITIONS = p_pallet_positions,
               SKU_COUNT = p_sku_count,
               OPERATING_HOURS = p_operating_hours,
               INTEGRATION_REQUIRED = NVL(p_integration_required, 0),
               MIN_MONTHLY_AMOUNT = p_min_monthly_amount,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_WAREHOUSE_ID = p_leg_warehouse_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_WAREHOUSE', 'LEG_WAREHOUSE_ID', p_leg_warehouse_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_WAREHOUSE;

  PROCEDURE GET_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_WAREHOUSE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_WAREHOUSE WHERE LEG_WAREHOUSE_ID = p_leg_warehouse_id;
  END GET_LEG_WAREHOUSE;

  PROCEDURE LIST_LEG_WAREHOUSE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_WAREHOUSE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_WAREHOUSE
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_WAREHOUSE_ID;
  END LIST_LEG_WAREHOUSE;

  PROCEDURE DELETE_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_WAREHOUSE WHERE LEG_WAREHOUSE_ID = p_leg_warehouse_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_WAREHOUSE WHERE LEG_WAREHOUSE_ID = p_leg_warehouse_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_WAREHOUSE', 'LEG_WAREHOUSE_ID', p_leg_warehouse_id);
    END IF;
  END DELETE_LEG_WAREHOUSE;

  PROCEDURE SAVE_LEG_EQUIPMENT(
    p_leg_equipment_id IN OUT CRM_LEG_EQUIPMENT.LEG_EQUIPMENT_ID%TYPE,
    p_row_version IN OUT CRM_LEG_EQUIPMENT.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_EQUIPMENT.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_EQUIPMENT.QUOTE_VERSION_ID%TYPE,
    p_equipment_type_id IN CRM_LEG_EQUIPMENT.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_LEG_EQUIPMENT.QUANTITY%TYPE,
    p_ownership IN CRM_LEG_EQUIPMENT.OWNERSHIP%TYPE,
    p_is_overweight IN CRM_LEG_EQUIPMENT.IS_OVERWEIGHT%TYPE,
    p_is_oog IN CRM_LEG_EQUIPMENT.IS_OOG%TYPE,
    p_remarks IN CRM_LEG_EQUIPMENT.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_leg_equipment_id IS NULL THEN
      INSERT INTO CRM_LEG_EQUIPMENT (QUOTE_LEG_ID, QUOTE_VERSION_ID, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, p_equipment_type_id, p_quantity, NVL(p_ownership, 'COC'), NVL(p_is_overweight, 0), NVL(p_is_oog, 0), p_remarks, p_user_id)
      RETURNING LEG_EQUIPMENT_ID INTO p_leg_equipment_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEG_EQUIPMENT
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               EQUIPMENT_TYPE_ID = p_equipment_type_id,
               QUANTITY = p_quantity,
               OWNERSHIP = NVL(p_ownership, 'COC'),
               IS_OVERWEIGHT = NVL(p_is_overweight, 0),
               IS_OOG = NVL(p_is_oog, 0),
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEG_EQUIPMENT_ID = p_leg_equipment_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_EQUIPMENT', 'LEG_EQUIPMENT_ID', p_leg_equipment_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEG_EQUIPMENT;

  PROCEDURE GET_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_EQUIPMENT_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_EQUIPMENT WHERE LEG_EQUIPMENT_ID = p_leg_equipment_id;
  END GET_LEG_EQUIPMENT;

  PROCEDURE LIST_LEG_EQUIPMENT(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEG_EQUIPMENT_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_EQUIPMENT
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY LEG_EQUIPMENT_ID;
  END LIST_LEG_EQUIPMENT;

  PROCEDURE DELETE_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_LEG_EQUIPMENT WHERE LEG_EQUIPMENT_ID = p_leg_equipment_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_LEG_EQUIPMENT WHERE LEG_EQUIPMENT_ID = p_leg_equipment_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEG_EQUIPMENT', 'LEG_EQUIPMENT_ID', p_leg_equipment_id);
    END IF;
  END DELETE_LEG_EQUIPMENT;

  PROCEDURE SAVE_QUOTE_CHARGE(
    p_quote_charge_id IN OUT CRM_QUOTE_CHARGE.QUOTE_CHARGE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CHARGE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_QUOTE_CHARGE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_CHARGE.QUOTE_VERSION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_CHARGE.SEQ_NO%TYPE,
    p_charge_code_id IN CRM_QUOTE_CHARGE.CHARGE_CODE_ID%TYPE,
    p_charge_side IN CRM_QUOTE_CHARGE.CHARGE_SIDE%TYPE,
    p_description IN CRM_QUOTE_CHARGE.DESCRIPTION%TYPE,
    p_basis IN CRM_QUOTE_CHARGE.BASIS%TYPE,
    p_rate_period IN CRM_QUOTE_CHARGE.RATE_PERIOD%TYPE,
    p_equipment_type_id IN CRM_QUOTE_CHARGE.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_QUOTE_CHARGE.QUANTITY%TYPE,
    p_buy_rate IN CRM_QUOTE_CHARGE.BUY_RATE%TYPE,
    p_buy_currency_id IN CRM_QUOTE_CHARGE.BUY_CURRENCY_ID%TYPE,
    p_buy_min_amount IN CRM_QUOTE_CHARGE.BUY_MIN_AMOUNT%TYPE,
    p_vendor_id IN CRM_QUOTE_CHARGE.VENDOR_ID%TYPE,
    p_buy_source IN CRM_QUOTE_CHARGE.BUY_SOURCE%TYPE,
    p_buy_source_ref IN CRM_QUOTE_CHARGE.BUY_SOURCE_REF%TYPE,
    p_sell_rate IN CRM_QUOTE_CHARGE.SELL_RATE%TYPE,
    p_sell_currency_id IN CRM_QUOTE_CHARGE.SELL_CURRENCY_ID%TYPE,
    p_sell_min_amount IN CRM_QUOTE_CHARGE.SELL_MIN_AMOUNT%TYPE,
    p_sell_source IN CRM_QUOTE_CHARGE.SELL_SOURCE%TYPE,
    p_sell_source_ref IN CRM_QUOTE_CHARGE.SELL_SOURCE_REF%TYPE,
    p_tax_code_id IN CRM_QUOTE_CHARGE.TAX_CODE_ID%TYPE,
    p_charge_category IN CRM_QUOTE_CHARGE.CHARGE_CATEGORY%TYPE,
    p_billing_behaviour IN CRM_QUOTE_CHARGE.BILLING_BEHAVIOUR%TYPE,
    p_is_pass_through IN CRM_QUOTE_CHARGE.IS_PASS_THROUGH%TYPE,
    p_price_display IN CRM_QUOTE_CHARGE.PRICE_DISPLAY%TYPE,
    p_bundle_group IN CRM_QUOTE_CHARGE.BUNDLE_GROUP%TYPE,
    p_charge_status IN CRM_QUOTE_CHARGE.CHARGE_STATUS%TYPE,
    p_freight_terms IN CRM_QUOTE_CHARGE.FREIGHT_TERMS%TYPE,
    p_buy_amount IN CRM_QUOTE_CHARGE.BUY_AMOUNT%TYPE,
    p_sell_amount IN CRM_QUOTE_CHARGE.SELL_AMOUNT%TYPE,
    p_buy_amount_base IN CRM_QUOTE_CHARGE.BUY_AMOUNT_BASE%TYPE,
    p_sell_amount_base IN CRM_QUOTE_CHARGE.SELL_AMOUNT_BASE%TYPE,
    p_tax_amount IN CRM_QUOTE_CHARGE.TAX_AMOUNT%TYPE,
    p_margin_base IN CRM_QUOTE_CHARGE.MARGIN_BASE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_quote_charge_id IS NULL THEN
      INSERT INTO CRM_QUOTE_CHARGE (QUOTE_LEG_ID, QUOTE_VERSION_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, CREATED_BY_ID)
      VALUES (p_quote_leg_id, p_quote_version_id, NVL(p_seq_no, 1), p_charge_code_id, p_charge_side, p_description, p_basis, p_rate_period, p_equipment_type_id, NVL(p_quantity, 1), p_buy_rate, p_buy_currency_id, p_buy_min_amount, p_vendor_id, p_buy_source, p_buy_source_ref, p_sell_rate, p_sell_currency_id, p_sell_min_amount, p_sell_source, p_sell_source_ref, p_tax_code_id, p_charge_category, NVL(p_billing_behaviour, 'MARGIN'), NVL(p_is_pass_through, 0), NVL(p_price_display, 'ITEMISED'), p_bundle_group, NVL(p_charge_status, 'INCLUDED'), p_freight_terms, p_buy_amount, p_sell_amount, p_buy_amount_base, p_sell_amount_base, p_tax_amount, p_margin_base, p_user_id)
      RETURNING QUOTE_CHARGE_ID INTO p_quote_charge_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_CHARGE
           SET QUOTE_LEG_ID = p_quote_leg_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               SEQ_NO = NVL(p_seq_no, 1),
               CHARGE_CODE_ID = p_charge_code_id,
               CHARGE_SIDE = p_charge_side,
               DESCRIPTION = p_description,
               BASIS = p_basis,
               RATE_PERIOD = p_rate_period,
               EQUIPMENT_TYPE_ID = p_equipment_type_id,
               QUANTITY = NVL(p_quantity, 1),
               BUY_RATE = p_buy_rate,
               BUY_CURRENCY_ID = p_buy_currency_id,
               BUY_MIN_AMOUNT = p_buy_min_amount,
               VENDOR_ID = p_vendor_id,
               BUY_SOURCE = p_buy_source,
               BUY_SOURCE_REF = p_buy_source_ref,
               SELL_RATE = p_sell_rate,
               SELL_CURRENCY_ID = p_sell_currency_id,
               SELL_MIN_AMOUNT = p_sell_min_amount,
               SELL_SOURCE = p_sell_source,
               SELL_SOURCE_REF = p_sell_source_ref,
               TAX_CODE_ID = p_tax_code_id,
               CHARGE_CATEGORY = p_charge_category,
               BILLING_BEHAVIOUR = NVL(p_billing_behaviour, 'MARGIN'),
               IS_PASS_THROUGH = NVL(p_is_pass_through, 0),
               PRICE_DISPLAY = NVL(p_price_display, 'ITEMISED'),
               BUNDLE_GROUP = p_bundle_group,
               CHARGE_STATUS = NVL(p_charge_status, 'INCLUDED'),
               FREIGHT_TERMS = p_freight_terms,
               BUY_AMOUNT = p_buy_amount,
               SELL_AMOUNT = p_sell_amount,
               BUY_AMOUNT_BASE = p_buy_amount_base,
               SELL_AMOUNT_BASE = p_sell_amount_base,
               TAX_AMOUNT = p_tax_amount,
               MARGIN_BASE = p_margin_base,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_CHARGE_ID = p_quote_charge_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_CHARGE', 'QUOTE_CHARGE_ID', p_quote_charge_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_CHARGE;

  PROCEDURE GET_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_CHARGE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CHARGE WHERE QUOTE_CHARGE_ID = p_quote_charge_id;
  END GET_QUOTE_CHARGE;

  PROCEDURE LIST_QUOTE_CHARGE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_CHARGE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CHARGE
      WHERE QUOTE_LEG_ID = p_quote_leg_id ORDER BY SEQ_NO, QUOTE_CHARGE_ID;
  END LIST_QUOTE_CHARGE;

  PROCEDURE DELETE_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_QUOTE_CHARGE WHERE QUOTE_CHARGE_ID = p_quote_charge_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_QUOTE_CHARGE WHERE QUOTE_CHARGE_ID = p_quote_charge_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_CHARGE', 'QUOTE_CHARGE_ID', p_quote_charge_id);
    END IF;
  END DELETE_QUOTE_CHARGE;

  PROCEDURE SAVE_QUOTE_TERM(
    p_quote_term_id IN OUT CRM_QUOTE_TERM.QUOTE_TERM_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_TERM.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_TERM.QUOTE_VERSION_ID%TYPE,
    p_term_template_id IN CRM_QUOTE_TERM.TERM_TEMPLATE_ID%TYPE,
    p_term_category IN CRM_QUOTE_TERM.TERM_CATEGORY%TYPE,
    p_term_text IN CRM_QUOTE_TERM.TERM_TEXT%TYPE,
    p_sort_no IN CRM_QUOTE_TERM.SORT_NO%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    IF p_quote_term_id IS NULL THEN
      INSERT INTO CRM_QUOTE_TERM (QUOTE_VERSION_ID, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_term_template_id, p_term_category, p_term_text, NVL(p_sort_no, 100), p_user_id)
      RETURNING QUOTE_TERM_ID INTO p_quote_term_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_TERM
           SET QUOTE_VERSION_ID = p_quote_version_id,
               TERM_TEMPLATE_ID = p_term_template_id,
               TERM_CATEGORY = p_term_category,
               TERM_TEXT = p_term_text,
               SORT_NO = NVL(p_sort_no, 100),
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_TERM_ID = p_quote_term_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_TERM', 'QUOTE_TERM_ID', p_quote_term_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_TERM;

  PROCEDURE GET_QUOTE_TERM(p_quote_term_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_TERM_ID, QUOTE_VERSION_ID, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_TERM WHERE QUOTE_TERM_ID = p_quote_term_id;
  END GET_QUOTE_TERM;

  PROCEDURE LIST_QUOTE_TERM(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_TERM_ID, QUOTE_VERSION_ID, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_TERM
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SORT_NO, QUOTE_TERM_ID;
  END LIST_QUOTE_TERM;

  PROCEDURE DELETE_QUOTE_TERM(p_quote_term_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
    v_version_id NUMBER;
  BEGIN
    SELECT MAX(QUOTE_VERSION_ID) INTO v_version_id FROM CRM_QUOTE_TERM WHERE QUOTE_TERM_ID = p_quote_term_id;
    IF v_version_id IS NOT NULL THEN ASSERT_VERSION_EDITABLE(v_version_id); END IF;
    DELETE FROM CRM_QUOTE_TERM WHERE QUOTE_TERM_ID = p_quote_term_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_TERM', 'QUOTE_TERM_ID', p_quote_term_id);
    END IF;
  END DELETE_QUOTE_TERM;

  PROCEDURE SAVE_QUOTE_STATUS_HISTORY(
    p_quote_status_history_id IN OUT CRM_QUOTE_STATUS_HISTORY.QUOTE_STATUS_HISTORY_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_STATUS_HISTORY.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_HEADER_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_VERSION_ID%TYPE,
    p_status_level IN CRM_QUOTE_STATUS_HISTORY.STATUS_LEVEL%TYPE,
    p_from_status IN CRM_QUOTE_STATUS_HISTORY.FROM_STATUS%TYPE,
    p_to_status IN CRM_QUOTE_STATUS_HISTORY.TO_STATUS%TYPE,
    p_changed_at IN CRM_QUOTE_STATUS_HISTORY.CHANGED_AT%TYPE,
    p_remarks IN CRM_QUOTE_STATUS_HISTORY.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_status_history_id IS NULL THEN
      INSERT INTO CRM_QUOTE_STATUS_HISTORY (QUOTE_HEADER_ID, QUOTE_VERSION_ID, STATUS_LEVEL, FROM_STATUS, TO_STATUS, CHANGED_AT, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_header_id, p_quote_version_id, p_status_level, p_from_status, p_to_status, p_changed_at, p_remarks, p_user_id)
      RETURNING QUOTE_STATUS_HISTORY_ID INTO p_quote_status_history_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_STATUS_HISTORY
           SET QUOTE_HEADER_ID = p_quote_header_id,
               QUOTE_VERSION_ID = p_quote_version_id,
               STATUS_LEVEL = p_status_level,
               FROM_STATUS = p_from_status,
               TO_STATUS = p_to_status,
               CHANGED_AT = p_changed_at,
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_STATUS_HISTORY_ID = p_quote_status_history_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_STATUS_HISTORY', 'QUOTE_STATUS_HISTORY_ID', p_quote_status_history_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_STATUS_HISTORY;

  PROCEDURE GET_QUOTE_STATUS_HISTORY(p_quote_status_history_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_STATUS_HISTORY_ID, QUOTE_HEADER_ID, QUOTE_VERSION_ID, STATUS_LEVEL, FROM_STATUS, TO_STATUS, CHANGED_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_STATUS_HISTORY WHERE QUOTE_STATUS_HISTORY_ID = p_quote_status_history_id;
  END GET_QUOTE_STATUS_HISTORY;

  PROCEDURE LIST_QUOTE_STATUS_HISTORY(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_STATUS_HISTORY_ID, QUOTE_HEADER_ID, QUOTE_VERSION_ID, STATUS_LEVEL, FROM_STATUS, TO_STATUS, CHANGED_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_STATUS_HISTORY
      WHERE QUOTE_HEADER_ID = p_quote_header_id ORDER BY QUOTE_STATUS_HISTORY_ID;
  END LIST_QUOTE_STATUS_HISTORY;

  PROCEDURE SAVE_QUOTE_APPROVAL(
    p_quote_approval_id IN OUT CRM_QUOTE_APPROVAL.QUOTE_APPROVAL_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_APPROVAL.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_APPROVAL.QUOTE_VERSION_ID%TYPE,
    p_approval_rule_id IN CRM_QUOTE_APPROVAL.APPROVAL_RULE_ID%TYPE,
    p_step_no IN CRM_QUOTE_APPROVAL.STEP_NO%TYPE,
    p_required_role_id IN CRM_QUOTE_APPROVAL.REQUIRED_ROLE_ID%TYPE,
    p_assigned_to_id IN CRM_QUOTE_APPROVAL.ASSIGNED_TO_ID%TYPE,
    p_trigger_reason IN CRM_QUOTE_APPROVAL.TRIGGER_REASON%TYPE,
    p_decision IN CRM_QUOTE_APPROVAL.DECISION%TYPE,
    p_decided_by_id IN CRM_QUOTE_APPROVAL.DECIDED_BY_ID%TYPE,
    p_decided_at IN CRM_QUOTE_APPROVAL.DECIDED_AT%TYPE,
    p_decision_comment IN CRM_QUOTE_APPROVAL.DECISION_COMMENT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_approval_id IS NULL THEN
      INSERT INTO CRM_QUOTE_APPROVAL (QUOTE_VERSION_ID, APPROVAL_RULE_ID, STEP_NO, REQUIRED_ROLE_ID, ASSIGNED_TO_ID, TRIGGER_REASON, DECISION, DECIDED_BY_ID, DECIDED_AT, DECISION_COMMENT, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_approval_rule_id, p_step_no, p_required_role_id, p_assigned_to_id, p_trigger_reason, NVL(p_decision, 'PENDING'), p_decided_by_id, p_decided_at, p_decision_comment, p_user_id)
      RETURNING QUOTE_APPROVAL_ID INTO p_quote_approval_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_APPROVAL
           SET QUOTE_VERSION_ID = p_quote_version_id,
               APPROVAL_RULE_ID = p_approval_rule_id,
               STEP_NO = p_step_no,
               REQUIRED_ROLE_ID = p_required_role_id,
               ASSIGNED_TO_ID = p_assigned_to_id,
               TRIGGER_REASON = p_trigger_reason,
               DECISION = NVL(p_decision, 'PENDING'),
               DECIDED_BY_ID = p_decided_by_id,
               DECIDED_AT = p_decided_at,
               DECISION_COMMENT = p_decision_comment,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_APPROVAL_ID = p_quote_approval_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_APPROVAL', 'QUOTE_APPROVAL_ID', p_quote_approval_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_APPROVAL;

  PROCEDURE GET_QUOTE_APPROVAL(p_quote_approval_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_APPROVAL_ID, QUOTE_VERSION_ID, APPROVAL_RULE_ID, STEP_NO, REQUIRED_ROLE_ID, ASSIGNED_TO_ID, TRIGGER_REASON, DECISION, DECIDED_BY_ID, DECIDED_AT, DECISION_COMMENT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_APPROVAL WHERE QUOTE_APPROVAL_ID = p_quote_approval_id;
  END GET_QUOTE_APPROVAL;

  PROCEDURE LIST_QUOTE_APPROVAL(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_APPROVAL_ID, QUOTE_VERSION_ID, APPROVAL_RULE_ID, STEP_NO, REQUIRED_ROLE_ID, ASSIGNED_TO_ID, TRIGGER_REASON, DECISION, DECIDED_BY_ID, DECIDED_AT, DECISION_COMMENT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_APPROVAL
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY STEP_NO, QUOTE_APPROVAL_ID;
  END LIST_QUOTE_APPROVAL;

  PROCEDURE SAVE_QUOTE_DOCUMENT(
    p_quote_document_id IN OUT CRM_QUOTE_DOCUMENT.QUOTE_DOCUMENT_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_DOCUMENT.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_DOCUMENT.QUOTE_VERSION_ID%TYPE,
    p_doc_type IN CRM_QUOTE_DOCUMENT.DOC_TYPE%TYPE,
    p_file_ref IN CRM_QUOTE_DOCUMENT.FILE_REF%TYPE,
    p_sent_to IN CRM_QUOTE_DOCUMENT.SENT_TO%TYPE,
    p_sent_at IN CRM_QUOTE_DOCUMENT.SENT_AT%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_document_id IS NULL THEN
      INSERT INTO CRM_QUOTE_DOCUMENT (QUOTE_VERSION_ID, DOC_TYPE, FILE_REF, SENT_TO, SENT_AT, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_doc_type, p_file_ref, p_sent_to, p_sent_at, p_user_id)
      RETURNING QUOTE_DOCUMENT_ID INTO p_quote_document_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_DOCUMENT
           SET QUOTE_VERSION_ID = p_quote_version_id,
               DOC_TYPE = p_doc_type,
               FILE_REF = p_file_ref,
               SENT_TO = p_sent_to,
               SENT_AT = p_sent_at,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_DOCUMENT_ID = p_quote_document_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_DOCUMENT', 'QUOTE_DOCUMENT_ID', p_quote_document_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_DOCUMENT;

  PROCEDURE GET_QUOTE_DOCUMENT(p_quote_document_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_DOCUMENT_ID, QUOTE_VERSION_ID, DOC_TYPE, FILE_REF, SENT_TO, SENT_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_DOCUMENT WHERE QUOTE_DOCUMENT_ID = p_quote_document_id;
  END GET_QUOTE_DOCUMENT;

  PROCEDURE LIST_QUOTE_DOCUMENT(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_DOCUMENT_ID, QUOTE_VERSION_ID, DOC_TYPE, FILE_REF, SENT_TO, SENT_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_DOCUMENT
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY QUOTE_DOCUMENT_ID;
  END LIST_QUOTE_DOCUMENT;

  PROCEDURE SAVE_QUOTE_ACCEPTANCE(
    p_quote_acceptance_id IN OUT CRM_QUOTE_ACCEPTANCE.QUOTE_ACCEPTANCE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_ACCEPTANCE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_OPTION_ID%TYPE,
    p_accepted_by_name IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_BY_NAME%TYPE,
    p_acceptance_channel IN CRM_QUOTE_ACCEPTANCE.ACCEPTANCE_CHANNEL%TYPE,
    p_customer_po_ref IN CRM_QUOTE_ACCEPTANCE.CUSTOMER_PO_REF%TYPE,
    p_accepted_at IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_AT%TYPE,
    p_remarks IN CRM_QUOTE_ACCEPTANCE.REMARKS%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_quote_acceptance_id IS NULL THEN
      INSERT INTO CRM_QUOTE_ACCEPTANCE (QUOTE_VERSION_ID, QUOTE_OPTION_ID, ACCEPTED_BY_NAME, ACCEPTANCE_CHANNEL, CUSTOMER_PO_REF, ACCEPTED_AT, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_version_id, p_quote_option_id, p_accepted_by_name, p_acceptance_channel, p_customer_po_ref, p_accepted_at, p_remarks, p_user_id)
      RETURNING QUOTE_ACCEPTANCE_ID INTO p_quote_acceptance_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_QUOTE_ACCEPTANCE
           SET QUOTE_VERSION_ID = p_quote_version_id,
               QUOTE_OPTION_ID = p_quote_option_id,
               ACCEPTED_BY_NAME = p_accepted_by_name,
               ACCEPTANCE_CHANNEL = p_acceptance_channel,
               CUSTOMER_PO_REF = p_customer_po_ref,
               ACCEPTED_AT = p_accepted_at,
               REMARKS = p_remarks,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE QUOTE_ACCEPTANCE_ID = p_quote_acceptance_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_ACCEPTANCE', 'QUOTE_ACCEPTANCE_ID', p_quote_acceptance_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_QUOTE_ACCEPTANCE;

  PROCEDURE GET_QUOTE_ACCEPTANCE(p_quote_acceptance_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_ACCEPTANCE_ID, QUOTE_VERSION_ID, QUOTE_OPTION_ID, ACCEPTED_BY_NAME, ACCEPTANCE_CHANNEL, CUSTOMER_PO_REF, ACCEPTED_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_ACCEPTANCE WHERE QUOTE_ACCEPTANCE_ID = p_quote_acceptance_id;
  END GET_QUOTE_ACCEPTANCE;

  PROCEDURE LIST_QUOTE_ACCEPTANCE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT QUOTE_ACCEPTANCE_ID, QUOTE_VERSION_ID, QUOTE_OPTION_ID, ACCEPTED_BY_NAME, ACCEPTANCE_CHANNEL, CUSTOMER_PO_REF, ACCEPTED_AT, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_ACCEPTANCE
      WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY QUOTE_ACCEPTANCE_ID;
  END LIST_QUOTE_ACCEPTANCE;

  PROCEDURE GET_VERSION_BUNDLE(
    p_quote_version_id IN NUMBER,
    p_version_cur OUT SYS_REFCURSOR,
    p_options_cur OUT SYS_REFCURSOR,
    p_cargo_cur OUT SYS_REFCURSOR,
    p_legs_cur OUT SYS_REFCURSOR,
    p_air_cur OUT SYS_REFCURSOR,
    p_ocean_cur OUT SYS_REFCURSOR,
    p_road_cur OUT SYS_REFCURSOR,
    p_rail_cur OUT SYS_REFCURSOR,
    p_customs_cur OUT SYS_REFCURSOR,
    p_customs_lines_cur OUT SYS_REFCURSOR,
    p_courier_cur OUT SYS_REFCURSOR,
    p_warehouse_cur OUT SYS_REFCURSOR,
    p_equipment_cur OUT SYS_REFCURSOR,
    p_charges_cur OUT SYS_REFCURSOR,
    p_terms_cur OUT SYS_REFCURSOR,
    p_approvals_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_version_cur FOR SELECT QUOTE_VERSION_ID, QUOTE_HEADER_ID, VERSION_NO, PARENT_VERSION_ID, REVISION_REASON, INCOTERM_ID, INCOTERM_PLACE, QUOTE_CURRENCY_ID, VALID_FROM, VALID_TO, VALIDITY_BASIS, CARGO_READY_DATE, PAYMENT_TERMS_DAYS, TERM_MONTHS, SHIPPER_ID, CONSIGNEE_ID, NOTIFY_PARTY_ID, FX_SNAPSHOT_ID, REMARKS, TOTAL_BUY_BASE, TOTAL_SELL_BASE, TOTAL_PASS_THROUGH_BASE, MARGIN_BASE, MARGIN_PCT, TOTAL_SELL_QUOTE_CCY, TOTAL_TAX_QUOTE_CCY, MONTHLY_SELL_QUOTE_CCY, ONE_OFF_SELL_QUOTE_CCY, SELECTED_OPTION_ID, VERSION_STATUS, APPROVAL_STATUS, IS_FROZEN, SUBMITTED_AT, RELEASED_AT, SENT_AT, SENT_TO, CUSTOMER_RESPONSE_AT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_VERSION WHERE QUOTE_VERSION_ID = p_quote_version_id;
    OPEN p_options_cur FOR SELECT QUOTE_OPTION_ID, QUOTE_VERSION_ID, OPTION_CODE, OPTION_LABEL, TRANSIT_DAYS, ROUTING_SUMMARY, IS_SELECTED, SORT_NO, TOTAL_BUY_BASE, TOTAL_SELL_BASE, MARGIN_BASE, MARGIN_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_OPTION WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SORT_NO, QUOTE_OPTION_ID;
    OPEN p_cargo_cur FOR SELECT QUOTE_CARGO_LINE_ID, QUOTE_VERSION_ID, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CARGO_LINE WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LINE_NO, QUOTE_CARGO_LINE_ID;
    OPEN p_legs_cur FOR SELECT QUOTE_LEG_ID, QUOTE_VERSION_ID, QUOTE_OPTION_ID, SEQ_NO, SERVICE_TYPE_ID, PARENT_LEG_ID, ORIGIN_LOCATION_ID, DESTINATION_LOCATION_ID, PICKUP_ADDRESS, DELIVERY_ADDRESS, RESPONSIBILITY_SIDE, LEG_COUNTRY_ID, LEG_BRANCH_ID, EST_TRANSIT_DAYS, PREFERRED_VENDOR_ID, CHARGEABLE_QTY, CHARGEABLE_UOM, ISSUE_HOUSE_DOC, HOUSE_DOC_TYPE, MASTER_DOC_TYPE, CONSOLIDATION_TYPE, LEG_BUY_BASE, LEG_SELL_BASE, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_LEG WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SEQ_NO, QUOTE_LEG_ID;
    OPEN p_air_cur FOR SELECT LEG_AIR_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_AIR WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_AIR_ID;
    OPEN p_ocean_cur FOR SELECT LEG_OCEAN_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_OCEAN WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_OCEAN_ID;
    OPEN p_road_cur FOR SELECT LEG_ROAD_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_ROAD WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_ROAD_ID;
    OPEN p_rail_cur FOR SELECT LEG_RAIL_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_RAIL WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_RAIL_ID;
    OPEN p_customs_cur FOR SELECT LEG_CUSTOMS_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_CUSTOMS_ID;
    OPEN p_customs_lines_cur FOR SELECT LEG_CUSTOMS_LINE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_CUSTOMS_LINE WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LINE_NO, LEG_CUSTOMS_LINE_ID;
    OPEN p_courier_cur FOR SELECT LEG_COURIER_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_COURIER WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_COURIER_ID;
    OPEN p_warehouse_cur FOR SELECT LEG_WAREHOUSE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_WAREHOUSE WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_WAREHOUSE_ID;
    OPEN p_equipment_cur FOR SELECT LEG_EQUIPMENT_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEG_EQUIPMENT WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY LEG_EQUIPMENT_ID;
    OPEN p_charges_cur FOR SELECT QUOTE_CHARGE_ID, QUOTE_LEG_ID, QUOTE_VERSION_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_CHARGE WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SEQ_NO, QUOTE_CHARGE_ID;
    OPEN p_terms_cur FOR SELECT QUOTE_TERM_ID, QUOTE_VERSION_ID, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_TERM WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY SORT_NO, QUOTE_TERM_ID;
    OPEN p_approvals_cur FOR SELECT QUOTE_APPROVAL_ID, QUOTE_VERSION_ID, APPROVAL_RULE_ID, STEP_NO, REQUIRED_ROLE_ID, ASSIGNED_TO_ID, TRIGGER_REASON, DECISION, DECIDED_BY_ID, DECIDED_AT, DECISION_COMMENT, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_QUOTE_APPROVAL WHERE QUOTE_VERSION_ID = p_quote_version_id ORDER BY STEP_NO, QUOTE_APPROVAL_ID;
  END GET_VERSION_BUNDLE;

  PROCEDURE CLONE_VERSION(
    p_source_version_id IN NUMBER,
    p_new_version_no    IN NUMBER,
    p_revision_reason   IN VARCHAR2,
    p_user_id           IN NUMBER,
    p_new_version_id    OUT NUMBER) IS
    TYPE t_id_map IS TABLE OF NUMBER INDEX BY VARCHAR2(20);
    v_leg_map       t_id_map;
    v_parent_of     t_id_map;
    v_new_option_id NUMBER;
    v_new_leg_id    NUMBER;
    v_key           VARCHAR2(20);
  BEGIN
    FOR r IN (SELECT * FROM CRM_QUOTE_VERSION WHERE QUOTE_VERSION_ID = p_source_version_id) LOOP
      INSERT INTO CRM_QUOTE_VERSION (QUOTE_HEADER_ID, VERSION_NO, PARENT_VERSION_ID, REVISION_REASON, INCOTERM_ID, INCOTERM_PLACE, QUOTE_CURRENCY_ID, VALID_FROM, VALID_TO, VALIDITY_BASIS, CARGO_READY_DATE, PAYMENT_TERMS_DAYS, TERM_MONTHS, SHIPPER_ID, CONSIGNEE_ID, NOTIFY_PARTY_ID, FX_SNAPSHOT_ID, REMARKS, CREATED_BY_ID)
      VALUES (r.QUOTE_HEADER_ID, p_new_version_no, p_source_version_id, p_revision_reason, r.INCOTERM_ID, r.INCOTERM_PLACE, r.QUOTE_CURRENCY_ID, r.VALID_FROM, r.VALID_TO, r.VALIDITY_BASIS, r.CARGO_READY_DATE, r.PAYMENT_TERMS_DAYS, r.TERM_MONTHS, r.SHIPPER_ID, r.CONSIGNEE_ID, r.NOTIFY_PARTY_ID, r.FX_SNAPSHOT_ID, r.REMARKS, p_user_id)
      RETURNING QUOTE_VERSION_ID INTO p_new_version_id;
    END LOOP;
    IF p_new_version_id IS NULL THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_QUOTE_VERSION', 'QUOTE_VERSION_ID', p_source_version_id);
    END IF;

    INSERT INTO CRM_QUOTE_CARGO_LINE (QUOTE_VERSION_ID, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, CREATED_BY_ID)
    SELECT p_new_version_id, LINE_NO, COMMODITY, HS_CODE_ID, PACKAGE_COUNT, PACKAGE_TYPE_ID, LENGTH_CM, WIDTH_CM, HEIGHT_CM, GROSS_WEIGHT_KG, VOLUME_CBM, IS_STACKABLE, IS_DG, DG_CLASS, UN_NO, TEMP_MIN_C, TEMP_MAX_C, CARGO_VALUE, CARGO_VALUE_CURRENCY_ID, p_user_id FROM CRM_QUOTE_CARGO_LINE WHERE QUOTE_VERSION_ID = p_source_version_id;
    INSERT INTO CRM_QUOTE_TERM (QUOTE_VERSION_ID, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, CREATED_BY_ID)
    SELECT p_new_version_id, TERM_TEMPLATE_ID, TERM_CATEGORY, TERM_TEXT, SORT_NO, p_user_id FROM CRM_QUOTE_TERM WHERE QUOTE_VERSION_ID = p_source_version_id;

    FOR r IN (SELECT * FROM CRM_QUOTE_OPTION WHERE QUOTE_VERSION_ID = p_source_version_id ORDER BY SORT_NO) LOOP
      INSERT INTO CRM_QUOTE_OPTION (QUOTE_VERSION_ID, OPTION_CODE, OPTION_LABEL, TRANSIT_DAYS, ROUTING_SUMMARY, IS_SELECTED, SORT_NO, TOTAL_BUY_BASE, TOTAL_SELL_BASE, MARGIN_BASE, MARGIN_PCT, CREATED_BY_ID)
      VALUES (p_new_version_id, r.OPTION_CODE, r.OPTION_LABEL, r.TRANSIT_DAYS, r.ROUTING_SUMMARY, r.IS_SELECTED, r.SORT_NO, r.TOTAL_BUY_BASE, r.TOTAL_SELL_BASE, r.MARGIN_BASE, r.MARGIN_PCT, p_user_id)
      RETURNING QUOTE_OPTION_ID INTO v_new_option_id;

      FOR l IN (SELECT * FROM CRM_QUOTE_LEG WHERE QUOTE_OPTION_ID = r.QUOTE_OPTION_ID ORDER BY SEQ_NO) LOOP
        INSERT INTO CRM_QUOTE_LEG (QUOTE_VERSION_ID, QUOTE_OPTION_ID, SEQ_NO, SERVICE_TYPE_ID, PARENT_LEG_ID, ORIGIN_LOCATION_ID, DESTINATION_LOCATION_ID, PICKUP_ADDRESS, DELIVERY_ADDRESS, RESPONSIBILITY_SIDE, LEG_COUNTRY_ID, LEG_BRANCH_ID, EST_TRANSIT_DAYS, PREFERRED_VENDOR_ID, CHARGEABLE_QTY, CHARGEABLE_UOM, ISSUE_HOUSE_DOC, HOUSE_DOC_TYPE, MASTER_DOC_TYPE, CONSOLIDATION_TYPE, LEG_BUY_BASE, LEG_SELL_BASE, REMARKS, CREATED_BY_ID)
        VALUES (p_new_version_id, v_new_option_id, l.SEQ_NO, l.SERVICE_TYPE_ID, NULL, l.ORIGIN_LOCATION_ID, l.DESTINATION_LOCATION_ID, l.PICKUP_ADDRESS, l.DELIVERY_ADDRESS, l.RESPONSIBILITY_SIDE, l.LEG_COUNTRY_ID, l.LEG_BRANCH_ID, l.EST_TRANSIT_DAYS, l.PREFERRED_VENDOR_ID, l.CHARGEABLE_QTY, l.CHARGEABLE_UOM, l.ISSUE_HOUSE_DOC, l.HOUSE_DOC_TYPE, l.MASTER_DOC_TYPE, l.CONSOLIDATION_TYPE, l.LEG_BUY_BASE, l.LEG_SELL_BASE, l.REMARKS, p_user_id)
        RETURNING QUOTE_LEG_ID INTO v_new_leg_id;
        v_leg_map(TO_CHAR(l.QUOTE_LEG_ID)) := v_new_leg_id;
        IF l.PARENT_LEG_ID IS NOT NULL THEN
          v_parent_of(TO_CHAR(v_new_leg_id)) := l.PARENT_LEG_ID;
        END IF;
      INSERT INTO CRM_LEG_AIR (QUOTE_LEG_ID, QUOTE_VERSION_ID, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, AIRLINE_ID, ROUTING, SERVICE_LEVEL, VOLUMETRIC_DIVISOR, ACTUAL_WEIGHT_KG, VOLUME_WEIGHT_KG, CHARGEABLE_WEIGHT_KG, WEIGHT_BREAK, p_user_id FROM CRM_LEG_AIR WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_OCEAN (QUOTE_LEG_ID, QUOTE_VERSION_ID, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, CARRIER_ID, POL_ID, POD_ID, FINAL_DELIVERY_ID, TRANSHIPMENT_PORT_ID, SERVICE_CONTRACT_NO, FREE_DAYS_DETENTION, FREE_DAYS_DEMURRAGE, FREE_DAYS_COMBINED, REVENUE_TONS, SAILING_FREQUENCY, CUTOFF_NOTE, p_user_id FROM CRM_LEG_OCEAN WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_ROAD (QUOTE_LEG_ID, QUOTE_VERSION_ID, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, TRUCK_TYPE_ID, BORDER_CROSSINGS, TRANSIT_PERMIT_REQUIRED, DISTANCE_KM, DROP_COUNT, IS_GROUPAGE, p_user_id FROM CRM_LEG_ROAD WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_RAIL (QUOTE_LEG_ID, QUOTE_VERSION_ID, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, RAIL_OPERATOR_ID, ORIGIN_TERMINAL_ID, DEST_TERMINAL_ID, WAGON_TYPE, p_user_id FROM CRM_LEG_RAIL WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_CUSTOMS (QUOTE_LEG_ID, QUOTE_VERSION_ID, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, DECLARATION_TYPE, CUSTOMS_AUTHORITY, CUSTOMS_LOCATION_ID, CLEARING_MODE, HS_LINE_COUNT, INSPECTION_EXPECTED, BOND_REQUIRED, PERMITS_REQUIRED, IMPORTER_OF_RECORD, CUSTOMER_IMPORTER_CODE, BROKER_AUTH_REF, DUTY_PAYER, DUTY_PAYMENT_METHOD, CUSTOMS_VALUE_BASIS, p_user_id FROM CRM_LEG_CUSTOMS WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_CUSTOMS_LINE (QUOTE_LEG_ID, QUOTE_VERSION_ID, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, LINE_NO, HS_CODE_ID, HS_CODE_TEXT, DESCRIPTION, ORIGIN_COUNTRY_ID, CUSTOMS_VALUE, VALUE_CURRENCY_ID, DUTY_RATE_PCT, EST_DUTY, EST_VAT, EXEMPTION_CODE, p_user_id FROM CRM_LEG_CUSTOMS_LINE WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_COURIER (QUOTE_LEG_ID, QUOTE_VERSION_ID, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, PRODUCT_TYPE, COURIER_ID, ZONE_CODE, DELIVERY_SPEED, INCLUDED_WEIGHT_KG, ATTEMPTS_INCLUDED, CASH_ON_DELIVERY, VOLUMETRIC_DIVISOR, CHARGEABLE_WEIGHT_KG, DELIVERY_TERMS, DUTY_RISK_BUFFER_PCT, p_user_id FROM CRM_LEG_COURIER WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_WAREHOUSE (QUOTE_LEG_ID, QUOTE_VERSION_ID, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, LOCATION_ID, STORAGE_TYPE, SPACE_TYPE, AREA_SQM, PALLET_POSITIONS, SKU_COUNT, OPERATING_HOURS, INTEGRATION_REQUIRED, MIN_MONTHLY_AMOUNT, p_user_id FROM CRM_LEG_WAREHOUSE WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_LEG_EQUIPMENT (QUOTE_LEG_ID, QUOTE_VERSION_ID, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, EQUIPMENT_TYPE_ID, QUANTITY, OWNERSHIP, IS_OVERWEIGHT, IS_OOG, REMARKS, p_user_id FROM CRM_LEG_EQUIPMENT WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      INSERT INTO CRM_QUOTE_CHARGE (QUOTE_LEG_ID, QUOTE_VERSION_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, CREATED_BY_ID)
      SELECT v_new_leg_id, p_new_version_id, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, BASIS, RATE_PERIOD, EQUIPMENT_TYPE_ID, QUANTITY, BUY_RATE, BUY_CURRENCY_ID, BUY_MIN_AMOUNT, VENDOR_ID, BUY_SOURCE, BUY_SOURCE_REF, SELL_RATE, SELL_CURRENCY_ID, SELL_MIN_AMOUNT, SELL_SOURCE, SELL_SOURCE_REF, TAX_CODE_ID, CHARGE_CATEGORY, BILLING_BEHAVIOUR, IS_PASS_THROUGH, PRICE_DISPLAY, BUNDLE_GROUP, CHARGE_STATUS, FREIGHT_TERMS, BUY_AMOUNT, SELL_AMOUNT, BUY_AMOUNT_BASE, SELL_AMOUNT_BASE, TAX_AMOUNT, MARGIN_BASE, p_user_id FROM CRM_QUOTE_CHARGE WHERE QUOTE_LEG_ID = l.QUOTE_LEG_ID;
      END LOOP;
    END LOOP;

    -- re-point attached services (e.g. clearance leg -> ocean leg) at the copied legs
    v_key := v_parent_of.FIRST;
    WHILE v_key IS NOT NULL LOOP
      IF v_leg_map.EXISTS(TO_CHAR(v_parent_of(v_key))) THEN
        UPDATE CRM_QUOTE_LEG SET PARENT_LEG_ID = v_leg_map(TO_CHAR(v_parent_of(v_key)))
         WHERE QUOTE_LEG_ID = TO_NUMBER(v_key);
      END IF;
      v_key := v_parent_of.NEXT(v_key);
    END LOOP;
  END CLONE_VERSION;

  PROCEDURE ASSERT_VERSION_EDITABLE(p_quote_version_id IN NUMBER) IS
    v_status CRM_QUOTE_VERSION.VERSION_STATUS%TYPE;
    v_frozen CRM_QUOTE_VERSION.IS_FROZEN%TYPE;
  BEGIN
    SELECT VERSION_STATUS, IS_FROZEN INTO v_status, v_frozen
      FROM CRM_QUOTE_VERSION WHERE QUOTE_VERSION_ID = p_quote_version_id;
    IF v_frozen = 1 OR v_status <> 'DRAFT' THEN
      RAISE_APPLICATION_ERROR(CRM_UTIL_PKG.c_frozen,
        'Quote version ' || p_quote_version_id || ' is ' || v_status || ' and cannot be changed. Create a new revision.');
    END IF;
  EXCEPTION
    WHEN NO_DATA_FOUND THEN
      RAISE_APPLICATION_ERROR(CRM_UTIL_PKG.c_not_found, 'Quote version ' || p_quote_version_id || ' was not found.');
  END ASSERT_VERSION_EDITABLE;

  PROCEDURE SEARCH_QUOTES(
    p_legal_entity_id IN NUMBER,
    p_customer_id     IN NUMBER,
    p_header_status   IN VARCHAR2,
    p_owner_user_id   IN NUMBER,
    p_text            IN VARCHAR2,
    p_from_date       IN DATE,
    p_to_date         IN DATE,
    p_quotation_type_id IN NUMBER,
    p_cur             OUT SYS_REFCURSOR) IS
    v_text VARCHAR2(210) := CASE WHEN p_text IS NOT NULL THEN '%' || UPPER(p_text) || '%' END;
  BEGIN
    OPEN p_cur FOR
      SELECT h.QUOTE_HEADER_ID, h.QUOTE_NO, h.LEGAL_ENTITY_ID, h.CUSTOMER_ID, p.PARTY_NAME AS CUSTOMER_NAME,
             h.QUOTE_TYPE, h.QUOTATION_TYPE_ID, t.TYPE_NAME AS QUOTATION_TYPE_NAME, h.DIRECTION, h.SERVICE_SCOPE, h.CUSTOMER_REF, h.HEADER_STATUS, h.OWNER_USER_ID,
             u.FULL_NAME AS OWNER_NAME, h.CREATED_AT, h.CURRENT_VERSION_ID, h.APPROVED_VERSION_ID,
             v.VERSION_NO, v.VERSION_STATUS, v.APPROVAL_STATUS, v.VALID_TO, c.CURRENCY_CODE AS QUOTE_CURRENCY_CODE,
             v.TOTAL_SELL_QUOTE_CCY, v.MARGIN_PCT
        FROM CRM_QUOTE_HEADER h
        JOIN CRM_PARTY p ON p.PARTY_ID = h.CUSTOMER_ID
        JOIN CRM_QUOTATION_TYPE t ON t.QUOTATION_TYPE_ID = h.QUOTATION_TYPE_ID
        LEFT JOIN CRM_APP_USER u ON u.APP_USER_ID = h.OWNER_USER_ID
        LEFT JOIN CRM_QUOTE_VERSION v ON v.QUOTE_VERSION_ID = h.CURRENT_VERSION_ID
        LEFT JOIN CRM_CURRENCY c ON c.CURRENCY_ID = v.QUOTE_CURRENCY_ID
       WHERE (p_legal_entity_id IS NULL OR h.LEGAL_ENTITY_ID = p_legal_entity_id)
         AND (p_customer_id IS NULL OR h.CUSTOMER_ID = p_customer_id)
         AND (p_header_status IS NULL OR h.HEADER_STATUS = p_header_status)
         AND (p_quotation_type_id IS NULL OR h.QUOTATION_TYPE_ID = p_quotation_type_id)
         AND (p_owner_user_id IS NULL OR h.OWNER_USER_ID = p_owner_user_id)
         AND (v_text IS NULL OR UPPER(h.QUOTE_NO) LIKE v_text OR UPPER(p.PARTY_NAME) LIKE v_text
              OR UPPER(h.CUSTOMER_REF) LIKE v_text)
         AND (p_from_date IS NULL OR h.CREATED_AT >= p_from_date)
         AND (p_to_date IS NULL OR h.CREATED_AT < p_to_date + 1)
       ORDER BY h.QUOTE_HEADER_ID DESC
       FETCH FIRST 500 ROWS ONLY;
  END SEARCH_QUOTES;

  PROCEDURE SET_VERSION_STATUS(
    p_quote_version_id IN NUMBER,
    p_version_status   IN VARCHAR2,
    p_approval_status  IN VARCHAR2,
    p_sent_to          IN VARCHAR2,
    p_remarks          IN VARCHAR2,
    p_user_id          IN NUMBER) IS
    v_old    CRM_QUOTE_VERSION.VERSION_STATUS%TYPE;
    v_frozen CRM_QUOTE_VERSION.IS_FROZEN%TYPE;
    v_header CRM_QUOTE_VERSION.QUOTE_HEADER_ID%TYPE;
  BEGIN
    SELECT VERSION_STATUS, IS_FROZEN, QUOTE_HEADER_ID INTO v_old, v_frozen, v_header
      FROM CRM_QUOTE_VERSION WHERE QUOTE_VERSION_ID = p_quote_version_id FOR UPDATE;

    IF v_frozen = 1 AND p_version_status IN ('DRAFT', 'PENDING_APPROVAL', 'RELEASED') THEN
      RAISE_APPLICATION_ERROR(CRM_UTIL_PKG.c_frozen,
        'Version ' || p_quote_version_id || ' was sent to the customer and cannot go back to ' || p_version_status || '.');
    END IF;

    UPDATE CRM_QUOTE_VERSION
       SET VERSION_STATUS       = p_version_status,
           APPROVAL_STATUS      = NVL(p_approval_status, APPROVAL_STATUS),
           IS_FROZEN            = CASE WHEN p_version_status = 'SENT' THEN 1 ELSE IS_FROZEN END,
           SUBMITTED_AT         = CASE WHEN p_version_status = 'PENDING_APPROVAL' THEN SYSTIMESTAMP ELSE SUBMITTED_AT END,
           RELEASED_AT          = CASE WHEN p_version_status = 'RELEASED' THEN SYSTIMESTAMP ELSE RELEASED_AT END,
           SENT_AT              = CASE WHEN p_version_status = 'SENT' THEN SYSTIMESTAMP ELSE SENT_AT END,
           SENT_TO              = CASE WHEN p_version_status = 'SENT' THEN p_sent_to ELSE SENT_TO END,
           CUSTOMER_RESPONSE_AT = CASE WHEN p_version_status IN ('COUNTERED', 'ACCEPTED', 'DECLINED')
                                       THEN SYSTIMESTAMP ELSE CUSTOMER_RESPONSE_AT END,
           UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE QUOTE_VERSION_ID = p_quote_version_id;

    INSERT INTO CRM_QUOTE_STATUS_HISTORY
      (QUOTE_HEADER_ID, QUOTE_VERSION_ID, STATUS_LEVEL, FROM_STATUS, TO_STATUS, CHANGED_AT, REMARKS, CREATED_BY_ID)
    VALUES (v_header, p_quote_version_id, 'VERSION', v_old, p_version_status, SYSTIMESTAMP, p_remarks, p_user_id);
  EXCEPTION
    WHEN NO_DATA_FOUND THEN
      RAISE_APPLICATION_ERROR(CRM_UTIL_PKG.c_not_found, 'Quote version ' || p_quote_version_id || ' was not found.');
  END SET_VERSION_STATUS;

  PROCEDURE SET_HEADER_STATUS(
    p_quote_header_id     IN NUMBER,
    p_header_status       IN VARCHAR2,
    p_current_version_id  IN NUMBER,
    p_approved_version_id IN NUMBER,
    p_lost_reason         IN VARCHAR2,
    p_lost_remarks        IN VARCHAR2,
    p_competitor_name     IN VARCHAR2,
    p_handover_job_ref    IN VARCHAR2,
    p_remarks             IN VARCHAR2,
    p_user_id             IN NUMBER) IS
    v_old CRM_QUOTE_HEADER.HEADER_STATUS%TYPE;
  BEGIN
    SELECT HEADER_STATUS INTO v_old FROM CRM_QUOTE_HEADER WHERE QUOTE_HEADER_ID = p_quote_header_id FOR UPDATE;

    UPDATE CRM_QUOTE_HEADER
       SET HEADER_STATUS       = NVL(p_header_status, HEADER_STATUS),
           CURRENT_VERSION_ID  = NVL(p_current_version_id, CURRENT_VERSION_ID),
           APPROVED_VERSION_ID = NVL(p_approved_version_id, APPROVED_VERSION_ID),
           LOST_REASON         = NVL(p_lost_reason, LOST_REASON),
           LOST_REMARKS        = NVL(p_lost_remarks, LOST_REMARKS),
           COMPETITOR_NAME     = NVL(p_competitor_name, COMPETITOR_NAME),
           HANDOVER_JOB_REF    = NVL(p_handover_job_ref, HANDOVER_JOB_REF),
           HANDED_OVER_AT      = CASE WHEN p_header_status = 'HANDED_OVER' THEN SYSTIMESTAMP ELSE HANDED_OVER_AT END,
           UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE QUOTE_HEADER_ID = p_quote_header_id;

    IF p_header_status IS NOT NULL AND p_header_status <> v_old THEN
      INSERT INTO CRM_QUOTE_STATUS_HISTORY
        (QUOTE_HEADER_ID, QUOTE_VERSION_ID, STATUS_LEVEL, FROM_STATUS, TO_STATUS, CHANGED_AT, REMARKS, CREATED_BY_ID)
      VALUES (p_quote_header_id, p_current_version_id, 'HEADER', v_old, p_header_status, SYSTIMESTAMP, p_remarks, p_user_id);
    END IF;
  EXCEPTION
    WHEN NO_DATA_FOUND THEN
      RAISE_APPLICATION_ERROR(CRM_UTIL_PKG.c_not_found, 'Quote ' || p_quote_header_id || ' was not found.');
  END SET_HEADER_STATUS;

  PROCEDURE UPDATE_VERSION_TOTALS(
    p_quote_version_id        IN NUMBER,
    p_total_buy_base          IN NUMBER,
    p_total_sell_base         IN NUMBER,
    p_total_pass_through_base IN NUMBER,
    p_margin_base             IN NUMBER,
    p_margin_pct              IN NUMBER,
    p_total_sell_quote_ccy    IN NUMBER,
    p_total_tax_quote_ccy     IN NUMBER,
    p_monthly_sell_quote_ccy  IN NUMBER,
    p_one_off_sell_quote_ccy  IN NUMBER,
    p_selected_option_id      IN NUMBER,
    p_user_id                 IN NUMBER) IS
  BEGIN
    ASSERT_VERSION_EDITABLE(p_quote_version_id);
    UPDATE CRM_QUOTE_VERSION
       SET TOTAL_BUY_BASE = p_total_buy_base, TOTAL_SELL_BASE = p_total_sell_base,
           TOTAL_PASS_THROUGH_BASE = p_total_pass_through_base, MARGIN_BASE = p_margin_base,
           MARGIN_PCT = p_margin_pct, TOTAL_SELL_QUOTE_CCY = p_total_sell_quote_ccy,
           TOTAL_TAX_QUOTE_CCY = p_total_tax_quote_ccy, MONTHLY_SELL_QUOTE_CCY = p_monthly_sell_quote_ccy,
           ONE_OFF_SELL_QUOTE_CCY = p_one_off_sell_quote_ccy, SELECTED_OPTION_ID = p_selected_option_id,
           UPDATED_BY_ID = p_user_id, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE QUOTE_VERSION_ID = p_quote_version_id;
  END UPDATE_VERSION_TOTALS;

  PROCEDURE LIST_PENDING_APPROVALS(p_user_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR
      SELECT a.QUOTE_APPROVAL_ID, a.QUOTE_VERSION_ID, a.STEP_NO, a.REQUIRED_ROLE_ID, rr.ROLE_CODE AS REQUIRED_ROLE_CODE,
             a.ASSIGNED_TO_ID, a.TRIGGER_REASON, a.ROW_VERSION, a.CREATED_AT,
             h.QUOTE_HEADER_ID, h.QUOTE_NO, p.PARTY_NAME AS CUSTOMER_NAME, v.VERSION_NO, v.MARGIN_PCT,
             v.TOTAL_SELL_BASE, v.MARGIN_BASE, cu.FULL_NAME AS REQUESTED_BY_NAME
        FROM CRM_QUOTE_APPROVAL a
        JOIN CRM_QUOTE_VERSION v ON v.QUOTE_VERSION_ID = a.QUOTE_VERSION_ID
        JOIN CRM_QUOTE_HEADER h ON h.QUOTE_HEADER_ID = v.QUOTE_HEADER_ID
        JOIN CRM_PARTY p ON p.PARTY_ID = h.CUSTOMER_ID
        LEFT JOIN CRM_ROLE rr ON rr.ROLE_ID = a.REQUIRED_ROLE_ID
        LEFT JOIN CRM_APP_USER cu ON cu.APP_USER_ID = v.CREATED_BY_ID
       WHERE a.DECISION = 'PENDING'
         AND v.VERSION_STATUS = 'PENDING_APPROVAL'
         AND NOT EXISTS (SELECT 1 FROM CRM_QUOTE_APPROVAL e
                          WHERE e.QUOTE_VERSION_ID = a.QUOTE_VERSION_ID AND e.DECISION = 'PENDING' AND e.STEP_NO < a.STEP_NO)
         AND (a.ASSIGNED_TO_ID = p_user_id
              OR (a.ASSIGNED_TO_ID IS NULL AND EXISTS (
                    SELECT 1 FROM CRM_USER_ROLE ur JOIN CRM_ROLE r ON r.ROLE_ID = ur.ROLE_ID
                     WHERE ur.APP_USER_ID = p_user_id AND ur.LEGAL_ENTITY_ID = h.LEGAL_ENTITY_ID
                       AND r.CAN_APPROVE = 1 AND r.RANK_NO >= rr.RANK_NO
                       AND ur.VALID_FROM <= SYSDATE AND (ur.VALID_TO IS NULL OR ur.VALID_TO >= TRUNC(SYSDATE)))))
       ORDER BY a.CREATED_AT;
  END LIST_PENDING_APPROVALS;

  PROCEDURE LIST_VERSIONS_TO_EXPIRE(p_as_of IN DATE, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR
      SELECT v.QUOTE_VERSION_ID, v.QUOTE_HEADER_ID, v.VERSION_NO, v.VERSION_STATUS, v.VALID_TO
        FROM CRM_QUOTE_VERSION v
       WHERE v.VERSION_STATUS IN ('SENT', 'COUNTERED') AND v.VALID_TO < TRUNC(NVL(p_as_of, SYSDATE));
  END LIST_VERSIONS_TO_EXPIRE;

END CRM_QUOTE_PKG;
/

PROMPT === Verify: quotation types with their quotes, then invalid objects (expect none)
SET LINESIZE 120
COLUMN TYPE_NAME FORMAT A30
SELECT t.TYPE_NAME, (SELECT COUNT(*) FROM CRM_QUOTE_HEADER h WHERE h.QUOTATION_TYPE_ID = t.QUOTATION_TYPE_ID) AS QUOTES,
       (SELECT COUNT(*) FROM CRM_QUOTE_TEMPLATE m WHERE m.QUOTATION_TYPE_ID = t.QUOTATION_TYPE_ID) AS TEMPLATES
  FROM CRM_QUOTATION_TYPE t ORDER BY t.SORT_NO;
SELECT object_name, object_type, status FROM user_objects
 WHERE status <> 'VALID' AND object_name LIKE 'CRM\_%' ESCAPE '\';
PROMPT === Upgrade finished
WHENEVER SQLERROR CONTINUE

PROMPT quotation templates (starter set, no prices; edit or archive them on the Templates screen)
DECLARE
  v_cnt NUMBER;
  v_tpl NUMBER;
  v_leg NUMBER;
  v_seq NUMBER;

  PROCEDURE template(p_name VARCHAR2, p_description VARCHAR2, p_direction VARCHAR2, p_services VARCHAR2,
                     p_type VARCHAR2 DEFAULT 'FREIGHT') IS
  BEGIN
    INSERT INTO CRM_QUOTE_TEMPLATE (TEMPLATE_NAME, DESCRIPTION, TEMPLATE_SCOPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, CREATED_BY_ID)
    VALUES (p_name, p_description, 'STANDARD', (SELECT QUOTATION_TYPE_ID FROM CRM_QUOTATION_TYPE WHERE TYPE_CODE = p_type), p_direction, p_services, 0) RETURNING QUOTE_TEMPLATE_ID INTO v_tpl;
    v_seq := 0;
  END;

  PROCEDURE leg(p_service VARCHAR2, p_side VARCHAR2 DEFAULT NULL, p_serves NUMBER DEFAULT NULL, p_detail VARCHAR2 DEFAULT NULL) IS
  BEGIN
    v_seq := v_seq + 1;
    INSERT INTO CRM_TEMPLATE_LEG (QUOTE_TEMPLATE_ID, SEQ_NO, SERVICE_TYPE_ID, SERVES_SEQ_NO, RESPONSIBILITY_SIDE, DETAIL_JSON, CREATED_BY_ID)
    VALUES (v_tpl, v_seq, (SELECT SERVICE_TYPE_ID FROM CRM_SERVICE_TYPE WHERE SERVICE_CODE = p_service), p_serves, p_side, p_detail, 0)
    RETURNING TEMPLATE_LEG_ID INTO v_leg;
  END;

  -- no unit = the usual unit of the charge code or service
  PROCEDURE charge(p_code VARCHAR2, p_side VARCHAR2 DEFAULT NULL, p_description VARCHAR2 DEFAULT NULL, p_status VARCHAR2 DEFAULT 'INCLUDED') IS
  BEGIN
    INSERT INTO CRM_TEMPLATE_CHARGE (TEMPLATE_LEG_ID, QUOTE_TEMPLATE_ID, SEQ_NO, CHARGE_CODE_ID, CHARGE_SIDE, DESCRIPTION, CHARGE_STATUS, CREATED_BY_ID)
    VALUES (v_leg, v_tpl, (SELECT COUNT(*) + 1 FROM CRM_TEMPLATE_CHARGE WHERE TEMPLATE_LEG_ID = v_leg),
            (SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_code), p_side, p_description, p_status, 0);
  END;

  PROCEDURE import_clearance(p_serves NUMBER, p_mode VARCHAR2) IS
  BEGIN
    leg('CUSTOMS', 'DESTINATION', p_serves, '{"declarationType":"IMPORT","clearingMode":"' || p_mode || '","importerOfRecord":"CUSTOMER_CODE"}');
    charge('CLR');
    charge('GOV', NULL, 'Bill of entry');
    charge('INSP', NULL, NULL, 'AT_ACTUALS');
    charge('DUTY', NULL, NULL, 'AT_ACTUALS');
    charge('IMP-VAT', NULL, NULL, 'AT_ACTUALS');
  END;
BEGIN
  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_TEMPLATE;
  IF v_cnt > 0 THEN
    DBMS_OUTPUT.PUT_LINE('skip: there are templates already');
    RETURN;
  END IF;

  template('Sea import FCL, cleared and delivered', 'Port to door: ocean freight, import clearance and trucking.', 'IMPORT', 'OCEAN_FCL+CUSTOMS+ROAD_FTL');
  leg('OCEAN_FCL', 'MAIN');
  charge('FRT'); charge('THC', 'DESTINATION'); charge('DO');
  import_clearance(1, 'SEA');
  charge('PORT');
  leg('ROAD_FTL', 'DESTINATION');
  charge('FRT', NULL, 'Delivery to door');

  template('Sea import LCL, cleared and delivered', 'Port to door for part loads.', 'IMPORT', 'OCEAN_LCL+CUSTOMS+ROAD_LTL');
  leg('OCEAN_LCL', 'MAIN');
  charge('FRT'); charge('THC', 'DESTINATION'); charge('DO');
  import_clearance(1, 'SEA');
  leg('ROAD_LTL', 'DESTINATION');
  charge('FRT', NULL, 'Delivery to door');

  template('Air import, cleared and delivered', 'Airport to door: air freight, import clearance and delivery.', 'IMPORT', 'AIR+CUSTOMS+ROAD_LTL');
  leg('AIR', 'MAIN');
  charge('FRT'); charge('FUEL'); charge('SEC'); charge('THC', 'DESTINATION'); charge('DO');
  import_clearance(1, 'AIR');
  leg('ROAD_LTL', 'DESTINATION');
  charge('FRT', NULL, 'Delivery to door');

  template('Air export with clearance', 'Export clearance and air freight to the destination airport.', 'EXPORT', 'CUSTOMS+AIR');
  leg('CUSTOMS', 'ORIGIN', 2, '{"declarationType":"EXPORT","clearingMode":"AIR","importerOfRecord":"CUSTOMER_CODE"}');
  charge('CLR'); charge('GOV', NULL, 'Export declaration');
  leg('AIR', 'MAIN');
  charge('FRT'); charge('FUEL'); charge('SEC'); charge('THC', 'ORIGIN'); charge('DOC', NULL, 'Air waybill');

  template('Import customs clearance only', 'Standalone clearance under the customer''s importer code.', 'IMPORT', 'CUSTOMS');
  import_clearance(NULL, 'SEA');

  template('Local transport', 'Trucking within the country.', 'DOMESTIC', 'ROAD_FTL', 'LOCAL_TRANSPORT');
  leg('ROAD_FTL');
  charge('FRT', NULL, 'Transport');
END;
/


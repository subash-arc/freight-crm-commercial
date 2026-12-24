PROMPT managed logistics: departments for its services, and one quotation template (no prices; edit or archive it on the Templates screen)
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
  SELECT QUOTATION_TYPE_ID INTO v_type FROM CRM_QUOTATION_TYPE WHERE TYPE_CODE = 'MANAGED_4PL';

  -- the usual department of a courier is Airfreight, which does not fit deliveries within the country
  SELECT COUNT(*) INTO v_cnt FROM CRM_DEPARTMENT_SERVICE WHERE QUOTATION_TYPE_ID = v_type;
  IF v_cnt = 0 THEN
    INSERT INTO CRM_DEPARTMENT_SERVICE (DEPARTMENT_ID, SERVICE_TYPE_ID, QUOTATION_TYPE_ID, CREATED_BY_ID)
    SELECT d.DEPARTMENT_ID, s.SERVICE_TYPE_ID, v_type, 0
      FROM CRM_DEPARTMENT d JOIN CRM_SERVICE_TYPE s ON (d.DEPARTMENT_CODE = 'WAREHOUSE' AND s.SERVICE_CODE = 'GENERAL')
                                                    OR (d.DEPARTMENT_CODE = 'ECOMMERCE' AND s.SERVICE_CODE = 'COURIER');
  END IF;

  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_TEMPLATE WHERE QUOTATION_TYPE_ID = v_type AND TEMPLATE_SCOPE = 'STANDARD';
  IF v_cnt > 0 THEN
    DBMS_OUTPUT.PUT_LINE('skip: there is a standard managed logistics template already');
    RETURN;
  END IF;

  INSERT INTO CRM_QUOTE_TEMPLATE (TEMPLATE_NAME, DESCRIPTION, TEMPLATE_SCOPE, QUOTATION_TYPE_ID, DIRECTION, SERVICE_SCOPE, TERM_MONTHS, PRICE_MODEL, CREATED_BY_ID)
  VALUES ('Managed logistics, 12 months', 'Management fee plus provider costs, open book. Keep the fee per month, the fee as a % of provider costs, or both.',
          'STANDARD', v_type, 'DOMESTIC', 'GENERAL+WAREHOUSE+ROAD_FTL', 12, 'OPEN_BOOK', 0)
  RETURNING QUOTE_TEMPLATE_ID INTO v_tpl;
  service(1, 'GENERAL', NULL);
  charge('ADMIN', 'Management fee per month', 'LUMPSUM', 'MONTH');
  charge('ADMIN', 'Management fee on provider costs', 'PCT_OF_FREIGHT', NULL);
  charge('ADMIN', 'Setup', 'LUMPSUM', 'ONCE');
  service(2, 'WAREHOUSE', NULL);
  charge('STOR', 'Storage', 'PER_PALLET', 'MONTH');
  charge('HDL', 'Receiving, picking and packing', 'PER_PALLET', NULL);
  service(3, 'ROAD_FTL', NULL);
  charge('FRT', 'Delivery', 'PER_TRUCK', NULL);
END;
/

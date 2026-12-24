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

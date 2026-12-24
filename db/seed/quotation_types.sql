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
  -- p_provider = 1 marks what other companies charge us for: passed on at cost on an open-book quote
  PROCEDURE charge(p_code VARCHAR2, p_name VARCHAR2, p_basis VARCHAR2, p_sort NUMBER, p_provider NUMBER DEFAULT 0) IS
  BEGIN
    INSERT INTO CRM_QUOTATION_TYPE_CHARGE (QUOTATION_TYPE_ID, CHARGE_CODE_ID, DISPLAY_NAME, DEFAULT_BASIS, IS_PROVIDER_COST, SORT_NO, CREATED_BY_ID)
    VALUES (v_type, (SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = p_code), p_name, p_basis, p_provider, p_sort, 0);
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

  add_type('MANAGED_4PL', 'Managed logistics (4PL)', 'We run the customer''s logistics with other providers, for a management fee.', 0, 50);
  IF v_new THEN
    service('GENERAL', 'Management', 10);
    service('WAREHOUSE', 'Warehousing by provider', 20);
    service('ROAD_FTL', 'Transport by provider, full vehicle', 30);
    service('ROAD_LTL', 'Transport by provider, shared vehicle', 40);
    service('COURIER', 'Home delivery by provider', 50);
    charge('ADMIN', 'Management fee', 'LUMPSUM', 10);
    charge('STOR', 'Provider storage', 'PER_PALLET', 20, 1);
    charge('HDL', 'Provider handling', 'PER_PALLET', 30, 1);
    charge('FRT', 'Provider transport', NULL, 40, 1);
    term('VAL-4PL', 'VALIDITY', 'Rates are valid until the date shown. Provider rates can change until the providers are contracted.');
    term('CON-4PL', 'CONDITION', 'Monthly amounts are estimates based on the quantities shown. Invoices follow the actual quantities and the price model agreed in this quotation.');
    term('EXC-4PL', 'EXCLUSION', 'Services and providers outside the agreed scope of management, and insurance of the goods, are excluded unless shown.');
  END IF;
END;
/

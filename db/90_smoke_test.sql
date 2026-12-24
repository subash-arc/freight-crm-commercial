-- Smoke test for the quote packages. Runs inside a transaction and rolls back; safe on a dev schema with seed data.
SET SERVEROUTPUT ON
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
DECLARE
  v_user   NUMBER; v_ent NUMBER; v_cust NUMBER; v_aed NUMBER; v_usd NUMBER;
  v_hdr    NUMBER; v_hrv NUMBER; v_no VARCHAR2(30);
  v_ver    NUMBER; v_vrv NUMBER;
  v_opt    NUMBER; v_orv NUMBER;
  v_leg1   NUMBER; v_l1rv NUMBER; v_leg2 NUMBER; v_l2rv NUMBER;
  v_det    NUMBER; v_drv NUMBER;
  v_chg    NUMBER; v_crv NUMBER;
  v_v2     NUMBER; v_cnt NUMBER;
  FUNCTION id_of(p_sql VARCHAR2) RETURN NUMBER IS v NUMBER; BEGIN EXECUTE IMMEDIATE p_sql INTO v; RETURN v; END;
BEGIN
  v_user := id_of(q'[SELECT APP_USER_ID FROM CRM_APP_USER WHERE LOGIN_NAME = 'clerk.dxb']');
  v_ent  := id_of(q'[SELECT LEGAL_ENTITY_ID FROM CRM_LEGAL_ENTITY WHERE ENTITY_CODE = 'UAE']');
  v_cust := id_of(q'[SELECT PARTY_ID FROM CRM_PARTY WHERE PARTY_CODE = 'C-0001']');
  v_aed  := id_of(q'[SELECT CURRENCY_ID FROM CRM_CURRENCY WHERE CURRENCY_CODE = 'AED']');
  v_usd  := id_of(q'[SELECT CURRENCY_ID FROM CRM_CURRENCY WHERE CURRENCY_CODE = 'USD']');

  CRM_MASTER_PKG.NEXT_DOC_NO(v_ent, 'QUOTE', v_user, v_no);
  DBMS_OUTPUT.PUT_LINE('quote no ' || v_no);

  CRM_QUOTE_PKG.SAVE_QUOTE_HEADER(v_hdr, v_hrv, v_no, v_ent, NULL, NULL, v_cust, NULL, v_user, v_user,
    'SPOT', id_of(q'[SELECT QUOTATION_TYPE_ID FROM CRM_QUOTATION_TYPE WHERE TYPE_CODE = 'FREIGHT']'), 'IMPORT', 'OCEAN_FCL+CUSTOMS', 'PO-1', 'EMAIL', SYSTIMESTAMP, v_user);
  CRM_QUOTE_PKG.SAVE_QUOTE_VERSION(v_ver, v_vrv, v_hdr, 1, NULL, NULL, NULL, NULL, v_aed, TRUNC(SYSDATE), TRUNC(SYSDATE) + 14,
    NULL, NULL, 30, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, v_user);
  CRM_QUOTE_PKG.SAVE_QUOTE_OPTION(v_opt, v_orv, v_ver, 'A', 'Via Jebel Ali', 22, NULL, 1, 1, NULL, NULL, NULL, NULL, v_user);

  CRM_QUOTE_PKG.SAVE_QUOTE_LEG(v_leg1, v_l1rv, v_ver, v_opt, 1,
    id_of(q'[SELECT SERVICE_TYPE_ID FROM CRM_SERVICE_TYPE WHERE SERVICE_CODE = 'OCEAN_FCL']'), NULL,
    id_of(q'[SELECT LOCATION_ID FROM CRM_LOCATION WHERE LOCATION_CODE = 'CNSHA']'),
    id_of(q'[SELECT LOCATION_ID FROM CRM_LOCATION WHERE LOCATION_CODE = 'AEJEA']'),
    NULL, NULL, 'MAIN', NULL, NULL, 22, NULL, 2, 'CONTAINER', 1, 'HBL', 'MBL', 'DIRECT', NULL, NULL, NULL, NULL, v_user);
  CRM_QUOTE_PKG.SAVE_QUOTE_LEG(v_leg2, v_l2rv, v_ver, v_opt, 2,
    id_of(q'[SELECT SERVICE_TYPE_ID FROM CRM_SERVICE_TYPE WHERE SERVICE_CODE = 'CUSTOMS']'), v_leg1,
    NULL, NULL, NULL, NULL, 'DESTINATION', NULL, NULL, 2, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, v_user);
  CRM_QUOTE_PKG.SAVE_LEG_CUSTOMS(v_det, v_drv, v_leg2, v_ver, 'IMPORT', 'Dubai Customs', NULL, 'SEA', 3, 0, 0, NULL,
    NULL, 'IMP-12345', NULL, 'CONSIGNEE', 'CUSTOMER_ACCOUNT', 'CIF', v_user);

  CRM_QUOTE_PKG.SAVE_QUOTE_CHARGE(v_chg, v_crv, v_leg1, v_ver, 1,
    id_of(q'[SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = 'FRT']'), NULL, NULL, 'PER_CONTAINER', NULL,
    id_of(q'[SELECT EQUIPMENT_TYPE_ID FROM CRM_EQUIPMENT_TYPE WHERE EQUIPMENT_CODE = '40HC']'), 2,
    1400, v_usd, NULL, NULL, 'MANUAL', NULL, 1650, v_usd, NULL, 'MANUAL', NULL, NULL, 'FREIGHT', 'MARGIN', 0,
    'ITEMISED', NULL, 'INCLUDED', 'PREPAID', NULL, NULL, NULL, NULL, NULL, NULL, v_user);

  -- update with the right row version works, with a stale one fails
  CRM_QUOTE_PKG.SAVE_QUOTE_OPTION(v_opt, v_orv, v_ver, 'A', 'Via Jebel Ali (MSC)', 22, NULL, 1, 1, NULL, NULL, NULL, NULL, v_user);
  BEGIN
    v_orv := 1;
    CRM_QUOTE_PKG.SAVE_QUOTE_OPTION(v_opt, v_orv, v_ver, 'A', 'stale', 22, NULL, 1, 1, NULL, NULL, NULL, NULL, v_user);
    RAISE_APPLICATION_ERROR(-20999, 'stale update was accepted');
  EXCEPTION WHEN OTHERS THEN
    IF SQLCODE <> -20002 THEN RAISE; END IF;
    DBMS_OUTPUT.PUT_LINE('ok: stale update refused');
  END;

  -- send v1: it freezes
  CRM_QUOTE_PKG.SET_VERSION_STATUS(v_ver, 'PENDING_APPROVAL', 'PENDING', NULL, NULL, v_user);
  CRM_QUOTE_PKG.SET_VERSION_STATUS(v_ver, 'RELEASED', 'APPROVED', NULL, NULL, v_user);
  CRM_QUOTE_PKG.SET_VERSION_STATUS(v_ver, 'SENT', NULL, 'customer@example.com', NULL, v_user);
  CRM_QUOTE_PKG.SET_HEADER_STATUS(v_hdr, 'QUOTED', v_ver, NULL, NULL, NULL, NULL, NULL, NULL, NULL, v_user);
  BEGIN
    v_chg := NULL;
    CRM_QUOTE_PKG.SAVE_QUOTE_CHARGE(v_chg, v_crv, v_leg1, v_ver, 2,
      id_of(q'[SELECT CHARGE_CODE_ID FROM CRM_CHARGE_CODE WHERE CHARGE_CODE = 'THC']'), 'ORIGIN', NULL, 'PER_CONTAINER', NULL, NULL, 2,
      180, v_usd, NULL, NULL, 'MANUAL', NULL, 180, v_usd, NULL, 'MANUAL', NULL, NULL, 'SURCHARGE', 'MARGIN', 0,
      'ITEMISED', NULL, 'INCLUDED', NULL, NULL, NULL, NULL, NULL, NULL, NULL, v_user);
    RAISE_APPLICATION_ERROR(-20999, 'charge added to a sent version');
  EXCEPTION WHEN OTHERS THEN
    IF SQLCODE <> -20004 THEN RAISE; END IF;
    DBMS_OUTPUT.PUT_LINE('ok: sent version is frozen');
  END;

  -- revise: v2 is a full copy with the clearance leg re-pointed at the copied ocean leg
  CRM_QUOTE_PKG.CLONE_VERSION(v_ver, 2, 'Customer asked for a better ocean rate', v_user, v_v2);
  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_LEG c JOIN CRM_QUOTE_LEG p ON p.QUOTE_LEG_ID = c.PARENT_LEG_ID
   WHERE c.QUOTE_VERSION_ID = v_v2 AND p.QUOTE_VERSION_ID = v_v2;
  IF v_cnt <> 1 THEN RAISE_APPLICATION_ERROR(-20999, 'parent leg not remapped'); END IF;
  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_CHARGE WHERE QUOTE_VERSION_ID = v_v2 AND EQUIPMENT_TYPE_ID IS NOT NULL;
  IF v_cnt <> 1 THEN RAISE_APPLICATION_ERROR(-20999, 'charges not copied'); END IF;
  SELECT COUNT(*) INTO v_cnt FROM CRM_LEG_CUSTOMS WHERE QUOTE_VERSION_ID = v_v2;
  IF v_cnt <> 1 THEN RAISE_APPLICATION_ERROR(-20999, 'customs detail not copied'); END IF;
  DBMS_OUTPUT.PUT_LINE('ok: v2 cloned as ' || v_v2);

  BEGIN
    CRM_QUOTE_PKG.SET_VERSION_STATUS(v_ver, 'DRAFT', NULL, NULL, NULL, v_user);
    RAISE_APPLICATION_ERROR(-20999, 'sent version went back to draft');
  EXCEPTION WHEN OTHERS THEN
    IF SQLCODE <> -20004 THEN RAISE; END IF;
    DBMS_OUTPUT.PUT_LINE('ok: sent version cannot return to draft');
  END;

  SELECT COUNT(*) INTO v_cnt FROM CRM_QUOTE_STATUS_HISTORY WHERE QUOTE_HEADER_ID = v_hdr;
  DBMS_OUTPUT.PUT_LINE('status history rows: ' || v_cnt);
  ROLLBACK;
  DBMS_OUTPUT.PUT_LINE('SMOKE TEST PASSED');
END;
/
EXIT

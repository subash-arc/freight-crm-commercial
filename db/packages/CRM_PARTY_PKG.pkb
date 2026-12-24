CREATE OR REPLACE PACKAGE BODY CRM_PARTY_PKG AS

  PROCEDURE SAVE_PARTY(
    p_party_id IN OUT CRM_PARTY.PARTY_ID%TYPE,
    p_row_version IN OUT CRM_PARTY.ROW_VERSION%TYPE,
    p_party_code IN CRM_PARTY.PARTY_CODE%TYPE,
    p_party_name IN CRM_PARTY.PARTY_NAME%TYPE,
    p_party_type IN CRM_PARTY.PARTY_TYPE%TYPE,
    p_is_customer IN CRM_PARTY.IS_CUSTOMER%TYPE,
    p_is_vendor IN CRM_PARTY.IS_VENDOR%TYPE,
    p_is_agent IN CRM_PARTY.IS_AGENT%TYPE,
    p_is_carrier IN CRM_PARTY.IS_CARRIER%TYPE,
    p_customer_segment IN CRM_PARTY.CUSTOMER_SEGMENT%TYPE,
    p_country_id IN CRM_PARTY.COUNTRY_ID%TYPE,
    p_trade_licence_no IN CRM_PARTY.TRADE_LICENCE_NO%TYPE,
    p_vat_reg_no IN CRM_PARTY.VAT_REG_NO%TYPE,
    p_importer_code IN CRM_PARTY.IMPORTER_CODE%TYPE,
    p_importer_code_expiry IN CRM_PARTY.IMPORTER_CODE_EXPIRY%TYPE,
    p_broker_auth_ref IN CRM_PARTY.BROKER_AUTH_REF%TYPE,
    p_broker_auth_expiry IN CRM_PARTY.BROKER_AUTH_EXPIRY%TYPE,
    p_scac_code IN CRM_PARTY.SCAC_CODE%TYPE,
    p_iata_prefix IN CRM_PARTY.IATA_PREFIX%TYPE,
    p_credit_terms_days IN CRM_PARTY.CREDIT_TERMS_DAYS%TYPE,
    p_credit_limit IN CRM_PARTY.CREDIT_LIMIT%TYPE,
    p_credit_currency_id IN CRM_PARTY.CREDIT_CURRENCY_ID%TYPE,
    p_outstanding_amount IN CRM_PARTY.OUTSTANDING_AMOUNT%TYPE,
    p_default_currency_id IN CRM_PARTY.DEFAULT_CURRENCY_ID%TYPE,
    p_party_status IN CRM_PARTY.PARTY_STATUS%TYPE,
    p_address_text IN CRM_PARTY.ADDRESS_TEXT%TYPE,
    p_owner_user_id IN CRM_PARTY.OWNER_USER_ID%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_party_id IS NULL THEN
      INSERT INTO CRM_PARTY (PARTY_CODE, PARTY_NAME, PARTY_TYPE, IS_CUSTOMER, IS_VENDOR, IS_AGENT, IS_CARRIER, CUSTOMER_SEGMENT, COUNTRY_ID, TRADE_LICENCE_NO, VAT_REG_NO, IMPORTER_CODE, IMPORTER_CODE_EXPIRY, BROKER_AUTH_REF, BROKER_AUTH_EXPIRY, SCAC_CODE, IATA_PREFIX, CREDIT_TERMS_DAYS, CREDIT_LIMIT, CREDIT_CURRENCY_ID, OUTSTANDING_AMOUNT, DEFAULT_CURRENCY_ID, PARTY_STATUS, ADDRESS_TEXT, OWNER_USER_ID, CREATED_BY_ID)
      VALUES (p_party_code, p_party_name, NVL(p_party_type, 'COMPANY'), NVL(p_is_customer, 0), NVL(p_is_vendor, 0), NVL(p_is_agent, 0), NVL(p_is_carrier, 0), p_customer_segment, p_country_id, p_trade_licence_no, p_vat_reg_no, p_importer_code, p_importer_code_expiry, p_broker_auth_ref, p_broker_auth_expiry, p_scac_code, p_iata_prefix, p_credit_terms_days, p_credit_limit, p_credit_currency_id, p_outstanding_amount, p_default_currency_id, NVL(p_party_status, 'ACTIVE'), p_address_text, p_owner_user_id, p_user_id)
      RETURNING PARTY_ID INTO p_party_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_PARTY
           SET PARTY_CODE = p_party_code,
               PARTY_NAME = p_party_name,
               PARTY_TYPE = NVL(p_party_type, 'COMPANY'),
               IS_CUSTOMER = NVL(p_is_customer, 0),
               IS_VENDOR = NVL(p_is_vendor, 0),
               IS_AGENT = NVL(p_is_agent, 0),
               IS_CARRIER = NVL(p_is_carrier, 0),
               CUSTOMER_SEGMENT = p_customer_segment,
               COUNTRY_ID = p_country_id,
               TRADE_LICENCE_NO = p_trade_licence_no,
               VAT_REG_NO = p_vat_reg_no,
               IMPORTER_CODE = p_importer_code,
               IMPORTER_CODE_EXPIRY = p_importer_code_expiry,
               BROKER_AUTH_REF = p_broker_auth_ref,
               BROKER_AUTH_EXPIRY = p_broker_auth_expiry,
               SCAC_CODE = p_scac_code,
               IATA_PREFIX = p_iata_prefix,
               CREDIT_TERMS_DAYS = p_credit_terms_days,
               CREDIT_LIMIT = p_credit_limit,
               CREDIT_CURRENCY_ID = p_credit_currency_id,
               OUTSTANDING_AMOUNT = p_outstanding_amount,
               DEFAULT_CURRENCY_ID = p_default_currency_id,
               PARTY_STATUS = NVL(p_party_status, 'ACTIVE'),
               ADDRESS_TEXT = p_address_text,
               OWNER_USER_ID = p_owner_user_id,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = LOCALTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE PARTY_ID = p_party_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_PARTY', 'PARTY_ID', p_party_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_PARTY;

  PROCEDURE GET_PARTY(p_party_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT PARTY_ID, PARTY_CODE, PARTY_NAME, PARTY_TYPE, IS_CUSTOMER, IS_VENDOR, IS_AGENT, IS_CARRIER, CUSTOMER_SEGMENT, COUNTRY_ID, TRADE_LICENCE_NO, VAT_REG_NO, IMPORTER_CODE, IMPORTER_CODE_EXPIRY, BROKER_AUTH_REF, BROKER_AUTH_EXPIRY, SCAC_CODE, IATA_PREFIX, CREDIT_TERMS_DAYS, CREDIT_LIMIT, CREDIT_CURRENCY_ID, OUTSTANDING_AMOUNT, DEFAULT_CURRENCY_ID, PARTY_STATUS, ADDRESS_TEXT, OWNER_USER_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_PARTY WHERE PARTY_ID = p_party_id;
  END GET_PARTY;

  PROCEDURE LIST_PARTY(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT PARTY_ID, PARTY_CODE, PARTY_NAME, PARTY_TYPE, IS_CUSTOMER, IS_VENDOR, IS_AGENT, IS_CARRIER, CUSTOMER_SEGMENT, COUNTRY_ID, TRADE_LICENCE_NO, VAT_REG_NO, IMPORTER_CODE, IMPORTER_CODE_EXPIRY, BROKER_AUTH_REF, BROKER_AUTH_EXPIRY, SCAC_CODE, IATA_PREFIX, CREDIT_TERMS_DAYS, CREDIT_LIMIT, CREDIT_CURRENCY_ID, OUTSTANDING_AMOUNT, DEFAULT_CURRENCY_ID, PARTY_STATUS, ADDRESS_TEXT, OWNER_USER_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_PARTY ORDER BY PARTY_ID DESC FETCH FIRST 2000 ROWS ONLY;
  END LIST_PARTY;

  PROCEDURE SAVE_CONTACT(
    p_contact_id IN OUT CRM_CONTACT.CONTACT_ID%TYPE,
    p_row_version IN OUT CRM_CONTACT.ROW_VERSION%TYPE,
    p_party_id IN CRM_CONTACT.PARTY_ID%TYPE,
    p_contact_name IN CRM_CONTACT.CONTACT_NAME%TYPE,
    p_email IN CRM_CONTACT.EMAIL%TYPE,
    p_phone IN CRM_CONTACT.PHONE%TYPE,
    p_job_title IN CRM_CONTACT.JOB_TITLE%TYPE,
    p_is_primary IN CRM_CONTACT.IS_PRIMARY%TYPE,
    p_is_active IN CRM_CONTACT.IS_ACTIVE%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_contact_id IS NULL THEN
      INSERT INTO CRM_CONTACT (PARTY_ID, CONTACT_NAME, EMAIL, PHONE, JOB_TITLE, IS_PRIMARY, IS_ACTIVE, CREATED_BY_ID)
      VALUES (p_party_id, p_contact_name, p_email, p_phone, p_job_title, NVL(p_is_primary, 0), NVL(p_is_active, 1), p_user_id)
      RETURNING CONTACT_ID INTO p_contact_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_CONTACT
           SET PARTY_ID = p_party_id,
               CONTACT_NAME = p_contact_name,
               EMAIL = p_email,
               PHONE = p_phone,
               JOB_TITLE = p_job_title,
               IS_PRIMARY = NVL(p_is_primary, 0),
               IS_ACTIVE = NVL(p_is_active, 1),
               UPDATED_BY_ID = p_user_id, UPDATED_AT = LOCALTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE CONTACT_ID = p_contact_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_CONTACT', 'CONTACT_ID', p_contact_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_CONTACT;

  PROCEDURE GET_CONTACT(p_contact_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT CONTACT_ID, PARTY_ID, CONTACT_NAME, EMAIL, PHONE, JOB_TITLE, IS_PRIMARY, IS_ACTIVE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_CONTACT WHERE CONTACT_ID = p_contact_id;
  END GET_CONTACT;

  PROCEDURE LIST_CONTACT(p_party_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT CONTACT_ID, PARTY_ID, CONTACT_NAME, EMAIL, PHONE, JOB_TITLE, IS_PRIMARY, IS_ACTIVE, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_CONTACT
      WHERE PARTY_ID = p_party_id ORDER BY CONTACT_ID;
  END LIST_CONTACT;

  PROCEDURE DELETE_CONTACT(p_contact_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER) IS
  BEGIN
    DELETE FROM CRM_CONTACT WHERE CONTACT_ID = p_contact_id AND ROW_VERSION = p_row_version;
    IF SQL%ROWCOUNT = 0 THEN
      CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_CONTACT', 'CONTACT_ID', p_contact_id);
    END IF;
  END DELETE_CONTACT;

  PROCEDURE SAVE_LEAD(
    p_lead_id IN OUT CRM_LEAD.LEAD_ID%TYPE,
    p_row_version IN OUT CRM_LEAD.ROW_VERSION%TYPE,
    p_lead_source IN CRM_LEAD.LEAD_SOURCE%TYPE,
    p_company_name IN CRM_LEAD.COMPANY_NAME%TYPE,
    p_contact_name IN CRM_LEAD.CONTACT_NAME%TYPE,
    p_email IN CRM_LEAD.EMAIL%TYPE,
    p_phone IN CRM_LEAD.PHONE%TYPE,
    p_owner_user_id IN CRM_LEAD.OWNER_USER_ID%TYPE,
    p_lead_status IN CRM_LEAD.LEAD_STATUS%TYPE,
    p_converted_party_id IN CRM_LEAD.CONVERTED_PARTY_ID%TYPE,
    p_notes IN CRM_LEAD.NOTES%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_lead_id IS NULL THEN
      INSERT INTO CRM_LEAD (LEAD_SOURCE, COMPANY_NAME, CONTACT_NAME, EMAIL, PHONE, OWNER_USER_ID, LEAD_STATUS, CONVERTED_PARTY_ID, NOTES, CREATED_BY_ID)
      VALUES (p_lead_source, p_company_name, p_contact_name, p_email, p_phone, p_owner_user_id, NVL(p_lead_status, 'NEW'), p_converted_party_id, p_notes, p_user_id)
      RETURNING LEAD_ID INTO p_lead_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_LEAD
           SET LEAD_SOURCE = p_lead_source,
               COMPANY_NAME = p_company_name,
               CONTACT_NAME = p_contact_name,
               EMAIL = p_email,
               PHONE = p_phone,
               OWNER_USER_ID = p_owner_user_id,
               LEAD_STATUS = NVL(p_lead_status, 'NEW'),
               CONVERTED_PARTY_ID = p_converted_party_id,
               NOTES = p_notes,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = LOCALTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE LEAD_ID = p_lead_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_LEAD', 'LEAD_ID', p_lead_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_LEAD;

  PROCEDURE GET_LEAD(p_lead_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEAD_ID, LEAD_SOURCE, COMPANY_NAME, CONTACT_NAME, EMAIL, PHONE, OWNER_USER_ID, LEAD_STATUS, CONVERTED_PARTY_ID, NOTES, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEAD WHERE LEAD_ID = p_lead_id;
  END GET_LEAD;

  PROCEDURE LIST_LEAD(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT LEAD_ID, LEAD_SOURCE, COMPANY_NAME, CONTACT_NAME, EMAIL, PHONE, OWNER_USER_ID, LEAD_STATUS, CONVERTED_PARTY_ID, NOTES, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_LEAD ORDER BY LEAD_ID DESC FETCH FIRST 500 ROWS ONLY;
  END LIST_LEAD;

  PROCEDURE SAVE_OPPORTUNITY(
    p_opportunity_id IN OUT CRM_OPPORTUNITY.OPPORTUNITY_ID%TYPE,
    p_row_version IN OUT CRM_OPPORTUNITY.ROW_VERSION%TYPE,
    p_opportunity_no IN CRM_OPPORTUNITY.OPPORTUNITY_NO%TYPE,
    p_party_id IN CRM_OPPORTUNITY.PARTY_ID%TYPE,
    p_lead_id IN CRM_OPPORTUNITY.LEAD_ID%TYPE,
    p_owner_user_id IN CRM_OPPORTUNITY.OWNER_USER_ID%TYPE,
    p_stage IN CRM_OPPORTUNITY.STAGE%TYPE,
    p_trade_lanes IN CRM_OPPORTUNITY.TRADE_LANES%TYPE,
    p_est_monthly_volume IN CRM_OPPORTUNITY.EST_MONTHLY_VOLUME%TYPE,
    p_est_revenue IN CRM_OPPORTUNITY.EST_REVENUE%TYPE,
    p_est_revenue_currency_id IN CRM_OPPORTUNITY.EST_REVENUE_CURRENCY_ID%TYPE,
    p_expected_close_date IN CRM_OPPORTUNITY.EXPECTED_CLOSE_DATE%TYPE,
    p_notes IN CRM_OPPORTUNITY.NOTES%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_opportunity_id IS NULL THEN
      INSERT INTO CRM_OPPORTUNITY (OPPORTUNITY_NO, PARTY_ID, LEAD_ID, OWNER_USER_ID, STAGE, TRADE_LANES, EST_MONTHLY_VOLUME, EST_REVENUE, EST_REVENUE_CURRENCY_ID, EXPECTED_CLOSE_DATE, NOTES, CREATED_BY_ID)
      VALUES (p_opportunity_no, p_party_id, p_lead_id, p_owner_user_id, NVL(p_stage, 'QUOTING'), p_trade_lanes, p_est_monthly_volume, p_est_revenue, p_est_revenue_currency_id, p_expected_close_date, p_notes, p_user_id)
      RETURNING OPPORTUNITY_ID INTO p_opportunity_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_OPPORTUNITY
           SET OPPORTUNITY_NO = p_opportunity_no,
               PARTY_ID = p_party_id,
               LEAD_ID = p_lead_id,
               OWNER_USER_ID = p_owner_user_id,
               STAGE = NVL(p_stage, 'QUOTING'),
               TRADE_LANES = p_trade_lanes,
               EST_MONTHLY_VOLUME = p_est_monthly_volume,
               EST_REVENUE = p_est_revenue,
               EST_REVENUE_CURRENCY_ID = p_est_revenue_currency_id,
               EXPECTED_CLOSE_DATE = p_expected_close_date,
               NOTES = p_notes,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = LOCALTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE OPPORTUNITY_ID = p_opportunity_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_OPPORTUNITY', 'OPPORTUNITY_ID', p_opportunity_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_OPPORTUNITY;

  PROCEDURE GET_OPPORTUNITY(p_opportunity_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT OPPORTUNITY_ID, OPPORTUNITY_NO, PARTY_ID, LEAD_ID, OWNER_USER_ID, STAGE, TRADE_LANES, EST_MONTHLY_VOLUME, EST_REVENUE, EST_REVENUE_CURRENCY_ID, EXPECTED_CLOSE_DATE, NOTES, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_OPPORTUNITY WHERE OPPORTUNITY_ID = p_opportunity_id;
  END GET_OPPORTUNITY;

  PROCEDURE LIST_OPPORTUNITY(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT OPPORTUNITY_ID, OPPORTUNITY_NO, PARTY_ID, LEAD_ID, OWNER_USER_ID, STAGE, TRADE_LANES, EST_MONTHLY_VOLUME, EST_REVENUE, EST_REVENUE_CURRENCY_ID, EXPECTED_CLOSE_DATE, NOTES, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_OPPORTUNITY ORDER BY OPPORTUNITY_ID DESC FETCH FIRST 500 ROWS ONLY;
  END LIST_OPPORTUNITY;

  PROCEDURE SAVE_ACTIVITY(
    p_activity_id IN OUT CRM_ACTIVITY.ACTIVITY_ID%TYPE,
    p_row_version IN OUT CRM_ACTIVITY.ROW_VERSION%TYPE,
    p_link_type IN CRM_ACTIVITY.LINK_TYPE%TYPE,
    p_link_id IN CRM_ACTIVITY.LINK_ID%TYPE,
    p_activity_type IN CRM_ACTIVITY.ACTIVITY_TYPE%TYPE,
    p_activity_date IN CRM_ACTIVITY.ACTIVITY_DATE%TYPE,
    p_subject IN CRM_ACTIVITY.SUBJECT%TYPE,
    p_notes IN CRM_ACTIVITY.NOTES%TYPE,
    p_owner_user_id IN CRM_ACTIVITY.OWNER_USER_ID%TYPE,
    p_user_id IN NUMBER) IS
  BEGIN
    IF p_activity_id IS NULL THEN
      INSERT INTO CRM_ACTIVITY (LINK_TYPE, LINK_ID, ACTIVITY_TYPE, ACTIVITY_DATE, SUBJECT, NOTES, OWNER_USER_ID, CREATED_BY_ID)
      VALUES (p_link_type, p_link_id, p_activity_type, p_activity_date, p_subject, p_notes, p_owner_user_id, p_user_id)
      RETURNING ACTIVITY_ID INTO p_activity_id;
      p_row_version := 1;
    ELSE
      UPDATE CRM_ACTIVITY
           SET LINK_TYPE = p_link_type,
               LINK_ID = p_link_id,
               ACTIVITY_TYPE = p_activity_type,
               ACTIVITY_DATE = p_activity_date,
               SUBJECT = p_subject,
               NOTES = p_notes,
               OWNER_USER_ID = p_owner_user_id,
               UPDATED_BY_ID = p_user_id, UPDATED_AT = LOCALTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
         WHERE ACTIVITY_ID = p_activity_id AND ROW_VERSION = p_row_version;
      IF SQL%ROWCOUNT = 0 THEN
        CRM_UTIL_PKG.RAISE_NOT_FOUND_OR_STALE('CRM_ACTIVITY', 'ACTIVITY_ID', p_activity_id);
      END IF;
      p_row_version := p_row_version + 1;
    END IF;
  END SAVE_ACTIVITY;

  PROCEDURE GET_ACTIVITY(p_activity_id IN NUMBER, p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT ACTIVITY_ID, LINK_TYPE, LINK_ID, ACTIVITY_TYPE, ACTIVITY_DATE, SUBJECT, NOTES, OWNER_USER_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_ACTIVITY WHERE ACTIVITY_ID = p_activity_id;
  END GET_ACTIVITY;

  PROCEDURE LIST_ACTIVITY(p_cur OUT SYS_REFCURSOR) IS
  BEGIN
    OPEN p_cur FOR SELECT ACTIVITY_ID, LINK_TYPE, LINK_ID, ACTIVITY_TYPE, ACTIVITY_DATE, SUBJECT, NOTES, OWNER_USER_ID, CREATED_BY_ID, CREATED_AT, UPDATED_BY_ID, UPDATED_AT, ROW_VERSION FROM CRM_ACTIVITY ORDER BY ACTIVITY_ID DESC FETCH FIRST 500 ROWS ONLY;
  END LIST_ACTIVITY;

END CRM_PARTY_PKG;
/

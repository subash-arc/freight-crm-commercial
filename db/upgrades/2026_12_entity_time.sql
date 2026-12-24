PROMPT === Step 1: time zone per legal entity
DECLARE
  v_nullable user_tab_columns.nullable%TYPE;
BEGIN
  SELECT MAX(nullable) INTO v_nullable FROM user_tab_columns WHERE table_name = 'CRM_LEGAL_ENTITY' AND column_name = 'TIME_ZONE';
  IF v_nullable IS NULL THEN
    EXECUTE IMMEDIATE 'ALTER TABLE CRM_LEGAL_ENTITY ADD (TIME_ZONE VARCHAR2(50 CHAR))';
    v_nullable := 'Y';
  END IF;
  IF v_nullable = 'Y' THEN
    EXECUTE IMMEDIATE q'[UPDATE CRM_LEGAL_ENTITY e SET TIME_ZONE = CASE (SELECT c.COUNTRY_CODE FROM CRM_COUNTRY c WHERE c.COUNTRY_ID = e.COUNTRY_ID) WHEN 'SA' THEN 'Asia/Riyadh' ELSE 'Asia/Dubai' END WHERE TIME_ZONE IS NULL]';
    EXECUTE IMMEDIATE 'ALTER TABLE CRM_LEGAL_ENTITY MODIFY (TIME_ZONE NOT NULL)';
  END IF;
END;
/

PROMPT === Step 2: new rows take their time from the session
BEGIN
  FOR c IN (SELECT table_name, column_name, data_default FROM user_tab_columns WHERE column_name = 'CREATED_AT' AND table_name IN ({TABLES})) LOOP
    IF UPPER(TRIM(c.data_default)) LIKE 'SYSTIMESTAMP%' THEN
      EXECUTE IMMEDIATE 'ALTER TABLE ' || c.table_name || ' MODIFY (' || c.column_name || ' DEFAULT LOCALTIMESTAMP)';
    END IF;
  END LOOP;
END;
/


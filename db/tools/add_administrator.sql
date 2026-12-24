-- Gives a Microsoft work account administrator rights in the CRM.
-- Run as the schema owner. SQL Developer: open this file and press F5 (Run Script); it asks for two values.
--   login_name: the Microsoft user name, normally the work e-mail address
--   full_name:  the name shown in the CRM (used only when the user is new)
-- Adds the user when missing, switches it on again when inactive, and gives the role ADMIN in every active legal entity.
-- Changes nobody else. Safe to run again. ADMIN may do everything except approve quotations.
SET SERVEROUTPUT ON
SET VERIFY OFF
SET DEFINE ON
WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK
UNDEFINE login_name
UNDEFINE full_name
ACCEPT login_name CHAR PROMPT 'Microsoft user name (work e-mail): '
ACCEPT full_name CHAR PROMPT 'Full name: '

DECLARE
  v_login CRM_APP_USER.LOGIN_NAME%TYPE := LOWER(TRIM(q'[&&login_name]'));
  v_name  CRM_APP_USER.FULL_NAME%TYPE  := TRIM(q'[&&full_name]');
  v_user  CRM_APP_USER.APP_USER_ID%TYPE;
  v_role  CRM_ROLE.ROLE_ID%TYPE;
  v_added PLS_INTEGER;
BEGIN
  IF v_login IS NULL OR INSTR(v_login, '@') = 0 THEN
    RAISE_APPLICATION_ERROR(-20003, 'Enter the full Microsoft user name, for example name@company.com. Nothing was changed.');
  END IF;
  SELECT ROLE_ID INTO v_role FROM CRM_ROLE WHERE ROLE_CODE = 'ADMIN';

  SELECT MIN(APP_USER_ID) INTO v_user FROM CRM_APP_USER WHERE UPPER(LOGIN_NAME) = UPPER(v_login);
  IF v_user IS NULL THEN
    INSERT INTO CRM_APP_USER (LOGIN_NAME, FULL_NAME, EMAIL, LEGAL_ENTITY_ID, BRANCH_ID, CREATED_BY_ID)
    SELECT v_login, NVL(v_name, v_login), v_login, e.LEGAL_ENTITY_ID,
           (SELECT MIN(b.BRANCH_ID) FROM CRM_BRANCH b WHERE b.BRANCH_CODE = 'DXB' AND b.LEGAL_ENTITY_ID = e.LEGAL_ENTITY_ID), 0
      FROM CRM_LEGAL_ENTITY e WHERE e.ENTITY_CODE = 'UAE';
    IF SQL%ROWCOUNT = 0 THEN
      RAISE_APPLICATION_ERROR(-20003, 'Legal entity UAE not found. Run CRM_02_seed.sql first. Nothing was changed.');
    END IF;
    SELECT APP_USER_ID INTO v_user FROM CRM_APP_USER WHERE LOGIN_NAME = v_login;
    DBMS_OUTPUT.PUT_LINE('User added: ' || v_login);
  ELSE
    UPDATE CRM_APP_USER SET IS_ACTIVE = 1, UPDATED_BY_ID = 0, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE APP_USER_ID = v_user AND IS_ACTIVE = 0;
    DBMS_OUTPUT.PUT_LINE('User already there: ' || v_login);
  END IF;

  INSERT INTO CRM_USER_ROLE (APP_USER_ID, ROLE_ID, LEGAL_ENTITY_ID, VALID_FROM, CREATED_BY_ID)
  SELECT v_user, v_role, e.LEGAL_ENTITY_ID, TRUNC(SYSDATE), 0
    FROM CRM_LEGAL_ENTITY e
   WHERE e.IS_ACTIVE = 1
     AND NOT EXISTS (SELECT 1 FROM CRM_USER_ROLE ur
                      WHERE ur.APP_USER_ID = v_user AND ur.ROLE_ID = v_role AND ur.LEGAL_ENTITY_ID = e.LEGAL_ENTITY_ID
                        AND ur.VALID_FROM <= SYSDATE AND (ur.VALID_TO IS NULL OR ur.VALID_TO >= TRUNC(SYSDATE)));
  v_added := SQL%ROWCOUNT;
  COMMIT;
  DBMS_OUTPUT.PUT_LINE('Administrator role added in ' || v_added || ' legal entities.');
END;
/

SELECT u.LOGIN_NAME, u.FULL_NAME, u.IS_ACTIVE, r.ROLE_CODE, e.ENTITY_CODE
  FROM CRM_APP_USER u
  JOIN CRM_USER_ROLE ur ON ur.APP_USER_ID = u.APP_USER_ID
  JOIN CRM_ROLE r ON r.ROLE_ID = ur.ROLE_ID
  JOIN CRM_LEGAL_ENTITY e ON e.LEGAL_ENTITY_ID = ur.LEGAL_ENTITY_ID
 WHERE UPPER(u.LOGIN_NAME) = UPPER(TRIM(q'[&&login_name]'))
 ORDER BY e.ENTITY_CODE, r.ROLE_CODE;

UNDEFINE login_name
UNDEFINE full_name
WHENEVER SQLERROR CONTINUE

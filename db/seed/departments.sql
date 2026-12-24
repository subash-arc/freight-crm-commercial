PROMPT departments, the services they answer for, and the approval steps
-- Only adds what is missing, so running it again keeps what was changed on the screen.
DECLARE
  v_cnt NUMBER;

  PROCEDURE department(p_code VARCHAR2, p_name VARCHAR2, p_sort NUMBER) IS
  BEGIN
    INSERT INTO CRM_DEPARTMENT (DEPARTMENT_CODE, DEPARTMENT_NAME, SORT_NO, CREATED_BY_ID)
    SELECT p_code, p_name, p_sort, 0 FROM dual WHERE NOT EXISTS (SELECT 1 FROM CRM_DEPARTMENT WHERE DEPARTMENT_CODE = p_code);
  END;
  -- without a quotation type the row covers every type; a row for the type wins
  PROCEDURE service(p_department VARCHAR2, p_service VARCHAR2, p_type VARCHAR2 DEFAULT NULL) IS
  BEGIN
    INSERT INTO CRM_DEPARTMENT_SERVICE (DEPARTMENT_ID, SERVICE_TYPE_ID, QUOTATION_TYPE_ID, CREATED_BY_ID)
    SELECT d.DEPARTMENT_ID, s.SERVICE_TYPE_ID, t.QUOTATION_TYPE_ID, 0
      FROM CRM_DEPARTMENT d CROSS JOIN CRM_SERVICE_TYPE s LEFT JOIN CRM_QUOTATION_TYPE t ON t.TYPE_CODE = p_type
     WHERE d.DEPARTMENT_CODE = p_department AND s.SERVICE_CODE = p_service AND (p_type IS NULL OR t.QUOTATION_TYPE_ID IS NOT NULL);
  END;
  PROCEDURE rule(p_code VARCHAR2, p_name VARCHAR2, p_approver VARCHAR2, p_role VARCHAR2, p_step NUMBER, p_active NUMBER) IS
  BEGIN
    INSERT INTO CRM_APPROVAL_RULE (RULE_CODE, RULE_NAME, CONDITION_TYPE, APPROVER_TYPE, REQUIRED_ROLE_ID, STEP_NO, IS_ACTIVE, CREATED_BY_ID)
    SELECT p_code, p_name, 'ALWAYS', p_approver, ROLE_ID, p_step, p_active, 0 FROM CRM_ROLE WHERE ROLE_CODE = p_role;
  END;
  PROCEDURE delegation(p_name VARCHAR2, p_from VARCHAR2, p_to VARCHAR2, p_same NUMBER) IS
  BEGIN
    INSERT INTO CRM_DELEGATION_RULE (RULE_NAME, FROM_ROLE_ID, TO_ROLE_ID, SAME_DEPARTMENT, CREATED_BY_ID)
    SELECT p_name, f.ROLE_ID, t.ROLE_ID, p_same, 0 FROM CRM_ROLE f CROSS JOIN CRM_ROLE t WHERE f.ROLE_CODE = p_from AND t.ROLE_CODE = p_to;
  END;
BEGIN
  department('AIR', 'Airfreight', 10);
  department('SEA', 'Sea freight', 20);
  department('LINER', 'Liner agency', 30);
  department('TRANSPORT', 'Local transportation', 40);
  department('ECOMMERCE', 'E-commerce', 50);
  department('WAREHOUSE', 'Warehousing', 60);
  department('CUSTOMS', 'Customs clearance', 70);

  SELECT COUNT(*) INTO v_cnt FROM CRM_DEPARTMENT_SERVICE;
  IF v_cnt = 0 THEN
    service('AIR', 'AIR');
    service('AIR', 'COURIER');
    service('SEA', 'OCEAN_FCL');
    service('SEA', 'OCEAN_LCL');
    service('SEA', 'RAIL');
    service('TRANSPORT', 'ROAD_FTL');
    service('TRANSPORT', 'ROAD_LTL');
    service('WAREHOUSE', 'WAREHOUSE');
    service('CUSTOMS', 'CUSTOMS');
    service('ECOMMERCE', 'COURIER', 'LOCAL_ECOMMERCE');
    service('ECOMMERCE', 'WAREHOUSE', 'LOCAL_ECOMMERCE');
  END IF;

  -- every service: department Manager, then department HOD. The GM is added below target, below floor and over the credit limit.
  SELECT COUNT(*) INTO v_cnt FROM CRM_APPROVAL_RULE WHERE RULE_CODE IN ('DEPT_REVIEW', 'DEPT_APPROVAL', 'GM_ALWAYS');
  IF v_cnt = 0 THEN
    rule('DEPT_REVIEW', 'Department Manager review', 'DEPARTMENT', 'MANAGER', 1, 1);
    rule('DEPT_APPROVAL', 'Department HOD approval', 'DEPARTMENT', 'HOD', 2, 1);
    rule('GM_ALWAYS', 'GM approves every quotation', 'ROLE', 'GM', 3, 0);  -- switched off
    UPDATE CRM_APPROVAL_RULE SET IS_ACTIVE = 0, UPDATED_BY_ID = 0, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE RULE_CODE = 'LINE_MANAGER' AND IS_ACTIVE = 1;
    UPDATE CRM_APPROVAL_RULE SET REQUIRED_ROLE_ID = (SELECT ROLE_ID FROM CRM_ROLE WHERE ROLE_CODE = 'GM'), STEP_NO = 3,
           UPDATED_BY_ID = 0, UPDATED_AT = SYSTIMESTAMP, ROW_VERSION = ROW_VERSION + 1
     WHERE RULE_CODE = 'BELOW_TARGET';
  END IF;

  SELECT COUNT(*) INTO v_cnt FROM CRM_DELEGATION_RULE;
  IF v_cnt = 0 THEN
    delegation('Manager to another Manager', 'MANAGER', 'MANAGER', 0);
    delegation('HOD to a Manager of the same department', 'HOD', 'MANAGER', 1);
    delegation('HOD to another HOD', 'HOD', 'HOD', 0);
  END IF;

  UPDATE CRM_APP_FUNCTION SET DESCRIPTION = 'Review or approve for a department, or approve by role level. Nobody can approve their own quotation.'
   WHERE FUNCTION_CODE = 'QUOTE_APPROVAL' AND DESCRIPTION LIKE '%as line manager%';

  -- the SAMPLE users approve for every department, so the steps can be tried before the real people are entered
  SELECT COUNT(*) INTO v_cnt FROM CRM_DEPARTMENT_MEMBER;
  IF v_cnt = 0 THEN
    INSERT INTO CRM_DEPARTMENT_MEMBER (DEPARTMENT_ID, LEGAL_ENTITY_ID, APP_USER_ID, ROLE_ID, CREATED_BY_ID)
    SELECT d.DEPARTMENT_ID, u.LEGAL_ENTITY_ID, u.APP_USER_ID, r.ROLE_ID, 0
      FROM CRM_APP_USER u
      JOIN CRM_ROLE r ON (u.LOGIN_NAME = 'sup.dxb' AND u.FULL_NAME = 'Pricing Manager Dubai' AND r.ROLE_CODE = 'MANAGER')
                      OR (u.LOGIN_NAME = 'hod.dxb' AND u.FULL_NAME = 'HOD Sales Dubai' AND r.ROLE_CODE = 'HOD')
     CROSS JOIN CRM_DEPARTMENT d;
  END IF;
END;
/

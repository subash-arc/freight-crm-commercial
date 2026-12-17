CREATE OR REPLACE PACKAGE CRM_SECURITY_PKG AS
  -- Save / get / list procedures for the security tables.
  -- SAVE_*: pass a NULL id to insert; pass id + row_version to update (optimistic locking).
  -- Errors: ORA-20001 not found, ORA-20002 changed by another user, ORA-20003 rule violation,
  --         ORA-20004 version is frozen. Constraint errors (FK, CHECK, UNIQUE) pass through.

  -- CRM_APP_USER
  PROCEDURE SAVE_APP_USER(
    p_app_user_id IN OUT CRM_APP_USER.APP_USER_ID%TYPE,
    p_row_version IN OUT CRM_APP_USER.ROW_VERSION%TYPE,
    p_login_name IN CRM_APP_USER.LOGIN_NAME%TYPE,
    p_full_name IN CRM_APP_USER.FULL_NAME%TYPE,
    p_email IN CRM_APP_USER.EMAIL%TYPE,
    p_legal_entity_id IN CRM_APP_USER.LEGAL_ENTITY_ID%TYPE,
    p_branch_id IN CRM_APP_USER.BRANCH_ID%TYPE,
    p_line_manager_id IN CRM_APP_USER.LINE_MANAGER_ID%TYPE,
    p_is_active IN CRM_APP_USER.IS_ACTIVE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_APP_USER(p_app_user_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_APP_USER(p_active_only IN NUMBER DEFAULT 1, p_cur OUT SYS_REFCURSOR);

  -- CRM_USER_ROLE
  PROCEDURE SAVE_USER_ROLE(
    p_user_role_id IN OUT CRM_USER_ROLE.USER_ROLE_ID%TYPE,
    p_row_version IN OUT CRM_USER_ROLE.ROW_VERSION%TYPE,
    p_app_user_id IN CRM_USER_ROLE.APP_USER_ID%TYPE,
    p_role_id IN CRM_USER_ROLE.ROLE_ID%TYPE,
    p_legal_entity_id IN CRM_USER_ROLE.LEGAL_ENTITY_ID%TYPE,
    p_valid_from IN CRM_USER_ROLE.VALID_FROM%TYPE,
    p_valid_to IN CRM_USER_ROLE.VALID_TO%TYPE,
    p_delegated_from_id IN CRM_USER_ROLE.DELEGATED_FROM_ID%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_USER_ROLE(p_user_role_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_USER_ROLE(p_app_user_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_USER_ROLE(p_user_role_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- User plus the role codes and ranks they hold today (used to build the API identity).
  PROCEDURE GET_USER_BY_LOGIN(p_login_name IN VARCHAR2, p_user_cur OUT SYS_REFCURSOR, p_roles_cur OUT SYS_REFCURSOR);

END CRM_SECURITY_PKG;
/

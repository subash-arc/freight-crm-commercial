PROMPT functions a role can be given, and the starting permissions per role
-- Only adds what is missing, so running it again keeps the ticks changed on the screen.
-- The administrator role needs no rows: it may do everything except approve quotations.
DECLARE
  PROCEDURE add_function(p_sort NUMBER, p_code VARCHAR2, p_name VARCHAR2, p_group VARCHAR2, p_text VARCHAR2,
                         p_view NUMBER, p_create NUMBER, p_edit NUMBER, p_approve NUMBER) IS
  BEGIN
    INSERT INTO CRM_APP_FUNCTION (FUNCTION_CODE, FUNCTION_NAME, FUNCTION_GROUP, DESCRIPTION, HAS_VIEW, HAS_CREATE, HAS_EDIT, HAS_APPROVE, SORT_NO, CREATED_BY_ID)
    SELECT p_code, p_name, p_group, p_text, p_view, p_create, p_edit, p_approve, p_sort, 0 FROM dual
     WHERE NOT EXISTS (SELECT 1 FROM CRM_APP_FUNCTION WHERE FUNCTION_CODE = p_code);
  END;
  PROCEDURE allow(p_role VARCHAR2, p_function VARCHAR2, p_view NUMBER, p_create NUMBER, p_edit NUMBER, p_approve NUMBER) IS
  BEGIN
    INSERT INTO CRM_ROLE_PERMISSION (ROLE_ID, APP_FUNCTION_ID, CAN_VIEW, CAN_CREATE, CAN_EDIT, CAN_APPROVE, CREATED_BY_ID)
    SELECT r.ROLE_ID, f.APP_FUNCTION_ID, p_view, p_create, p_edit, p_approve, 0
      FROM CRM_ROLE r CROSS JOIN CRM_APP_FUNCTION f
     WHERE r.ROLE_CODE = p_role AND f.FUNCTION_CODE = p_function
       AND NOT EXISTS (SELECT 1 FROM CRM_ROLE_PERMISSION p WHERE p.ROLE_ID = r.ROLE_ID AND p.APP_FUNCTION_ID = f.APP_FUNCTION_ID);
  END;
BEGIN
  --                                                                                 view, create, edit, approve
  add_function(10, 'QUOTE', 'Quotations', 'Quotations', 'Own quotations and those of people who report to the user. Edit covers services, cargo, selling prices, terms, submitting and revising.', 1, 1, 1, 0);
  add_function(20, 'QUOTE_ALL', 'Quotations of other people', 'Quotations', 'Extends the line above to every quotation of the company.', 1, 0, 1, 0);
  add_function(30, 'QUOTE_COST', 'Buy rates and margin on quotations', 'Quotations', 'Without View, buy rates and margin are hidden.', 1, 0, 1, 0);
  add_function(40, 'QUOTE_APPROVAL', 'Approve quotations', 'Quotations', 'Open, approve, return or reject as line manager or by role level. Nobody can approve their own quotation.', 0, 0, 0, 1);
  add_function(50, 'QUOTE_SEND', 'Send to the customer', 'Quotations', 'Mark an approved version as sent.', 0, 0, 1, 0);
  add_function(60, 'QUOTE_ANSWER', 'Record the customer''s answer', 'Quotations', 'Accepted, countered or declined.', 0, 0, 1, 0);
  add_function(70, 'QUOTE_CLOSE', 'Mark as lost or cancel', 'Quotations', NULL, 0, 0, 1, 0);
  add_function(75, 'QUOTE_REOPEN', 'Withdraw an offer or reopen a quotation', 'Quotations', 'Take back an offer the customer has not answered, and reopen a lost or cancelled quotation within 90 days.', 0, 0, 1, 0);
  add_function(80, 'QUOTE_HANDOVER', 'Hand over to Operations', 'Quotations', 'For a quotation the customer has accepted.', 0, 0, 1, 0);
  add_function(90, 'TEMPLATE', 'Own quotation templates', 'Templates', 'View includes the standard templates.', 1, 1, 1, 0);
  add_function(100, 'TEMPLATE_STANDARD', 'Standard templates', 'Templates', 'Create and change standard templates, and see and change the templates of other people.', 0, 0, 1, 0);
  add_function(110, 'SUPPLIER_RATE', 'Supplier rate uploads', 'Suppliers', 'Create uploads a rate sheet. Approve publishes it into a supplier contract.', 1, 1, 0, 1);
  add_function(120, 'CONTRACT', 'Contracts and contract rates', 'Suppliers', 'Supplier and customer contracts, vendor rate requests and upload column mappings.', 1, 1, 1, 0);
  add_function(130, 'PARTY', 'Customers, suppliers and contacts', 'Customers', 'Everyone can look them up; this controls who adds and changes them.', 0, 1, 1, 0);
  add_function(140, 'LEAD', 'Sales leads', 'Customers', 'Leads, opportunities and sales activities.', 1, 1, 1, 0);
  add_function(150, 'MARGIN_RULE', 'Margin targets and approval rules', 'Setup', 'Decides which quotations need whose approval.', 0, 1, 1, 0);
  add_function(160, 'MASTER_DATA', 'Master data', 'Setup', 'Charge codes, services, locations, currencies, tax, terms and quotation types.', 0, 1, 1, 0);

  allow('EXECUTIVE', 'QUOTE', 1, 1, 1, 0);
  allow('EXECUTIVE', 'QUOTE_COST', 1, 0, 1, 0);
  allow('EXECUTIVE', 'QUOTE_SEND', 0, 0, 1, 0);
  allow('EXECUTIVE', 'QUOTE_ANSWER', 0, 0, 1, 0);
  allow('EXECUTIVE', 'QUOTE_CLOSE', 0, 0, 1, 0);
  allow('EXECUTIVE', 'QUOTE_HANDOVER', 0, 0, 1, 0);
  allow('EXECUTIVE', 'TEMPLATE', 1, 1, 1, 0);
  allow('EXECUTIVE', 'SUPPLIER_RATE', 1, 1, 0, 0);
  allow('EXECUTIVE', 'CONTRACT', 1, 0, 0, 0);
  allow('EXECUTIVE', 'PARTY', 0, 1, 1, 0);
  allow('EXECUTIVE', 'LEAD', 1, 1, 1, 0);

  allow('MANAGER', 'QUOTE', 1, 1, 1, 0);
  allow('MANAGER', 'QUOTE_ALL', 1, 0, 1, 0);
  allow('MANAGER', 'QUOTE_COST', 1, 0, 1, 0);
  allow('MANAGER', 'QUOTE_APPROVAL', 0, 0, 0, 1);
  allow('MANAGER', 'QUOTE_SEND', 0, 0, 1, 0);
  allow('MANAGER', 'QUOTE_ANSWER', 0, 0, 1, 0);
  allow('MANAGER', 'QUOTE_CLOSE', 0, 0, 1, 0);
  allow('MANAGER', 'QUOTE_REOPEN', 0, 0, 1, 0);
  allow('MANAGER', 'QUOTE_HANDOVER', 0, 0, 1, 0);
  allow('MANAGER', 'TEMPLATE', 1, 1, 1, 0);
  allow('MANAGER', 'TEMPLATE_STANDARD', 0, 0, 1, 0);
  allow('MANAGER', 'SUPPLIER_RATE', 1, 1, 0, 1);
  allow('MANAGER', 'CONTRACT', 1, 1, 1, 0);
  allow('MANAGER', 'PARTY', 0, 1, 1, 0);
  allow('MANAGER', 'LEAD', 1, 1, 1, 0);

  allow('HOD', 'QUOTE', 1, 1, 1, 0);
  allow('HOD', 'QUOTE_ALL', 1, 0, 1, 0);
  allow('HOD', 'QUOTE_COST', 1, 0, 1, 0);
  allow('HOD', 'QUOTE_APPROVAL', 0, 0, 0, 1);
  allow('HOD', 'QUOTE_SEND', 0, 0, 1, 0);
  allow('HOD', 'QUOTE_ANSWER', 0, 0, 1, 0);
  allow('HOD', 'QUOTE_CLOSE', 0, 0, 1, 0);
  allow('HOD', 'QUOTE_REOPEN', 0, 0, 1, 0);
  allow('HOD', 'QUOTE_HANDOVER', 0, 0, 1, 0);
  allow('HOD', 'TEMPLATE', 1, 1, 1, 0);
  allow('HOD', 'TEMPLATE_STANDARD', 0, 0, 1, 0);
  allow('HOD', 'SUPPLIER_RATE', 1, 1, 0, 1);
  allow('HOD', 'CONTRACT', 1, 1, 1, 0);
  allow('HOD', 'PARTY', 0, 1, 1, 0);
  allow('HOD', 'LEAD', 1, 1, 1, 0);

  allow('GM', 'QUOTE', 1, 1, 1, 0);
  allow('GM', 'QUOTE_ALL', 1, 0, 1, 0);
  allow('GM', 'QUOTE_COST', 1, 0, 1, 0);
  allow('GM', 'QUOTE_APPROVAL', 0, 0, 0, 1);
  allow('GM', 'QUOTE_SEND', 0, 0, 1, 0);
  allow('GM', 'QUOTE_ANSWER', 0, 0, 1, 0);
  allow('GM', 'QUOTE_CLOSE', 0, 0, 1, 0);
  allow('GM', 'QUOTE_REOPEN', 0, 0, 1, 0);
  allow('GM', 'QUOTE_HANDOVER', 0, 0, 1, 0);
  allow('GM', 'TEMPLATE', 1, 1, 1, 0);
  allow('GM', 'TEMPLATE_STANDARD', 0, 0, 1, 0);
  allow('GM', 'SUPPLIER_RATE', 1, 1, 0, 1);
  allow('GM', 'CONTRACT', 1, 1, 1, 0);
  allow('GM', 'PARTY', 0, 1, 1, 0);
  allow('GM', 'LEAD', 1, 1, 1, 0);

  allow('FINANCE', 'QUOTE', 1, 0, 0, 0);
  allow('FINANCE', 'QUOTE_ALL', 1, 0, 0, 0);
  allow('FINANCE', 'QUOTE_COST', 1, 0, 0, 0);
  allow('FINANCE', 'TEMPLATE', 1, 0, 0, 0);
  allow('FINANCE', 'SUPPLIER_RATE', 1, 0, 0, 0);
  allow('FINANCE', 'CONTRACT', 1, 0, 0, 0);

  allow('OPS', 'QUOTE', 1, 0, 0, 0);
  allow('OPS', 'QUOTE_ALL', 1, 0, 0, 0);

  -- the two settings on the role itself follow the table from now on
  UPDATE CRM_ROLE r
     SET CAN_APPROVE = NVL((SELECT p.CAN_APPROVE FROM CRM_ROLE_PERMISSION p JOIN CRM_APP_FUNCTION f ON f.APP_FUNCTION_ID = p.APP_FUNCTION_ID
                             WHERE p.ROLE_ID = r.ROLE_ID AND f.FUNCTION_CODE = 'QUOTE_APPROVAL'), 0),
         CAN_SEE_BUY_RATES = NVL((SELECT p.CAN_VIEW FROM CRM_ROLE_PERMISSION p JOIN CRM_APP_FUNCTION f ON f.APP_FUNCTION_ID = p.APP_FUNCTION_ID
                                   WHERE p.ROLE_ID = r.ROLE_ID AND f.FUNCTION_CODE = 'QUOTE_COST'), 0)
   WHERE r.ROLE_CODE <> 'ADMIN';
END;
/

-- DEV ONLY: drops every CRM_ table and package in the current schema. Never run against production.
SET SERVEROUTPUT ON
BEGIN
  FOR r IN (SELECT object_name FROM user_objects WHERE object_type = 'PACKAGE' AND object_name LIKE 'CRM\_%' ESCAPE '\') LOOP
    EXECUTE IMMEDIATE 'DROP PACKAGE ' || r.object_name;
  END LOOP;
  FOR r IN (SELECT table_name FROM user_tables WHERE table_name LIKE 'CRM\_%' ESCAPE '\') LOOP
    EXECUTE IMMEDIATE 'DROP TABLE ' || r.table_name || ' CASCADE CONSTRAINTS PURGE';
  END LOOP;
END;
/

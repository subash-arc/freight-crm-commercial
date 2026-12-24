CREATE OR REPLACE PACKAGE CRM_QUOTE_PKG AS
  -- Save / get / list procedures for the quote tables.
  -- SAVE_*: pass a NULL id to insert; pass id + row_version to update (optimistic locking).
  -- Errors: ORA-20001 not found, ORA-20002 changed by another user, ORA-20003 rule violation,
  --         ORA-20004 version is frozen. Constraint errors (FK, CHECK, UNIQUE) pass through.

  PROCEDURE ASSERT_VERSION_EDITABLE(p_quote_version_id IN NUMBER);

  -- CRM_FX_SNAPSHOT
  PROCEDURE SAVE_FX_SNAPSHOT(
    p_fx_snapshot_id IN OUT CRM_FX_SNAPSHOT.FX_SNAPSHOT_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT.ROW_VERSION%TYPE,
    p_base_currency_id IN CRM_FX_SNAPSHOT.BASE_CURRENCY_ID%TYPE,
    p_rate_source IN CRM_FX_SNAPSHOT.RATE_SOURCE%TYPE,
    p_taken_at IN CRM_FX_SNAPSHOT.TAKEN_AT%TYPE,
    p_remarks IN CRM_FX_SNAPSHOT.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_FX_SNAPSHOT(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_FX_SNAPSHOT(p_cur OUT SYS_REFCURSOR);

  -- CRM_FX_SNAPSHOT_RATE
  PROCEDURE SAVE_FX_SNAPSHOT_RATE(
    p_fx_snapshot_rate_id IN OUT CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_RATE_ID%TYPE,
    p_row_version IN OUT CRM_FX_SNAPSHOT_RATE.ROW_VERSION%TYPE,
    p_fx_snapshot_id IN CRM_FX_SNAPSHOT_RATE.FX_SNAPSHOT_ID%TYPE,
    p_currency_id IN CRM_FX_SNAPSHOT_RATE.CURRENCY_ID%TYPE,
    p_rate_to_base IN CRM_FX_SNAPSHOT_RATE.RATE_TO_BASE%TYPE,
    p_buffer_pct IN CRM_FX_SNAPSHOT_RATE.BUFFER_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_FX_SNAPSHOT_RATE(p_fx_snapshot_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_FX_SNAPSHOT_RATE(p_fx_snapshot_rate_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_HEADER
  PROCEDURE SAVE_QUOTE_HEADER(
    p_quote_header_id IN OUT CRM_QUOTE_HEADER.QUOTE_HEADER_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_HEADER.ROW_VERSION%TYPE,
    p_quote_no IN CRM_QUOTE_HEADER.QUOTE_NO%TYPE,
    p_legal_entity_id IN CRM_QUOTE_HEADER.LEGAL_ENTITY_ID%TYPE,
    p_branch_id IN CRM_QUOTE_HEADER.BRANCH_ID%TYPE,
    p_opportunity_id IN CRM_QUOTE_HEADER.OPPORTUNITY_ID%TYPE,
    p_customer_id IN CRM_QUOTE_HEADER.CUSTOMER_ID%TYPE,
    p_contact_id IN CRM_QUOTE_HEADER.CONTACT_ID%TYPE,
    p_salesperson_id IN CRM_QUOTE_HEADER.SALESPERSON_ID%TYPE,
    p_owner_user_id IN CRM_QUOTE_HEADER.OWNER_USER_ID%TYPE,
    p_quote_type IN CRM_QUOTE_HEADER.QUOTE_TYPE%TYPE,
    p_quotation_type_id IN CRM_QUOTE_HEADER.QUOTATION_TYPE_ID%TYPE,
    p_direction IN CRM_QUOTE_HEADER.DIRECTION%TYPE,
    p_service_scope IN CRM_QUOTE_HEADER.SERVICE_SCOPE%TYPE,
    p_customer_ref IN CRM_QUOTE_HEADER.CUSTOMER_REF%TYPE,
    p_enquiry_channel IN CRM_QUOTE_HEADER.ENQUIRY_CHANNEL%TYPE,
    p_enquiry_received_at IN CRM_QUOTE_HEADER.ENQUIRY_RECEIVED_AT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_HEADER(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_HEADER(p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_VERSION
  PROCEDURE SAVE_QUOTE_VERSION(
    p_quote_version_id IN OUT CRM_QUOTE_VERSION.QUOTE_VERSION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_VERSION.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_VERSION.QUOTE_HEADER_ID%TYPE,
    p_version_no IN CRM_QUOTE_VERSION.VERSION_NO%TYPE,
    p_parent_version_id IN CRM_QUOTE_VERSION.PARENT_VERSION_ID%TYPE,
    p_revision_reason IN CRM_QUOTE_VERSION.REVISION_REASON%TYPE,
    p_incoterm_id IN CRM_QUOTE_VERSION.INCOTERM_ID%TYPE,
    p_incoterm_place IN CRM_QUOTE_VERSION.INCOTERM_PLACE%TYPE,
    p_quote_currency_id IN CRM_QUOTE_VERSION.QUOTE_CURRENCY_ID%TYPE,
    p_valid_from IN CRM_QUOTE_VERSION.VALID_FROM%TYPE,
    p_valid_to IN CRM_QUOTE_VERSION.VALID_TO%TYPE,
    p_validity_basis IN CRM_QUOTE_VERSION.VALIDITY_BASIS%TYPE,
    p_cargo_ready_date IN CRM_QUOTE_VERSION.CARGO_READY_DATE%TYPE,
    p_payment_terms_days IN CRM_QUOTE_VERSION.PAYMENT_TERMS_DAYS%TYPE,
    p_term_months IN CRM_QUOTE_VERSION.TERM_MONTHS%TYPE,
    p_price_model IN CRM_QUOTE_VERSION.PRICE_MODEL%TYPE,
    p_management_scope IN CRM_QUOTE_VERSION.MANAGEMENT_SCOPE%TYPE,
    p_shipper_id IN CRM_QUOTE_VERSION.SHIPPER_ID%TYPE,
    p_consignee_id IN CRM_QUOTE_VERSION.CONSIGNEE_ID%TYPE,
    p_notify_party_id IN CRM_QUOTE_VERSION.NOTIFY_PARTY_ID%TYPE,
    p_fx_snapshot_id IN CRM_QUOTE_VERSION.FX_SNAPSHOT_ID%TYPE,
    p_remarks IN CRM_QUOTE_VERSION.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_VERSION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_VERSION(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_OPTION
  PROCEDURE SAVE_QUOTE_OPTION(
    p_quote_option_id IN OUT CRM_QUOTE_OPTION.QUOTE_OPTION_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_OPTION.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_OPTION.QUOTE_VERSION_ID%TYPE,
    p_option_code IN CRM_QUOTE_OPTION.OPTION_CODE%TYPE,
    p_option_label IN CRM_QUOTE_OPTION.OPTION_LABEL%TYPE,
    p_transit_days IN CRM_QUOTE_OPTION.TRANSIT_DAYS%TYPE,
    p_routing_summary IN CRM_QUOTE_OPTION.ROUTING_SUMMARY%TYPE,
    p_is_selected IN CRM_QUOTE_OPTION.IS_SELECTED%TYPE,
    p_sort_no IN CRM_QUOTE_OPTION.SORT_NO%TYPE,
    p_total_buy_base IN CRM_QUOTE_OPTION.TOTAL_BUY_BASE%TYPE,
    p_total_sell_base IN CRM_QUOTE_OPTION.TOTAL_SELL_BASE%TYPE,
    p_margin_base IN CRM_QUOTE_OPTION.MARGIN_BASE%TYPE,
    p_margin_pct IN CRM_QUOTE_OPTION.MARGIN_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_OPTION(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_OPTION(p_quote_option_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_CARGO_LINE
  PROCEDURE SAVE_QUOTE_CARGO_LINE(
    p_quote_cargo_line_id IN OUT CRM_QUOTE_CARGO_LINE.QUOTE_CARGO_LINE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CARGO_LINE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_CARGO_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_QUOTE_CARGO_LINE.LINE_NO%TYPE,
    p_commodity IN CRM_QUOTE_CARGO_LINE.COMMODITY%TYPE,
    p_hs_code_id IN CRM_QUOTE_CARGO_LINE.HS_CODE_ID%TYPE,
    p_package_count IN CRM_QUOTE_CARGO_LINE.PACKAGE_COUNT%TYPE,
    p_package_type_id IN CRM_QUOTE_CARGO_LINE.PACKAGE_TYPE_ID%TYPE,
    p_length_cm IN CRM_QUOTE_CARGO_LINE.LENGTH_CM%TYPE,
    p_width_cm IN CRM_QUOTE_CARGO_LINE.WIDTH_CM%TYPE,
    p_height_cm IN CRM_QUOTE_CARGO_LINE.HEIGHT_CM%TYPE,
    p_gross_weight_kg IN CRM_QUOTE_CARGO_LINE.GROSS_WEIGHT_KG%TYPE,
    p_volume_cbm IN CRM_QUOTE_CARGO_LINE.VOLUME_CBM%TYPE,
    p_is_stackable IN CRM_QUOTE_CARGO_LINE.IS_STACKABLE%TYPE,
    p_is_dg IN CRM_QUOTE_CARGO_LINE.IS_DG%TYPE,
    p_dg_class IN CRM_QUOTE_CARGO_LINE.DG_CLASS%TYPE,
    p_un_no IN CRM_QUOTE_CARGO_LINE.UN_NO%TYPE,
    p_temp_min_c IN CRM_QUOTE_CARGO_LINE.TEMP_MIN_C%TYPE,
    p_temp_max_c IN CRM_QUOTE_CARGO_LINE.TEMP_MAX_C%TYPE,
    p_cargo_value IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE%TYPE,
    p_cargo_value_currency_id IN CRM_QUOTE_CARGO_LINE.CARGO_VALUE_CURRENCY_ID%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_CARGO_LINE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_CARGO_LINE(p_quote_cargo_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_LEG
  PROCEDURE SAVE_QUOTE_LEG(
    p_quote_leg_id IN OUT CRM_QUOTE_LEG.QUOTE_LEG_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_LEG.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_LEG.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_LEG.QUOTE_OPTION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_LEG.SEQ_NO%TYPE,
    p_service_type_id IN CRM_QUOTE_LEG.SERVICE_TYPE_ID%TYPE,
    p_parent_leg_id IN CRM_QUOTE_LEG.PARENT_LEG_ID%TYPE,
    p_origin_location_id IN CRM_QUOTE_LEG.ORIGIN_LOCATION_ID%TYPE,
    p_destination_location_id IN CRM_QUOTE_LEG.DESTINATION_LOCATION_ID%TYPE,
    p_pickup_address IN CRM_QUOTE_LEG.PICKUP_ADDRESS%TYPE,
    p_delivery_address IN CRM_QUOTE_LEG.DELIVERY_ADDRESS%TYPE,
    p_responsibility_side IN CRM_QUOTE_LEG.RESPONSIBILITY_SIDE%TYPE,
    p_leg_country_id IN CRM_QUOTE_LEG.LEG_COUNTRY_ID%TYPE,
    p_leg_branch_id IN CRM_QUOTE_LEG.LEG_BRANCH_ID%TYPE,
    p_est_transit_days IN CRM_QUOTE_LEG.EST_TRANSIT_DAYS%TYPE,
    p_preferred_vendor_id IN CRM_QUOTE_LEG.PREFERRED_VENDOR_ID%TYPE,
    p_chargeable_qty IN CRM_QUOTE_LEG.CHARGEABLE_QTY%TYPE,
    p_chargeable_uom IN CRM_QUOTE_LEG.CHARGEABLE_UOM%TYPE,
    p_issue_house_doc IN CRM_QUOTE_LEG.ISSUE_HOUSE_DOC%TYPE,
    p_house_doc_type IN CRM_QUOTE_LEG.HOUSE_DOC_TYPE%TYPE,
    p_master_doc_type IN CRM_QUOTE_LEG.MASTER_DOC_TYPE%TYPE,
    p_consolidation_type IN CRM_QUOTE_LEG.CONSOLIDATION_TYPE%TYPE,
    p_leg_buy_base IN CRM_QUOTE_LEG.LEG_BUY_BASE%TYPE,
    p_leg_sell_base IN CRM_QUOTE_LEG.LEG_SELL_BASE%TYPE,
    p_remarks IN CRM_QUOTE_LEG.REMARKS%TYPE,
    p_department_id IN CRM_QUOTE_LEG.DEPARTMENT_ID%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_LEG(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_LEG(p_quote_leg_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_AIR
  PROCEDURE SAVE_LEG_AIR(
    p_leg_air_id IN OUT CRM_LEG_AIR.LEG_AIR_ID%TYPE,
    p_row_version IN OUT CRM_LEG_AIR.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_AIR.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_AIR.QUOTE_VERSION_ID%TYPE,
    p_airline_id IN CRM_LEG_AIR.AIRLINE_ID%TYPE,
    p_routing IN CRM_LEG_AIR.ROUTING%TYPE,
    p_service_level IN CRM_LEG_AIR.SERVICE_LEVEL%TYPE,
    p_volumetric_divisor IN CRM_LEG_AIR.VOLUMETRIC_DIVISOR%TYPE,
    p_actual_weight_kg IN CRM_LEG_AIR.ACTUAL_WEIGHT_KG%TYPE,
    p_volume_weight_kg IN CRM_LEG_AIR.VOLUME_WEIGHT_KG%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_AIR.CHARGEABLE_WEIGHT_KG%TYPE,
    p_weight_break IN CRM_LEG_AIR.WEIGHT_BREAK%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_AIR(p_leg_air_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_AIR(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_AIR(p_leg_air_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_OCEAN
  PROCEDURE SAVE_LEG_OCEAN(
    p_leg_ocean_id IN OUT CRM_LEG_OCEAN.LEG_OCEAN_ID%TYPE,
    p_row_version IN OUT CRM_LEG_OCEAN.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_OCEAN.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_OCEAN.QUOTE_VERSION_ID%TYPE,
    p_carrier_id IN CRM_LEG_OCEAN.CARRIER_ID%TYPE,
    p_pol_id IN CRM_LEG_OCEAN.POL_ID%TYPE,
    p_pod_id IN CRM_LEG_OCEAN.POD_ID%TYPE,
    p_final_delivery_id IN CRM_LEG_OCEAN.FINAL_DELIVERY_ID%TYPE,
    p_transhipment_port_id IN CRM_LEG_OCEAN.TRANSHIPMENT_PORT_ID%TYPE,
    p_service_contract_no IN CRM_LEG_OCEAN.SERVICE_CONTRACT_NO%TYPE,
    p_free_days_detention IN CRM_LEG_OCEAN.FREE_DAYS_DETENTION%TYPE,
    p_free_days_demurrage IN CRM_LEG_OCEAN.FREE_DAYS_DEMURRAGE%TYPE,
    p_free_days_combined IN CRM_LEG_OCEAN.FREE_DAYS_COMBINED%TYPE,
    p_revenue_tons IN CRM_LEG_OCEAN.REVENUE_TONS%TYPE,
    p_sailing_frequency IN CRM_LEG_OCEAN.SAILING_FREQUENCY%TYPE,
    p_cutoff_note IN CRM_LEG_OCEAN.CUTOFF_NOTE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_OCEAN(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_OCEAN(p_leg_ocean_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_ROAD
  PROCEDURE SAVE_LEG_ROAD(
    p_leg_road_id IN OUT CRM_LEG_ROAD.LEG_ROAD_ID%TYPE,
    p_row_version IN OUT CRM_LEG_ROAD.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_ROAD.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_ROAD.QUOTE_VERSION_ID%TYPE,
    p_truck_type_id IN CRM_LEG_ROAD.TRUCK_TYPE_ID%TYPE,
    p_border_crossings IN CRM_LEG_ROAD.BORDER_CROSSINGS%TYPE,
    p_transit_permit_required IN CRM_LEG_ROAD.TRANSIT_PERMIT_REQUIRED%TYPE,
    p_distance_km IN CRM_LEG_ROAD.DISTANCE_KM%TYPE,
    p_drop_count IN CRM_LEG_ROAD.DROP_COUNT%TYPE,
    p_is_groupage IN CRM_LEG_ROAD.IS_GROUPAGE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_ROAD(p_leg_road_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_ROAD(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_ROAD(p_leg_road_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_RAIL
  PROCEDURE SAVE_LEG_RAIL(
    p_leg_rail_id IN OUT CRM_LEG_RAIL.LEG_RAIL_ID%TYPE,
    p_row_version IN OUT CRM_LEG_RAIL.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_RAIL.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_RAIL.QUOTE_VERSION_ID%TYPE,
    p_rail_operator_id IN CRM_LEG_RAIL.RAIL_OPERATOR_ID%TYPE,
    p_origin_terminal_id IN CRM_LEG_RAIL.ORIGIN_TERMINAL_ID%TYPE,
    p_dest_terminal_id IN CRM_LEG_RAIL.DEST_TERMINAL_ID%TYPE,
    p_wagon_type IN CRM_LEG_RAIL.WAGON_TYPE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_RAIL(p_leg_rail_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_RAIL(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_RAIL(p_leg_rail_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_CUSTOMS
  PROCEDURE SAVE_LEG_CUSTOMS(
    p_leg_customs_id IN OUT CRM_LEG_CUSTOMS.LEG_CUSTOMS_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS.QUOTE_VERSION_ID%TYPE,
    p_declaration_type IN CRM_LEG_CUSTOMS.DECLARATION_TYPE%TYPE,
    p_customs_authority IN CRM_LEG_CUSTOMS.CUSTOMS_AUTHORITY%TYPE,
    p_customs_location_id IN CRM_LEG_CUSTOMS.CUSTOMS_LOCATION_ID%TYPE,
    p_clearing_mode IN CRM_LEG_CUSTOMS.CLEARING_MODE%TYPE,
    p_hs_line_count IN CRM_LEG_CUSTOMS.HS_LINE_COUNT%TYPE,
    p_inspection_expected IN CRM_LEG_CUSTOMS.INSPECTION_EXPECTED%TYPE,
    p_bond_required IN CRM_LEG_CUSTOMS.BOND_REQUIRED%TYPE,
    p_permits_required IN CRM_LEG_CUSTOMS.PERMITS_REQUIRED%TYPE,
    p_importer_of_record IN CRM_LEG_CUSTOMS.IMPORTER_OF_RECORD%TYPE,
    p_customer_importer_code IN CRM_LEG_CUSTOMS.CUSTOMER_IMPORTER_CODE%TYPE,
    p_broker_auth_ref IN CRM_LEG_CUSTOMS.BROKER_AUTH_REF%TYPE,
    p_duty_payer IN CRM_LEG_CUSTOMS.DUTY_PAYER%TYPE,
    p_duty_payment_method IN CRM_LEG_CUSTOMS.DUTY_PAYMENT_METHOD%TYPE,
    p_customs_value_basis IN CRM_LEG_CUSTOMS.CUSTOMS_VALUE_BASIS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_CUSTOMS(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_CUSTOMS(p_leg_customs_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_CUSTOMS_LINE
  PROCEDURE SAVE_LEG_CUSTOMS_LINE(
    p_leg_customs_line_id IN OUT CRM_LEG_CUSTOMS_LINE.LEG_CUSTOMS_LINE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_CUSTOMS_LINE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_CUSTOMS_LINE.QUOTE_VERSION_ID%TYPE,
    p_line_no IN CRM_LEG_CUSTOMS_LINE.LINE_NO%TYPE,
    p_hs_code_id IN CRM_LEG_CUSTOMS_LINE.HS_CODE_ID%TYPE,
    p_hs_code_text IN CRM_LEG_CUSTOMS_LINE.HS_CODE_TEXT%TYPE,
    p_description IN CRM_LEG_CUSTOMS_LINE.DESCRIPTION%TYPE,
    p_origin_country_id IN CRM_LEG_CUSTOMS_LINE.ORIGIN_COUNTRY_ID%TYPE,
    p_customs_value IN CRM_LEG_CUSTOMS_LINE.CUSTOMS_VALUE%TYPE,
    p_value_currency_id IN CRM_LEG_CUSTOMS_LINE.VALUE_CURRENCY_ID%TYPE,
    p_duty_rate_pct IN CRM_LEG_CUSTOMS_LINE.DUTY_RATE_PCT%TYPE,
    p_est_duty IN CRM_LEG_CUSTOMS_LINE.EST_DUTY%TYPE,
    p_est_vat IN CRM_LEG_CUSTOMS_LINE.EST_VAT%TYPE,
    p_exemption_code IN CRM_LEG_CUSTOMS_LINE.EXEMPTION_CODE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_CUSTOMS_LINE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_CUSTOMS_LINE(p_leg_customs_line_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_COURIER
  PROCEDURE SAVE_LEG_COURIER(
    p_leg_courier_id IN OUT CRM_LEG_COURIER.LEG_COURIER_ID%TYPE,
    p_row_version IN OUT CRM_LEG_COURIER.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_COURIER.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_COURIER.QUOTE_VERSION_ID%TYPE,
    p_product_type IN CRM_LEG_COURIER.PRODUCT_TYPE%TYPE,
    p_courier_id IN CRM_LEG_COURIER.COURIER_ID%TYPE,
    p_zone_code IN CRM_LEG_COURIER.ZONE_CODE%TYPE,
    p_delivery_speed IN CRM_LEG_COURIER.DELIVERY_SPEED%TYPE,
    p_included_weight_kg IN CRM_LEG_COURIER.INCLUDED_WEIGHT_KG%TYPE,
    p_attempts_included IN CRM_LEG_COURIER.ATTEMPTS_INCLUDED%TYPE,
    p_cash_on_delivery IN CRM_LEG_COURIER.CASH_ON_DELIVERY%TYPE,
    p_volumetric_divisor IN CRM_LEG_COURIER.VOLUMETRIC_DIVISOR%TYPE,
    p_chargeable_weight_kg IN CRM_LEG_COURIER.CHARGEABLE_WEIGHT_KG%TYPE,
    p_delivery_terms IN CRM_LEG_COURIER.DELIVERY_TERMS%TYPE,
    p_duty_risk_buffer_pct IN CRM_LEG_COURIER.DUTY_RISK_BUFFER_PCT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_COURIER(p_leg_courier_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_COURIER(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_COURIER(p_leg_courier_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_WAREHOUSE
  PROCEDURE SAVE_LEG_WAREHOUSE(
    p_leg_warehouse_id IN OUT CRM_LEG_WAREHOUSE.LEG_WAREHOUSE_ID%TYPE,
    p_row_version IN OUT CRM_LEG_WAREHOUSE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_WAREHOUSE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_WAREHOUSE.QUOTE_VERSION_ID%TYPE,
    p_location_id IN CRM_LEG_WAREHOUSE.LOCATION_ID%TYPE,
    p_storage_type IN CRM_LEG_WAREHOUSE.STORAGE_TYPE%TYPE,
    p_space_type IN CRM_LEG_WAREHOUSE.SPACE_TYPE%TYPE,
    p_area_sqm IN CRM_LEG_WAREHOUSE.AREA_SQM%TYPE,
    p_pallet_positions IN CRM_LEG_WAREHOUSE.PALLET_POSITIONS%TYPE,
    p_sku_count IN CRM_LEG_WAREHOUSE.SKU_COUNT%TYPE,
    p_operating_hours IN CRM_LEG_WAREHOUSE.OPERATING_HOURS%TYPE,
    p_integration_required IN CRM_LEG_WAREHOUSE.INTEGRATION_REQUIRED%TYPE,
    p_min_monthly_amount IN CRM_LEG_WAREHOUSE.MIN_MONTHLY_AMOUNT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_WAREHOUSE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_WAREHOUSE(p_leg_warehouse_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_LEG_EQUIPMENT
  PROCEDURE SAVE_LEG_EQUIPMENT(
    p_leg_equipment_id IN OUT CRM_LEG_EQUIPMENT.LEG_EQUIPMENT_ID%TYPE,
    p_row_version IN OUT CRM_LEG_EQUIPMENT.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_LEG_EQUIPMENT.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_LEG_EQUIPMENT.QUOTE_VERSION_ID%TYPE,
    p_equipment_type_id IN CRM_LEG_EQUIPMENT.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_LEG_EQUIPMENT.QUANTITY%TYPE,
    p_ownership IN CRM_LEG_EQUIPMENT.OWNERSHIP%TYPE,
    p_is_overweight IN CRM_LEG_EQUIPMENT.IS_OVERWEIGHT%TYPE,
    p_is_oog IN CRM_LEG_EQUIPMENT.IS_OOG%TYPE,
    p_remarks IN CRM_LEG_EQUIPMENT.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_LEG_EQUIPMENT(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_LEG_EQUIPMENT(p_leg_equipment_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_CHARGE
  PROCEDURE SAVE_QUOTE_CHARGE(
    p_quote_charge_id IN OUT CRM_QUOTE_CHARGE.QUOTE_CHARGE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_CHARGE.ROW_VERSION%TYPE,
    p_quote_leg_id IN CRM_QUOTE_CHARGE.QUOTE_LEG_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_CHARGE.QUOTE_VERSION_ID%TYPE,
    p_seq_no IN CRM_QUOTE_CHARGE.SEQ_NO%TYPE,
    p_charge_code_id IN CRM_QUOTE_CHARGE.CHARGE_CODE_ID%TYPE,
    p_charge_side IN CRM_QUOTE_CHARGE.CHARGE_SIDE%TYPE,
    p_description IN CRM_QUOTE_CHARGE.DESCRIPTION%TYPE,
    p_basis IN CRM_QUOTE_CHARGE.BASIS%TYPE,
    p_rate_period IN CRM_QUOTE_CHARGE.RATE_PERIOD%TYPE,
    p_equipment_type_id IN CRM_QUOTE_CHARGE.EQUIPMENT_TYPE_ID%TYPE,
    p_quantity IN CRM_QUOTE_CHARGE.QUANTITY%TYPE,
    p_buy_rate IN CRM_QUOTE_CHARGE.BUY_RATE%TYPE,
    p_buy_currency_id IN CRM_QUOTE_CHARGE.BUY_CURRENCY_ID%TYPE,
    p_buy_min_amount IN CRM_QUOTE_CHARGE.BUY_MIN_AMOUNT%TYPE,
    p_vendor_id IN CRM_QUOTE_CHARGE.VENDOR_ID%TYPE,
    p_buy_source IN CRM_QUOTE_CHARGE.BUY_SOURCE%TYPE,
    p_buy_source_ref IN CRM_QUOTE_CHARGE.BUY_SOURCE_REF%TYPE,
    p_sell_rate IN CRM_QUOTE_CHARGE.SELL_RATE%TYPE,
    p_sell_currency_id IN CRM_QUOTE_CHARGE.SELL_CURRENCY_ID%TYPE,
    p_sell_min_amount IN CRM_QUOTE_CHARGE.SELL_MIN_AMOUNT%TYPE,
    p_sell_source IN CRM_QUOTE_CHARGE.SELL_SOURCE%TYPE,
    p_sell_source_ref IN CRM_QUOTE_CHARGE.SELL_SOURCE_REF%TYPE,
    p_tax_code_id IN CRM_QUOTE_CHARGE.TAX_CODE_ID%TYPE,
    p_charge_category IN CRM_QUOTE_CHARGE.CHARGE_CATEGORY%TYPE,
    p_billing_behaviour IN CRM_QUOTE_CHARGE.BILLING_BEHAVIOUR%TYPE,
    p_is_pass_through IN CRM_QUOTE_CHARGE.IS_PASS_THROUGH%TYPE,
    p_price_display IN CRM_QUOTE_CHARGE.PRICE_DISPLAY%TYPE,
    p_bundle_group IN CRM_QUOTE_CHARGE.BUNDLE_GROUP%TYPE,
    p_charge_status IN CRM_QUOTE_CHARGE.CHARGE_STATUS%TYPE,
    p_freight_terms IN CRM_QUOTE_CHARGE.FREIGHT_TERMS%TYPE,
    p_buy_amount IN CRM_QUOTE_CHARGE.BUY_AMOUNT%TYPE,
    p_sell_amount IN CRM_QUOTE_CHARGE.SELL_AMOUNT%TYPE,
    p_buy_amount_base IN CRM_QUOTE_CHARGE.BUY_AMOUNT_BASE%TYPE,
    p_sell_amount_base IN CRM_QUOTE_CHARGE.SELL_AMOUNT_BASE%TYPE,
    p_tax_amount IN CRM_QUOTE_CHARGE.TAX_AMOUNT%TYPE,
    p_margin_base IN CRM_QUOTE_CHARGE.MARGIN_BASE%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_CHARGE(p_quote_leg_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_CHARGE(p_quote_charge_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_TERM
  PROCEDURE SAVE_QUOTE_TERM(
    p_quote_term_id IN OUT CRM_QUOTE_TERM.QUOTE_TERM_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_TERM.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_TERM.QUOTE_VERSION_ID%TYPE,
    p_term_template_id IN CRM_QUOTE_TERM.TERM_TEMPLATE_ID%TYPE,
    p_term_category IN CRM_QUOTE_TERM.TERM_CATEGORY%TYPE,
    p_term_text IN CRM_QUOTE_TERM.TERM_TEXT%TYPE,
    p_sort_no IN CRM_QUOTE_TERM.SORT_NO%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_TERM(p_quote_term_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_TERM(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE DELETE_QUOTE_TERM(p_quote_term_id IN NUMBER, p_row_version IN NUMBER, p_user_id IN NUMBER);

  -- CRM_QUOTE_STATUS_HISTORY
  PROCEDURE SAVE_QUOTE_STATUS_HISTORY(
    p_quote_status_history_id IN OUT CRM_QUOTE_STATUS_HISTORY.QUOTE_STATUS_HISTORY_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_STATUS_HISTORY.ROW_VERSION%TYPE,
    p_quote_header_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_HEADER_ID%TYPE,
    p_quote_version_id IN CRM_QUOTE_STATUS_HISTORY.QUOTE_VERSION_ID%TYPE,
    p_status_level IN CRM_QUOTE_STATUS_HISTORY.STATUS_LEVEL%TYPE,
    p_from_status IN CRM_QUOTE_STATUS_HISTORY.FROM_STATUS%TYPE,
    p_to_status IN CRM_QUOTE_STATUS_HISTORY.TO_STATUS%TYPE,
    p_changed_at IN CRM_QUOTE_STATUS_HISTORY.CHANGED_AT%TYPE,
    p_remarks IN CRM_QUOTE_STATUS_HISTORY.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_STATUS_HISTORY(p_quote_status_history_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_STATUS_HISTORY(p_quote_header_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_APPROVAL
  PROCEDURE SAVE_QUOTE_APPROVAL(
    p_quote_approval_id IN OUT CRM_QUOTE_APPROVAL.QUOTE_APPROVAL_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_APPROVAL.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_APPROVAL.QUOTE_VERSION_ID%TYPE,
    p_approval_rule_id IN CRM_QUOTE_APPROVAL.APPROVAL_RULE_ID%TYPE,
    p_step_no IN CRM_QUOTE_APPROVAL.STEP_NO%TYPE,
    p_required_role_id IN CRM_QUOTE_APPROVAL.REQUIRED_ROLE_ID%TYPE,
    p_assigned_to_id IN CRM_QUOTE_APPROVAL.ASSIGNED_TO_ID%TYPE,
    p_trigger_reason IN CRM_QUOTE_APPROVAL.TRIGGER_REASON%TYPE,
    p_decision IN CRM_QUOTE_APPROVAL.DECISION%TYPE,
    p_decided_by_id IN CRM_QUOTE_APPROVAL.DECIDED_BY_ID%TYPE,
    p_decided_at IN CRM_QUOTE_APPROVAL.DECIDED_AT%TYPE,
    p_decision_comment IN CRM_QUOTE_APPROVAL.DECISION_COMMENT%TYPE,
    p_department_id IN CRM_QUOTE_APPROVAL.DEPARTMENT_ID%TYPE,
    p_scope_text IN CRM_QUOTE_APPROVAL.SCOPE_TEXT%TYPE,
    p_scope_sell_base IN CRM_QUOTE_APPROVAL.SCOPE_SELL_BASE%TYPE,
    p_scope_margin_base IN CRM_QUOTE_APPROVAL.SCOPE_MARGIN_BASE%TYPE,
    p_on_behalf_of_id IN CRM_QUOTE_APPROVAL.ON_BEHALF_OF_ID%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_APPROVAL(p_quote_approval_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_APPROVAL(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_DOCUMENT
  PROCEDURE SAVE_QUOTE_DOCUMENT(
    p_quote_document_id IN OUT CRM_QUOTE_DOCUMENT.QUOTE_DOCUMENT_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_DOCUMENT.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_DOCUMENT.QUOTE_VERSION_ID%TYPE,
    p_doc_type IN CRM_QUOTE_DOCUMENT.DOC_TYPE%TYPE,
    p_file_ref IN CRM_QUOTE_DOCUMENT.FILE_REF%TYPE,
    p_sent_to IN CRM_QUOTE_DOCUMENT.SENT_TO%TYPE,
    p_sent_at IN CRM_QUOTE_DOCUMENT.SENT_AT%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_DOCUMENT(p_quote_document_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_DOCUMENT(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- CRM_QUOTE_ACCEPTANCE
  PROCEDURE SAVE_QUOTE_ACCEPTANCE(
    p_quote_acceptance_id IN OUT CRM_QUOTE_ACCEPTANCE.QUOTE_ACCEPTANCE_ID%TYPE,
    p_row_version IN OUT CRM_QUOTE_ACCEPTANCE.ROW_VERSION%TYPE,
    p_quote_version_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_VERSION_ID%TYPE,
    p_quote_option_id IN CRM_QUOTE_ACCEPTANCE.QUOTE_OPTION_ID%TYPE,
    p_accepted_by_name IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_BY_NAME%TYPE,
    p_acceptance_channel IN CRM_QUOTE_ACCEPTANCE.ACCEPTANCE_CHANNEL%TYPE,
    p_customer_po_ref IN CRM_QUOTE_ACCEPTANCE.CUSTOMER_PO_REF%TYPE,
    p_accepted_at IN CRM_QUOTE_ACCEPTANCE.ACCEPTED_AT%TYPE,
    p_remarks IN CRM_QUOTE_ACCEPTANCE.REMARKS%TYPE,
    p_user_id IN NUMBER);
  PROCEDURE GET_QUOTE_ACCEPTANCE(p_quote_acceptance_id IN NUMBER, p_cur OUT SYS_REFCURSOR);
  PROCEDURE LIST_QUOTE_ACCEPTANCE(p_quote_version_id IN NUMBER, p_cur OUT SYS_REFCURSOR);

  -- Whole version in one round trip: header row plus every child collection.
  PROCEDURE GET_VERSION_BUNDLE(
    p_quote_version_id IN NUMBER,
    p_version_cur OUT SYS_REFCURSOR,
    p_options_cur OUT SYS_REFCURSOR,
    p_cargo_cur OUT SYS_REFCURSOR,
    p_legs_cur OUT SYS_REFCURSOR,
    p_air_cur OUT SYS_REFCURSOR,
    p_ocean_cur OUT SYS_REFCURSOR,
    p_road_cur OUT SYS_REFCURSOR,
    p_rail_cur OUT SYS_REFCURSOR,
    p_customs_cur OUT SYS_REFCURSOR,
    p_customs_lines_cur OUT SYS_REFCURSOR,
    p_courier_cur OUT SYS_REFCURSOR,
    p_warehouse_cur OUT SYS_REFCURSOR,
    p_equipment_cur OUT SYS_REFCURSOR,
    p_charges_cur OUT SYS_REFCURSOR,
    p_terms_cur OUT SYS_REFCURSOR,
    p_approvals_cur OUT SYS_REFCURSOR);
  -- Copy a version with all options, legs, details and charges into a new DRAFT version.
  PROCEDURE CLONE_VERSION(
    p_source_version_id IN NUMBER,
    p_new_version_no    IN NUMBER,
    p_revision_reason   IN VARCHAR2,
    p_user_id           IN NUMBER,
    p_new_version_id    OUT NUMBER);

  -- Quote search for the list screen: header + customer + current version summary.
  PROCEDURE SEARCH_QUOTES(
    p_legal_entity_id IN NUMBER,
    p_customer_id     IN NUMBER,
    p_header_status   IN VARCHAR2,
    p_owner_user_id   IN NUMBER,
    p_text            IN VARCHAR2,
    p_from_date       IN DATE,
    p_to_date         IN DATE,
    p_quotation_type_id IN NUMBER,
    p_cur             OUT SYS_REFCURSOR);

  -- Lifecycle setters. The business layer decides which transition is allowed;
  -- the database only refuses to unfreeze a sent version and keeps the status history.
  PROCEDURE SET_VERSION_STATUS(
    p_quote_version_id IN NUMBER,
    p_version_status   IN VARCHAR2,
    p_approval_status  IN VARCHAR2,
    p_sent_to          IN VARCHAR2,
    p_remarks          IN VARCHAR2,
    p_user_id          IN NUMBER);

  PROCEDURE SET_HEADER_STATUS(
    p_quote_header_id     IN NUMBER,
    p_header_status       IN VARCHAR2,
    p_current_version_id  IN NUMBER,
    p_approved_version_id IN NUMBER,
    p_lost_reason         IN VARCHAR2,
    p_lost_remarks        IN VARCHAR2,
    p_competitor_name     IN VARCHAR2,
    p_cancel_reason       IN VARCHAR2,
    p_handover_job_ref    IN VARCHAR2,
    p_remarks             IN VARCHAR2,
    p_user_id             IN NUMBER);

  -- Totals are calculated in the business layer and stored here (draft versions only).
  PROCEDURE UPDATE_VERSION_TOTALS(
    p_quote_version_id        IN NUMBER,
    p_total_buy_base          IN NUMBER,
    p_total_sell_base         IN NUMBER,
    p_total_pass_through_base IN NUMBER,
    p_margin_base             IN NUMBER,
    p_margin_pct              IN NUMBER,
    p_total_sell_quote_ccy    IN NUMBER,
    p_total_tax_quote_ccy     IN NUMBER,
    p_monthly_sell_quote_ccy  IN NUMBER,
    p_one_off_sell_quote_ccy  IN NUMBER,
    p_selected_option_id      IN NUMBER,
    p_user_id                 IN NUMBER);

  -- Every pending step of the versions waiting for approval; the API works out who may decide which.
  PROCEDURE LIST_PENDING_APPROVALS(p_cur OUT SYS_REFCURSOR);

  -- Sent or countered versions whose validity has ended (picked up by the nightly expiry job).
  PROCEDURE LIST_VERSIONS_TO_EXPIRE(p_legal_entity_id IN NUMBER, p_as_of IN DATE, p_cur OUT SYS_REFCURSOR);

END CRM_QUOTE_PKG;
/

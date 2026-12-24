// Generated from the CRM_ schema. Mirrors the API JSON (camelCase).

export interface Audited {
  createdById?: number;
  createdAt?: string;
  updatedById?: number | null;
  updatedAt?: string | null;
  rowVersion?: number;
}

export interface Country extends Audited {
  countryId?: number | null;
  countryCode: string;
  countryName: string;
  isGcc?: boolean;
  isActive?: boolean;
}

export interface Currency extends Audited {
  currencyId?: number | null;
  currencyCode: string;
  currencyName: string;
  decimalPlaces?: number;
  isActive?: boolean;
}

export interface LegalEntity extends Audited {
  legalEntityId?: number | null;
  entityCode: string;
  entityName: string;
  countryId: number;
  baseCurrencyId: number;
  timeZone: string;
  vatRegNo?: string | null;
  tradeLicenceNo?: string | null;
  customsBrokerLicenceNo?: string | null;
  iataAgentCode?: string | null;
  fiataMemberNo?: string | null;
  einvoiceProfile?: string | null;
  addressText?: string | null;
  isActive?: boolean;
}

export interface EntityCurrency extends Audited {
  entityCurrencyId?: number | null;
  legalEntityId: number;
  currencyId: number;
  isDefault?: boolean;
}

export interface Branch extends Audited {
  branchId?: number | null;
  legalEntityId: number;
  branchCode: string;
  branchName: string;
  city?: string | null;
  isActive?: boolean;
}

export interface Location extends Audited {
  locationId?: number | null;
  locationCode: string;
  locationName: string;
  countryId: number;
  locationType: 'SEAPORT' | 'AIRPORT' | 'ICD' | 'RAIL_TERMINAL' | 'BORDER_POST' | 'CITY' | 'WAREHOUSE' | 'FREE_ZONE';
  iataCode?: string | null;
  isActive?: boolean;
}

export interface ServiceType extends Audited {
  serviceTypeId?: number | null;
  serviceCode: string;
  serviceName: string;
  modeGroup: 'AIR' | 'OCEAN' | 'ROAD' | 'RAIL' | 'CUSTOMS' | 'COURIER' | 'WAREHOUSE' | 'INSURANCE' | 'GENERAL';
  volumetricDivisor?: number | null;
  cbmToKgFactor?: number | null;
  defaultBasis?: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM' | null;
  sortNo?: number;
  isActive?: boolean;
}

export interface EquipmentType extends Audited {
  equipmentTypeId?: number | null;
  equipmentCode: string;
  equipmentName: string;
  isoCode?: string | null;
  equipmentClass: 'CONTAINER' | 'TRUCK' | 'WAGON' | 'ULD';
  teuFactor?: number | null;
  maxPayloadKg?: number | null;
  isReefer?: boolean;
  isActive?: boolean;
}

export interface PackageType extends Audited {
  packageTypeId?: number | null;
  packageCode: string;
  packageName: string;
  isActive?: boolean;
}

export interface Incoterm extends Audited {
  incotermId?: number | null;
  incotermCode: string;
  incotermName: string;
  sellerPaysExportClearance?: boolean;
  sellerPaysMainCarriage?: boolean;
  sellerPaysDestination?: boolean;
  sellerPaysImportClearance?: boolean;
  sellerPaysDuties?: boolean;
  riskTransferPoint?: string | null;
  isActive?: boolean;
}

export interface TaxCode extends Audited {
  taxCodeId?: number | null;
  code: string;
  taxName: string;
  countryId?: number | null;
  ratePct?: number;
  taxTreatment: 'STANDARD' | 'ZERO' | 'EXEMPT' | 'OUT_OF_SCOPE';
  effectiveFrom: string;
  effectiveTo?: string | null;
  isActive?: boolean;
}

export interface TaxRule extends Audited {
  taxRuleId?: number | null;
  countryId: number;
  chargeCategory?: 'FREIGHT' | 'ORIGIN' | 'DESTINATION' | 'CUSTOMS' | 'SURCHARGE' | 'PASS_THROUGH' | 'DOCUMENT' | 'OTHER' | null;
  serviceTypeId?: number | null;
  placeOfSupply?: 'ANY' | 'INTERNATIONAL' | 'ORIGIN' | 'DESTINATION' | 'LOCAL';
  customerVatStatus?: 'ANY' | 'REGISTERED' | 'UNREGISTERED';
  taxCodeId: number;
  priorityNo?: number;
  isActive?: boolean;
}

export interface ChargeCode extends Audited {
  chargeCodeId?: number | null;
  code: string;
  chargeName: string;
  defaultBasis?: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM' | null;
  isSideRequired?: boolean;
  chargeCategory: 'FREIGHT' | 'ORIGIN' | 'DESTINATION' | 'CUSTOMS' | 'SURCHARGE' | 'PASS_THROUGH' | 'DOCUMENT' | 'OTHER';
  defaultBilling?: 'MARGIN' | 'AT_COST' | 'DISBURSEMENT';
  defaultTaxCodeId?: number | null;
  isPassThrough?: boolean;
  glRevenueAccount?: string | null;
  glCostAccount?: string | null;
  applicableServices?: string | null;
  isActive?: boolean;
}

export interface QuotationType extends Audited {
  quotationTypeId?: number | null;
  typeCode: string;
  typeName: string;
  description?: string | null;
  isFreight?: boolean;
  sortNo: number;
  isActive?: boolean;
}

export interface QuotationTypeService extends Audited {
  quotationTypeServiceId?: number | null;
  quotationTypeId: number;
  serviceTypeId: number;
  displayName?: string | null;
  sortNo: number;
}

export interface QuotationTypeCharge extends Audited {
  quotationTypeChargeId?: number | null;
  quotationTypeId: number;
  chargeCodeId: number;
  displayName?: string | null;
  defaultBasis?: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM' | null;
  isProviderCost?: boolean;
  sortNo: number;
}

export interface HsCode extends Audited {
  hsCodeId?: number | null;
  code: string;
  description: string;
  countryId?: number | null;
  dutyRatePct?: number | null;
  isRestricted?: boolean;
  isProhibited?: boolean;
  permitAuthority?: string | null;
  isActive?: boolean;
}

export interface FxRate extends Audited {
  fxRateId?: number | null;
  fromCurrencyId: number;
  toCurrencyId: number;
  rateDate: string;
  rate: number;
  rateSource: 'CBUAE' | 'SAMA' | 'BANK' | 'MANUAL';
  bufferPct?: number;
}

export interface TermTemplate extends Audited {
  termTemplateId?: number | null;
  termCode: string;
  termCategory: 'INCLUSION' | 'EXCLUSION' | 'CONDITION' | 'VALIDITY' | 'FX' | 'LIABILITY' | 'PAYMENT';
  serviceTypeId?: number | null;
  quotationTypeId?: number | null;
  legalEntityId?: number | null;
  termText: string;
  sortNo?: number;
  isDefault?: boolean;
  isActive?: boolean;
}

export interface MarginPolicy extends Audited {
  marginPolicyId?: number | null;
  legalEntityId: number;
  serviceTypeId: number;
  quoteType?: 'ANY' | 'SPOT' | 'CONTRACT' | 'TENDER';
  quotationTypeId?: number | null;
  customerSegment?: string | null;
  targetMarginPct: number;
  floorMarginPct: number;
  minMarginAmount?: number | null;
  defaultValidityDays: number;
  validFrom: string;
  validTo?: string | null;
  isActive?: boolean;
}

export interface Role extends Audited {
  roleId?: number | null;
  roleCode: string;
  roleName: string;
  rankNo: number;
  canApprove?: boolean;
  canSeeBuyRates?: boolean;
  isActive?: boolean;
}

export interface ApprovalRule extends Audited {
  approvalRuleId?: number | null;
  ruleCode: string;
  ruleName: string;
  conditionType: 'ALWAYS' | 'MARGIN_BELOW_TARGET' | 'MARGIN_BELOW_FLOOR' | 'MIN_MARGIN_AMOUNT' | 'CREDIT_LIMIT_BREACH' | 'MANUAL_BUY_RATE' | 'VALIDITY_EXCEEDED' | 'PAYMENT_TERMS_EXCEEDED';
  thresholdValue?: number | null;
  approverType: 'LINE_MANAGER' | 'ROLE' | 'DEPARTMENT';
  requiredRoleId?: number | null;
  stepNo: number;
  legalEntityId?: number | null;
  isActive?: boolean;
}

export interface DocSequence extends Audited {
  docSequenceId?: number | null;
  legalEntityId: number;
  docType: 'QUOTE' | 'CONTRACT' | 'RFQ' | 'RATE_BATCH' | 'PARTY';
  prefix: string;
  seqYear: number;
  lastNo?: number;
  padLength?: number;
}

export interface AppUser extends Audited {
  appUserId?: number | null;
  loginName: string;
  fullName: string;
  email?: string | null;
  legalEntityId: number;
  branchId?: number | null;
  lineManagerId?: number | null;
  isActive?: boolean;
}

export interface UserRole extends Audited {
  userRoleId?: number | null;
  appUserId: number;
  roleId: number;
  legalEntityId: number;
  validFrom: string;
  validTo?: string | null;
  delegatedFromId?: number | null;
}

export interface Party extends Audited {
  partyId?: number | null;
  partyCode: string;
  partyName: string;
  partyType?: 'COMPANY' | 'INDIVIDUAL';
  isCustomer?: boolean;
  isVendor?: boolean;
  isAgent?: boolean;
  isCarrier?: boolean;
  customerSegment?: 'DIRECT' | 'AGENT' | 'FORWARDER' | 'KEY_ACCOUNT' | null;
  countryId?: number | null;
  tradeLicenceNo?: string | null;
  vatRegNo?: string | null;
  importerCode?: string | null;
  importerCodeExpiry?: string | null;
  brokerAuthRef?: string | null;
  brokerAuthExpiry?: string | null;
  scacCode?: string | null;
  iataPrefix?: string | null;
  creditTermsDays?: number | null;
  creditLimit?: number | null;
  creditCurrencyId?: number | null;
  outstandingAmount?: number | null;
  defaultCurrencyId?: number | null;
  partyStatus?: 'PROSPECT' | 'ACTIVE' | 'BLOCKED' | 'INACTIVE';
  addressText?: string | null;
  ownerUserId?: number | null;
}

export interface Contact extends Audited {
  contactId?: number | null;
  partyId: number;
  contactName: string;
  email?: string | null;
  phone?: string | null;
  jobTitle?: string | null;
  isPrimary?: boolean;
  isActive?: boolean;
}

export interface Lead extends Audited {
  leadId?: number | null;
  leadSource?: string | null;
  companyName: string;
  contactName?: string | null;
  email?: string | null;
  phone?: string | null;
  ownerUserId?: number | null;
  leadStatus?: 'NEW' | 'QUALIFIED' | 'DISQUALIFIED' | 'CONVERTED';
  convertedPartyId?: number | null;
  notes?: string | null;
}

export interface Opportunity extends Audited {
  opportunityId?: number | null;
  opportunityNo?: string | null;
  partyId: number;
  leadId?: number | null;
  ownerUserId?: number | null;
  stage?: 'PROSPECTING' | 'QUALIFICATION' | 'QUOTING' | 'NEGOTIATION' | 'WON' | 'LOST';
  tradeLanes?: string | null;
  estMonthlyVolume?: string | null;
  estRevenue?: number | null;
  estRevenueCurrencyId?: number | null;
  expectedCloseDate?: string | null;
  notes?: string | null;
}

export interface Activity extends Audited {
  activityId?: number | null;
  linkType: 'LEAD' | 'OPPORTUNITY' | 'QUOTE' | 'PARTY';
  linkId: number;
  activityType: 'CALL' | 'VISIT' | 'EMAIL' | 'MEETING' | 'NOTE';
  activityDate: string;
  subject?: string | null;
  notes?: string | null;
  ownerUserId?: number | null;
}

export interface FxSnapshot extends Audited {
  fxSnapshotId?: number | null;
  baseCurrencyId: number;
  rateSource: string;
  takenAt: string;
  remarks?: string | null;
}

export interface FxSnapshotRate extends Audited {
  fxSnapshotRateId?: number | null;
  fxSnapshotId: number;
  currencyId: number;
  rateToBase: number;
  bufferPct?: number;
}

export interface QuoteHeader extends Audited {
  quoteHeaderId?: number | null;
  quoteNo: string;
  legalEntityId: number;
  branchId?: number | null;
  opportunityId?: number | null;
  customerId: number;
  contactId?: number | null;
  salespersonId?: number | null;
  ownerUserId: number;
  quoteType?: 'SPOT' | 'CONTRACT' | 'TENDER';
  quotationTypeId: number;
  direction: 'IMPORT' | 'EXPORT' | 'CROSS_TRADE' | 'DOMESTIC';
  serviceScope?: string | null;
  customerRef?: string | null;
  enquiryChannel?: 'EMAIL' | 'PHONE' | 'PORTAL' | 'WALK_IN' | 'CRM' | 'TENDER' | null;
  enquiryReceivedAt?: string | null;
  headerStatus?: 'OPEN' | 'IN_PREPARATION' | 'QUOTED' | 'NEGOTIATING' | 'WON' | 'HANDED_OVER' | 'LOST' | 'EXPIRED' | 'CANCELLED';
  currentVersionId?: number | null;
  approvedVersionId?: number | null;
  lostReason?: 'PRICE' | 'TRANSIT_TIME' | 'SERVICE' | 'NO_RESPONSE' | 'CUSTOMER_CANCELLED' | 'COMPETITOR' | 'OTHER' | null;
  lostRemarks?: string | null;
  competitorName?: string | null;
  cancelReason?: 'CUSTOMER_WITHDREW' | 'NO_CAPACITY' | 'COMPLIANCE' | 'CREDIT' | 'DUPLICATE' | 'OTHER' | null;
  handoverJobRef?: string | null;
  handedOverAt?: string | null;
}

export interface QuoteVersion extends Audited {
  quoteVersionId?: number | null;
  quoteHeaderId: number;
  versionNo: number;
  parentVersionId?: number | null;
  revisionReason?: string | null;
  incotermId?: number | null;
  incotermPlace?: string | null;
  quoteCurrencyId: number;
  validFrom: string;
  validTo: string;
  validityBasis?: 'QUOTE_DATE' | 'CARGO_READY' | 'VESSEL_SAILING';
  cargoReadyDate?: string | null;
  paymentTermsDays?: number | null;
  termMonths?: number | null;
  priceModel?: 'OPEN_BOOK' | 'FIXED_PRICE' | null;
  managementScope?: string | null;
  shipperId?: number | null;
  consigneeId?: number | null;
  notifyPartyId?: number | null;
  fxSnapshotId?: number | null;
  remarks?: string | null;
  totalBuyBase?: number | null;
  totalSellBase?: number | null;
  totalPassThroughBase?: number | null;
  marginBase?: number | null;
  marginPct?: number | null;
  totalSellQuoteCcy?: number | null;
  totalTaxQuoteCcy?: number | null;
  monthlySellQuoteCcy?: number | null;
  oneOffSellQuoteCcy?: number | null;
  selectedOptionId?: number | null;
  versionStatus?: 'DRAFT' | 'PENDING_APPROVAL' | 'RELEASED' | 'SENT' | 'COUNTERED' | 'SUPERSEDED' | 'ACCEPTED' | 'DECLINED' | 'EXPIRED' | 'WITHDRAWN';
  approvalStatus?: 'NOT_SUBMITTED' | 'PENDING' | 'APPROVED' | 'REJECTED' | 'RETURNED' | 'NOT_REQUIRED';
  isFrozen?: boolean;
  submittedAt?: string | null;
  releasedAt?: string | null;
  sentAt?: string | null;
  sentTo?: string | null;
  customerResponseAt?: string | null;
}

export interface QuoteOption extends Audited {
  quoteOptionId?: number | null;
  quoteVersionId: number;
  optionCode: string;
  optionLabel?: string | null;
  transitDays?: number | null;
  routingSummary?: string | null;
  isSelected?: boolean;
  sortNo?: number;
  totalBuyBase?: number | null;
  totalSellBase?: number | null;
  marginBase?: number | null;
  marginPct?: number | null;
}

export interface QuoteCargoLine extends Audited {
  quoteCargoLineId?: number | null;
  quoteVersionId: number;
  lineNo: number;
  commodity: string;
  hsCodeId?: number | null;
  packageCount?: number | null;
  packageTypeId?: number | null;
  lengthCm?: number | null;
  widthCm?: number | null;
  heightCm?: number | null;
  grossWeightKg?: number | null;
  volumeCbm?: number | null;
  isStackable?: boolean;
  isDg?: boolean;
  dgClass?: string | null;
  unNo?: string | null;
  tempMinC?: number | null;
  tempMaxC?: number | null;
  cargoValue?: number | null;
  cargoValueCurrencyId?: number | null;
}

export interface QuoteLeg extends Audited {
  quoteLegId?: number | null;
  quoteVersionId: number;
  quoteOptionId: number;
  seqNo: number;
  serviceTypeId: number;
  parentLegId?: number | null;
  originLocationId?: number | null;
  destinationLocationId?: number | null;
  pickupAddress?: string | null;
  deliveryAddress?: string | null;
  responsibilitySide?: 'ORIGIN' | 'MAIN' | 'DESTINATION' | null;
  legCountryId?: number | null;
  legBranchId?: number | null;
  estTransitDays?: number | null;
  preferredVendorId?: number | null;
  chargeableQty?: number | null;
  chargeableUom?: 'KG' | 'CBM' | 'WM' | 'CONTAINER' | 'TRUCK' | 'SHIPMENT' | null;
  issueHouseDoc?: boolean;
  houseDocType?: 'HBL' | 'HAWB' | 'FCR' | 'CMR' | 'CIM' | 'SMGS' | null;
  masterDocType?: 'MBL' | 'MAWB' | null;
  consolidationType?: 'DIRECT' | 'CONSOL' | null;
  legBuyBase?: number | null;
  legSellBase?: number | null;
  remarks?: string | null;
  departmentId?: number | null;
}

export interface LegAir extends Audited {
  legAirId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  airlineId?: number | null;
  routing?: string | null;
  serviceLevel?: 'EXPRESS' | 'STANDARD' | 'DEFERRED' | 'CONSOLIDATION' | null;
  volumetricDivisor?: number;
  actualWeightKg?: number | null;
  volumeWeightKg?: number | null;
  chargeableWeightKg?: number | null;
  weightBreak?: string | null;
}

export interface LegOcean extends Audited {
  legOceanId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  carrierId?: number | null;
  polId?: number | null;
  podId?: number | null;
  finalDeliveryId?: number | null;
  transhipmentPortId?: number | null;
  serviceContractNo?: string | null;
  freeDaysDetention?: number | null;
  freeDaysDemurrage?: number | null;
  freeDaysCombined?: number | null;
  revenueTons?: number | null;
  sailingFrequency?: string | null;
  cutoffNote?: string | null;
}

export interface LegRoad extends Audited {
  legRoadId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  truckTypeId?: number | null;
  borderCrossings?: string | null;
  transitPermitRequired?: boolean;
  distanceKm?: number | null;
  dropCount?: number;
  isGroupage?: boolean;
}

export interface LegRail extends Audited {
  legRailId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  railOperatorId?: number | null;
  originTerminalId?: number | null;
  destTerminalId?: number | null;
  wagonType?: string | null;
}

export interface LegCustoms extends Audited {
  legCustomsId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  declarationType: 'IMPORT' | 'EXPORT' | 'TRANSIT' | 'RE_EXPORT' | 'TEMPORARY_ADMISSION' | 'FREE_ZONE';
  customsAuthority?: string | null;
  customsLocationId?: number | null;
  clearingMode?: 'SEA' | 'AIR' | 'LAND' | 'COURIER' | null;
  hsLineCount?: number | null;
  inspectionExpected?: boolean;
  bondRequired?: boolean;
  permitsRequired?: string | null;
  importerOfRecord?: 'CUSTOMER_CODE' | 'OWN_CODE' | 'COURIER_CONSOLIDATED';
  customerImporterCode?: string | null;
  brokerAuthRef?: string | null;
  dutyPayer?: 'CONSIGNEE' | 'SHIPPER' | 'FORWARDER_ACCOUNT' | null;
  dutyPaymentMethod?: 'CUSTOMER_ACCOUNT' | 'OUR_DEPOSIT' | 'OUR_CREDIT' | null;
  customsValueBasis?: 'CIF' | 'FOB_PLUS_FREIGHT' | 'TRANSACTION' | null;
}

export interface LegCustomsLine extends Audited {
  legCustomsLineId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  lineNo: number;
  hsCodeId?: number | null;
  hsCodeText?: string | null;
  description?: string | null;
  originCountryId?: number | null;
  customsValue?: number | null;
  valueCurrencyId?: number | null;
  dutyRatePct?: number | null;
  estDuty?: number | null;
  estVat?: number | null;
  exemptionCode?: string | null;
}

export interface LegCourier extends Audited {
  legCourierId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  productType: 'DOCUMENT' | 'PARCEL' | 'HEAVY';
  courierId?: number | null;
  zoneCode?: string | null;
  deliverySpeed?: 'SAME_DAY' | 'NEXT_DAY' | 'STANDARD' | null;
  includedWeightKg?: number | null;
  attemptsIncluded?: number | null;
  cashOnDelivery?: boolean;
  volumetricDivisor?: number;
  chargeableWeightKg?: number | null;
  deliveryTerms?: 'DAP' | 'DDP';
  dutyRiskBufferPct?: number | null;
}

export interface LegWarehouse extends Audited {
  legWarehouseId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  locationId?: number | null;
  storageType?: 'AMBIENT' | 'TEMP_CONTROLLED' | 'DANGEROUS_GOODS' | 'OPEN_YARD';
  spaceType?: 'SHARED' | 'DEDICATED';
  areaSqm?: number | null;
  palletPositions?: number | null;
  skuCount?: number | null;
  operatingHours?: string | null;
  integrationRequired?: boolean;
  minMonthlyAmount?: number | null;
}

export interface LegEquipment extends Audited {
  legEquipmentId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  equipmentTypeId: number;
  quantity: number;
  ownership?: 'COC' | 'SOC';
  isOverweight?: boolean;
  isOog?: boolean;
  remarks?: string | null;
}

export interface QuoteCharge extends Audited {
  quoteChargeId?: number | null;
  quoteLegId: number;
  quoteVersionId: number;
  seqNo?: number;
  chargeCodeId: number;
  chargeSide?: 'ORIGIN' | 'DESTINATION' | null;
  description?: string | null;
  basis: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM';
  ratePeriod?: 'DAY' | 'WEEK' | 'MONTH' | 'ONCE' | null;
  equipmentTypeId?: number | null;
  quantity?: number;
  buyRate?: number | null;
  buyCurrencyId?: number | null;
  buyMinAmount?: number | null;
  vendorId?: number | null;
  buySource?: 'CONTRACT' | 'IMPORT_BATCH' | 'VENDOR_RFQ' | 'TARIFF' | 'MANUAL' | 'ESTIMATE' | null;
  buySourceRef?: string | null;
  sellRate?: number | null;
  sellCurrencyId: number;
  sellMinAmount?: number | null;
  sellSource?: 'CONTRACT' | 'TARIFF' | 'MARKUP' | 'MANUAL' | null;
  sellSourceRef?: string | null;
  taxCodeId?: number | null;
  chargeCategory: 'FREIGHT' | 'ORIGIN' | 'DESTINATION' | 'CUSTOMS' | 'SURCHARGE' | 'PASS_THROUGH' | 'DOCUMENT' | 'OTHER';
  billingBehaviour?: 'MARGIN' | 'AT_COST' | 'DISBURSEMENT';
  isPassThrough?: boolean;
  priceDisplay?: 'ITEMISED' | 'BUNDLED' | 'HIDDEN';
  bundleGroup?: string | null;
  chargeStatus?: 'INCLUDED' | 'OPTIONAL' | 'SUBJECT_TO' | 'AT_ACTUALS';
  freightTerms?: 'PREPAID' | 'COLLECT' | null;
  buyAmount?: number | null;
  sellAmount?: number | null;
  buyAmountBase?: number | null;
  sellAmountBase?: number | null;
  taxAmount?: number | null;
  marginBase?: number | null;
}

export interface QuoteTerm extends Audited {
  quoteTermId?: number | null;
  quoteVersionId: number;
  termTemplateId?: number | null;
  termCategory?: string | null;
  termText: string;
  sortNo?: number;
}

export interface QuoteStatusHistory extends Audited {
  quoteStatusHistoryId?: number | null;
  quoteHeaderId: number;
  quoteVersionId?: number | null;
  statusLevel: 'HEADER' | 'VERSION';
  fromStatus?: string | null;
  toStatus: string;
  changedAt: string;
  remarks?: string | null;
}

export interface QuoteApproval extends Audited {
  quoteApprovalId?: number | null;
  quoteVersionId: number;
  approvalRuleId?: number | null;
  stepNo: number;
  requiredRoleId?: number | null;
  assignedToId?: number | null;
  triggerReason?: string | null;
  decision?: 'PENDING' | 'APPROVED' | 'REJECTED' | 'RETURNED' | 'FORWARDED' | 'CANCELLED';
  decidedById?: number | null;
  decidedAt?: string | null;
  decisionComment?: string | null;
  departmentId?: number | null;
  scopeText?: string | null;
  scopeSellBase?: number | null;
  scopeMarginBase?: number | null;
  onBehalfOfId?: number | null;
}

export interface QuoteDocument extends Audited {
  quoteDocumentId?: number | null;
  quoteVersionId: number;
  docType: 'QUOTE_PDF' | 'ACCEPTANCE' | 'CUSTOMER_EMAIL' | 'OTHER';
  fileRef: string;
  sentTo?: string | null;
  sentAt?: string | null;
}

export interface QuoteAcceptance extends Audited {
  quoteAcceptanceId?: number | null;
  quoteVersionId: number;
  quoteOptionId?: number | null;
  acceptedByName?: string | null;
  acceptanceChannel: 'SIGNATURE' | 'EMAIL' | 'PORTAL' | 'PHONE';
  customerPoRef?: string | null;
  acceptedAt: string;
  remarks?: string | null;
}

export interface Contract extends Audited {
  contractId?: number | null;
  contractNo: string;
  contractSide: 'BUY' | 'SELL';
  partyId: number;
  legalEntityId: number;
  validFrom: string;
  validTo: string;
  renewalOfId?: number | null;
  autoRenew?: boolean;
  noticeDays?: number;
  currencyId?: number | null;
  paymentTermsDays?: number | null;
  volumeCommitment?: string | null;
  surchargePolicy?: 'FIXED' | 'FLOATING';
  contractStatus?: 'DRAFT' | 'PENDING_APPROVAL' | 'ACTIVE' | 'EXPIRING' | 'EXPIRED' | 'SUPERSEDED' | 'CANCELLED';
  originQuoteVersionId?: number | null;
  remarks?: string | null;
}

export interface RateMappingTemplate extends Audited {
  rateMappingTemplateId?: number | null;
  templateName: string;
  vendorId?: number | null;
  sheetName?: string | null;
  headerRowNo?: number;
  columnMapJson?: string | null;
  defaultCurrencyId?: number | null;
  defaultServiceTypeId?: number | null;
  isActive?: boolean;
}

export interface RateImportBatch extends Audited {
  rateImportBatchId?: number | null;
  batchNo: string;
  sourceType: 'EXCEL_UPLOAD' | 'EMAIL' | 'CARRIER_PORTAL' | 'API' | 'MANUAL';
  vendorId?: number | null;
  contractId?: number | null;
  mappingTemplateId?: number | null;
  sourceRef?: string | null;
  receivedAt: string;
  batchStatus?: 'RECEIVED' | 'PARSED' | 'IN_REVIEW' | 'PUBLISHED' | 'REJECTED';
  totalRowCount?: number | null;
  errorRowCount?: number | null;
  errorSummary?: string | null;
  publishedById?: number | null;
  publishedAt?: string | null;
}

export interface RateImportRow extends Audited {
  rateImportRowId?: number | null;
  rateImportBatchId: number;
  rowNo: number;
  rawDataJson?: string | null;
  serviceCode?: string | null;
  originCode?: string | null;
  destinationCode?: string | null;
  equipmentCode?: string | null;
  weightBreak?: string | null;
  chargeCode?: string | null;
  chargeSide?: string | null;
  description?: string | null;
  basis?: string | null;
  rate?: number | null;
  currencyCode?: string | null;
  minAmount?: number | null;
  validFrom?: string | null;
  validTo?: string | null;
  transitDays?: number | null;
  rowStatus?: 'VALID' | 'ERROR' | 'PUBLISHED';
  errorText?: string | null;
}

export interface ContractRate extends Audited {
  contractRateId?: number | null;
  contractId: number;
  serviceTypeId: number;
  originLocationId?: number | null;
  destinationLocationId?: number | null;
  equipmentTypeId?: number | null;
  weightBreak?: string | null;
  chargeCodeId: number;
  chargeSide?: 'ORIGIN' | 'DESTINATION' | null;
  description?: string | null;
  basis: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM';
  ratePeriod?: 'DAY' | 'WEEK' | 'MONTH' | 'ONCE' | null;
  rate: number;
  currencyId: number;
  minAmount?: number | null;
  rateValidFrom?: string | null;
  rateValidTo?: string | null;
  freeDays?: number | null;
  transitDays?: number | null;
  rateImportBatchId?: number | null;
}

export interface VendorRfq extends Audited {
  vendorRfqId?: number | null;
  rfqNo: string;
  quoteLegId: number;
  vendorId: number;
  sentAt?: string | null;
  replyDueAt?: string | null;
  emailThreadRef?: string | null;
  rfqStatus?: 'DRAFT' | 'SENT' | 'REPLIED' | 'SELECTED' | 'DECLINED' | 'EXPIRED';
  remarks?: string | null;
}

export interface VendorRfqReply extends Audited {
  vendorRfqReplyId?: number | null;
  vendorRfqId: number;
  chargeCodeId: number;
  chargeSide?: 'ORIGIN' | 'DESTINATION' | null;
  basis: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM';
  equipmentTypeId?: number | null;
  rate: number;
  currencyId: number;
  minAmount?: number | null;
  validTo?: string | null;
  transitDays?: number | null;
  isSelected?: boolean;
  remarks?: string | null;
}

export interface WebhookSubscription extends Audited {
  webhookSubscriptionId?: number | null;
  subscriberName: string;
  targetUrl: string;
  eventFilter?: string;
  secretKey: string;
  maxAttempts?: number;
  isActive?: boolean;
}

export interface WebhookEvent extends Audited {
  webhookEventId?: number | null;
  eventType: string;
  aggregateType: string;
  aggregateId: number;
  payloadJson: string;
  occurredAt: string;
  eventStatus?: 'PENDING' | 'DISPATCHED' | 'NO_SUBSCRIBERS';
  dispatchedAt?: string | null;
}

export interface WebhookDelivery extends Audited {
  webhookDeliveryId?: number | null;
  webhookEventId: number;
  webhookSubscriptionId: number;
  attemptCount?: number;
  deliveryStatus?: 'PENDING' | 'SUCCEEDED' | 'FAILED' | 'DEAD';
  nextAttemptAt?: string | null;
  lastHttpStatus?: number | null;
  lastError?: string | null;
  deliveredAt?: string | null;
}

export interface InboundMessage extends Audited {
  inboundMessageId?: number | null;
  sourceSystem: string;
  messageType: string;
  externalRef?: string | null;
  payloadJson: string;
  receivedAt: string;
  processStatus?: 'RECEIVED' | 'PROCESSED' | 'FAILED' | 'IGNORED';
  errorText?: string | null;
}

export interface QuoteTemplate extends Audited {
  quoteTemplateId?: number | null;
  templateName: string;
  description?: string | null;
  templateScope?: 'STANDARD' | 'CUSTOM';
  ownerUserId?: number | null;
  legalEntityId?: number | null;
  customerId?: number | null;
  quoteType?: 'SPOT' | 'CONTRACT' | 'TENDER' | null;
  quotationTypeId: number;
  direction?: 'IMPORT' | 'EXPORT' | 'CROSS_TRADE' | 'DOMESTIC' | null;
  serviceScope?: string | null;
  quoteCurrencyId?: number | null;
  incotermId?: number | null;
  incotermPlace?: string | null;
  validityDays?: number | null;
  paymentTermsDays?: number | null;
  termMonths?: number | null;
  priceModel?: 'OPEN_BOOK' | 'FIXED_PRICE' | null;
  managementScope?: string | null;
  remarks?: string | null;
  isActive?: boolean;
}

export interface TemplateLeg extends Audited {
  templateLegId?: number | null;
  quoteTemplateId: number;
  seqNo: number;
  serviceTypeId: number;
  servesSeqNo?: number | null;
  originLocationId?: number | null;
  destinationLocationId?: number | null;
  pickupAddress?: string | null;
  deliveryAddress?: string | null;
  responsibilitySide?: 'ORIGIN' | 'MAIN' | 'DESTINATION' | null;
  estTransitDays?: number | null;
  preferredVendorId?: number | null;
  issueHouseDoc?: boolean;
  houseDocType?: 'HBL' | 'HAWB' | 'FCR' | 'CMR' | 'CIM' | 'SMGS' | null;
  masterDocType?: 'MBL' | 'MAWB' | null;
  consolidationType?: 'DIRECT' | 'CONSOL' | null;
  detailJson?: string | null;
  remarks?: string | null;
}

export interface TemplateEquipment extends Audited {
  templateEquipmentId?: number | null;
  templateLegId: number;
  quoteTemplateId: number;
  equipmentTypeId: number;
  quantity?: number;
  ownership?: 'COC' | 'SOC';
}

export interface TemplateCharge extends Audited {
  templateChargeId?: number | null;
  templateLegId: number;
  quoteTemplateId: number;
  seqNo?: number;
  chargeCodeId: number;
  chargeSide?: 'ORIGIN' | 'DESTINATION' | null;
  description?: string | null;
  basis?: 'PER_SHIPMENT' | 'PER_CONTAINER' | 'PER_KG' | 'PER_CHARGEABLE_KG' | 'PER_CBM' | 'PER_WM' | 'PER_BL' | 'PER_AWB' | 'PER_TRUCK' | 'PER_HS_LINE' | 'PER_BOE' | 'PER_PALLET' | 'PER_ORDER' | 'PER_PIECE' | 'PER_CARTON' | 'PER_SQM' | 'PER_HOUR' | 'PER_DROP' | 'PER_DAY' | 'PCT_OF_VALUE' | 'PCT_OF_FREIGHT' | 'LUMPSUM' | null;
  ratePeriod?: 'DAY' | 'WEEK' | 'MONTH' | 'ONCE' | null;
  equipmentTypeId?: number | null;
  quantity?: number;
  buyRate?: number | null;
  buyCurrencyId?: number | null;
  buyMinAmount?: number | null;
  vendorId?: number | null;
  sellRate?: number | null;
  sellCurrencyId?: number | null;
  sellMinAmount?: number | null;
  billingBehaviour?: 'MARGIN' | 'AT_COST' | 'DISBURSEMENT' | null;
  priceDisplay?: 'ITEMISED' | 'BUNDLED' | 'HIDDEN';
  bundleGroup?: string | null;
  chargeStatus?: 'INCLUDED' | 'OPTIONAL' | 'SUBJECT_TO' | 'AT_ACTUALS';
  freightTerms?: 'PREPAID' | 'COLLECT' | null;
}

export interface TemplateTerm extends Audited {
  templateTermId?: number | null;
  quoteTemplateId: number;
  termTemplateId?: number | null;
  termCategory?: string | null;
  termText?: string | null;
  sortNo?: number;
}

export interface ApprovalDelegation extends Audited {
  approvalDelegationId?: number | null;
  legalEntityId: number;
  fromUserId: number;
  toUserId: number;
  roleId: number;
  departmentId?: number | null;
  validFrom: string;
  validTo?: string | null;
  reason?: string | null;
  isActive?: boolean;
}

import type { VersionPart } from '../api/endpoints'

/** Fields shown for a service leg and its mode details, shared by the quote editor and the template editor. */
const LEG_FIELDS = ['originLocationId', 'destinationLocationId', 'pickupAddress', 'deliveryAddress', 'estTransitDays',
  'preferredVendorId', 'responsibilitySide', 'issueHouseDoc', 'houseDocType', 'masterDocType', 'consolidationType', 'departmentId', 'remarks']

/** Work done in one place has no route. */
const ROUTE = new Set(['originLocationId', 'destinationLocationId', 'pickupAddress', 'deliveryAddress', 'estTransitDays'])
export const legFields = (mode?: string, freight = true) => (mode === 'WAREHOUSE' || mode === 'INSURANCE' || (!freight && mode === 'GENERAL') ? LEG_FIELDS.filter(f => !ROUTE.has(f)) : LEG_FIELDS)

export const DETAIL: Record<string, { part: VersionPart; entity: string; fields: string[] }> = {
  AIR: { part: 'air', entity: 'legAir', fields: ['airlineId', 'routing', 'serviceLevel', 'volumetricDivisor', 'actualWeightKg', 'volumeWeightKg', 'chargeableWeightKg', 'weightBreak'] },
  OCEAN: { part: 'ocean', entity: 'legOcean', fields: ['carrierId', 'polId', 'podId', 'finalDeliveryId', 'transhipmentPortId', 'serviceContractNo', 'freeDaysDetention', 'freeDaysDemurrage', 'sailingFrequency'] },
  ROAD: { part: 'road', entity: 'legRoad', fields: ['truckTypeId', 'borderCrossings', 'transitPermitRequired', 'distanceKm', 'dropCount', 'isGroupage'] },
  RAIL: { part: 'rail', entity: 'legRail', fields: ['railOperatorId', 'originTerminalId', 'destTerminalId', 'wagonType'] },
  CUSTOMS: { part: 'customs', entity: 'legCustoms', fields: ['declarationType', 'customsAuthority', 'customsLocationId', 'clearingMode', 'hsLineCount', 'inspectionExpected', 'bondRequired', 'importerOfRecord', 'customerImporterCode', 'brokerAuthRef', 'dutyPayer', 'dutyPaymentMethod', 'customsValueBasis', 'permitsRequired'] },
  COURIER: { part: 'courier', entity: 'legCourier', fields: ['productType', 'courierId', 'zoneCode', 'deliverySpeed', 'includedWeightKg', 'attemptsIncluded', 'cashOnDelivery', 'volumetricDivisor', 'chargeableWeightKg', 'deliveryTerms', 'dutyRiskBufferPct'] },
  WAREHOUSE: { part: 'warehouse', entity: 'legWarehouse', fields: ['locationId', 'storageType', 'spaceType', 'areaSqm', 'palletPositions', 'skuCount', 'operatingHours', 'minMonthlyAmount', 'integrationRequired'] },
}

/** Worked out from one shipment or tied to one customer's quote, so a template does not offer them. */
export const NOT_IN_TEMPLATE = new Set(['actualWeightKg', 'volumeWeightKg', 'chargeableWeightKg', 'weightBreak', 'hsLineCount'])

export const hasEquipment = (mode?: string) => mode === 'OCEAN' || mode === 'ROAD' || mode === 'RAIL'

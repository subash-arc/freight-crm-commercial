import { useQueries } from '@tanstack/react-query'
import { entitiesApi } from '../api/endpoints'
import type { QuotationType, QuotationTypeCharge, QuotationTypeService, ServiceType } from '../api/types'
import { useLookup } from '../components/hooks'
import { metaOf, type EntityMeta } from './meta'

/** Labels used instead of the freight wording on every quotation type that is not freight. */
const PLAIN_WORDS: Record<string, Record<string, string>> = {
  quoteVersion: { cargoReadyDate: 'Start date' },
  quoteLeg: { originLocationId: 'From', destinationLocationId: 'To', pickupAddress: 'Collection address', estTransitDays: 'Days needed', preferredVendorId: 'Subcontractor' },
  legRoad: { truckTypeId: 'Vehicle type', distanceKm: 'Distance (km)', dropCount: 'Number of drops' },
  legCourier: { productType: 'Parcel type', courierId: 'Delivery company', zoneCode: 'Delivery zone' },
  legEquipment: { equipmentTypeId: 'Vehicle', isOverweight: 'Heavy load', isOog: 'Oversize load' },
  quoteCargoLine: { commodity: 'Goods', packageCount: 'Packages', isDg: 'Hazardous', cargoValue: 'Value', cargoValueCurrencyId: 'Value currency' },
  quoteCharge: { chargeCodeId: 'Charge', basis: 'Unit' },
}
for (const [quote, template] of [['quoteLeg', 'templateLeg'], ['legEquipment', 'templateEquipment'], ['quoteCharge', 'templateCharge']])
  PLAIN_WORDS[template] = PLAIN_WORDS[quote]

/** Labels on top of those, for a type that sells the work of other companies. */
const PROVIDER_WORDS: Record<string, Record<string, string>> = {
  quoteLeg: { preferredVendorId: 'Provider' }, templateLeg: { preferredVendorId: 'Provider' },
  quoteCharge: { vendorId: 'Provider' }, templateCharge: { vendorId: 'Provider' },
}

/** Fields that only make sense when goods move as freight across a border. */
const FREIGHT_ONLY = new Set(['direction', 'incotermId', 'incotermPlace', 'validityBasis', 'shipperId', 'consigneeId', 'notifyPartyId',
  'responsibilitySide', 'issueHouseDoc', 'houseDocType', 'masterDocType', 'consolidationType', 'borderCrossings', 'transitPermitRequired',
  'isGroupage', 'ownership', 'chargeSide', 'dgClass', 'unNo', 'deliveryTerms', 'dutyRiskBufferPct', 'volumetricDivisor', 'chargeableWeightKg'])

/** Fields freight does not use: contracts billed by the month, and what a home delivery includes. */
const LOCAL_ONLY = new Set(['termMonths', 'ratePeriod', 'minMonthlyAmount', 'deliverySpeed', 'includedWeightKg', 'attemptsIncluded', 'cashOnDelivery'])

/** Fields of a type that sells the work of other companies, open book or at a fixed price. */
const PROVIDER_ONLY = new Set(['priceModel', 'managementScope'])

/** What a quotation type offers and the words it uses. */
export interface TypeSetup {
  id: number
  name: string
  isFreight: boolean
  /** Has charges that are the costs of other companies, so its quotes are open book or at a fixed price. */
  hasProviderCosts: boolean
  /** Services that can be added, with the names of this type. */
  services: ServiceType[]
  serviceName: (id: number) => string
  /** "ROAD_FTL+CUSTOMS" as readable names. */
  scopeNames: (scope?: string | null) => string
  /** Charge code id → name on this type, in its order; undefined = every code under its standard name. */
  chargeNames?: Map<number, string>
  /** Table metadata with the labels of this type. */
  words: (entity: string) => EntityMeta
  /** Leaves out the fields this type does not use. */
  fields: (names: string[]) => string[]
}

function build(type: QuotationType | undefined, offered: QuotationTypeService[], charges: QuotationTypeCharge[], all: ServiceType[],
  codes: Map<number, string>): TypeSetup {
  const isFreight = type?.isFreight ?? true
  const hasProviderCosts = charges.some(c => c.isProviderCost)
  const byId = new Map(offered.map(o => [o.serviceTypeId, o]))
  const named = all.map(s => ({ ...s, serviceName: byId.get(s.serviceTypeId!)?.displayName || s.serviceName }))
  const order = (s: ServiceType) => byId.get(s.serviceTypeId!)?.sortNo ?? 0
  return {
    id: type?.quotationTypeId ?? 0,
    name: type?.typeName ?? '',
    isFreight,
    hasProviderCosts,
    services: named.filter(s => s.isActive && (!offered.length || byId.has(s.serviceTypeId!))).sort((a, b) => order(a) - order(b)),
    serviceName: id => named.find(s => s.serviceTypeId === id)?.serviceName ?? 'Service',
    scopeNames: scope => (scope ?? '').split('+').filter(Boolean).map(c => named.find(s => s.serviceCode === c)?.serviceName ?? c).join(' + '),
    chargeNames: charges.length ? new Map(charges.map(c => [c.chargeCodeId, c.displayName || codes.get(c.chargeCodeId) || ''])) : undefined,
    words: entity => {
      const meta = metaOf(entity)
      const words = isFreight ? undefined : { ...PLAIN_WORDS[entity], ...(hasProviderCosts ? PROVIDER_WORDS[entity] : undefined) }
      return words ? { ...meta, fields: meta.fields.map(f => (words[f.name] ? { ...f, label: words[f.name] } : f)) } : meta
    },
    fields: names => names.filter(n => !(isFreight ? LOCAL_ONLY : FREIGHT_ONLY).has(n) && (hasProviderCosts || !PROVIDER_ONLY.has(n))),
  }
}

/** Every quotation type with its setup. `of` falls back to freight wording until the types are loaded. */
export function useQuotationTypes() {
  const types = useLookup<QuotationType>('quotationType')
  const services = useLookup<ServiceType>('serviceType')
  const codes = useLookup<{ chargeCodeId: number; chargeName: string }>('chargeCode')
  const list = types.data ?? []
  const children = useQueries({
    queries: list.flatMap(t => ['quotationTypeService', 'quotationTypeCharge'].map(entity => ({
      queryKey: ['lookup', entity, t.quotationTypeId],
      queryFn: () => entitiesApi.list<unknown>(metaOf(entity).route, { parentId: t.quotationTypeId!, activeOnly: false }),
      staleTime: 5 * 60_000,
    }))),
  })
  const names = new Map((codes.data ?? []).map(c => [c.chargeCodeId, c.chargeName]))
  const setups = list.map((t, i) => build(t, (children[2 * i]?.data ?? []) as QuotationTypeService[],
    (children[2 * i + 1]?.data ?? []) as QuotationTypeCharge[], services.data ?? [], names))
  const freight = setups[list.findIndex(t => t.typeCode === 'FREIGHT')] ?? build(undefined, [], [], services.data ?? [], names)
  return {
    types: [...list].filter(t => t.isActive),
    freight,
    of: (id?: number | null) => setups.find(s => s.id === id) ?? freight,
    ready: !!types.data && !!services.data && children.every(c => !c.isPending),
    error: types.error ?? services.error ?? children.find(c => c.error)?.error ?? null,
  }
}

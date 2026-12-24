import type { EquipmentType } from '../api/types'
import { metaOf } from '../meta/meta'
import { useLookup } from './hooks'

const SIZE_BASIS: Record<string, string> = { CONTAINER: 'PER_CONTAINER', TRUCK: 'PER_TRUCK' }
const LABELS: Record<string, string> = {
  PER_CONTAINER: 'Container (any size)', PER_TRUCK: 'Truck (any size)', PER_KG: 'Kg', PER_CHARGEABLE_KG: 'Chargeable kg',
  PER_CBM: 'CBM', PER_WM: 'W/M', PER_BL: 'B/L', PER_AWB: 'AWB', PER_HS_LINE: 'HS line', PER_BOE: 'Bill of entry',
  PER_SQM: 'Sq m', PCT_OF_VALUE: '% of value', PCT_OF_FREIGHT: '% of freight', LUMPSUM: 'Lump sum',
}
/** On a type that sells the work of other companies this unit is the percentage of their costs. */
const PCT_OF_COSTS = 'PCT_OF_FREIGHT'
/** Units that only freight and customs work is charged by. */
const FREIGHT_BASIS = new Set(['PER_CONTAINER', 'PER_WM', 'PER_BL', 'PER_AWB', 'PER_HS_LINE', 'PER_BOE', 'PCT_OF_FREIGHT'])
const text = (basis: string) => LABELS[basis] ?? basis.replace(/^PER_/, '').toLowerCase().replace(/^\w/, c => c.toUpperCase())

/**
 * Unit of a charge in one list: container and truck sizes (40HC, 20GP, 3T) next to kg, W/M, B/L and so on.
 * `ofCosts` offers the percentage of the provider costs.
 * A size is stored as its basis plus the equipment type. Without `freight`, a truck is offered as a trip and the freight units are left out.
 */
export function UomSelect({ basis, equipmentTypeId, onChange, disabled, freight = true, ofCosts = false }: {
  basis?: string | null; equipmentTypeId?: number | null; disabled?: boolean; freight?: boolean; ofCosts?: boolean
  onChange: (v: { basis: string | null; equipmentTypeId: number | null }) => void
}) {
  const { data } = useLookup<EquipmentType>('equipmentType')
  const bases = metaOf('quoteCharge').fields.find(f => f.name === 'basis')?.options ?? []
  const sizes = (cls: string) => (data ?? []).filter(e => e.equipmentClass === cls && (e.isActive || e.equipmentTypeId === equipmentTypeId))
  const pick = (v: string) => {
    const size = data?.find(e => `size:${e.equipmentTypeId}` === v)
    onChange(size ? { basis: SIZE_BASIS[size.equipmentClass], equipmentTypeId: size.equipmentTypeId! } : { basis: v || null, equipmentTypeId: null })
  }
  const offered = (b: string) => freight || !FREIGHT_BASIS.has(b) || b === basis || (ofCosts && b === PCT_OF_COSTS)
  const groups: [string, string][] = freight ? [['CONTAINER', 'Container'], ['TRUCK', 'Truck']] : [['TRUCK', 'Trip by vehicle']]
  return (
    <select aria-label="UOM" value={equipmentTypeId ? `size:${equipmentTypeId}` : basis ?? ''} disabled={disabled} onChange={e => pick(e.target.value)}>
      {!basis && <option value="">Usual unit</option>}
      {groups.map(([cls, label]) => (
        <optgroup key={cls} label={label}>
          {sizes(cls).map(e => <option key={e.equipmentTypeId} value={`size:${e.equipmentTypeId}`}>{freight ? e.equipmentCode : e.equipmentName}</option>)}
          <option value={SIZE_BASIS[cls]}>{freight ? text(SIZE_BASIS[cls]) : 'Trip (any vehicle)'}</option>
        </optgroup>
      ))}
      <optgroup label="Other units">
        {bases.filter(b => (b !== 'PER_TRUCK' && (freight ? b !== 'PER_CONTAINER' : offered(b)))).map(b => <option key={b} value={b}>{ofCosts && b === PCT_OF_COSTS ? '% of provider costs' : text(b)}</option>)}
      </optgroup>
    </select>
  )
}

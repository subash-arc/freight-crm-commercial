import type { EquipmentType } from '../api/types'
import { metaOf } from '../meta/meta'
import { useLookup } from './hooks'

const SIZE_BASIS: Record<string, string> = { CONTAINER: 'PER_CONTAINER', TRUCK: 'PER_TRUCK' }
const LABELS: Record<string, string> = {
  PER_CONTAINER: 'Container (any size)', PER_TRUCK: 'Truck (any size)', PER_KG: 'Kg', PER_CHARGEABLE_KG: 'Chargeable kg',
  PER_CBM: 'CBM', PER_WM: 'W/M', PER_BL: 'B/L', PER_AWB: 'AWB', PER_HS_LINE: 'HS line', PER_BOE: 'Bill of entry',
  PCT_OF_VALUE: '% of value', PCT_OF_FREIGHT: '% of freight', LUMPSUM: 'Lump sum',
}
const text = (basis: string) => LABELS[basis] ?? basis.replace(/^PER_/, '').toLowerCase().replace(/^\w/, c => c.toUpperCase())

/**
 * Unit of a charge in one list: container and truck sizes (40HC, 20GP, 3T) next to kg, W/M, B/L and so on.
 * A size is stored as its basis plus the equipment type.
 */
export function UomSelect({ basis, equipmentTypeId, onChange, disabled }: {
  basis?: string | null; equipmentTypeId?: number | null; disabled?: boolean
  onChange: (v: { basis: string | null; equipmentTypeId: number | null }) => void
}) {
  const { data } = useLookup<EquipmentType>('equipmentType')
  const bases = metaOf('quoteCharge').fields.find(f => f.name === 'basis')?.options ?? []
  const sizes = (cls: string) => (data ?? []).filter(e => e.equipmentClass === cls && (e.isActive || e.equipmentTypeId === equipmentTypeId))
  const pick = (v: string) => {
    const size = data?.find(e => `size:${e.equipmentTypeId}` === v)
    onChange(size ? { basis: SIZE_BASIS[size.equipmentClass], equipmentTypeId: size.equipmentTypeId! } : { basis: v || null, equipmentTypeId: null })
  }
  return (
    <select aria-label="UOM" value={equipmentTypeId ? `size:${equipmentTypeId}` : basis ?? ''} disabled={disabled} onChange={e => pick(e.target.value)}>
      {!basis && <option value="">Usual unit</option>}
      {Object.entries({ CONTAINER: 'Container', TRUCK: 'Truck' }).map(([cls, label]) => (
        <optgroup key={cls} label={label}>
          {sizes(cls).map(e => <option key={e.equipmentTypeId} value={`size:${e.equipmentTypeId}`}>{e.equipmentCode}</option>)}
          <option value={SIZE_BASIS[cls]}>{text(SIZE_BASIS[cls])}</option>
        </optgroup>
      ))}
      <optgroup label="Other units">
        {bases.filter(b => !Object.values(SIZE_BASIS).includes(b)).map(b => <option key={b} value={b}>{text(b)}</option>)}
      </optgroup>
    </select>
  )
}

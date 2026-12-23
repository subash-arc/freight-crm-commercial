import type { TypeSetup } from '../meta/quotationTypes'
import { RefSelect } from './FieldInput'

type Ids = { chargeCodeId?: number; equipmentTypeId?: number }
type Cells = Record<string, (row: object, patch: (p: Ids) => void, disabled: boolean) => React.ReactNode>

/** The charge column offers the charge codes of the quotation type under its own names. */
export const chargeCell = (setup: TypeSetup): Cells => !setup.chargeNames ? {} : {
  chargeCodeId: (r, patch, disabled) => (
    <RefSelect entity="chargeCode" value={(r as Ids).chargeCodeId || null} required disabled={disabled}
      names={setup.chargeNames} onChange={v => patch({ chargeCodeId: v ?? 0 })} />),
}

/** Outside freight only vehicles are offered, not containers. */
export const vehicleCell = (setup: TypeSetup): Cells => setup.isFreight ? {} : {
  equipmentTypeId: (r, patch, disabled) => (
    <RefSelect entity="equipmentType" value={(r as Ids).equipmentTypeId || null} required disabled={disabled}
      filter={e => e.equipmentClass === 'TRUCK'} onChange={v => patch({ equipmentTypeId: v ?? 0 })} />),
}

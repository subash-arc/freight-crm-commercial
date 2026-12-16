import type { EntityMeta } from '../meta/meta'
import { FieldInput } from './FieldInput'

type Row = Record<string, unknown>

/** Grid form for any table, driven by its metadata. `only` limits and orders the fields shown. */
export function RecordForm({ meta, value, onChange, only, hide = [], disabled }: {
  meta: EntityMeta; value: Row; onChange: (v: Row) => void; only?: string[]; hide?: string[]; disabled?: boolean
}) {
  const fields = (only ? only.map(n => meta.fields.find(f => f.name === n)!).filter(Boolean) : meta.fields)
    .filter(f => !hide.includes(f.name))
  return (
    <div className="form-grid">
      {fields.map(f => (
        <label key={f.name} className={f.type === 'text' ? 'wide' : f.type === 'bool' ? 'check' : ''}>
          <span>{f.label}{f.required && !f.readOnly ? ' *' : ''}</span>
          <FieldInput field={f} value={value[f.name] as never} disabled={disabled}
            onChange={v => onChange({ ...value, [f.name]: v })} />
        </label>
      ))}
    </div>
  )
}

import type { FieldMeta } from '../meta/meta'
import { useLookup } from './hooks'
import { metaOf } from '../meta/meta'

type Value = string | number | boolean | null | undefined

/** One input rendered from schema metadata: text, number, date, checkbox, allowed-values select or lookup select. */
export function FieldInput({ field, value, onChange, disabled }: {
  field: FieldMeta; value: Value; onChange: (v: Value) => void; disabled?: boolean
}) {
  const ro = disabled || field.readOnly
  if (field.ref) return <RefSelect entity={field.ref.entity} value={value as number} onChange={onChange} disabled={ro} required={field.required} />
  if (field.options)
    return (
      <select value={(value as string) ?? ''} disabled={ro} onChange={e => onChange(e.target.value || null)}>
        {!field.required && <option value="">—</option>}
        {field.options.map(o => <option key={o} value={o}>{o.replace(/_/g, ' ')}</option>)}
      </select>
    )
  switch (field.type) {
    case 'bool':
      return <input type="checkbox" checked={!!value} disabled={ro} onChange={e => onChange(e.target.checked)} />
    case 'number': case 'int': case 'decimal':
      return <input type="number" step={field.type === 'decimal' ? 'any' : 1} value={value == null ? '' : String(value)} disabled={ro}
        onChange={e => onChange(e.target.value === '' ? null : Number(e.target.value))} />
    case 'date': case 'datetime':
      return <input type="date" value={value ? String(value).slice(0, 10) : ''} disabled={ro} onChange={e => onChange(e.target.value || null)} />
    case 'text':
      return <textarea rows={3} maxLength={field.maxLength} value={(value as string) ?? ''} disabled={ro} onChange={e => onChange(e.target.value)} />
    default:
      return <input value={(value as string) ?? ''} maxLength={field.maxLength} disabled={ro} onChange={e => onChange(e.target.value)} />
  }
}

export function RefSelect({ entity, value, onChange, disabled, required, filter }: {
  entity: string; value?: number | null; onChange: (v: number | null) => void; disabled?: boolean; required?: boolean
  filter?: (row: Record<string, unknown>) => boolean
}) {
  const meta = metaOf(entity)
  const { data } = useLookup<Record<string, unknown>>(entity)
  if (!meta) return <input value={value ?? ''} disabled />
  const rows = (data ?? []).filter(r => Number(r[meta.key]) === value || (r.isActive !== false && (!filter || filter(r))))
  const codeField = meta.fields.find(f => f.name.endsWith('Code') && f.name !== meta.display)?.name
  return (
    <select value={value ?? ''} disabled={disabled} onChange={e => onChange(e.target.value ? Number(e.target.value) : null)}>
      {!required || value == null ? <option value="">—</option> : null}
      {rows.map(r => {
        const id = Number(r[meta.key])
        const text = String(r[meta.display ?? meta.key] ?? id)
        const code = codeField && r[codeField] && r[codeField] !== text ? `${r[codeField]} · ` : ''
        return <option key={id} value={id}>{code}{text}</option>
      })}
    </select>
  )
}

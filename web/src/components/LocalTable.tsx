import type { ReactNode } from 'react'
import type { EntityMeta } from '../meta/meta'
import { FieldInput } from './FieldInput'

/** Grid whose rows live in the parent's state and are saved together with it (EditableTable saves row by row). */
export function LocalTable<T extends object>({ meta, rows, columns, newRow, editable, onChange, cells = {} }: {
  meta: EntityMeta; rows: T[]; columns: string[]; newRow: () => T; editable: boolean; onChange: (rows: T[]) => void
  cells?: Record<string, (row: T, patch: (p: Partial<T>) => void, disabled: boolean) => ReactNode>
}) {
  const fields = columns.map(c => meta.fields.find(f => f.name === c)!)
  const patchRow = (i: number, p: Partial<T>) => onChange(rows.map((r, k) => (k === i ? { ...r, ...p } : r)))
  return (
    <div className="table-wrap">
      {rows.length > 0 && <table className="grid edit">
        <thead><tr>{fields.map(f => <th key={f.name}>{f.label}</th>)}{editable && <th />}</tr></thead>
        <tbody>{rows.map((r, i) => (
          <tr key={i}>
            {fields.map(f => (
              <td key={f.name} className={`col-${f.name}`}>
                {cells[f.name]?.(r, p => patchRow(i, p), !editable)
                  ?? <FieldInput field={f} value={(r as Record<string, unknown>)[f.name] as never} disabled={!editable}
                    onChange={v => patchRow(i, { [f.name]: v } as Partial<T>)} />}
              </td>
            ))}
            {editable && <td className="actions"><button className="btn small danger" onClick={() => onChange(rows.filter((_, k) => k !== i))}>Remove</button></td>}
          </tr>))}</tbody>
      </table>}
      {!editable && !rows.length && <p className="muted small">None</p>}
      {editable && <button className="btn small" onClick={() => onChange([...rows, newRow()])}>+ Add</button>}
    </div>
  )
}

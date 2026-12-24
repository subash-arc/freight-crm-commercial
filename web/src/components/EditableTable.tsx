import { useEffect, useState, type ReactNode } from 'react'
import type { EntityMeta } from '../meta/meta'
import { FieldInput } from './FieldInput'

type Row = Record<string, unknown>

/**
 * Inline grid editor for child rows (cargo, equipment, charges, terms...). Each row saves on its own,
 * carrying its rowVersion so the API can refuse a stale save.
 */
export function EditableTable({ meta, rows, columns, readOnlyColumns = [], lockedColumns = [], newRow, editable, onSave, onDelete, summary, cells = {} }: {
  meta: EntityMeta; rows: Row[]; columns: string[]; readOnlyColumns?: string[]; lockedColumns?: string[]; newRow: () => Row
  editable: boolean; onSave: (r: Row) => Promise<unknown>; onDelete?: (r: Row) => Promise<unknown>; summary?: (r: Row) => string
  /** Custom input for a column, e.g. one that edits two fields together. */
  cells?: Record<string, (row: Row, patch: (p: Row) => void, disabled: boolean) => ReactNode>
}) {
  const [drafts, setDrafts] = useState<Row[]>(rows)
  const [busy, setBusy] = useState<number | null>(null)
  useEffect(() => setDrafts(rows), [rows])
  const fields = [...columns, ...readOnlyColumns].map(c => meta.fields.find(f => f.name === c)!).filter(Boolean)
  const locked = (name: string) => !editable || readOnlyColumns.includes(name) || lockedColumns.includes(name)
  const dirty = (i: number) => JSON.stringify(drafts[i]) !== JSON.stringify(rows[i])

  const patchRow = (i: number, p: Row) => setDrafts(d => d.map((x, k) => (k === i ? { ...x, ...p } : x)))

  const run = async (i: number, fn: () => Promise<unknown>) => {
    setBusy(i)
    try { await fn() } finally { setBusy(null) }
  }

  return (
    <div className="table-wrap">
      <table className="grid edit">
        <thead><tr>{fields.map(f => <th key={f.name}>{f.label}</th>)}{summary && <th />}{editable && <th />}</tr></thead>
        <tbody>
          {drafts.map((r, i) => (
            <tr key={String(r[meta.key] ?? `new-${i}`)} className={dirty(i) ? 'dirty' : ''}>
              {fields.map(f => (
                <td key={f.name} className={`col-${f.name}`}>
                  {cells[f.name]
                    ? cells[f.name](r, p => patchRow(i, p), locked(f.name))
                    : <FieldInput field={f} value={r[f.name] as never} disabled={locked(f.name)}
                        onChange={v => patchRow(i, { [f.name]: v })} />}
                </td>
              ))}
              {summary && <td className="muted small">{summary(r)}</td>}
              {editable && (
                <td className="actions">
                  <button className="btn small" disabled={!dirty(i) || busy === i} onClick={() => run(i, () => onSave(drafts[i]))}>Save</button>
                  {onDelete && r[meta.key] != null &&
                    <button className="btn small danger" disabled={busy === i} onClick={() => run(i, () => onDelete(r))}>Delete</button>}
                  {r[meta.key] == null && <button className="btn small" onClick={() => setDrafts(d => d.filter((_, k) => k !== i))}>Discard</button>}
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
      {editable && <button className="btn small" onClick={() => setDrafts(d => [...d, newRow()])}>+ Add</button>}
    </div>
  )
}

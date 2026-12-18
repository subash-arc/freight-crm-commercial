import { useEffect, useState } from 'react'
import type { EntityMeta } from '../meta/meta'
import { FieldInput } from './FieldInput'

type Row = Record<string, unknown>

/**
 * Inline grid editor for child rows (cargo, equipment, charges, terms...). Each row saves on its own,
 * carrying its rowVersion so the API can refuse a stale save.
 */
export function EditableTable({ meta, rows, columns, readOnlyColumns = [], newRow, editable, onSave, onDelete, summary }: {
  meta: EntityMeta; rows: Row[]; columns: string[]; readOnlyColumns?: string[]; newRow: () => Row
  editable: boolean; onSave: (r: Row) => Promise<unknown>; onDelete?: (r: Row) => Promise<unknown>; summary?: (r: Row) => string
}) {
  const [drafts, setDrafts] = useState<Row[]>(rows)
  const [busy, setBusy] = useState<number | null>(null)
  useEffect(() => setDrafts(rows), [rows])
  const fields = [...columns, ...readOnlyColumns].map(c => meta.fields.find(f => f.name === c)!).filter(Boolean)
  const dirty = (i: number) => JSON.stringify(drafts[i]) !== JSON.stringify(rows[i])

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
                <td key={f.name}>
                  <FieldInput field={f} value={r[f.name] as never} disabled={!editable || readOnlyColumns.includes(f.name)}
                    onChange={v => setDrafts(d => d.map((x, k) => (k === i ? { ...x, [f.name]: v } : x)))} />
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

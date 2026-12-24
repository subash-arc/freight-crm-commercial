import { useState } from 'react'
import { label } from '../meta/meta'

export interface ActionField {
  name: string; label: string; type?: 'text' | 'long'; maxLength?: number; required?: boolean
  /** Makes it a choice: plain codes, or value and text. */
  options?: (string | [value: string, text: string])[]
}
/** One step of the status flow: what it asks for and what it does with the answers (empty answers are left out). */
export interface Action {
  title: string; button: string; note?: string; danger?: boolean; fields: ActionField[]
  initial?: Record<string, string>; run: (answers: Record<string, string>) => void
}

/** Asks for the details of a status change before it is made. */
export function ActionForm({ action, busy, onClose }: { action: Action; busy: boolean; onClose: () => void }) {
  const [v, setV] = useState<Record<string, string>>(action.initial ?? {})
  const set = (name: string, value: string) => setV({ ...v, [name]: value })
  const answers = Object.fromEntries(Object.entries(v).map(([k, x]) => [k, x.trim()]).filter(([, x]) => x))
  const missing = action.fields.some(f => f.required && !answers[f.name])
  return (
    <form className="card" onSubmit={e => { e.preventDefault(); if (!missing && !busy) action.run(answers) }}>
      <header className="card-head"><h3>{action.title}</h3></header>
      {action.note && <p className="muted">{action.note}</p>}
      <div className="form-grid">
        {action.fields.map(f => (
          <label key={f.name} className={f.type === 'long' ? 'wide' : ''}>
            <span>{f.label}{f.required ? ' *' : ''}</span>
            {f.options
              ? <select value={v[f.name] ?? ''} onChange={e => set(f.name, e.target.value)}>
                  <option value="">—</option>
                  {f.options.map(o => typeof o === 'string' ? <option key={o} value={o}>{label(o)}</option> : <option key={o[0]} value={o[0]}>{o[1]}</option>)}
                </select>
              : f.type === 'long'
                ? <textarea rows={2} maxLength={f.maxLength ?? 1000} value={v[f.name] ?? ''} onChange={e => set(f.name, e.target.value)} />
                : <input maxLength={f.maxLength} value={v[f.name] ?? ''} onChange={e => set(f.name, e.target.value)} />}
          </label>
        ))}
      </div>
      <div className="row gap">
        <button className={`btn ${action.danger ? 'danger' : 'primary'}`} disabled={missing || busy}>{action.button}</button>
        <button type="button" className="btn" onClick={onClose}>Back</button>
      </div>
    </form>
  )
}

const LOST_REASONS = ['PRICE', 'TRANSIT_TIME', 'SERVICE', 'NO_RESPONSE', 'CUSTOMER_CANCELLED', 'COMPETITOR', 'OTHER']
export const lostFields: ActionField[] = [
  { name: 'lostReason', label: 'Reason', options: LOST_REASONS, required: true },
  { name: 'competitorName', label: 'Competitor', maxLength: 200 },
  { name: 'remarks', label: 'Remarks', type: 'long' },
]
export const cancelFields: ActionField[] = [
  { name: 'reason', label: 'Reason', options: ['CUSTOMER_WITHDREW', 'NO_CAPACITY', 'COMPLIANCE', 'CREDIT', 'DUPLICATE', 'OTHER'], required: true },
  { name: 'remarks', label: 'Remarks', type: 'long' },
]

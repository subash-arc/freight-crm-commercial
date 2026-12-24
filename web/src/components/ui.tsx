import type { ReactNode } from 'react'
import { ApiError } from '../api/client'

export function ErrorBox({ error }: { error: unknown }) {
  if (!error) return null
  const e = error as Error
  return <div className="error">{e instanceof ApiError ? <><b>{e.title}.</b> {e.message}</> : e.message}</div>
}

const tone: Record<string, string> = {
  DRAFT: 'grey', OPEN: 'grey', IN_PREPARATION: 'grey', PENDING_APPROVAL: 'amber', PENDING: 'amber', RELEASED: 'blue',
  SENT: 'blue', QUOTED: 'blue', COUNTERED: 'amber', NEGOTIATING: 'amber', ACCEPTED: 'green', WON: 'green',
  HANDED_OVER: 'green', APPROVED: 'green', DECLINED: 'red', LOST: 'red', REJECTED: 'red', EXPIRED: 'red',
  SUPERSEDED: 'grey', WITHDRAWN: 'grey', CANCELLED: 'grey', RETURNED: 'amber', FORWARDED: 'blue', NOT_REQUIRED: 'grey',
}

export function Badge({ value }: { value?: string | null }) {
  if (!value) return null
  return <span className={`badge ${tone[value] ?? 'grey'}`}>{value.replace(/_/g, ' ').toLowerCase()}</span>
}

export function Section({ title, actions, children }: { title: string; actions?: ReactNode; children: ReactNode }) {
  return (
    <section className="card">
      <header className="card-head"><h3>{title}</h3><div className="row gap">{actions}</div></header>
      {children}
    </section>
  )
}

export const fmt = {
  money: (v?: number | null, ccy?: string) =>
    v == null ? '' : `${ccy ? ccy + ' ' : ''}${v.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`,
  pct: (v?: number | null) => (v == null ? '' : `${v.toFixed(2)}%`),
  /** Date and time as recorded, in the legal entity's local time. */
  dateTime: (v?: string | null) => (v ? `${v.slice(0, 10)} ${v.slice(11, 16)}` : ''),
  date: (v?: string | null) => (v ? v.slice(0, 10) : ''),
}

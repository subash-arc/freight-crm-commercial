import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import { Badge, ErrorBox, fmt } from '../components/ui'

const STATUSES = ['', 'IN_PREPARATION', 'QUOTED', 'NEGOTIATING', 'WON', 'HANDED_OVER', 'LOST', 'EXPIRED', 'CANCELLED']

export default function QuotesPage() {
  const nav = useNavigate()
  const [text, setText] = useState('')
  const [status, setStatus] = useState('')
  const filter: Record<string, string> = {}
  if (text) filter.text = text
  if (status) filter.headerStatus = status
  const q = useQuery({ queryKey: ['quotes', filter], queryFn: () => quotesApi.search(filter) })

  return (
    <>
      <div className="page-head">
        <h2>Quotes</h2>
        <div className="row gap">
          <input placeholder="Quote no, customer or reference" value={text} onChange={e => setText(e.target.value)} />
          <select value={status} onChange={e => setStatus(e.target.value)}>
            {STATUSES.map(s => <option key={s} value={s}>{s ? s.replace(/_/g, ' ').toLowerCase() : 'All statuses'}</option>)}
          </select>
          <Link className="btn primary" to="/quotes/new">New quote</Link>
        </div>
      </div>
      <ErrorBox error={q.error} />
      <table className="grid clickable">
        <thead><tr><th>Quote</th><th>Customer</th><th>Services</th><th>Direction</th><th>Status</th><th>Version</th>
          <th>Valid to</th><th className="num">Sell</th><th className="num">Margin</th><th>Owner</th></tr></thead>
        <tbody>
          {q.data?.map(r => (
            <tr key={r.quoteHeaderId} onClick={() => nav(`/quotes/${r.quoteHeaderId}`)}>
              <td><b>{r.quoteNo}</b>{r.customerRef && <small> · {r.customerRef}</small>}</td>
              <td>{r.customerName}</td><td>{r.serviceScope}</td><td>{r.direction.toLowerCase()}</td>
              <td><Badge value={r.headerStatus} /></td>
              <td>{r.versionNo ? <>v{r.versionNo} <Badge value={r.versionStatus} /></> : null}</td>
              <td>{fmt.date(r.validTo)}</td>
              <td className="num">{fmt.money(r.totalSellQuoteCcy, r.quoteCurrencyCode)}</td>
              <td className="num">{fmt.pct(r.marginPct)}</td><td>{r.ownerName}</td>
            </tr>
          ))}
          {q.data?.length === 0 && <tr><td colSpan={10} className="muted">No quotes yet.</td></tr>}
        </tbody>
      </table>
    </>
  )
}

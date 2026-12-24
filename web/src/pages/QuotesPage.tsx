import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import { useCan } from '../meta/permissions'
import { useQuotationTypes } from '../meta/quotationTypes'
import { Badge, ErrorBox, fmt } from '../components/ui'

const STATUSES = ['', 'IN_PREPARATION', 'QUOTED', 'NEGOTIATING', 'WON', 'HANDED_OVER', 'LOST', 'EXPIRED', 'CANCELLED']

export default function QuotesPage() {
  const nav = useNavigate()
  const can = useCan()
  const seeCost = can('QUOTE_COST', 'view')
  const [text, setText] = useState('')
  const [status, setStatus] = useState('')
  const [typeId, setTypeId] = useState('')
  const types = useQuotationTypes()
  const filter: Record<string, string> = {}
  if (text) filter.text = text
  if (status) filter.headerStatus = status
  if (typeId) filter.quotationTypeId = typeId
  const q = useQuery({ queryKey: ['quotes', filter], queryFn: () => quotesApi.search(filter) })

  return (
    <>
      <div className="page-head">
        <h2>Quotations</h2>
        <div className="row gap">
          <input placeholder="Quote no, customer or reference" value={text} onChange={e => setText(e.target.value)} />
          <select aria-label="Quotation type" value={typeId} onChange={e => setTypeId(e.target.value)}>
            <option value="">All types</option>
            {types.types.map(t => <option key={t.quotationTypeId} value={t.quotationTypeId!}>{t.typeName}</option>)}
          </select>
          <select value={status} onChange={e => setStatus(e.target.value)}>
            {STATUSES.map(s => <option key={s} value={s}>{s ? s.replace(/_/g, ' ').toLowerCase() : 'All statuses'}</option>)}
          </select>
          {can('QUOTE', 'create') && <Link className="btn primary" to="/quotes/new">New quotation</Link>}
        </div>
      </div>
      <ErrorBox error={q.error} />
      <table className="grid clickable">
        <thead><tr><th>Quote</th><th>Customer</th><th>Type</th><th>Services</th><th>Direction</th><th>Status</th><th>Version</th>
          <th>Valid to</th><th className="num">Sell</th>{seeCost && <th className="num">Margin</th>}<th>Owner</th></tr></thead>
        <tbody>
          {q.data?.map(r => (
            <tr key={r.quoteHeaderId} onClick={() => nav(`/quotes/${r.quoteHeaderId}`)}>
              <td><b>{r.quoteNo}</b>{r.customerRef && <small> · {r.customerRef}</small>}</td>
              <td>{r.customerName}</td><td>{r.quotationTypeName}</td><td>{types.of(r.quotationTypeId).scopeNames(r.serviceScope)}</td>
              <td>{types.of(r.quotationTypeId).isFreight ? r.direction.replace('_', ' ').toLowerCase() : ''}</td>
              <td><Badge value={r.headerStatus} /></td>
              <td>{r.versionNo ? <>v{r.versionNo} <Badge value={r.versionStatus} /></> : null}</td>
              <td className="date">{fmt.date(r.validTo)}</td>
              <td className="num">{fmt.money(r.totalSellQuoteCcy, r.quoteCurrencyCode)}</td>
              {seeCost && <td className="num">{fmt.pct(r.marginPct)}</td>}<td>{r.ownerName}</td>
            </tr>
          ))}
          {q.data?.length === 0 && <tr><td colSpan={11} className="muted">No quotations yet.</td></tr>}
        </tbody>
      </table>
    </>
  )
}

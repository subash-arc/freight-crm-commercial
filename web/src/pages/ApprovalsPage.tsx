import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import { ErrorBox, fmt } from '../components/ui'

/** Approval inbox: steps assigned to me as line manager, or open to my role (HOD, GM) for my entity. */
export default function ApprovalsPage() {
  const qc = useQueryClient()
  const q = useQuery({ queryKey: ['inbox'], queryFn: quotesApi.inbox })
  const decide = useMutation({
    mutationFn: (a: { id: number; decision: string; rowVersion: number; comment?: string }) => quotesApi.decide(a.id, a.decision, a.rowVersion, a.comment),
    onSuccess: () => qc.invalidateQueries(),
  })
  return (
    <>
      <div className="page-head"><h2>Approvals</h2></div>
      <ErrorBox error={q.error ?? decide.error} />
      <table className="grid">
        <thead><tr><th>Quote</th><th>Customer</th><th>Version</th><th>Step</th><th>Why</th><th className="num">Sell (base)</th>
          <th className="num">Margin</th><th>Requested by</th><th /></tr></thead>
        <tbody>
          {q.data?.map(a => (
            <tr key={a.quoteApprovalId}>
              <td><Link to={`/quotes/${a.quoteHeaderId}`}>{a.quoteNo}</Link></td><td>{a.customerName}</td><td>v{a.versionNo}</td>
              <td>{a.stepNo}{a.requiredRoleCode ? ` · ${a.requiredRoleCode}` : ' · line manager'}</td><td>{a.triggerReason}</td>
              <td className="num">{fmt.money(a.totalSellBase)}</td><td className="num">{fmt.money(a.marginBase)} · {fmt.pct(a.marginPct)}</td>
              <td>{a.requestedByName}</td>
              <td className="actions">
                <button className="btn small primary" onClick={() => decide.mutate({ id: a.quoteApprovalId, decision: 'APPROVED', rowVersion: a.rowVersion })}>Approve</button>
                <button className="btn small" onClick={() => { const c = prompt('What should change?'); if (c) decide.mutate({ id: a.quoteApprovalId, decision: 'RETURNED', rowVersion: a.rowVersion, comment: c }) }}>Return</button>
                <button className="btn small danger" onClick={() => { const c = prompt('Reason for rejection'); if (c) decide.mutate({ id: a.quoteApprovalId, decision: 'REJECTED', rowVersion: a.rowVersion, comment: c }) }}>Reject</button>
              </td>
            </tr>
          ))}
          {q.data?.length === 0 && <tr><td colSpan={9} className="muted">Nothing waiting for you.</td></tr>}
        </tbody>
      </table>
    </>
  )
}

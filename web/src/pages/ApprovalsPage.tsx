import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, type DirectApproval, type PendingApproval } from '../api/endpoints'
import { useLookupMap } from '../components/hooks'
import { ErrorBox, Section, fmt } from '../components/ui'
import Delegations from './Delegations'

/** Approval inbox: open steps of my department and role, steps handed to me, and my delegations. */
export default function ApprovalsPage() {
  const qc = useQueryClient()
  const q = useQuery({ queryKey: ['inbox'], queryFn: quotesApi.inbox })
  const users = useLookupMap('appUser')
  const [handing, setHanding] = useState<number | null>(null)
  const act = useMutation({ mutationFn: (fn: () => Promise<unknown>) => fn(), onSuccess: () => { setHanding(null); qc.invalidateQueries() } })
  const decide = (a: PendingApproval, decision: string, question?: string) => {
    const comment = question ? prompt(question) : undefined
    if (question && !comment) return
    act.mutate(() => quotesApi.decide(a.quoteApprovalId, decision, a.rowVersion, comment ?? undefined))
  }
  // a department sees the figures of its own services
  const sell = (a: PendingApproval) => a.scopeSellBase ?? a.totalSellBase
  const margin = (a: PendingApproval) => a.scopeSellBase == null ? { amount: a.marginBase, pct: a.marginPct }
    : { amount: a.scopeMarginBase, pct: a.scopeMarginBase != null && a.scopeSellBase !== 0 ? a.scopeMarginBase / a.scopeSellBase * 100 : undefined }

  return (
    <div className="stack">
      <div className="page-head"><h2>Approvals</h2></div>
      <ErrorBox error={q.error ?? act.error} />
      <div className="table-wrap"><table className="grid">
        <thead><tr><th>Quote</th><th>Customer</th><th>For</th><th>Approve as</th><th>Why</th><th className="num">Sell (base)</th>
          <th className="num">Margin</th><th>Requested by</th><th /></tr></thead>
        <tbody>
          {q.data?.map(a => (
            <tr key={a.quoteApprovalId}>
              <td><Link to={`/quotes/${a.quoteHeaderId}`}>{a.quoteNo}</Link> v{a.versionNo}</td><td>{a.customerName}</td>
              <td>{a.departmentName ?? 'Whole quotation'}{a.scopeText && <div className="muted">{a.scopeText}</div>}</td>
              <td>{a.requiredRoleName ?? 'Line manager'}{a.onBehalfOfId != null && <div className="muted">for {users.get(a.onBehalfOfId)}</div>}</td>
              <td>{a.triggerReason}</td>
              <td className="num">{fmt.money(sell(a))}</td><td className="num">{fmt.money(margin(a).amount)} · {fmt.pct(margin(a).pct)}</td>
              <td>{a.requestedByName}</td>
              <td className="actions">
                {handing === a.quoteApprovalId
                  ? <HandOver step={a} busy={act.isPending} onCancel={() => setHanding(null)}
                      onPick={to => act.mutate(() => quotesApi.delegateStep(a.quoteApprovalId, to, a.rowVersion))} />
                  : <>
                    <button className="btn small primary" disabled={act.isPending} onClick={() => decide(a, 'APPROVED')}>Approve</button>
                    <button className="btn small" disabled={act.isPending} onClick={() => decide(a, 'RETURNED', 'What should change?')}>Return</button>
                    <button className="btn small danger" disabled={act.isPending} onClick={() => decide(a, 'REJECTED', 'Reason for rejection')}>Reject</button>
                    {a.forwardTo && <button className="btn small" disabled={act.isPending} onClick={() => decide(a, 'FORWARDED', `Why should the ${a.forwardTo} decide?`)}>Forward to {a.forwardTo}</button>}
                    {a.canDelegate && <button className="btn small" onClick={() => setHanding(a.quoteApprovalId)}>Delegate</button>}
                  </>}
              </td>
            </tr>
          ))}
          {q.data?.length === 0 && <tr><td colSpan={9} className="muted">Nothing waiting for you.</td></tr>}
        </tbody>
      </table></div>
      <DirectApprovals />
      <Delegations />
    </div>
  )
}

/** Quotations still with people below me. I can decide them myself once I confirm that I reviewed them. */
function DirectApprovals() {
  const qc = useQueryClient()
  const q = useQuery({ queryKey: ['direct-approvals'], queryFn: quotesApi.direct })
  const [reviewed, setReviewed] = useState<Record<string, boolean>>({})
  const act = useMutation({ mutationFn: (fn: () => Promise<unknown>) => fn(), onSuccess: () => qc.invalidateQueries() })
  const decide = (a: DirectApproval, decision: string, question?: string) => {
    const comment = question ? prompt(question) : undefined
    if (question && !comment) return
    act.mutate(() => quotesApi.decideDirectly(a.approvalIds, decision, !!reviewed[a.approvalIds.join()], comment ?? undefined))
  }
  if (!q.error && !q.data?.length) return null
  return (
    <Section title="Still with others: you can decide directly">
      <ErrorBox error={q.error ?? act.error} />
      <div className="table-wrap"><table className="grid">
        <thead><tr><th>Quote</th><th>Customer</th><th>For</th><th>Waiting for</th><th>Why</th><th className="num">Sell (base)</th><th className="num">Margin</th><th>Requested by</th><th>Reviewed</th><th /></tr></thead>
        <tbody>{q.data?.map(a => {
          const key = a.approvalIds.join()
          return (
            <tr key={key}>
              <td><Link to={`/quotes/${a.quoteHeaderId}`}>{a.quoteNo}</Link> v{a.versionNo}</td><td>{a.customerName}</td>
              <td>{a.departmentName ?? 'Whole quotation'}{a.scopeText && <div className="muted">{a.scopeText}</div>}</td><td>{a.waitingFor}</td><td>{a.triggerReason}</td>
              <td className="num">{fmt.money(a.sellBase)}</td>
              <td className="num">{fmt.money(a.marginBase)} · {fmt.pct(a.marginBase != null && a.sellBase ? a.marginBase / a.sellBase * 100 : undefined)}</td>
              <td>{a.requestedByName}</td>
              <td><input type="checkbox" aria-label={`I reviewed ${a.quoteNo}`} checked={!!reviewed[key]} onChange={e => setReviewed({ ...reviewed, [key]: e.target.checked })} /></td>
              <td className="actions">
                <button className="btn small primary" disabled={!reviewed[key] || act.isPending} onClick={() => decide(a, 'APPROVED')}>Approve</button>
                {a.forwardTo && <button className="btn small" disabled={!reviewed[key] || act.isPending} onClick={() => decide(a, 'FORWARDED', `Why should the ${a.forwardTo} decide?`)}>Forward to {a.forwardTo}</button>}
                <button className="btn small" disabled={act.isPending} onClick={() => decide(a, 'RETURNED', 'What should change?')}>Return</button>
                <button className="btn small danger" disabled={act.isPending} onClick={() => decide(a, 'REJECTED', 'Reason for rejection')}>Reject</button>
              </td>
            </tr>)
        })}</tbody>
      </table></div>
    </Section>
  )
}

function HandOver({ step, busy, onPick, onCancel }: { step: PendingApproval; busy: boolean; onPick: (userId: number) => void; onCancel: () => void }) {
  const people = useQuery({ queryKey: ['delegates', step.quoteApprovalId], queryFn: () => quotesApi.delegates(step.quoteApprovalId) })
  const [to, setTo] = useState('')
  return (
    <>
      <select aria-label="Delegate to" value={to} onChange={e => setTo(e.target.value)}>
        <option value="">Delegate to…</option>
        {people.data?.map(p => <option key={p.userId} value={p.userId}>{p.fullName}</option>)}
      </select>
      <button className="btn small primary" disabled={!to || busy} onClick={() => onPick(Number(to))}>Hand over</button>
      <button className="btn small" onClick={onCancel}>Cancel</button>
      <ErrorBox error={people.error} />
    </>
  )
}

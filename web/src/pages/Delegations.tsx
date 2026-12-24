import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { delegationsApi, quotesApi, type DelegationOption } from '../api/endpoints'
import { todayIn } from '../auth/time'
import { useLookupMap } from '../components/hooks'
import { RefSelect } from '../components/FieldInput'
import { ErrorBox, Section, fmt } from '../components/ui'

/** Hand all approvals of a role to somebody else for a period. An administrator can do it for another person. */
export default function Delegations() {
  const qc = useQueryClient()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const list = useQuery({ queryKey: ['delegations'], queryFn: delegationsApi.list })
  const users = useLookupMap('appUser'), roles = useLookupMap('role'), departments = useLookupMap('department'), entities = useLookupMap('legalEntity')
  const [adding, setAdding] = useState(false)
  const act = useMutation({ mutationFn: (fn: () => Promise<unknown>) => fn(), onSuccess: () => { setAdding(false); qc.invalidateQueries({ queryKey: ['delegations'] }) } })
  const what = (o: { roleId: number; departmentId?: number | null; legalEntityId: number }) =>
    `${roles.get(o.roleId) ?? ''}, ${o.departmentId != null ? departments.get(o.departmentId) ?? '' : 'whole quotations'} (${entities.get(o.legalEntityId) ?? ''})`

  return (
    <Section title="Delegations" actions={!adding && <button className="btn small" onClick={() => setAdding(true)}>Delegate for a period</button>}>
      <ErrorBox error={list.error ?? act.error} />
      {adding && <NewDelegation today={todayIn(me.data?.timeZone)} admin={!!me.data?.isAdmin} what={what} busy={act.isPending} onCancel={() => setAdding(false)}
        onSave={d => act.mutate(() => delegationsApi.create(d))} />}
      <div className="table-wrap"><table className="grid">
        <thead><tr><th>From</th><th>To</th><th>Approves as</th><th>Starts</th><th>Ends</th><th>Reason</th><th /></tr></thead>
        <tbody>
          {list.data?.map(d => (
            <tr key={d.approvalDelegationId}>
              <td>{users.get(d.fromUserId)}</td><td>{users.get(d.toUserId)}</td><td>{what(d)}</td>
              <td>{fmt.date(d.validFrom)}</td><td>{d.validTo ? fmt.date(d.validTo) : 'Until ended'}</td><td>{d.reason}</td>
              <td className="actions">{(d.fromUserId === me.data?.userId || me.data?.isAdmin) &&
                <button className="btn small" disabled={act.isPending} onClick={() => act.mutate(() => delegationsApi.end(d))}>End now</button>}</td>
            </tr>))}
          {list.data?.length === 0 && <tr><td colSpan={7} className="muted">No delegations.</td></tr>}
        </tbody>
      </table></div>
    </Section>
  )
}

function NewDelegation({ today, admin, what, busy, onSave, onCancel }: {
  today: string; admin: boolean; what: (o: DelegationOption) => string; busy: boolean
  onSave: (d: Parameters<typeof delegationsApi.create>[0]) => void; onCancel: () => void
}) {
  const [fromUserId, setFrom] = useState<number | null>(null)
  const [index, setIndex] = useState(0)
  const [to, setTo] = useState('')
  const [validFrom, setValidFrom] = useState(today)
  const [validTo, setValidTo] = useState('')
  const [reason, setReason] = useState('')
  const options = useQuery({ queryKey: ['delegation-options', fromUserId], queryFn: () => delegationsApi.options(fromUserId) })
  const chosen = options.data?.[index]
  return (
    <div className="stack">
      <ErrorBox error={options.error} />
      <div className="form-grid">
        {admin && <label><span>For (empty = me)</span><RefSelect entity="appUser" value={fromUserId} onChange={v => { setFrom(v); setIndex(0); setTo('') }} /></label>}
        <label><span>Approvals to hand over *</span>
          <select value={index} onChange={e => { setIndex(Number(e.target.value)); setTo('') }}>
            {options.data?.map((o, i) => <option key={i} value={i}>{what(o)}</option>)}
          </select></label>
        <label><span>Hand to *</span>
          <select value={to} onChange={e => setTo(e.target.value)}>
            <option value="">—</option>
            {chosen?.candidates.map(c => <option key={c.userId} value={c.userId}>{c.fullName}</option>)}
          </select></label>
        <label><span>Starts *</span><input type="date" value={validFrom} onChange={e => setValidFrom(e.target.value)} /></label>
        <label><span>Ends (empty = until ended)</span><input type="date" value={validTo} min={validFrom} onChange={e => setValidTo(e.target.value)} /></label>
        <label><span>Reason</span><input value={reason} maxLength={500} onChange={e => setReason(e.target.value)} /></label>
      </div>
      {options.data?.length === 0 && <p className="muted">There are no approvals to hand over here, or nobody who may receive them.</p>}
      <div className="row gap">
        <button className="btn primary" disabled={!chosen || !to || !validFrom || busy} onClick={() => onSave({
          fromUserId, legalEntityId: chosen!.legalEntityId, roleId: chosen!.roleId, departmentId: chosen!.departmentId,
          toUserId: Number(to), validFrom, validTo: validTo || null, reason: reason || null,
        })}>Delegate</button>
        <button className="btn" onClick={onCancel}>Cancel</button>
      </div>
    </div>
  )
}

import { useEffect, useState } from 'react'
import { useLocation, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import { todayIn, useZoneLabel } from '../auth/time'
import { ActionForm, cancelFields, lostFields, type Action } from '../components/ActionForm'
import { useLookupMap } from '../components/hooks'
import { useQuotationTypes } from '../meta/quotationTypes'
import type { QuoteHeader } from '../api/types'
import { Badge, ErrorBox, Section, fmt } from '../components/ui'
import { label } from '../meta/meta'
import QuoteDetails from './QuoteDetails'
import VersionEditor from './VersionEditor'

export default function QuotePage() {
  const id = Number(useParams().id)
  const qc = useQueryClient()
  const warnings = (useLocation().state as { warnings?: string[] } | null)?.warnings ?? []
  const q = useQuery({ queryKey: ['quote', id], queryFn: () => quotesApi.detail(id) })
  const types = useQuotationTypes()
  const parties = useLookupMap('party')
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const zone = useZoneLabel()
  const [versionId, setVersionId] = useState<number | null>(null)
  useEffect(() => { if (q.data && versionId == null) setVersionId(q.data.header.currentVersionId ?? q.data.versions.at(-1)?.quoteVersionId ?? null) }, [q.data, versionId])
  const [action, setAction] = useState<Action | null>(null)
  /** Reloads the quote, and opens the version it goes on with when that is another one. */
  const changed = async (goTo?: number) => {
    qc.invalidateQueries({ queryKey: ['quotes'] })
    await qc.invalidateQueries({ queryKey: ['quote', id] })
    if (goTo) setVersionId(goTo)
  }
  const act = useMutation({
    mutationFn: (fn: () => Promise<number | void>) => fn(),
    onSuccess: r => { setAction(null); qc.invalidateQueries({ queryKey: ['version'] }); return changed(typeof r === 'number' ? r : undefined) },
  })
  const open = (a: Action) => { act.reset(); setAction(a) }

  if (q.error) return <ErrorBox error={q.error} />
  if (!q.data) return <p className="muted">Loading…</p>
  const h = q.data.header
  const rights = q.data.rights
  const setup = types.of(h.quotationTypeId)
  // after a revision the header points at the new version: follow it
  const current = h.currentVersionId
  const version = (vid?: number | null) => q.data.versions.find(v => v.quoteVersionId === vid)
  const shown = versionId && q.data.versions.some(v => v.quoteVersionId === versionId) ? versionId : current

  const isOpen = !['WON', 'HANDED_OVER', 'LOST', 'CANCELLED'].includes(h.headerStatus!)
  const withCustomer = ['SENT', 'COUNTERED'].includes(version(shown)?.versionStatus ?? '')
  const mayReopen = !!q.data.reopenUntil && !!me.data && q.data.reopenUntil.slice(0, 10) >= todayIn(me.data.timeZone)

  return (
    <>
      <div className="page-head">
        <div><h2>{h.quoteNo} <Badge value={h.headerStatus} /></h2>
          <div className="muted">{parties.get(h.customerId)} · {setup.name} · {h.quoteType?.toLowerCase()}{setup.isFreight && <> · {h.direction?.toLowerCase()}</>} · {setup.scopeNames(h.serviceScope)}
            {h.customerRef && <> · ref {h.customerRef}</>}</div></div>
        <div className="row gap wrap">
          {h.headerStatus === 'WON' && rights.handover &&
            <button className="btn primary" onClick={() => open({
              title: 'Hand over to Operations', button: 'Hand over', fields: [{ name: 'jobRef', label: 'Operations job reference', maxLength: 50 }, { name: 'remarks', label: 'Remarks', type: 'long' }],
              run: a => act.mutate(() => quotesApi.handover(id, a)),
            })}>Hand over to Operations</button>}
          {isOpen && rights.close && !(withCustomer && rights.answer) &&
            <button className="btn" onClick={() => open({
              title: 'Mark as lost', button: 'Mark as lost', danger: true, fields: lostFields, run: a => act.mutate(() => quotesApi.lost(id, a)),
            })}>Mark as lost</button>}
          {isOpen && rights.close &&
            <button className="btn danger" onClick={() => open({
              title: 'Cancel this quotation', button: 'Cancel the quotation', danger: true, fields: cancelFields,
              note: 'Use this when we do not quote or take the enquiry back. If the customer said no, record it as lost.',
              run: a => act.mutate(() => quotesApi.cancel(id, a)),
            })}>Cancel quotation</button>}
          {mayReopen && rights.reopen &&
            <button className="btn primary" onClick={() => open({
              title: 'Reopen this quotation', button: 'Reopen', fields: [{ name: 'reason', label: 'Why', type: 'long', maxLength: 500, required: true }],
              note: 'Starts a new draft copied from the last version, valid from today with today’s exchange rates. Check the buy rates before you submit it.',
              run: a => act.mutate(() => quotesApi.reopenQuote(id, a.reason)),
            })}>Reopen</button>}
        </div>
      </div>
      <Outcome header={h} reopenUntil={mayReopen ? q.data.reopenUntil : null} />
      {action && <ActionForm key={action.title} action={action} busy={act.isPending} onClose={() => setAction(null)} />}
      <ErrorBox error={act.error} />
      {warnings.length > 0 && <div className="notice"><b>Check these lines from the template.</b><ul>{warnings.map(w => <li key={w}>{w}</li>)}</ul></div>}
      <QuoteDetails header={h} editable={isOpen && rights.edit} onSaved={() => changed()} />
      <div className="tabs">
        {q.data.versions.map(v => (
          <button key={v.quoteVersionId} className={`tab ${v.quoteVersionId === shown ? 'on' : ''}`} onClick={() => setVersionId(v.quoteVersionId!)}>
            v{v.versionNo} <Badge value={v.versionStatus} />
          </button>
        ))}
      </div>
      {shown && <VersionEditor key={shown} versionId={shown} quotationTypeId={h.quotationTypeId} rights={rights} quoteOpen={isOpen}
        versions={q.data.versions} onChanged={changed} />}
      <Section title="History">
        <table className="grid"><thead><tr><th>When ({zone})</th><th>Level</th><th>From</th><th>To</th><th>Remarks</th></tr></thead>
          <tbody>{[...q.data.history].reverse().map(x => (
            <tr key={x.quoteStatusHistoryId}><td>{fmt.dateTime(x.changedAt)}</td><td>{x.statusLevel.toLowerCase()}</td>
              <td><Badge value={x.fromStatus} /></td><td><Badge value={x.toStatus} /></td><td>{x.remarks}</td></tr>))}</tbody></table>
      </Section>
    </>
  )
}

/** How a closed quotation ended. */
function Outcome({ header: h, reopenUntil }: { header: QuoteHeader; reopenUntil?: string | null }) {
  const parts = h.headerStatus === 'LOST' ? ['Lost', h.lostReason && label(h.lostReason), h.competitorName && `Competitor: ${h.competitorName}`, h.lostRemarks]
    : h.headerStatus === 'CANCELLED' ? ['Cancelled', h.cancelReason && label(h.cancelReason), h.lostRemarks]
      : h.headerStatus === 'HANDED_OVER' ? ['Handed over to Operations', h.handoverJobRef && `Job ${h.handoverJobRef}`]
        : h.headerStatus === 'EXPIRED' ? ['The validity has ended. Revise the expired version to offer it again, or mark the quotation as lost.'] : null
  if (!parts) return null
  return <p className="muted">{parts.filter(Boolean).join(' · ')}{reopenUntil && ` · can be reopened until ${fmt.date(reopenUntil)}`}</p>
}

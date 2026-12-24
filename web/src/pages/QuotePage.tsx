import { useEffect, useState } from 'react'
import { useLocation, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import { useZoneLabel } from '../auth/time'
import { useLookupMap } from '../components/hooks'
import { useQuotationTypes } from '../meta/quotationTypes'
import { Badge, ErrorBox, Section, fmt } from '../components/ui'
import VersionEditor from './VersionEditor'

export default function QuotePage() {
  const id = Number(useParams().id)
  const qc = useQueryClient()
  const warnings = (useLocation().state as { warnings?: string[] } | null)?.warnings ?? []
  const q = useQuery({ queryKey: ['quote', id], queryFn: () => quotesApi.detail(id) })
  const types = useQuotationTypes()
  const parties = useLookupMap('party')
  const zone = useZoneLabel()
  const [versionId, setVersionId] = useState<number | null>(null)
  useEffect(() => { if (q.data && versionId == null) setVersionId(q.data.header.currentVersionId ?? q.data.versions.at(-1)?.quoteVersionId ?? null) }, [q.data, versionId])
  const changed = () => { qc.invalidateQueries({ queryKey: ['quote', id] }); qc.invalidateQueries({ queryKey: ['quotes'] }) }
  const handover = useMutation({ mutationFn: (ref: string) => quotesApi.handover(id, ref), onSuccess: changed })

  if (q.error) return <ErrorBox error={q.error} />
  if (!q.data) return <p className="muted">Loading…</p>
  const h = q.data.header
  const rights = q.data.rights
  const setup = types.of(h.quotationTypeId)
  // after a revision the header points at the new version: follow it
  const current = h.currentVersionId
  const shown = versionId && q.data.versions.some(v => v.quoteVersionId === versionId) ? versionId : current

  return (
    <>
      <div className="page-head">
        <div><h2>{h.quoteNo} <Badge value={h.headerStatus} /></h2>
          <div className="muted">{parties.get(h.customerId)} · {setup.name} · {h.quoteType?.toLowerCase()}{setup.isFreight && <> · {h.direction?.toLowerCase()}</>} · {setup.scopeNames(h.serviceScope)}
            {h.customerRef && <> · ref {h.customerRef}</>}</div></div>
        <div className="row gap">
          {h.headerStatus === 'WON' && rights.handover &&
            <button className="btn primary" onClick={() => { const r = prompt('Operations job reference (optional)') ?? ''; handover.mutate(r) }}>Hand over to Operations</button>}
        </div>
      </div>
      <ErrorBox error={handover.error} />
      {warnings.length > 0 && <div className="notice"><b>Check these lines from the template.</b><ul>{warnings.map(w => <li key={w}>{w}</li>)}</ul></div>}
      <div className="tabs">
        {q.data.versions.map(v => (
          <button key={v.quoteVersionId} className={`tab ${v.quoteVersionId === shown ? 'on' : ''}`} onClick={() => setVersionId(v.quoteVersionId!)}>
            v{v.versionNo} <Badge value={v.versionStatus} />
          </button>
        ))}
      </div>
      {shown && <VersionEditor key={shown} versionId={shown} quotationTypeId={h.quotationTypeId} rights={rights} onChanged={changed} />}
      <Section title="History">
        <table className="grid"><thead><tr><th>When ({zone})</th><th>Level</th><th>From</th><th>To</th><th>Remarks</th></tr></thead>
          <tbody>{[...q.data.history].reverse().map(x => (
            <tr key={x.quoteStatusHistoryId}><td>{fmt.dateTime(x.changedAt)}</td><td>{x.statusLevel.toLowerCase()}</td>
              <td><Badge value={x.fromStatus} /></td><td><Badge value={x.toStatus} /></td><td>{x.remarks}</td></tr>))}</tbody></table>
      </Section>
    </>
  )
}

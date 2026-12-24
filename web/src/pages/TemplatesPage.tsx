import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, templatesApi } from '../api/endpoints'
import type { QuoteTemplate } from '../api/types'
import { useLookupMap } from '../components/hooks'
import { ErrorBox, Section, fmt } from '../components/ui'
import { label } from '../meta/meta'
import { useQuotationTypes } from '../meta/quotationTypes'
import { useCan } from '../meta/permissions'
import { canEdit } from '../meta/templates'

export default function TemplatesPage() {
  const nav = useNavigate()
  const qc = useQueryClient()
  const can = useCan()
  const [archived, setArchived] = useState(false)
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const list = useQuery({ queryKey: ['templates', archived], queryFn: () => templatesApi.list(archived) })
  const refresh = () => qc.invalidateQueries({ queryKey: ['templates'] })
  const copy = useMutation({
    mutationFn: ({ t, name }: { t: QuoteTemplate; name: string }) => templatesApi.copy(t.quoteTemplateId!, name),
    onSuccess: b => { refresh(); nav(`/templates/${b.template.quoteTemplateId}`) },
  })
  const setActive = useMutation({ mutationFn: (t: QuoteTemplate) => templatesApi.setActive(t, !t.isActive), onSettled: refresh })
  const askCopy = (t: QuoteTemplate) => { const name = prompt('Name of your copy', `${t.templateName} (my version)`); if (name?.trim()) copy.mutate({ t, name }) }
  const all = list.data ?? []
  const rows = (scope: string) => all.filter(t => t.templateScope === scope)

  const table = (scope: string, empty: string) => (
    <TemplateTable rows={rows(scope)} empty={list.isLoading ? 'Loading…' : empty} editable={t => canEdit(me.data, t)} onCopy={askCopy} onToggle={t => setActive.mutate(t)} />
  )
  return (
    <>
      <div className="page-head">
        <h2>Quotation templates</h2>
        <div className="row gap">
          <label className="inline"><input type="checkbox" checked={archived} onChange={e => setArchived(e.target.checked)} /> show archived</label>
          {can('TEMPLATE', 'create') && <Link className="btn primary" to="/templates/new">New template</Link>}
        </div>
      </div>
      <ErrorBox error={list.error ?? copy.error ?? setActive.error} />
      <Section title="Standard templates">{table('STANDARD', 'No standard templates yet.')}</Section>
      <Section title="Customized templates">{table('CUSTOM', 'None yet. Copy a standard template, or open a quote and choose Save as template.')}</Section>
    </>
  )
}

function TemplateTable({ rows, empty, editable, onCopy, onToggle }: {
  rows: QuoteTemplate[]; empty: string; editable: (t: QuoteTemplate) => boolean; onCopy: (t: QuoteTemplate) => void; onToggle: (t: QuoteTemplate) => void
}) {
  const can = useCan()
  const types = useQuotationTypes()
  const parties = useLookupMap('party')
  const entities = useLookupMap('legalEntity')
  if (rows.length === 0) return <p className="muted">{empty}</p>
  return (
    <div className="table-wrap"><table className="grid">
      <thead><tr><th>Template</th><th>Type</th><th>Services</th><th>Direction</th><th>Customer</th><th>Entity</th><th>Last changed</th><th /></tr></thead>
      <tbody>{rows.map(t => (
        <tr key={t.quoteTemplateId}>
          <td><Link to={`/templates/${t.quoteTemplateId}`}><b>{t.templateName}</b></Link>{!t.isActive && <span className="badge grey">archived</span>}
            {t.description && <div className="muted small">{t.description}</div>}</td>
          <td>{types.of(t.quotationTypeId).name}</td><td>{types.of(t.quotationTypeId).scopeNames(t.serviceScope)}</td>
          <td>{!types.of(t.quotationTypeId).isFreight ? '' : t.direction ? label(t.direction) : 'Any'}</td>
          <td>{t.customerId ? parties.get(t.customerId) : 'Any'}</td><td>{t.legalEntityId ? entities.get(t.legalEntityId) : 'All'}</td>
          <td>{fmt.date(t.updatedAt ?? t.createdAt)}</td>
          <td className="actions"><span className="row gap push">
            {t.isActive && can('QUOTE', 'create') && <Link className="btn small primary" to={`/quotes/new?template=${t.quoteTemplateId}`}>Use</Link>}
            {can('TEMPLATE', 'create') && <button className="btn small" onClick={() => onCopy(t)}>Copy</button>}
            {editable(t) && <button className="btn small" onClick={() => onToggle(t)}>{t.isActive ? 'Archive' : 'Restore'}</button>}
          </span></td>
        </tr>))}</tbody>
    </table></div>
  )
}

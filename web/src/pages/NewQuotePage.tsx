import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useMutation, useQuery } from '@tanstack/react-query'
import { quotesApi, templatesApi, type CreateQuoteRequest } from '../api/endpoints'
import type { QuoteTemplate } from '../api/types'
import { RefSelect } from '../components/FieldInput'
import { useLookup } from '../components/hooks'
import { ErrorBox, Section } from '../components/ui'
import { useQuotationTypes } from '../meta/quotationTypes'
import { templatesFor } from '../meta/templates'

/** Enquiry intake: what kind of quotation, who, which entity and currency, and which services to bundle (one leg is created per service). */
export default function NewQuotePage() {
  const nav = useNavigate()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const types = useQuotationTypes()
  const [req, setReq] = useState<CreateQuoteRequest>({
    legalEntityId: 0, customerId: 0, quoteType: 'SPOT', direction: 'IMPORT', quoteCurrencyId: 0, services: [],
  })
  const setup = types.of(req.quotationTypeId)
  const entityId = req.legalEntityId || me.data?.legalEntityId || 0
  const allowed = useLookup<{ currencyId: number }>('entityCurrency', entityId || undefined)
  const allowedIds = new Set((allowed.data ?? []).map(a => a.currencyId))
  const create = useMutation({
    mutationFn: () => quotesApi.create({ ...req, quotationTypeId: setup.id, legalEntityId: entityId }),
    onSuccess: d => nav(`/quotes/${d.header.quoteHeaderId}`, { state: { warnings: d.warnings ?? [] } }),
  })
  const set = (patch: Partial<CreateQuoteRequest>) => setReq({ ...req, ...patch })

  const [params] = useSearchParams()
  const templates = useQuery({ queryKey: ['templates', false], queryFn: () => templatesApi.list() })
  const offered = templatesFor(templates.data ?? [], setup.id, entityId, req.customerId)
  const chosen = templates.data?.find(t => t.quoteTemplateId === req.quoteTemplateId)
  const content = useQuery({
    queryKey: ['template', req.quoteTemplateId], queryFn: () => templatesApi.get(req.quoteTemplateId!), enabled: !!req.quoteTemplateId,
  })
  const charges = content.data?.legs.flatMap(l => l.charges) ?? []

  /** Fills the form from the template; anything it leaves open keeps what the user already typed. */
  const pick = (t?: QuoteTemplate) => {
    if (!t) return set({ quoteTemplateId: null, services: [] })
    set({
      quoteTemplateId: t.quoteTemplateId, quotationTypeId: t.quotationTypeId, services: t.serviceScope?.split('+') ?? [],
      legalEntityId: t.legalEntityId ?? req.legalEntityId, customerId: t.customerId ?? req.customerId,
      quoteType: t.quoteType ?? req.quoteType, direction: t.direction ?? req.direction,
      quoteCurrencyId: t.quoteCurrencyId ?? req.quoteCurrencyId,
      incotermId: t.incotermId ?? req.incotermId, incotermPlace: t.incotermPlace ?? req.incotermPlace,
      termMonths: t.termMonths ?? req.termMonths,
    })
  }
  // opened with "Use" on the Templates screen
  const wanted = Number(params.get('template'))
  const loaded = templates.data
  useEffect(() => {
    const t = wanted ? loaded?.find(x => x.quoteTemplateId === wanted) : undefined
    if (t) pick(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps -- only when the link or the list changes
  }, [wanted, loaded])

  // a template for another type, entity or customer cannot stay selected
  const change = (patch: Partial<CreateQuoteRequest>) => {
    const next = { ...req, ...patch }
    const fits = !chosen || templatesFor([chosen], next.quotationTypeId ?? setup.id, next.legalEntityId || entityId, next.customerId).length > 0
    setReq(fits ? next : { ...next, quoteTemplateId: null, services: [] })
  }
  const changeType = (id: number) => {
    if (id === setup.id) return
    const offered = new Set(types.of(id).services.map(s => s.serviceCode))
    setReq({ ...req, quotationTypeId: id, quoteTemplateId: null, services: chosen ? [] : req.services.filter(s => offered.has(s)) })
  }
  const toggle = (code: string) =>
    set({ services: req.services.includes(code) ? req.services.filter(s => s !== code) : [...req.services, code] })

  return (
    <>
      <div className="page-head"><h2>New quotation</h2></div>
      <Section title="Quotation type">
        <div className="chips">
          {types.types.map(t => (
            <button key={t.quotationTypeId} className={`chip ${t.quotationTypeId === setup.id ? 'on' : ''}`} aria-pressed={t.quotationTypeId === setup.id}
              onClick={() => changeType(t.quotationTypeId!)}>{t.typeName}</button>
          ))}
        </div>
        <p className="muted">{types.types.find(t => t.quotationTypeId === setup.id)?.description}</p>
        <ErrorBox error={types.error} />
      </Section>
      <Section title="Start from a template (optional)">
        <div className="form-grid">
          <label><span>Template</span>
            <select value={req.quoteTemplateId ?? ''} onChange={e => pick(templates.data?.find(t => t.quoteTemplateId === Number(e.target.value)))}>
              <option value="">Blank quote</option>
              {[['STANDARD', 'Standard templates'], ['CUSTOM', 'Customized templates']].map(([scope, title]) => (
                <optgroup key={scope} label={title}>
                  {offered.filter(t => t.templateScope === scope).map(t => <option key={t.quoteTemplateId} value={t.quoteTemplateId!}>{t.templateName}</option>)}
                </optgroup>
              ))}
            </select></label>
        </div>
        {chosen && <p className="muted">{chosen.description && <>{chosen.description} </>}
          {content.data && <>Fills in {setup.scopeNames(chosen.serviceScope)} with {charges.length} charge
            {charges.length === 1 ? '' : 's'}, {charges.filter(c => c.sellRate != null).length} of them priced. You can change everything in the quote.</>}</p>}
        <ErrorBox error={templates.error ?? content.error} />
      </Section>
      <Section title="Enquiry">
        <div className="form-grid">
          <label><span>Legal entity *</span>
            <RefSelect entity="legalEntity" value={entityId || null} required onChange={v => change({ legalEntityId: v ?? 0, quoteCurrencyId: 0 })} /></label>
          <label><span>Customer *</span>
            <RefSelect entity="party" value={req.customerId || null} required filter={r => !!r.isCustomer} onChange={v => change({ customerId: v ?? 0 })} /></label>
          <label><span>Pricing basis</span>
            <select value={req.quoteType} onChange={e => set({ quoteType: e.target.value })}>
              <option>SPOT</option><option>CONTRACT</option><option>TENDER</option></select></label>
          {setup.isFreight && <label><span>Direction</span>
            <select value={req.direction} onChange={e => set({ direction: e.target.value })}>
              <option>IMPORT</option><option>EXPORT</option><option value="CROSS_TRADE">CROSS TRADE</option><option>DOMESTIC</option></select></label>}
          <label><span>Quote currency *</span>
            <RefSelect entity="currency" value={req.quoteCurrencyId || null} required
              filter={r => allowedIds.size === 0 || allowedIds.has(Number(r.currencyId))} onChange={v => set({ quoteCurrencyId: v ?? 0 })} /></label>
          {setup.isFreight && <label><span>Incoterm</span>
            <RefSelect entity="incoterm" value={req.incotermId ?? null} onChange={v => set({ incotermId: v })} /></label>}
          {setup.isFreight && <label><span>Named place</span><input value={req.incotermPlace ?? ''} onChange={e => set({ incotermPlace: e.target.value })} /></label>}
          <label><span>Customer reference</span><input value={req.customerRef ?? ''} onChange={e => set({ customerRef: e.target.value })} /></label>
          <label><span>{setup.isFreight ? 'Cargo ready' : 'Start date'}</span><input type="date" value={req.cargoReadyDate ?? ''} onChange={e => set({ cargoReadyDate: e.target.value || null })} /></label>
          {!setup.isFreight && <label><span>Contract term (months)</span>
            <input type="number" min={1} max={240} step={1} placeholder="Empty for a single job" value={req.termMonths ?? ''}
              onChange={e => set({ termMonths: e.target.value ? Number(e.target.value) : null })} /></label>}
          <label><span>Channel</span>
            <select value={req.enquiryChannel ?? ''} onChange={e => set({ enquiryChannel: e.target.value || undefined })}>
              <option value="">—</option><option>EMAIL</option><option>PHONE</option><option>PORTAL</option><option value="WALK_IN">WALK IN</option></select></label>
        </div>
      </Section>
      <Section title={setup.isFreight ? 'Services (one leg each; clearance attaches to the freight leg)' : 'Services'}>
        <div className="chips">
          {setup.services.map(s => (
            <button key={s.serviceCode} className={`chip ${req.services.includes(s.serviceCode) ? 'on' : ''}`} onClick={() => toggle(s.serviceCode)}>
              {s.serviceName}
            </button>
          ))}
        </div>
      </Section>
      <ErrorBox error={create.error} />
      <div className="row gap">
        <button className="btn primary" disabled={!setup.id || !req.customerId || !req.quoteCurrencyId || create.isPending} onClick={() => create.mutate()}>
          Create quote
        </button>
        <button className="btn" onClick={() => nav(-1)}>Cancel</button>
      </div>
    </>
  )
}

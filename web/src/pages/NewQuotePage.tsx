import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useMutation, useQuery } from '@tanstack/react-query'
import { quotesApi, type CreateQuoteRequest } from '../api/endpoints'
import type { ServiceType } from '../api/types'
import { RefSelect } from '../components/FieldInput'
import { useLookup } from '../components/hooks'
import { ErrorBox, Section } from '../components/ui'

/** Enquiry intake: who, which entity and currency, and which services to bundle (one leg is created per service). */
export default function NewQuotePage() {
  const nav = useNavigate()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const services = useLookup<ServiceType>('serviceType')
  const [req, setReq] = useState<CreateQuoteRequest>({
    legalEntityId: 0, customerId: 0, quoteType: 'SPOT', direction: 'IMPORT', quoteCurrencyId: 0, services: [],
  })
  const entityId = req.legalEntityId || me.data?.legalEntityId || 0
  const allowed = useLookup<{ currencyId: number }>('entityCurrency', entityId || undefined)
  const allowedIds = new Set((allowed.data ?? []).map(a => a.currencyId))
  const create = useMutation({
    mutationFn: () => quotesApi.create({ ...req, legalEntityId: entityId }),
    onSuccess: d => nav(`/quotes/${d.header.quoteHeaderId}`),
  })
  const set = (patch: Partial<CreateQuoteRequest>) => setReq({ ...req, ...patch })
  const toggle = (code: string) =>
    set({ services: req.services.includes(code) ? req.services.filter(s => s !== code) : [...req.services, code] })

  return (
    <>
      <div className="page-head"><h2>New quote</h2></div>
      <Section title="Enquiry">
        <div className="form-grid">
          <label><span>Legal entity *</span>
            <RefSelect entity="legalEntity" value={entityId || null} required onChange={v => set({ legalEntityId: v ?? 0, quoteCurrencyId: 0 })} /></label>
          <label><span>Customer *</span>
            <RefSelect entity="party" value={req.customerId || null} required filter={r => !!r.isCustomer} onChange={v => set({ customerId: v ?? 0 })} /></label>
          <label><span>Quote type</span>
            <select value={req.quoteType} onChange={e => set({ quoteType: e.target.value })}>
              <option>SPOT</option><option>CONTRACT</option><option>TENDER</option></select></label>
          <label><span>Direction</span>
            <select value={req.direction} onChange={e => set({ direction: e.target.value })}>
              <option>IMPORT</option><option>EXPORT</option><option value="CROSS_TRADE">CROSS TRADE</option><option>DOMESTIC</option></select></label>
          <label><span>Quote currency *</span>
            <RefSelect entity="currency" value={req.quoteCurrencyId || null} required
              filter={r => allowedIds.size === 0 || allowedIds.has(Number(r.currencyId))} onChange={v => set({ quoteCurrencyId: v ?? 0 })} /></label>
          <label><span>Incoterm</span>
            <RefSelect entity="incoterm" value={req.incotermId ?? null} onChange={v => set({ incotermId: v })} /></label>
          <label><span>Named place</span><input value={req.incotermPlace ?? ''} onChange={e => set({ incotermPlace: e.target.value })} /></label>
          <label><span>Customer reference</span><input value={req.customerRef ?? ''} onChange={e => set({ customerRef: e.target.value })} /></label>
          <label><span>Cargo ready</span><input type="date" value={req.cargoReadyDate ?? ''} onChange={e => set({ cargoReadyDate: e.target.value || null })} /></label>
          <label><span>Channel</span>
            <select value={req.enquiryChannel ?? ''} onChange={e => set({ enquiryChannel: e.target.value || undefined })}>
              <option value="">—</option><option>EMAIL</option><option>PHONE</option><option>PORTAL</option><option value="WALK_IN">WALK IN</option></select></label>
        </div>
      </Section>
      <Section title="Services (one leg each; clearance attaches to the freight leg)">
        <div className="chips">
          {services.data?.filter(s => s.isActive).map(s => (
            <button key={s.serviceCode} className={`chip ${req.services.includes(s.serviceCode) ? 'on' : ''}`} onClick={() => toggle(s.serviceCode)}>
              {s.serviceName}
            </button>
          ))}
        </div>
      </Section>
      <ErrorBox error={create.error} />
      <div className="row gap">
        <button className="btn primary" disabled={!req.customerId || !req.quoteCurrencyId || create.isPending} onClick={() => create.mutate()}>
          Create quote
        </button>
        <button className="btn" onClick={() => nav(-1)}>Cancel</button>
      </div>
    </>
  )
}

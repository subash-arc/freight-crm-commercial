import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, templatesApi, type TemplateBundle, type TemplateLegBundle } from '../api/endpoints'
import type { QuoteTemplate, ServiceType, TemplateCharge, TemplateEquipment, TemplateLeg, TemplateTerm } from '../api/types'
import { metaOf, type EntityMeta } from '../meta/meta'
import { useQuotationTypes, type TypeSetup } from '../meta/quotationTypes'
import { DETAIL, NOT_IN_TEMPLATE, hasEquipment, legFields } from '../meta/legFields'
import { canEdit, canManage } from '../meta/templates'
import { LocalTable } from '../components/LocalTable'
import { RecordForm } from '../components/RecordForm'
import { PeriodSelect, chargeCell, vehicleCell } from '../components/typeCells'
import { UomSelect } from '../components/UomSelect'
import { useLookup } from '../components/hooks'
import { ErrorBox, Section } from '../components/ui'

type Row = Record<string, unknown>

const HEADER_FIELDS = ['templateName', 'description', 'legalEntityId', 'customerId', 'quoteType', 'direction', 'quoteCurrencyId',
  'incotermId', 'incotermPlace', 'validityDays', 'termMonths', 'priceModel', 'paymentTermsDays', 'managementScope', 'remarks']
const CHARGE_COLS = ['chargeCodeId', 'chargeSide', 'description', 'basis', 'ratePeriod', 'quantity', 'buyRate', 'buyCurrencyId', 'vendorId',
  'sellRate', 'sellCurrencyId', 'chargeStatus', 'billingBehaviour', 'priceDisplay']
const BUY_COLS = ['buyRate', 'buyCurrencyId', 'vendorId']
const EMPTY: TemplateBundle = { template: { templateName: '', quotationTypeId: 0, templateScope: 'CUSTOM', isActive: true }, legs: [], terms: [] }

/** In a template every detail may stay open, so nothing is marked as required or shown with a value that is not set. */
const optional = (meta: EntityMeta) => ({ ...meta, fields: meta.fields.map(f => ({ ...f, required: false })) })

/** The whole template is edited on screen and saved in one go. */
export default function TemplatePage() {
  const param = useParams().id!
  const id = param === 'new' ? null : Number(param)
  const nav = useNavigate()
  const qc = useQueryClient()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const services = useLookup<ServiceType>('serviceType')
  const types = useQuotationTypes()
  const q = useQuery({ queryKey: ['template', id], queryFn: () => templatesApi.get(id!), enabled: id != null })
  const [draft, setDraft] = useState<TemplateBundle>(EMPTY)
  const [dirty, setDirty] = useState(false)
  useEffect(() => { setDraft(id == null ? EMPTY : q.data ?? EMPTY); setDirty(false) }, [id, q.data])
  const save = useMutation({
    mutationFn: () => templatesApi.save(draft),
    onSuccess: b => {
      qc.setQueryData(['template', b.template.quoteTemplateId], b)
      qc.invalidateQueries({ queryKey: ['templates'] })
      if (id == null) nav(`/templates/${b.template.quoteTemplateId}`, { replace: true })
    },
  })
  if (q.error) return <ErrorBox error={q.error} />
  if (types.error) return <ErrorBox error={types.error} />
  if ((id != null && !q.data) || !types.ready) return <p className="muted">Loading…</p>

  const t = draft.template
  const setup = types.of(t.quotationTypeId)
  const editable = id == null || canEdit(me.data, q.data!.template)
  const change = (patch: Partial<TemplateBundle>) => { setDraft({ ...draft, ...patch }); setDirty(true) }
  const setLeg = (i: number, l: TemplateLegBundle) => change({ legs: draft.legs.map((x, k) => (k === i ? l : x)) })
  const addLeg = (serviceTypeId: number) => change({
    legs: [...draft.legs, { leg: { quoteTemplateId: 0, serviceTypeId, seqNo: Math.max(0, ...draft.legs.map(l => l.leg.seqNo)) + 1 }, equipment: [], charges: [] }],
  })

  return (
    <>
      <div className="page-head">
        <div><h2>{id == null ? 'New template' : q.data!.template.templateName}</h2>
          <div className="muted">{t.templateScope === 'STANDARD' ? 'Standard template' : 'Customized template'}
            {!t.isActive && ' · archived'}{!editable && ' · read only, copy it from the list to customize it'}</div></div>
        <div className="row gap">
          {id != null && t.isActive && !dirty && <Link className="btn" to={`/quotes/new?template=${id}`}>Use for a new quote</Link>}
          {editable && <button className="btn primary" disabled={!t.templateName.trim() || !draft.legs.length || save.isPending || (id != null && !dirty)}
            onClick={() => save.mutate()}>Save template</button>}
          <Link className="btn" to="/templates">Back</Link>
        </div>
      </div>
      <ErrorBox error={save.error} />
      <Section title="General" actions={editable && canManage(me.data, t.legalEntityId) && (
        <label className="inline">Kind <select value={t.templateScope} onChange={e => change({ template: { ...t, templateScope: e.target.value as QuoteTemplate['templateScope'] } })}>
          <option value="CUSTOM">Customized</option><option value="STANDARD">Standard</option></select></label>)}>
        <div className="form-grid">
          <label><span>Quotation type *</span>
            <select value={setup.id} disabled={!editable || draft.legs.length > 0} title={draft.legs.length > 0 ? 'Remove the services first to change the type' : undefined}
              onChange={e => change({ template: { ...t, quotationTypeId: Number(e.target.value) } })}>
              {types.types.concat(types.types.some(x => x.quotationTypeId === setup.id) ? [] : [{ quotationTypeId: setup.id, typeCode: '', typeName: setup.name, sortNo: 0 }])
                .map(x => <option key={x.quotationTypeId} value={x.quotationTypeId!}>{x.typeName}</option>)}
            </select></label>
        </div>
        <RecordForm meta={metaOf('quoteTemplate')} value={t as unknown as Row} only={setup.fields(HEADER_FIELDS)} disabled={!editable}
          onChange={v => change({ template: v as unknown as QuoteTemplate })} />
        <p className="muted small">Anything left empty is chosen on the quote.</p>
      </Section>

      <Section title="Services and charges">
        {draft.legs.map((l, i) => (
          <LegEditor key={l.leg.seqNo} value={l} all={draft.legs} services={services.data ?? []} setup={setup} editable={editable}
            showBuy={!!me.data?.canSeeBuyRates} onChange={x => setLeg(i, x)}
            onRemove={() => change({ legs: draft.legs.filter((_, k) => k !== i) })} />
        ))}
        {editable && <select value="" onChange={e => addLeg(Number(e.target.value))}>
          <option value="">Add a service…</option>
          {setup.services.map(s => <option key={s.serviceTypeId} value={s.serviceTypeId!}>{s.serviceName}</option>)}
        </select>}
      </Section>

      <Section title="Terms and conditions">
        <p className="muted small">Pick a library term to always use its current wording, or write your own. With no terms here, the quote gets the usual ones.</p>
        <LocalTable<TemplateTerm> meta={metaOf('templateTerm')} rows={draft.terms} editable={editable} columns={['sortNo', 'termTemplateId', 'termText']}
          newRow={() => ({ quoteTemplateId: 0, sortNo: (draft.terms.length + 1) * 10 })} onChange={terms => change({ terms })} />
      </Section>
    </>
  )
}

function LegEditor({ value, all, services, setup, editable, showBuy, onChange, onRemove }: {
  value: TemplateLegBundle; all: TemplateLegBundle[]; services: ServiceType[]; setup: TypeSetup; editable: boolean; showBuy: boolean
  onChange: (l: TemplateLegBundle) => void; onRemove: () => void
}) {
  const { leg, equipment, charges } = value
  const nameOf = setup.serviceName
  const mode = services.find(s => s.serviceTypeId === leg.serviceTypeId)?.modeGroup
  const detail = DETAIL[mode ?? '']
  const patchLeg = (p: Partial<TemplateLeg>) => onChange({ ...value, leg: { ...leg, ...p } })
  const setDetail = (v: Row) => {
    const filled = Object.fromEntries(Object.entries(v).filter(([, x]) => x != null && x !== '' && x !== false))
    patchLeg({ detailJson: Object.keys(filled).length ? JSON.stringify(filled) : null })
  }
  return (
    <div className="leg">
      <div className="leg-head">
        <b>{nameOf(leg.serviceTypeId)}</b>
        <span className="row gap push">
          {all.length > 1 && <label className="inline small">Serves <select value={leg.servesSeqNo ?? ''} disabled={!editable}
            onChange={e => patchLeg({ servesSeqNo: e.target.value ? Number(e.target.value) : null })}>
            <option value="">—</option>
            {all.filter(o => o.leg.seqNo !== leg.seqNo).map(o => <option key={o.leg.seqNo} value={o.leg.seqNo}>{nameOf(o.leg.serviceTypeId)}</option>)}
          </select></label>}
          {editable && <button className="btn small danger" onClick={onRemove}>Remove</button>}
        </span>
      </div>
      <h4>Charges</h4>
      <LocalTable<TemplateCharge> meta={setup.words('templateCharge')} rows={charges} editable={editable}
        columns={setup.fields(showBuy ? CHARGE_COLS : CHARGE_COLS.filter(c => !BUY_COLS.includes(c)))}
        cells={{ ...chargeCell(setup), basis: (r, patch, disabled) => <UomSelect freight={setup.isFreight} ofCosts={setup.hasProviderCosts} basis={r.basis} equipmentTypeId={r.equipmentTypeId} disabled={disabled}
          onChange={v => patch(v as Partial<TemplateCharge>)} />,
          ratePeriod: (r, patch, disabled) => <PeriodSelect value={r.ratePeriod} disabled={disabled} onChange={v => patch({ ratePeriod: v })} /> }}
        newRow={() => ({ templateLegId: 0, quoteTemplateId: 0, chargeCodeId: 0, seqNo: charges.length + 1, quantity: 1, chargeStatus: 'INCLUDED', priceDisplay: 'ITEMISED' })}
        onChange={c => onChange({ ...value, charges: c })} />
      {hasEquipment(mode) && <>
        <h4>{setup.isFreight ? 'Equipment' : 'Vehicles'}</h4>
        <LocalTable<TemplateEquipment> meta={setup.words('templateEquipment')} rows={equipment} editable={editable} columns={setup.fields(['equipmentTypeId', 'quantity', 'ownership'])}
          cells={vehicleCell(setup)}
          newRow={() => ({ templateLegId: 0, quoteTemplateId: 0, equipmentTypeId: 0, quantity: 1, ownership: 'COC' })}
          onChange={e => onChange({ ...value, equipment: e })} />
      </>}
      <details>
        <summary>{setup.isFreight ? 'Route and service details' : 'Service details'}</summary>
        <RecordForm meta={optional(setup.words('templateLeg'))} value={leg as unknown as Row} only={setup.fields(legFields(mode, setup.isFreight))} disabled={!editable}
          onChange={v => onChange({ ...value, leg: v as unknown as TemplateLeg })} />
        {detail && <RecordForm meta={optional(setup.words(detail.entity))} value={leg.detailJson ? JSON.parse(leg.detailJson) as Row : {}} disabled={!editable}
          only={setup.fields(detail.fields).filter(f => !NOT_IN_TEMPLATE.has(f))} onChange={setDetail} />}
      </details>
    </div>
  )
}

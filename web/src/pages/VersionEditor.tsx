import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, type QuoteRights, type VersionBundle, type VersionPart } from '../api/endpoints'
import type { QuoteApproval, QuoteLeg, QuoteVersion, ServiceType } from '../api/types'
import { useZoneLabel } from '../auth/time'
import { metaOf, type EntityMeta } from '../meta/meta'
import { useCan } from '../meta/permissions'
import { useQuotationTypes, type TypeSetup } from '../meta/quotationTypes'
import { DETAIL, hasEquipment, legFields } from '../meta/legFields'
import SaveAsTemplate from './SaveAsTemplate'
import { ActionForm, lostFields, type Action } from '../components/ActionForm'
import { RecordForm } from '../components/RecordForm'
import { EditableTable } from '../components/EditableTable'
import { PeriodSelect, chargeCell, vehicleCell } from '../components/typeCells'
import { UomSelect } from '../components/UomSelect'
import { useLookup, useLookupMap } from '../components/hooks'
import { Badge, ErrorBox, Section, fmt } from '../components/ui'

type Row = Record<string, unknown>

const VERSION_FIELDS = ['quoteCurrencyId', 'incotermId', 'incotermPlace', 'validFrom', 'validTo', 'validityBasis',
  'cargoReadyDate', 'termMonths', 'priceModel', 'paymentTermsDays', 'shipperId', 'consigneeId', 'notifyPartyId', 'managementScope', 'remarks']
const COST_COLS = ['buyRate', 'buyCurrencyId', 'vendorId', 'buySource']
const CHARGE_COLS = ['chargeCodeId', 'chargeSide', 'description', 'basis', 'ratePeriod', 'quantity', 'buyRate', 'buyCurrencyId', 'vendorId', 'buySource',
  'sellRate', 'sellCurrencyId', 'chargeStatus', 'billingBehaviour', 'priceDisplay']

const MONTHLY: Record<string, string> = { sellAmount: 'Sell per month (or once)', marginBase: 'Margin per month (or once)' }

export default function VersionEditor({ versionId, quotationTypeId, rights, quoteOpen, versions, onChanged }: {
  versionId: number; quotationTypeId: number; rights: QuoteRights; quoteOpen: boolean; versions: QuoteVersion[]
  /** With the id of another version when the quote goes on with that one. */
  onChanged: (goTo?: number) => void
}) {
  const qc = useQueryClient()
  const key = ['version', versionId]
  const q = useQuery({ queryKey: key, queryFn: () => quotesApi.version(versionId) })
  const services = useLookup<ServiceType>('serviceType')
  const types = useQuotationTypes()
  const setup = types.of(quotationTypeId)
  const currencies = useLookupMap('currency')
  const [error, setError] = useState<unknown>(null)
  const can = useCan()
  const [savingTemplate, setSavingTemplate] = useState(false)
  const [action, setAction] = useState<Action | null>(null)
  const refresh = (b?: VersionBundle, goTo?: number) => { if (b) qc.setQueryData(key, b); else qc.invalidateQueries({ queryKey: key }); onChanged(goTo) }

  const act = useMutation({
    mutationFn: (fn: () => Promise<unknown>) => fn(),
    onSuccess: r => { setError(null); setAction(null); refresh(r && typeof r === 'object' && 'version' in r ? (r as VersionBundle) : undefined, typeof r === 'number' ? r : undefined) },
    onError: setError,
  })
  const savePart = (part: VersionPart) => async (row: Row) => {
    try { await quotesApi.savePart(versionId, part, row); setError(null); refresh() } catch (e) { setError(e); throw e }
  }
  const delPart = (part: VersionPart, idKey: string) => async (row: Row) => {
    try { await quotesApi.deletePart(versionId, part, Number(row[idKey]), Number(row.rowVersion)); setError(null); refresh() } catch (e) { setError(e) }
  }

  if (q.isLoading || (!types.ready && !types.error)) return <p className="muted">Loading version…</p>
  if (q.error || types.error || !q.data) return <ErrorBox error={q.error ?? types.error} />
  const b = q.data
  const v = b.version
  const editable = v.versionStatus === 'DRAFT' && rights.edit
  const withCustomer = v.versionStatus === 'SENT' || v.versionStatus === 'COUNTERED'
  const unsent = (s?: string) => ['DRAFT', 'PENDING_APPROVAL', 'RELEASED'].includes(s!)
  // one version in preparation at a time; the API checks all of this again
  const mayRevise = quoteOpen && rights.edit && !unsent(v.versionStatus) && !versions.some(x => unsent(x.versionStatus))
  const mayDiscard = quoteOpen && rights.edit && unsent(v.versionStatus) && versions.some(x => ['SENT', 'COUNTERED', 'EXPIRED'].includes(x.versionStatus!))
  const open = (a: Action) => { setError(null); setAction(a) }
  const svc = new Map((services.data ?? []).map(s => [s.serviceTypeId!, s]))
  const ccy = currencies.get(v.quoteCurrencyId) ?? ''
  const priced = b.options.find(o => o.isSelected) ?? b.options[0]
  const minimum = b.legs.filter(l => l.quoteOptionId === priced?.quoteOptionId)
    .reduce((sum, l) => sum + (b.warehouse.find(w => w.quoteLegId === l.quoteLegId)?.minMonthlyAmount ?? 0), 0)

  return (
    <div className="stack">
      <div className="actions-bar">
        <div className="row gap"><b>v{v.versionNo}</b><Badge value={v.versionStatus} /><Badge value={v.approvalStatus} />
          {v.revisionReason && <span className="muted">· {v.revisionReason}</span>}</div>
        <div className="row gap wrap">
          {b.legs.length > 0 && !savingTemplate && can('TEMPLATE', 'create') && <button className="btn" onClick={() => setSavingTemplate(true)}>Save as template</button>}
          {editable && <>
            <button className="btn" onClick={() => act.mutate(() => quotesApi.recalculate(versionId))}>Recalculate</button>
            <button className="btn" onClick={() => act.mutate(() => quotesApi.refreshFx(versionId))}>Refresh FX</button>
            <button className="btn primary" onClick={() => act.mutate(() => quotesApi.submit(versionId))}>Submit for approval</button>
          </>}
          {rights.edit && (v.versionStatus === 'PENDING_APPROVAL' || v.versionStatus === 'RELEASED') &&
            <button className="btn" onClick={() => act.mutate(() => quotesApi.reopen(versionId))}>Reopen to edit</button>}
          {rights.send && v.versionStatus === 'RELEASED' &&
            <button className="btn primary" onClick={() => open({
              title: 'Mark as sent', button: 'Mark as sent', note: 'The version is locked from here on. Changes need a new version.',
              fields: [{ name: 'sentTo', label: 'Sent to (email)', maxLength: 500, required: true }, { name: 'remarks', label: 'Remarks', type: 'long' }],
              run: a => act.mutate(() => quotesApi.send(versionId, a.sentTo, a.remarks)),
            })}>Mark as sent</button>}
          {withCustomer && rights.answer && <>
            <button className="btn primary" onClick={() => open({
              title: 'Customer accepted', button: 'Record acceptance', note: 'This locks the rates. A revision still in preparation is dropped.',
              initial: { acceptanceChannel: 'EMAIL', option: String(priced?.quoteOptionId ?? '') },
              fields: [
                ...(b.options.length > 1 ? [{ name: 'option', label: 'Accepted option', required: true,
                  options: b.options.map((o): [string, string] => [String(o.quoteOptionId), `${o.optionCode} ${o.optionLabel ?? ''}`]) }] : []),
                { name: 'acceptanceChannel', label: 'Accepted by way of', options: ['EMAIL', 'SIGNATURE', 'PORTAL', 'PHONE'], required: true },
                { name: 'acceptedByName', label: 'Accepted by (name)', maxLength: 150 },
                { name: 'customerPoRef', label: 'Customer PO / reference', maxLength: 100 },
                { name: 'remarks', label: 'Remarks', type: 'long' }],
              run: ({ option, ...a }) => act.mutate(() => quotesApi.respond(versionId, { ...a, response: 'ACCEPTED', quoteOptionId: Number(option) || null })),
            })}>Customer accepted</button>
            {v.versionStatus === 'SENT' && <button className="btn" onClick={() => open({
              title: 'Customer countered', button: 'Record counter-offer',
              fields: [{ name: 'remarks', label: 'What did the customer ask for?', type: 'long', required: true }],
              run: a => act.mutate(() => quotesApi.respond(versionId, { ...a, response: 'COUNTERED' })),
            })}>Countered</button>}
          </>}
          {mayRevise &&
            <button className="btn" onClick={() => open({
              title: `Revise v${v.versionNo}`, button: 'Start the revision',
              note: withCustomer ? undefined : 'Copies this version into a new draft, valid from today with today’s exchange rates. Check the buy rates before you submit it.',
              fields: [{ name: 'reason', label: 'Reason for the revision', type: 'long', maxLength: 500, required: true }],
              run: a => act.mutate(() => quotesApi.revise(versionId, a.reason)),
            })}>Revise</button>}
          {withCustomer && rights.reopen &&
            <button className="btn" onClick={() => open({
              title: 'Withdraw the offer', button: 'Withdraw', danger: true,
              note: 'The customer can no longer accept this version. The quotation goes on with a draft copy that you can correct and send again. Tell the customer yourself; no message is sent.',
              fields: [{ name: 'reason', label: 'Why', type: 'long', maxLength: 500, required: true }],
              run: a => act.mutate(() => quotesApi.withdraw(versionId, a.reason)),
            })}>Withdraw offer</button>}
          {mayDiscard &&
            <button className="btn danger" onClick={() => open({
              title: `Discard v${v.versionNo}`, button: 'Discard', danger: true, note: 'The quotation goes back to the offer before it.', fields: [],
              run: () => act.mutate(() => quotesApi.discard(versionId)),
            })}>Discard this version</button>}
          {withCustomer && rights.answer &&
            <button className="btn danger" onClick={() => open({
              title: 'Customer declined', button: 'Record as lost', danger: true, fields: lostFields,
              run: a => act.mutate(() => quotesApi.respond(versionId, { ...a, response: 'DECLINED' })),
            })}>Customer declined</button>}
        </div>
      </div>
      {action && <ActionForm key={action.title} action={action} busy={act.isPending} onClose={() => setAction(null)} />}
      <ErrorBox error={error} />
      {savingTemplate && <SaveAsTemplate versionId={versionId} freight={setup.isFreight} onClose={() => setSavingTemplate(false)} />}

      <div className="totals">
        {v.termMonths != null && <>
          <div><span>Per month (estimate)</span><b>{fmt.money(v.monthlySellQuoteCcy, ccy)}</b></div>
          <div><span>One-off</span><b>{fmt.money(v.oneOffSellQuoteCcy, ccy)}</b></div>
        </>}
        <div><span>{v.termMonths != null ? `Sell over ${v.termMonths} month${v.termMonths === 1 ? '' : 's'}` : 'Sell'}</span><b>{fmt.money(v.totalSellQuoteCcy, ccy)}</b></div>
        <div><span>Sell (base)</span><b>{fmt.money(v.totalSellBase)}</b></div>
        {rights.seeCost && <div><span>Buy (base)</span><b>{fmt.money(v.totalBuyBase)}</b></div>}
        {rights.seeCost && <div><span>Margin</span><b>{fmt.money(v.marginBase)} · {fmt.pct(v.marginPct)}</b></div>}
        {setup.isFreight && <div><span>Duties / pass-through</span><b>{fmt.money(v.totalPassThroughBase)}</b></div>}
        {v.priceModel === 'OPEN_BOOK' && <div><span>Provider costs at cost (base)</span><b>{fmt.money(v.totalPassThroughBase)}</b></div>}
        <div><span>VAT</span><b>{fmt.money(v.totalTaxQuoteCcy, ccy)}</b></div>
      </div>

      {v.monthlySellQuoteCcy != null && v.monthlySellQuoteCcy < minimum &&
        <p className="muted">The monthly estimate is below the minimum monthly bill of {fmt.money(minimum, ccy)}. The totals use the estimate.</p>}

      {v.priceModel === 'OPEN_BOOK' &&
        <p className="muted">Open book: the customer pays the provider costs at the buy rate, so their sell rate follows it. The margin is on the management fee only.</p>}

      <VersionFields bundle={b} setup={setup} editable={editable} onSave={row => act.mutate(() => quotesApi.saveVersion(versionId, row as never))} />

      <Section title={setup.isFreight ? 'Cargo' : 'Goods'}>
        <EditableTable meta={setup.words('quoteCargoLine')} rows={b.cargo as unknown as Row[]} editable={editable}
          columns={setup.fields(['lineNo', 'commodity', 'packageCount', 'packageTypeId', 'lengthCm', 'widthCm', 'heightCm', 'grossWeightKg', 'volumeCbm', 'isStackable', 'isDg', 'dgClass', 'unNo', 'cargoValue', 'cargoValueCurrencyId'])}
          newRow={() => ({ lineNo: b.cargo.length + 1, commodity: '', isStackable: true, isDg: false })}
          onSave={savePart('cargo')} onDelete={delPart('cargo', 'quoteCargoLineId')} />
      </Section>

      {b.options.map(opt => (
        <Section key={opt.quoteOptionId} title={`Option ${opt.optionCode}${opt.optionLabel ? ' · ' + opt.optionLabel : ''}`}
          actions={<span className="muted">Sell {fmt.money(opt.totalSellBase)}{rights.seeCost && <> · margin {fmt.pct(opt.marginPct)}</>}</span>}>
          {b.legs.filter(l => l.quoteOptionId === opt.quoteOptionId).map(leg => (
            <LegCard key={leg.quoteLegId} leg={leg} bundle={b} service={svc.get(leg.serviceTypeId)} setup={setup} editable={editable} rights={rights}
              savePart={savePart} delPart={delPart} />
          ))}
          {editable && <AddLeg bundle={b} optionId={opt.quoteOptionId!} setup={setup} onAdd={savePart('legs')} />}
        </Section>
      ))}

      <Section title="Terms and conditions">
        <EditableTable meta={metaOf('quoteTerm')} rows={b.terms as unknown as Row[]} editable={editable} columns={['sortNo', 'termCategory', 'termText']}
          newRow={() => ({ sortNo: (b.terms.length + 1) * 10, termText: '' })} onSave={savePart('terms')} onDelete={delPart('terms', 'quoteTermId')} />
      </Section>

      {b.approvals.length > 0 && (
        <Section title="Approvals">
          <ApprovalSteps steps={b.approvals} />
        </Section>
      )}
    </div>
  )
}

/** Department steps first, then the steps on the whole quotation; earlier rounds that were cancelled come last. */
function ApprovalSteps({ steps }: { steps: QuoteApproval[] }) {
  const departments = useLookupMap('department'), roles = useLookupMap('role'), users = useLookupMap('appUser')
  const zone = useZoneLabel()
  const last = (a: QuoteApproval) => (a.decision === 'CANCELLED' ? 1 : 0)
  const rows = [...steps].sort((x, y) => last(x) - last(y) || Number(x.departmentId == null) - Number(y.departmentId == null)
    || (x.departmentId ?? 0) - (y.departmentId ?? 0) || x.stepNo - y.stepNo)
  const name = (id?: number | null) => (id == null ? '' : users.get(id) ?? '')
  return (
    <div className="table-wrap"><table className="grid">
      <thead><tr><th>For</th><th>Approver</th><th>Why</th><th>Decision</th><th>By</th><th>Comment</th><th>When ({zone})</th></tr></thead>
      <tbody>{rows.map(a => (
        <tr key={a.quoteApprovalId}>
          <td>{a.departmentId != null ? departments.get(a.departmentId) : 'Whole quotation'}{a.scopeText && <div className="muted">{a.scopeText}</div>}</td>
          <td>{a.requiredRoleId != null ? roles.get(a.requiredRoleId) : 'Line manager'}
            {a.decision === 'PENDING' && a.assignedToId != null && <div className="muted">with {name(a.assignedToId)}</div>}</td>
          <td>{a.triggerReason}</td><td><Badge value={a.decision} /></td>
          <td>{name(a.decidedById)}{a.decidedById != null && a.onBehalfOfId != null && <div className="muted">for {name(a.onBehalfOfId)}</div>}</td>
          <td>{a.decisionComment}</td><td>{fmt.dateTime(a.decidedAt)}</td>
        </tr>))}</tbody>
    </table></div>
  )
}

function VersionFields({ bundle, setup, editable, onSave }: { bundle: VersionBundle; setup: TypeSetup; editable: boolean; onSave: (r: Row) => void }) {
  const [draft, setDraft] = useState<Row>(bundle.version as unknown as Row)
  useEffect(() => setDraft(bundle.version as unknown as Row), [bundle.version])
  return (
    <Section title="Commercial terms" actions={editable && <button className="btn small" onClick={() => onSave(draft)}>Save</button>}>
      <RecordForm meta={setup.words('quoteVersion')} value={draft} onChange={setDraft} only={setup.fields(VERSION_FIELDS)} disabled={!editable} />
    </Section>
  )
}

function LegCard({ leg, bundle, service, setup, editable, rights, savePart, delPart }: {
  leg: QuoteLeg; bundle: VersionBundle; service?: ServiceType; setup: TypeSetup; editable: boolean; rights: QuoteRights
  savePart: (p: VersionPart) => (r: Row) => Promise<void>; delPart: (p: VersionPart, k: string) => (r: Row) => Promise<void>
}) {
  const [draft, setDraft] = useState<Row>(leg as unknown as Row)
  useEffect(() => setDraft(leg as unknown as Row), [leg])
  const mode = service?.modeGroup ?? ''
  const detail = DETAIL[mode]
  const detailRow = detail ? (bundle[detail.part === 'customs' ? 'customs' : detail.part as keyof VersionBundle] as unknown as Row[])
    .find(d => d.quoteLegId === leg.quoteLegId) : undefined
  const parent = bundle.legs.find(l => l.quoteLegId === leg.parentLegId)
  const charges = bundle.charges.filter(c => c.quoteLegId === leg.quoteLegId)
  const sellCcy = bundle.version.quoteCurrencyId
  const words = setup.words('quoteCharge')
  // on a contract a line holds one month; only lines charged once hold their full amount
  const chargeMeta = bundle.version.termMonths == null ? words
    : { ...words, fields: words.fields.map(f => (MONTHLY[f.name] ? { ...f, label: MONTHLY[f.name] } : f)) }

  return (
    <div className="leg">
      <div className="leg-head">
        <b>{leg.seqNo}. {setup.serviceName(leg.serviceTypeId)}</b>
        {parent && <span className="muted">serves {setup.isFreight ? 'leg ' : ''}{parent.seqNo}</span>}
        {leg.chargeableQty != null && <span className="pill">{leg.chargeableQty} {leg.chargeableUom?.toLowerCase()}</span>}
        <span className="muted">{rights.seeCost && <>buy {fmt.money(leg.legBuyBase)} · </>}sell {fmt.money(leg.legSellBase)}</span>
        {editable && <span className="row gap push">
          <button className="btn small" onClick={() => savePart('legs')(draft)}>{setup.isFreight ? 'Save leg' : 'Save service'}</button>
          <button className="btn small danger" onClick={() => delPart('legs', 'quoteLegId')(leg as unknown as Row)}>Remove</button>
        </span>}
      </div>
      <RecordForm meta={setup.words('quoteLeg')} value={draft} onChange={setDraft} only={setup.fields(legFields(mode, setup.isFreight))} disabled={!editable} />
      {detail && detailRow && <DetailForm meta={setup.words(detail.entity)} fields={setup.fields(detail.fields)} row={detailRow} editable={editable} onSave={savePart(detail.part)} />}
      {hasEquipment(mode) && (
        <>
          <h4>{setup.isFreight ? 'Equipment' : 'Vehicles'}</h4>
          <EditableTable meta={setup.words('legEquipment')} rows={bundle.equipment.filter(e => e.quoteLegId === leg.quoteLegId) as unknown as Row[]}
            editable={editable} columns={setup.fields(['equipmentTypeId', 'quantity', 'ownership', 'isOverweight', 'isOog', 'remarks'])}
            cells={vehicleCell(setup)}
            newRow={() => ({ quoteLegId: leg.quoteLegId, quantity: 1, ownership: 'COC' })}
            onSave={savePart('equipment')} onDelete={delPart('equipment', 'legEquipmentId')} />
        </>
      )}
      {mode === 'CUSTOMS' && (
        <>
          <h4>HS lines (duty estimate)</h4>
          <EditableTable meta={metaOf('legCustomsLine')} rows={bundle.customsLines.filter(e => e.quoteLegId === leg.quoteLegId) as unknown as Row[]}
            editable={editable} columns={['lineNo', 'hsCodeText', 'description', 'originCountryId', 'customsValue', 'valueCurrencyId', 'dutyRatePct', 'estDuty', 'estVat']}
            newRow={() => ({ quoteLegId: leg.quoteLegId, lineNo: 1 })}
            onSave={savePart('customs-lines')} onDelete={delPart('customs-lines', 'legCustomsLineId')} />
        </>
      )}
      <h4>Charges</h4>
      <EditableTable meta={chargeMeta} rows={charges as unknown as Row[]} editable={editable} columns={setup.fields(CHARGE_COLS).filter(c => rights.seeCost || !COST_COLS.includes(c))}
        readOnlyColumns={['sellAmount', ...(rights.seeCost ? ['marginBase'] : []), 'taxCodeId']} lockedColumns={rights.editCost ? [] : COST_COLS}
        cells={{ ...chargeCell(setup), basis: (r, patch, disabled) => (
          <UomSelect freight={setup.isFreight} ofCosts={setup.hasProviderCosts} basis={r.basis as string} equipmentTypeId={r.equipmentTypeId as number} disabled={disabled} onChange={patch} />),
          ratePeriod: (r, patch, disabled) => <PeriodSelect value={r.ratePeriod as string} disabled={disabled} onChange={v => patch({ ratePeriod: v })} /> }}
        newRow={() => ({ quoteLegId: leg.quoteLegId, seqNo: charges.length + 1, quantity: 1, sellCurrencyId: sellCcy, chargeStatus: 'INCLUDED', priceDisplay: 'ITEMISED' })}
        onSave={savePart('charges')} onDelete={delPart('charges', 'quoteChargeId')} />
    </div>
  )
}

function DetailForm({ meta, fields, row, editable, onSave }: { meta: EntityMeta; fields: string[]; row: Row; editable: boolean; onSave: (r: Row) => Promise<void> }) {
  const [draft, setDraft] = useState<Row>(row)
  useEffect(() => setDraft(row), [row])
  return (
    <div className="detail-form">
      <RecordForm meta={meta} value={draft} onChange={setDraft} only={fields} disabled={!editable} />
      {editable && <button className="btn small" onClick={() => onSave(draft)}>Save details</button>}
    </div>
  )
}

function AddLeg({ bundle, optionId, setup, onAdd }: { bundle: VersionBundle; optionId: number; setup: TypeSetup; onAdd: (r: Row) => Promise<void> }) {
  const [sid, setSid] = useState<number>(0)
  const next = Math.max(0, ...bundle.legs.filter(l => l.quoteOptionId === optionId).map(l => l.seqNo)) + 1
  return (
    <div className="row gap add-leg">
      <select value={sid} onChange={e => setSid(Number(e.target.value))}>
        <option value={0}>{setup.isFreight ? 'Add a service leg…' : 'Add a service…'}</option>
        {setup.services.map(s => <option key={s.serviceTypeId} value={s.serviceTypeId!}>{s.serviceName}</option>)}
      </select>
      <button className="btn small" disabled={!sid} onClick={() => onAdd({ quoteOptionId: optionId, serviceTypeId: sid, seqNo: next, issueHouseDoc: false })}>Add</button>
    </div>
  )
}

import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, type VersionBundle, type VersionPart } from '../api/endpoints'
import type { QuoteLeg, ServiceType } from '../api/types'
import { metaOf } from '../meta/meta'
import { RecordForm } from '../components/RecordForm'
import { EditableTable } from '../components/EditableTable'
import { UomSelect } from '../components/UomSelect'
import { useLookup, useLookupMap } from '../components/hooks'
import { Badge, ErrorBox, Section, fmt } from '../components/ui'

type Row = Record<string, unknown>

const VERSION_FIELDS = ['quoteCurrencyId', 'incotermId', 'incotermPlace', 'validFrom', 'validTo', 'validityBasis',
  'cargoReadyDate', 'paymentTermsDays', 'shipperId', 'consigneeId', 'notifyPartyId', 'remarks']
const LEG_FIELDS = ['originLocationId', 'destinationLocationId', 'pickupAddress', 'deliveryAddress', 'estTransitDays',
  'preferredVendorId', 'responsibilitySide', 'issueHouseDoc', 'houseDocType', 'masterDocType', 'consolidationType', 'remarks']
const CHARGE_COLS = ['chargeCodeId', 'chargeSide', 'description', 'basis', 'quantity', 'buyRate', 'buyCurrencyId', 'vendorId', 'buySource',
  'sellRate', 'sellCurrencyId', 'chargeStatus', 'billingBehaviour', 'priceDisplay']
const DETAIL: Record<string, { part: VersionPart; entity: string; fields: string[] }> = {
  AIR: { part: 'air', entity: 'legAir', fields: ['airlineId', 'routing', 'serviceLevel', 'volumetricDivisor', 'actualWeightKg', 'volumeWeightKg', 'chargeableWeightKg', 'weightBreak'] },
  OCEAN: { part: 'ocean', entity: 'legOcean', fields: ['carrierId', 'polId', 'podId', 'finalDeliveryId', 'transhipmentPortId', 'serviceContractNo', 'freeDaysDetention', 'freeDaysDemurrage', 'sailingFrequency'] },
  ROAD: { part: 'road', entity: 'legRoad', fields: ['truckTypeId', 'borderCrossings', 'transitPermitRequired', 'distanceKm', 'dropCount', 'isGroupage'] },
  RAIL: { part: 'rail', entity: 'legRail', fields: ['railOperatorId', 'originTerminalId', 'destTerminalId', 'wagonType'] },
  CUSTOMS: { part: 'customs', entity: 'legCustoms', fields: ['declarationType', 'customsAuthority', 'customsLocationId', 'clearingMode', 'hsLineCount', 'inspectionExpected', 'bondRequired', 'importerOfRecord', 'customerImporterCode', 'brokerAuthRef', 'dutyPayer', 'dutyPaymentMethod', 'customsValueBasis', 'permitsRequired'] },
  COURIER: { part: 'courier', entity: 'legCourier', fields: ['productType', 'courierId', 'zoneCode', 'volumetricDivisor', 'chargeableWeightKg', 'deliveryTerms', 'dutyRiskBufferPct'] },
}

export default function VersionEditor({ versionId, onChanged }: { versionId: number; onChanged: () => void }) {
  const qc = useQueryClient()
  const key = ['version', versionId]
  const q = useQuery({ queryKey: key, queryFn: () => quotesApi.version(versionId) })
  const services = useLookup<ServiceType>('serviceType')
  const currencies = useLookupMap('currency')
  const [error, setError] = useState<unknown>(null)
  const refresh = (b?: VersionBundle) => { if (b) qc.setQueryData(key, b); else qc.invalidateQueries({ queryKey: key }); onChanged() }

  const act = useMutation({
    mutationFn: (fn: () => Promise<unknown>) => fn(),
    onSuccess: r => { setError(null); refresh(r && typeof r === 'object' && 'version' in r ? (r as VersionBundle) : undefined) },
    onError: setError,
  })
  const savePart = (part: VersionPart) => async (row: Row) => {
    try { await quotesApi.savePart(versionId, part, row); setError(null); refresh() } catch (e) { setError(e); throw e }
  }
  const delPart = (part: VersionPart, idKey: string) => async (row: Row) => {
    try { await quotesApi.deletePart(versionId, part, Number(row[idKey]), Number(row.rowVersion)); setError(null); refresh() } catch (e) { setError(e) }
  }

  if (q.isLoading) return <p className="muted">Loading version…</p>
  if (q.error || !q.data) return <ErrorBox error={q.error} />
  const b = q.data
  const v = b.version
  const editable = v.versionStatus === 'DRAFT'
  const svc = new Map((services.data ?? []).map(s => [s.serviceTypeId!, s]))
  const ccy = currencies.get(v.quoteCurrencyId) ?? ''

  return (
    <div className="stack">
      <div className="actions-bar">
        <div className="row gap"><b>v{v.versionNo}</b><Badge value={v.versionStatus} /><Badge value={v.approvalStatus} />
          {v.revisionReason && <span className="muted">· {v.revisionReason}</span>}</div>
        <div className="row gap">
          {editable && <>
            <button className="btn" onClick={() => act.mutate(() => quotesApi.recalculate(versionId))}>Recalculate</button>
            <button className="btn" onClick={() => act.mutate(() => quotesApi.refreshFx(versionId))}>Refresh FX</button>
            <button className="btn primary" onClick={() => act.mutate(() => quotesApi.submit(versionId))}>Submit for approval</button>
          </>}
          {(v.versionStatus === 'PENDING_APPROVAL' || v.versionStatus === 'RELEASED') &&
            <button className="btn" onClick={() => act.mutate(() => quotesApi.reopen(versionId))}>Reopen to edit</button>}
          {v.versionStatus === 'RELEASED' &&
            <button className="btn primary" onClick={() => { const to = prompt('Send to (email)'); if (to) act.mutate(() => quotesApi.send(versionId, to)) }}>Mark as sent</button>}
          {(v.versionStatus === 'SENT' || v.versionStatus === 'COUNTERED') && <>
            <button className="btn primary" onClick={() => {
              const opt = b.options.length > 1 ? prompt(`Accepted option (${b.options.map(o => o.optionCode).join('/')})`) : b.options[0]?.optionCode
              const o = b.options.find(x => x.optionCode === opt)
              if (o) act.mutate(() => quotesApi.respond(versionId, { response: 'ACCEPTED', quoteOptionId: o.quoteOptionId, acceptanceChannel: 'EMAIL', customerPoRef: prompt('Customer PO / reference') ?? undefined }))
            }}>Customer accepted</button>
            <button className="btn" onClick={() => { const r = prompt('What did the customer ask for?'); if (r) act.mutate(() => quotesApi.respond(versionId, { response: 'COUNTERED', remarks: r })) }}>Countered</button>
            <button className="btn" onClick={() => { const r = prompt('Reason for revision'); if (r) act.mutate(() => quotesApi.revise(versionId, r)) }}>Revise</button>
            <button className="btn danger" onClick={() => { const r = prompt('Lost reason: PRICE, TRANSIT_TIME, SERVICE, NO_RESPONSE, COMPETITOR, OTHER', 'PRICE'); if (r) act.mutate(() => quotesApi.respond(versionId, { response: 'DECLINED', lostReason: r })) }}>Declined</button>
          </>}
        </div>
      </div>
      <ErrorBox error={error} />

      <div className="totals">
        <div><span>Sell</span><b>{fmt.money(v.totalSellQuoteCcy, ccy)}</b></div>
        <div><span>Sell (base)</span><b>{fmt.money(v.totalSellBase)}</b></div>
        <div><span>Buy (base)</span><b>{fmt.money(v.totalBuyBase)}</b></div>
        <div><span>Margin</span><b>{fmt.money(v.marginBase)} · {fmt.pct(v.marginPct)}</b></div>
        <div><span>Duties / pass-through</span><b>{fmt.money(v.totalPassThroughBase)}</b></div>
        <div><span>VAT</span><b>{fmt.money(v.totalTaxQuoteCcy, ccy)}</b></div>
      </div>

      <VersionFields bundle={b} editable={editable} onSave={row => act.mutate(() => quotesApi.saveVersion(versionId, row as never))} />

      <Section title="Cargo">
        <EditableTable meta={metaOf('quoteCargoLine')} rows={b.cargo as unknown as Row[]} editable={editable}
          columns={['lineNo', 'commodity', 'packageCount', 'packageTypeId', 'lengthCm', 'widthCm', 'heightCm', 'grossWeightKg', 'volumeCbm', 'isStackable', 'isDg', 'dgClass', 'unNo', 'cargoValue', 'cargoValueCurrencyId']}
          newRow={() => ({ lineNo: b.cargo.length + 1, commodity: '', isStackable: true, isDg: false })}
          onSave={savePart('cargo')} onDelete={delPart('cargo', 'quoteCargoLineId')} />
      </Section>

      {b.options.map(opt => (
        <Section key={opt.quoteOptionId} title={`Option ${opt.optionCode}${opt.optionLabel ? ' · ' + opt.optionLabel : ''}`}
          actions={<span className="muted">Sell {fmt.money(opt.totalSellBase)} · margin {fmt.pct(opt.marginPct)}</span>}>
          {b.legs.filter(l => l.quoteOptionId === opt.quoteOptionId).map(leg => (
            <LegCard key={leg.quoteLegId} leg={leg} bundle={b} service={svc.get(leg.serviceTypeId)} editable={editable}
              savePart={savePart} delPart={delPart} />
          ))}
          {editable && <AddLeg bundle={b} optionId={opt.quoteOptionId!} services={services.data ?? []} onAdd={savePart('legs')} />}
        </Section>
      ))}

      <Section title="Terms and conditions">
        <EditableTable meta={metaOf('quoteTerm')} rows={b.terms as unknown as Row[]} editable={editable} columns={['sortNo', 'termCategory', 'termText']}
          newRow={() => ({ sortNo: (b.terms.length + 1) * 10, termText: '' })} onSave={savePart('terms')} onDelete={delPart('terms', 'quoteTermId')} />
      </Section>

      {b.approvals.length > 0 && (
        <Section title="Approvals">
          <table className="grid"><thead><tr><th>Step</th><th>Why</th><th>Decision</th><th>Comment</th><th>When</th></tr></thead>
            <tbody>{b.approvals.map(a => (
              <tr key={a.quoteApprovalId}><td>{a.stepNo}</td><td>{a.triggerReason}</td><td><Badge value={a.decision} /></td>
                <td>{a.decisionComment}</td><td>{fmt.date(a.decidedAt)}</td></tr>))}</tbody></table>
        </Section>
      )}
    </div>
  )
}

function VersionFields({ bundle, editable, onSave }: { bundle: VersionBundle; editable: boolean; onSave: (r: Row) => void }) {
  const [draft, setDraft] = useState<Row>(bundle.version as unknown as Row)
  useEffect(() => setDraft(bundle.version as unknown as Row), [bundle.version])
  return (
    <Section title="Commercial terms" actions={editable && <button className="btn small" onClick={() => onSave(draft)}>Save</button>}>
      <RecordForm meta={metaOf('quoteVersion')} value={draft} onChange={setDraft} only={VERSION_FIELDS} disabled={!editable} />
    </Section>
  )
}

function LegCard({ leg, bundle, service, editable, savePart, delPart }: {
  leg: QuoteLeg; bundle: VersionBundle; service?: ServiceType; editable: boolean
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

  return (
    <div className="leg">
      <div className="leg-head">
        <b>{leg.seqNo}. {service?.serviceName ?? 'Service'}</b>
        {parent && <span className="muted">serves leg {parent.seqNo}</span>}
        {leg.chargeableQty != null && <span className="pill">{leg.chargeableQty} {leg.chargeableUom?.toLowerCase()}</span>}
        <span className="muted">buy {fmt.money(leg.legBuyBase)} · sell {fmt.money(leg.legSellBase)}</span>
        {editable && <span className="row gap push">
          <button className="btn small" onClick={() => savePart('legs')(draft)}>Save leg</button>
          <button className="btn small danger" onClick={() => delPart('legs', 'quoteLegId')(leg as unknown as Row)}>Remove</button>
        </span>}
      </div>
      <RecordForm meta={metaOf('quoteLeg')} value={draft} onChange={setDraft} only={LEG_FIELDS} disabled={!editable} />
      {detail && detailRow && <DetailForm entity={detail.entity} fields={detail.fields} row={detailRow} editable={editable} onSave={savePart(detail.part)} />}
      {(mode === 'OCEAN' || mode === 'ROAD' || mode === 'RAIL') && (
        <>
          <h4>Equipment</h4>
          <EditableTable meta={metaOf('legEquipment')} rows={bundle.equipment.filter(e => e.quoteLegId === leg.quoteLegId) as unknown as Row[]}
            editable={editable} columns={['equipmentTypeId', 'quantity', 'ownership', 'isOverweight', 'isOog', 'remarks']}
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
      <EditableTable meta={metaOf('quoteCharge')} rows={charges as unknown as Row[]} editable={editable} columns={CHARGE_COLS}
        readOnlyColumns={['sellAmount', 'marginBase', 'taxCodeId']}
        cells={{ basis: (r, patch, disabled) => (
          <UomSelect basis={r.basis as string} equipmentTypeId={r.equipmentTypeId as number} disabled={disabled} onChange={patch} />) }}
        newRow={() => ({ quoteLegId: leg.quoteLegId, seqNo: charges.length + 1, quantity: 1, sellCurrencyId: sellCcy, chargeStatus: 'INCLUDED', priceDisplay: 'ITEMISED' })}
        onSave={savePart('charges')} onDelete={delPart('charges', 'quoteChargeId')} />
    </div>
  )
}

function DetailForm({ entity, fields, row, editable, onSave }: { entity: string; fields: string[]; row: Row; editable: boolean; onSave: (r: Row) => Promise<void> }) {
  const [draft, setDraft] = useState<Row>(row)
  useEffect(() => setDraft(row), [row])
  return (
    <div className="detail">
      <RecordForm meta={metaOf(entity)} value={draft} onChange={setDraft} only={fields} disabled={!editable} />
      {editable && <button className="btn small" onClick={() => onSave(draft)}>Save details</button>}
    </div>
  )
}

function AddLeg({ bundle, optionId, services, onAdd }: { bundle: VersionBundle; optionId: number; services: ServiceType[]; onAdd: (r: Row) => Promise<void> }) {
  const [sid, setSid] = useState<number>(0)
  const next = Math.max(0, ...bundle.legs.filter(l => l.quoteOptionId === optionId).map(l => l.seqNo)) + 1
  return (
    <div className="row gap add-leg">
      <select value={sid} onChange={e => setSid(Number(e.target.value))}>
        <option value={0}>Add a service leg…</option>
        {services.filter(s => s.isActive).map(s => <option key={s.serviceTypeId} value={s.serviceTypeId!}>{s.serviceName}</option>)}
      </select>
      <button className="btn small" disabled={!sid} onClick={() => onAdd({ quoteOptionId: optionId, serviceTypeId: sid, seqNo: next, issueHouseDoc: false })}>Add</button>
    </div>
  )
}

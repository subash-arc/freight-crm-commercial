import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { entitiesApi, quotesApi } from '../api/endpoints'
import type { Contract, RateImportBatch, RateImportRow } from '../api/types'
import { RefSelect } from '../components/FieldInput'
import { useLookupMap } from '../components/hooks'
import { useCan } from '../meta/permissions'
import { useZoneLabel } from '../auth/time'
import { Icon } from '../shell/Icon'
import { Badge, ErrorBox, Section, fmt } from '../components/ui'

/** Buy-rate intake: upload a vendor sheet, review the parsed rows, publish into a vendor contract. */
export default function RatesPage() {
  const qc = useQueryClient()
  const can = useCan()
  const zone = useZoneLabel()
  const publisher = can('SUPPLIER_RATE', 'approve')
  const parties = useLookupMap('party')
  const batches = useQuery({ queryKey: ['batches'], queryFn: () => entitiesApi.list<RateImportBatch>('rate-import-batch') })
  const contracts = useQuery({ queryKey: ['contracts'], queryFn: () => entitiesApi.list<Contract>('contract'), enabled: publisher && can('CONTRACT', 'view') })
  const [file, setFile] = useState<File | null>(null)
  const [over, setOver] = useState(false)
  const [wrongType, setWrongType] = useState(false)
  const choose = (f?: File) => {
    if (!f) return
    const ok = f.name.toLowerCase().endsWith('.xlsx')
    setWrongType(!ok)
    setFile(ok ? f : null)
  }
  const [vendorId, setVendorId] = useState<number | null>(null)
  const [templateId, setTemplateId] = useState<number | null>(null)
  const [open, setOpen] = useState<number | null>(null)
  const rows = useQuery({ queryKey: ['batch-rows', open], enabled: open != null,
    queryFn: () => entitiesApi.list<RateImportRow>('rate-import-row', { parentId: open! }) })

  const upload = useMutation({
    mutationFn: async () => {
      const me = await quotesApi.me()
      const f = new FormData()
      f.append('file', file!); f.append('legalEntityId', String(me.legalEntityId))
      if (vendorId) f.append('vendorId', String(vendorId))
      if (templateId) f.append('templateId', String(templateId))
      return quotesApi.uploadRates(f)
    },
    onSuccess: b => { qc.invalidateQueries({ queryKey: ['batches'] }); setOpen(b.rateImportBatchId ?? null) },
  })
  const publish = useMutation({
    mutationFn: (a: { batchId: number; contractId: number }) => quotesApi.publishBatch(a.batchId, a.contractId),
    onSuccess: r => { alert(`${r.published} rates published, ${r.errors} rows with errors`); qc.invalidateQueries({ queryKey: ['batches'] }) },
  })

  return (
    <>
      <div className="page-head"><h2>Supplier data upload</h2></div>
      {can('SUPPLIER_RATE', 'create') && <Section title="Upload a supplier rate sheet">
        <div className="intake">
          <label className={`drop ${over ? 'over' : ''}`} onDragOver={e => { e.preventDefault(); setOver(true) }} onDragLeave={() => setOver(false)}
            onDrop={e => { e.preventDefault(); setOver(false); choose(e.dataTransfer.files[0]) }}>
            <Icon name="upload" />
            <b>{file ? file.name : 'Drop the supplier rate sheet here'}</b>
            <span>{file ? 'Choose or drop another file to replace it' : 'or choose an Excel file (.xlsx)'}</span>
            <input type="file" accept=".xlsx" onChange={e => choose(e.target.files?.[0])} />
          </label>
          <div className="stack">
            <label className="field"><span>Supplier</span><RefSelect entity="party" value={vendorId} filter={r => !!r.isVendor} onChange={setVendorId} /></label>
            <label className="field"><span>Mapping template</span><RefSelect entity="rateMappingTemplate" value={templateId} onChange={setTemplateId} /></label>
            <button className="btn primary" disabled={!file || upload.isPending} onClick={() => upload.mutate()}>Upload and check rows</button>
          </div>
        </div>
        {wrongType && <div className="error">Only Excel files (.xlsx) can be uploaded.</div>}
        <p className="muted small">Without a template, use these column headers: SERVICE_CODE, ORIGIN_CODE, DESTINATION_CODE, CHARGE_CODE,
          CHARGE_SIDE (ORIGIN or DESTINATION, needed for terminal handling), DESCRIPTION, UOM (40HC, 20GP, KG, BL…), WEIGHT_BREAK, RATE,
          CURRENCY_CODE, MIN_AMOUNT, VALID_FROM, VALID_TO, TRANSIT_DAYS. Carrier portals and email
          parsers can post the same rows to the inbound webhook.</p>
        <ErrorBox error={upload.error} />
      </Section>}
      <ErrorBox error={batches.error ?? contracts.error ?? publish.error} />
      <Section title="Recent uploads">
        <table className="grid">
          <thead><tr><th>Batch</th><th>Source</th><th>Supplier</th><th>Received ({zone})</th><th>Status</th><th className="num">Rows</th><th className="num">Errors</th><th /></tr></thead>
          <tbody>{batches.data?.map(b => (
            <tr key={b.rateImportBatchId}>
              <td><a onClick={() => setOpen(b.rateImportBatchId!)}>{b.batchNo}</a></td><td>{b.sourceType.replace(/_/g, ' ').toLowerCase()}</td>
              <td>{b.vendorId ? parties.get(b.vendorId) : ''}</td><td>{fmt.dateTime(b.receivedAt)}</td><td><Badge value={b.batchStatus} /></td>
              <td className="num">{b.totalRowCount}</td><td className="num">{b.errorRowCount}</td>
              <td>{publisher && b.batchStatus !== 'PUBLISHED' && b.batchStatus !== 'REJECTED' && (
                <select defaultValue="" onChange={e => e.target.value && publish.mutate({ batchId: b.rateImportBatchId!, contractId: Number(e.target.value) })}>
                  <option value="">Publish into contract…</option>
                  {contracts.data?.filter(c => c.contractSide === 'BUY').map(c => <option key={c.contractId} value={c.contractId!}>{c.contractNo} · {parties.get(c.partyId)}</option>)}
                </select>)}</td>
            </tr>))}</tbody>
        </table>
      </Section>
      {open != null && rows.data && (
        <Section title="Rows" actions={<button className="btn small" onClick={() => setOpen(null)}>Close</button>}>
          <table className="grid"><thead><tr><th>#</th><th>Service</th><th>Origin</th><th>Destination</th><th>Charge</th><th>Side</th><th>Description</th><th>UOM</th>
            <th className="num">Rate</th><th>Ccy</th><th>Status</th><th>Error</th></tr></thead>
            <tbody>{rows.data.map(r => (
              <tr key={r.rateImportRowId}><td>{r.rowNo}</td><td>{r.serviceCode}</td><td>{r.originCode}</td><td>{r.destinationCode}</td>
                <td>{r.chargeCode}</td><td>{r.chargeSide?.toLowerCase()}</td><td>{r.description}</td>
                <td>{r.equipmentCode ?? r.basis?.replace(/^PER_/, '').replace(/_/g, ' ').toLowerCase()}</td><td className="num">{r.rate}</td><td>{r.currencyCode}</td>
                <td><Badge value={r.rowStatus} /></td><td className="error-text">{r.errorText}</td></tr>))}</tbody></table>
        </Section>
      )}
    </>
  )
}

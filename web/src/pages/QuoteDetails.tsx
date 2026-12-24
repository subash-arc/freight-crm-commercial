import { useEffect, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'
import type { Contact, QuoteHeader } from '../api/types'
import { FieldInput, RefSelect } from '../components/FieldInput'
import { useLookup } from '../components/hooks'
import { ErrorBox, Section } from '../components/ui'
import { metaOf } from '../meta/meta'

const FIELDS = ['salespersonId', 'customerRef', 'enquiryChannel', 'enquiryReceivedAt']
const LABELS: Record<string, string> = { customerRef: 'Customer reference', enquiryReceivedAt: 'Enquiry date' }

/** Who and where the enquiry came from. These stay editable after sending, because they are not part of the offer. */
export default function QuoteDetails({ header, editable, onSaved }: { header: QuoteHeader; editable: boolean; onSaved: () => void }) {
  const [draft, setDraft] = useState(header)
  useEffect(() => setDraft(header), [header])
  const contacts = useLookup<Contact>('contact', header.customerId)
  const save = useMutation({ mutationFn: () => quotesApi.saveHeader(draft), onSuccess: onSaved })
  const set = (patch: object) => setDraft({ ...draft, ...patch })
  const meta = metaOf('quoteHeader')
  const listed = (contacts.data ?? []).filter(c => c.isActive !== false || c.contactId === draft.contactId)

  return (
    <Section title="Quotation details" actions={editable && <button className="btn small" disabled={save.isPending} onClick={() => save.mutate()}>Save</button>}>
      <div className="form-grid">
        <label><span>Contact</span>
          <select value={draft.contactId ?? ''} disabled={!editable} onChange={e => set({ contactId: e.target.value ? Number(e.target.value) : null })}>
            <option value="">{contacts.data && !listed.length ? 'No contacts for this customer' : '—'}</option>
            {listed.map(c => <option key={c.contactId} value={c.contactId!}>{c.contactName}</option>)}
          </select></label>
        <label><span>Branch</span>
          <RefSelect entity="branch" value={draft.branchId} disabled={!editable} filter={r => r.legalEntityId === header.legalEntityId} onChange={v => set({ branchId: v })} /></label>
        {FIELDS.map(n => {
          const f = meta.fields.find(x => x.name === n)!
          return <label key={n}><span>{LABELS[n] ?? f.label}</span>
            <FieldInput field={f} value={draft[n as keyof QuoteHeader] as never} disabled={!editable} onChange={v => set({ [n]: v })} /></label>
        })}
      </div>
      <ErrorBox error={save.error} />
    </Section>
  )
}

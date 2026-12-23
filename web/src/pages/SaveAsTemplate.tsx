import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { quotesApi, templatesApi, type TemplateFromVersion, type TemplatePrices } from '../api/endpoints'
import { canManage } from '../meta/templates'
import { ErrorBox, Section } from '../components/ui'

/** Turns the quote on screen into a template. Goods, dates and HS lines are never copied. */
export default function SaveAsTemplate({ versionId, freight, onClose }: { versionId: number; freight: boolean; onClose: () => void }) {
  const qc = useQueryClient()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const [req, setReq] = useState<TemplateFromVersion>({ templateName: '', templateScope: 'CUSTOM', forThisCustomer: false, prices: freight ? 'EXCEPT_FREIGHT' : 'ALL' })
  const set = (patch: Partial<TemplateFromVersion>) => setReq({ ...req, ...patch })
  const save = useMutation({
    mutationFn: () => templatesApi.fromVersion(versionId, req),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['templates'] }),
  })
  const saved = save.data?.template

  if (saved) return (
    <Section title="Template saved" actions={<button className="btn small" onClick={onClose}>Close</button>}>
      <Link to={`/templates/${saved.quoteTemplateId}`}>{saved.templateName}</Link> is ready to use for new quotes.
    </Section>
  )
  return (
    <Section title="Save as template" actions={<>
      <button className="btn small primary" disabled={!req.templateName.trim() || save.isPending} onClick={() => save.mutate()}>Save template</button>
      <button className="btn small" onClick={onClose}>Cancel</button></>}>
      <div className="form-grid">
        <label><span>Template name *</span>
          <input autoFocus maxLength={150} value={req.templateName} onChange={e => set({ templateName: e.target.value })} /></label>
        <label><span>Description</span>
          <input maxLength={500} value={req.description ?? ''} onChange={e => set({ description: e.target.value })} /></label>
        <label><span>Prices</span>
          <select value={req.prices} onChange={e => set({ prices: e.target.value as TemplatePrices })}>
            {freight && <option value="EXCEPT_FREIGHT">Keep local charges, leave freight and surcharges empty</option>}
            <option value="ALL">Keep all prices</option>
            <option value="NONE">Keep no prices</option>
          </select></label>
        {canManage(me.data) && <label><span>Kind</span>
          <select value={req.templateScope} onChange={e => set({ templateScope: e.target.value as TemplateFromVersion['templateScope'] })}>
            <option value="CUSTOM">Customized: my own</option>
            <option value="STANDARD">Standard: for the whole team</option>
          </select></label>}
      </div>
      <p><label className="inline"><input type="checkbox" checked={req.forThisCustomer} onChange={e => set({ forThisCustomer: e.target.checked })} />
        Only for this customer (also keeps their addresses, payment terms{freight ? ' and importer code' : ''})</label></p>
      <ErrorBox error={save.error} />
    </Section>
  )
}

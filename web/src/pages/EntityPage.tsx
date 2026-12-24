import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { entitiesApi } from '../api/endpoints'
import { entityMeta, metaByRoute, type EntityMeta } from '../meta/meta'
import { useTableRights } from '../meta/permissions'
import { RecordForm } from '../components/RecordForm'
import { EditableTable } from '../components/EditableTable'
import { useLookupMap } from '../components/hooks'
import { ErrorBox, Section } from '../components/ui'

type Row = Record<string, unknown>

/** Generic list + form for any master table; child tables (e.g. contacts of a party) show under the selected row. */
export default function EntityPage({ route, title, only }: {
  route: string; title?: string
  /** Fixed column values: lists only the rows that have them, and new rows start with them. */
  only?: Row
}) {
  const meta = metaByRoute[route]
  const qc = useQueryClient()
  const rights = useTableRights().of(route)
  const [showInactive, setShowInactive] = useState(false)
  const [selected, setSelected] = useState<Row | null>(null)
  const list = useQuery({ queryKey: ['entity', route, showInactive], queryFn: () => entitiesApi.list<Row>(route, { activeOnly: !showInactive }) })
  const save = useMutation({
    mutationFn: (r: Row) => entitiesApi.save<Row>(route, r),
    onSuccess: r => { setSelected(r); qc.invalidateQueries({ queryKey: ['entity', route] }); qc.invalidateQueries({ queryKey: ['lookup'] }) },
  })
  const mayChange = selected?.[meta?.key] ? rights.edit : rights.create
  if (!meta) return <p>Unknown table.</p>
  const columns = meta.fields.filter(f => f.type !== 'text' && !f.readOnly).slice(0, 7)
  const rows = list.data?.filter(r => Object.entries(only ?? {}).every(([k, v]) => r[k] === v))
  const children = Object.values(entityMeta).filter(m => m.parent === meta.key)

  return (
    <>
      <div className="page-head">
        <h2>{title ?? <>{meta.label} <small className="muted">{meta.table}</small></>}</h2>
        <div className="row gap">
          {meta.fields.some(f => f.name === 'isActive') &&
            <label className="inline"><input type="checkbox" checked={showInactive} onChange={e => setShowInactive(e.target.checked)} /> show inactive</label>}
          {rights.create && <button className="btn primary" onClick={() => setSelected({ ...defaults(meta), ...only })}>New</button>}
        </div>
      </div>
      <ErrorBox error={list.error ?? save.error} />
      <div className="split">
        <div className="table-wrap"><table className="grid clickable">
          <thead><tr>{columns.map(c => <th key={c.name}>{c.label}</th>)}</tr></thead>
          <tbody>{rows?.map(r => (
            <tr key={String(r[meta.key])} className={selected?.[meta.key] === r[meta.key] ? 'sel' : ''} onClick={() => setSelected(r)}>
              {columns.map(c => <Cell key={c.name} meta={meta} field={c.name} row={r} />)}
            </tr>))}</tbody>
        </table></div>
        {selected && (
          <div className="stack">
            <Section title={!mayChange ? meta.label : selected[meta.key] ? 'Edit' : 'New'} actions={<>
              {mayChange && <button className="btn small primary" disabled={save.isPending} onClick={() => save.mutate(selected)}>Save</button>}
              <button className="btn small" onClick={() => setSelected(null)}>Close</button></>}>
              <RecordForm meta={meta} value={selected} onChange={setSelected} disabled={!mayChange} />
            </Section>
            {selected[meta.key] != null && children.map(c => <ChildTable key={c.route} meta={c} parentKey={meta.key} parentId={Number(selected[meta.key])} />)}
          </div>
        )}
      </div>
    </>
  )
}

function Cell({ meta, field, row }: { meta: EntityMeta; field: string; row: Row }) {
  const f = meta.fields.find(x => x.name === field)!
  const lookup = useLookupMap(f.ref?.entity ?? meta.route)
  const v = row[field]
  if (f.ref) return <td>{v != null ? lookup.get(Number(v)) ?? String(v) : ''}</td>
  if (f.type === 'bool') return <td>{v ? '✓' : ''}</td>
  if (f.type === 'date' || f.type === 'datetime') return <td>{v ? String(v).slice(0, 10) : ''}</td>
  return <td>{v as string}</td>
}

function ChildTable({ meta, parentKey, parentId }: { meta: EntityMeta; parentKey: string; parentId: number }) {
  const qc = useQueryClient()
  const rights = useTableRights().of(meta.route)
  const key = ['entity', meta.route, parentId]
  const q = useQuery({ queryKey: key, queryFn: () => entitiesApi.list<Row>(meta.route, { parentId }) })
  const cols = meta.fields.filter(f => f.name !== parentKey && !f.readOnly && f.type !== 'text').map(f => f.name).slice(0, 8)
  return (
    <Section title={meta.label}>
      <EditableTable meta={meta} rows={q.data ?? []} columns={cols} editable={rights.create && rights.edit}
        newRow={() => ({ ...defaults(meta), [parentKey]: parentId })}
        onSave={async r => { await entitiesApi.save(meta.route, r); qc.invalidateQueries({ queryKey: key }) }}
        onDelete={meta.deletable ? async r => { await entitiesApi.del(meta.route, Number(r[meta.key]), Number(r.rowVersion)); qc.invalidateQueries({ queryKey: key }) } : undefined} />
    </Section>
  )
}

function defaults(meta: EntityMeta): Row {
  const r: Row = {}
  for (const f of meta.fields) if (f.type === 'bool') r[f.name] = f.name === 'isActive'
  return r
}

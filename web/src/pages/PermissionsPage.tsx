import { Fragment, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { permissionsApi, type AppFunction, type RolePermission } from '../api/endpoints'
import type { Role } from '../api/types'
import { ErrorBox } from '../components/ui'

type Flag = 'canView' | 'canCreate' | 'canEdit' | 'canApprove'
const ACTIONS: { flag: Flag; has: 'hasView' | 'hasCreate' | 'hasEdit' | 'hasApprove'; name: string }[] = [
  { flag: 'canView', has: 'hasView', name: 'View' }, { flag: 'canCreate', has: 'hasCreate', name: 'Create' },
  { flag: 'canEdit', has: 'hasEdit', name: 'Edit' }, { flag: 'canApprove', has: 'hasApprove', name: 'Approve' },
]
const keyOf = (roleId: number, functionId: number) => `${roleId}:${functionId}`
const same = (a: RolePermission, b: RolePermission) => ACTIONS.every(x => a[x.flag] === b[x.flag])

/** The permission table: functions down, roles across. Administrators change it here, without new code. */
export default function PermissionsPage() {
  const qc = useQueryClient()
  const q = useQuery({ queryKey: ['permissions'], queryFn: permissionsApi.get, retry: false })
  const [drafts, setDrafts] = useState<Record<string, RolePermission>>({})
  const save = useMutation({
    mutationFn: () => permissionsApi.save(Object.values(drafts)),
    onSuccess: t => { setDrafts({}); qc.setQueryData(['permissions'], t); qc.invalidateQueries({ queryKey: ['me'] }) },
  })
  if (q.error) return <ErrorBox error={q.error} />
  if (!q.data) return <p className="muted">Loading…</p>

  const stored = new Map(q.data.permissions.map(p => [keyOf(p.roleId, p.appFunctionId), p]))
  const blank = (role: Role, f: AppFunction): RolePermission =>
    ({ roleId: role.roleId!, appFunctionId: f.appFunctionId, canView: false, canCreate: false, canEdit: false, canApprove: false })
  const cell = (role: Role, f: AppFunction) => {
    const k = keyOf(role.roleId!, f.appFunctionId)
    return drafts[k] ?? stored.get(k) ?? blank(role, f)
  }
  const roles = q.data.roles.filter(r => r.roleCode !== 'ADMIN')
    .sort((a, b) => (a.rankNo || 99) - (b.rankNo || 99) || a.roleName.localeCompare(b.roleName))
  const groups = [...new Set(q.data.functions.map(f => f.functionGroup))]
  const changes = Object.keys(drafts).length

  const toggle = (role: Role, f: AppFunction, flag: Flag) => {
    const k = keyOf(role.roleId!, f.appFunctionId)
    const next = { ...cell(role, f) }
    next[flag] = !next[flag]
    // nobody can change what they cannot see
    if (f.hasView && flag === 'canView' && !next.canView) next.canCreate = next.canEdit = next.canApprove = false
    if (f.hasView && next[flag]) next.canView = true
    const { [k]: _, ...rest } = drafts
    setDrafts(same(next, stored.get(k) ?? blank(role, f)) ? rest : { ...rest, [k]: next })
  }

  return (
    <>
      <div className="page-head">
        <h2>What each role can do</h2>
        <div className="row gap">
          {changes > 0 && <span className="muted">{changes} unsaved change{changes === 1 ? '' : 's'}</span>}
          <button className="btn" disabled={!changes || save.isPending} onClick={() => { setDrafts({}); save.reset() }}>Undo</button>
          <button className="btn primary" disabled={!changes || save.isPending} onClick={() => save.mutate()}>Save</button>
        </div>
      </div>
      <p className="muted">Changes apply the next time a user opens or refreshes a screen. System administrators can always do everything except approve quotations.</p>
      <ErrorBox error={save.error} />
      <div className="card table-wrap">
        <table className="grid permissions">
          <thead><tr><th>Function</th>{roles.map(r => <th key={r.roleId}>{r.roleName}</th>)}</tr></thead>
          <tbody>
            {groups.map(g => (
              <Fragment key={g}>
                <tr className="group"><th colSpan={roles.length + 1}>{g}</th></tr>
                {q.data.functions.filter(f => f.functionGroup === g).map(f => {
                  const actions = ACTIONS.filter(a => f[a.has])
                  return (
                    <tr key={f.appFunctionId}>
                      <td><b>{f.functionName}</b>{f.description && <div className="muted small">{f.description}</div>}</td>
                      {roles.map(r => {
                        const p = cell(r, f)
                        return (
                          <td key={r.roleId} className={drafts[keyOf(r.roleId!, f.appFunctionId)] ? 'changed' : ''}>
                            {actions.map(a => (
                              <label key={a.flag}>
                                <input type="checkbox" checked={p[a.flag]} disabled={save.isPending} onChange={() => toggle(r, f, a.flag)}
                                  aria-label={`${r.roleName}: ${f.functionName}, ${actions.length > 1 ? a.name.toLowerCase() : 'allowed'}`} />
                                {actions.length > 1 ? a.name : 'Allowed'}
                              </label>
                            ))}
                          </td>
                        )
                      })}
                    </tr>
                  )
                })}
              </Fragment>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

import { NavLink, Route, Routes, Navigate } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { auth } from './api/client'
import { quotesApi } from './api/endpoints'
import QuotesPage from './pages/QuotesPage'
import NewQuotePage from './pages/NewQuotePage'
import QuotePage from './pages/QuotePage'
import TemplatesPage from './pages/TemplatesPage'
import TemplatePage from './pages/TemplatePage'
import ApprovalsPage from './pages/ApprovalsPage'
import RatesPage from './pages/RatesPage'
import MasterDataPage from './pages/MasterDataPage'
import EntityPage from './pages/EntityPage'
import PermissionsPage from './pages/PermissionsPage'
import { useCan, useTableRights } from './meta/permissions'

const DEV_USERS = ['clerk.dxb', 'sup.dxb', 'hod.dxb', 'gm.dxb', 'admin']

export default function App() {
  const qc = useQueryClient()
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const inbox = useQuery({ queryKey: ['inbox'], queryFn: quotesApi.inbox, refetchInterval: 60_000 })
  const can = useCan()
  const tables = useTableRights()

  return (
    <div className="shell">
      <aside className="nav">
        <div className="brand">Freight CRM<small>Commercial</small></div>
        {can('QUOTE', 'view') && <NavLink to="/quotes">Quotes</NavLink>}
        {can('TEMPLATE', 'view') && <NavLink to="/templates">Templates</NavLink>}
        {can('QUOTE_APPROVAL', 'approve') && <NavLink to="/approvals">Approvals {inbox.data?.length ? <span className="count">{inbox.data.length}</span> : null}</NavLink>}
        {can('SUPPLIER_RATE', 'view') && <NavLink to="/rates">Buy rates</NavLink>}
        {tables.any && <NavLink to="/data">Master data</NavLink>}
        <div className="spacer" />
        {!auth.token && (
          <label className="dev-user" title="Development sign-in (X-Dev-User header)">
            <span>Signed in as</span>
            <select defaultValue={auth.devUser} onChange={e => { auth.devUser = e.target.value; qc.invalidateQueries() }}>
              {DEV_USERS.map(u => <option key={u}>{u}</option>)}
            </select>
          </label>
        )}
        {me.data && <div className="who">{me.data.fullName}<small>{me.data.roles.map(r => r.roleCode).join(', ')}</small></div>}
        {me.error && <div className="who error-text">Not a CRM user</div>}
      </aside>
      <main className="content">
        <Routes>
          <Route path="/" element={<Navigate to="/quotes" replace />} />
          <Route path="/quotes" element={<QuotesPage />} />
          <Route path="/quotes/new" element={<NewQuotePage />} />
          <Route path="/quotes/:id" element={<QuotePage />} />
          <Route path="/templates" element={<TemplatesPage />} />
          <Route path="/templates/:id" element={<TemplatePage />} />
          <Route path="/approvals" element={<ApprovalsPage />} />
          <Route path="/rates" element={<RatesPage />} />
          <Route path="/data" element={<MasterDataPage />} />
          <Route path="/data/permissions" element={<PermissionsPage />} />
          <Route path="/data/:route" element={<EntityPage />} />
        </Routes>
      </main>
    </div>
  )
}

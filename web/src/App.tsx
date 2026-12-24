import { Navigate, Route, Routes, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { ApiError } from './api/client'
import { quotesApi } from './api/endpoints'
import { auth, rememberPage, returnTo } from './auth/auth'
import { Sidebar } from './shell/Sidebar'
import LoginPage from './pages/LoginPage'
import QuotesPage from './pages/QuotesPage'
import NewQuotePage from './pages/NewQuotePage'
import QuotePage from './pages/QuotePage'
import TemplatesPage from './pages/TemplatesPage'
import TemplatePage from './pages/TemplatePage'
import ApprovalsPage from './pages/ApprovalsPage'
import RatesPage from './pages/RatesPage'
import LeadsPage from './pages/LeadsPage'
import MasterDataPage from './pages/MasterDataPage'
import EntityPage from './pages/EntityPage'
import PermissionsPage from './pages/PermissionsPage'

export default function App() {
  const ready = auth.signedIn && !!auth.entityId
  if (!ready) rememberPage()
  return (
    <Routes>
      <Route path="/login" element={ready ? <Navigate to={returnTo()} replace /> : <LoginPage />} />
      <Route path="*" element={ready ? <Workspace /> : <Navigate to="/login" replace />} />
    </Routes>
  )
}

/** Everything behind the sign-in: the left menu and the open screen. */
function Workspace() {
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  if (me.error instanceof ApiError && me.error.status === 403) return <NoAccess reason={me.error.message} />
  return (
    <div className="shell">
      <Sidebar me={me.data} />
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
          <Route path="/contracts" element={<EntityPage key="buy" route="contract" title="Supplier contracts" only={{ contractSide: 'BUY' }} />} />
          <Route path="/leads" element={<LeadsPage />} />
          <Route path="/data" element={<MasterDataPage />} />
          <Route path="/data/permissions" element={<PermissionsPage />} />
          <Route path="/data/:route" element={<MasterTable />} />
          <Route path="*" element={<p>This page does not exist.</p>} />
        </Routes>
      </main>
    </div>
  )
}

function MasterTable() {
  const route = useParams().route!
  return <EntityPage key={route} route={route} />
}

/** Signed in, but no longer a CRM user or without a role in the chosen legal entity. */
function NoAccess({ reason }: { reason: string }) {
  return (
    <main className="no-access">
      <h1>You don't have access yet</h1>
      <p>{reason} Ask your administrator if you need it, or choose another legal entity.</p>
      <div className="row gap">
        <button className="btn primary" onClick={() => location.reload()}>Try again</button>
        <button className="btn" onClick={() => auth.leaveEntity()}>Choose legal entity</button>
        <button className="btn" onClick={() => auth.signOut()}>Sign out</button>
      </div>
    </main>
  )
}

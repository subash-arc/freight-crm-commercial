import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { auth, DEV_USERS, hasTestUsers } from '../auth/auth'
import { quotesApi } from '../api/endpoints'
import { timeIn, zoneLabel } from '../auth/time'
import { FreightScene } from '../components/FreightScene'
import { Logo } from '../shell/Logo'
import './login.css'

/** Signing in takes two steps: who you are, then the legal entity to work in. */
export default function LoginPage() {
  return (
    <div className="login">
      <div className="login-scene"><div className="scene-box"><FreightScene /></div></div>
      <main className="login-panel">
        <div className="login-form">
          <Logo width={178} />
          {auth.signedIn ? <ChooseEntity /> : <SignIn />}
        </div>
      </main>
    </div>
  )
}

/** The legal entities the user has a role in. Everything they do is recorded in the time of the chosen one. */
function ChooseEntity() {
  const entities = useQuery({ queryKey: ['my-entities'], queryFn: quotesApi.myEntities, refetchInterval: 30_000 }) // keeps the clocks right
  return (
    <>
      <header><h1>Choose legal entity</h1><p>Quotations, approvals and times follow the one you choose.</p></header>
      {entities.error && <div className="error" role="alert">{entities.error.message}</div>}
      {entities.data?.length === 0 && <div className="error" role="alert">You have no role in any legal entity yet. Ask your administrator to add one.</div>}
      {entities.isPending && <p>Loading…</p>}
      {entities.data?.map(e => (
        <button key={e.legalEntityId} className="login-entity" onClick={() => auth.enterEntity(e.legalEntityId)}>
          <b>{e.entityName}</b><span>{zoneLabel(e.timeZone)}, now {timeIn(e.timeZone)}</span>
        </button>
      ))}
      <button className="btn" onClick={() => auth.signOut()}>Sign out</button>
    </>
  )
}

function SignIn() {
  const expired = useSearchParams()[0].has('expired')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState(auth.failure)
  const [user, setUser] = useState(DEV_USERS[0])
  const microsoft = () => {
    setBusy(true)
    setError('')
    auth.signInMicrosoft().catch((e: Error) => { setError(e.message); setBusy(false) })
  }

  return (
    <>
      <header><h1>Sign in</h1><p>Commercial and quotations</p></header>
      {expired && !error && <div className="notice" role="status">Your session has ended. Sign in again to continue.</div>}
      {error && <div className="error" role="alert"><b>Sign-in did not finish.</b> {error}</div>}
      <button className="login-btn" disabled={busy || !auth.ready} onClick={microsoft}>
        <svg width="20" height="20" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true"><path d="M0 0h9v9H0zM11 0h9v9h-9zM0 11h9v9H0zM11 11h9v9h-9z" /></svg>
        {busy ? 'Opening Microsoft…' : 'Continue with Microsoft'}
      </button>
      <p>Use your Trident work account. Your role decides which menus and margins you see.</p>
      {hasTestUsers && (
        <form className="login-dev" onSubmit={e => { e.preventDefault(); auth.signInTestUser(user) }}>
          <label className="field"><span>Test user (development only)</span>
            <select value={user} onChange={e => setUser(e.target.value)}>{DEV_USERS.map(u => <option key={u}>{u}</option>)}</select></label>
          <button className="btn">Sign in as test user</button>
        </form>
      )}
    </>
  )
}

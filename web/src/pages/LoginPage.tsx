import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { auth, DEV_USERS, hasMicrosoft, hasTestUsers } from '../auth/auth'
import { FreightScene } from '../components/FreightScene'
import { Logo } from '../shell/Logo'
import './login.css'

export default function LoginPage() {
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
    <div className="login">
      <div className="login-scene"><div className="scene-box"><FreightScene /></div></div>
      <main className="login-panel">
        <div className="login-form">
          <Logo width={178} />
          <header><h1>Sign in</h1><p>Commercial and quotations</p></header>
          {expired && !error && <div className="notice" role="status">Your session has ended. Sign in again to continue.</div>}
          {error && <div className="error" role="alert"><b>Sign-in did not finish.</b> {error}</div>}
          <button className="login-btn" disabled={!hasMicrosoft || busy} onClick={microsoft}>
            <svg width="20" height="20" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true"><path d="M0 0h9v9H0zM11 0h9v9h-9zM0 11h9v9H0zM11 11h9v9h-9z" /></svg>
            {busy ? 'Opening Microsoft…' : 'Continue with Microsoft'}
          </button>
          <p>{hasMicrosoft ? 'Use your Trident work account. Your role decides which menus and margins you see.'
            : 'Microsoft sign-in is not connected yet.'}</p>
          {hasTestUsers && (
            <form className="login-dev" onSubmit={e => { e.preventDefault(); auth.signInTestUser(user) }}>
              <label className="field"><span>Test user (development only)</span>
                <select value={user} onChange={e => setUser(e.target.value)}>{DEV_USERS.map(u => <option key={u}>{u}</option>)}</select></label>
              <button className="btn">Sign in as test user</button>
            </form>
          )}
        </div>
      </main>
    </div>
  )
}

import type { AccountInfo, PublicClientApplication } from '@azure/msal-browser'

// Who is signed in, and the header that proves it to the API.
// Microsoft (Entra ID) is the real sign-in. `npm run dev` also offers the seeded test users, to try out other roles.

// The Entra ID app registration "Trident CRM". Public identifiers, not secrets; the API has the same two in appsettings.json ("Auth").
const TENANT = (import.meta.env.VITE_ENTRA_TENANT_ID as string | undefined) || '01819cdb-09cb-4120-bdad-8df099f97968'
const CLIENT = (import.meta.env.VITE_ENTRA_CLIENT_ID as string | undefined) || 'ea42a0e2-c513-4cac-8d5b-962db24bdda2'
const SCOPES = [(import.meta.env.VITE_ENTRA_SCOPE as string | undefined) || `api://${CLIENT}/access_as_user`]
const DEV_USER_KEY = 'crm.devUser'
const RETURN_KEY = 'crm.returnTo'
const ENTITY_KEY = 'crm.legalEntity'

export const DEV_USERS = ['clerk.dxb', 'sup.dxb', 'hod.dxb', 'gm.dxb', 'admin']
export const hasTestUsers = import.meta.env.DEV

let msal: PublicClientApplication | undefined
let account: AccountInfo | null = null
let failure = ''

// Each browser tab keeps its own legal entity; a new tab starts with the one chosen last.
let entityId = sessionStorage.getItem(ENTITY_KEY) ?? localStorage.getItem(ENTITY_KEY)
if (entityId) sessionStorage.setItem(ENTITY_KEY, entityId)
function setEntity(id: string | null) {
  entityId = id
  for (const store of [sessionStorage, localStorage]) {
    if (id) store.setItem(ENTITY_KEY, id)
    else store.removeItem(ENTITY_KEY)
  }
}

const devUser = () => (hasTestUsers ? localStorage.getItem(DEV_USER_KEY) : null)

export const auth = {
  /** Runs once before the app renders; also finishes the sign-in when Microsoft sends the user back to /login. */
  async init() {
    try {
      const { PublicClientApplication } = await import('@azure/msal-browser')
      msal = new PublicClientApplication({
        auth: { clientId: CLIENT, authority: `https://login.microsoftonline.com/${TENANT}`, redirectUri: `${location.origin}/login` },
        cache: { cacheLocation: 'localStorage' },
        system: { allowPlatformBroker: false },
      })
      await msal.initialize()
      const back = await msal.handleRedirectPromise({ navigateToLoginRequestUrl: false })
      account = back?.account ?? msal.getActiveAccount() ?? msal.getAllAccounts()[0] ?? null
      msal.setActiveAccount(account)
      if (back) {
        localStorage.removeItem(DEV_USER_KEY)
        setEntity(null)
      }
    } catch (e) {
      failure = (e as Error).message
    }
  },

  get signedIn() { return !!devUser() || !!account },
  /** The legal entity chosen at sign-in; sent with every request. */
  get entityId() { return entityId },
  /** Last step of signing in: work in this legal entity from now on. */
  enterEntity(id: number) {
    setEntity(String(id))
    location.replace(returnTo())
  },
  /** Back to that step; the user stays signed in. */
  leaveEntity() {
    setEntity(null)
    sessionStorage.removeItem(RETURN_KEY) // the open page belongs to the entity they leave
    location.replace('/login')
  },
  /** False when the Microsoft library could not start; `failure` says why. */
  get ready() { return !!msal },
  /** Why the last Microsoft sign-in did not finish. */
  get failure() { return failure },
  get devUser() { return devUser() },

  signInMicrosoft: () => msal!.loginRedirect({ scopes: SCOPES, prompt: 'select_account' }),

  signInTestUser(login: string) {
    localStorage.setItem(DEV_USER_KEY, login)
    setEntity(null)
    location.replace('/login')
  },

  async signOut() {
    setEntity(null)
    sessionStorage.removeItem(RETURN_KEY)
    if (devUser() || !account) {
      localStorage.removeItem(DEV_USER_KEY)
      location.replace('/login')
    } else await msal!.logoutRedirect({ account, postLogoutRedirectUri: `${location.origin}/login` })
  },

  /** The API or Microsoft no longer accepts this session: forget it here and ask the user to sign in again. */
  async expire() {
    rememberPage()
    setEntity(null)
    localStorage.removeItem(DEV_USER_KEY)
    if (msal && account) await msal.clearCache({ account })
    account = null
    location.replace('/login?expired=1')
  },

  async headers(): Promise<Record<string, string>> {
    const dev = devUser()
    if (dev) return { 'X-Dev-User': dev }
    if (!msal || !account) return {}
    const { CacheLookupPolicy, InteractionRequiredAuthError } = await import('@azure/msal-browser')
    try {
      const token = await msal.acquireTokenSilent({ scopes: SCOPES, account, cacheLookupPolicy: CacheLookupPolicy.AccessTokenAndRefreshToken })
      return { Authorization: `Bearer ${token.accessToken}` }
    } catch (e) {
      if (e instanceof InteractionRequiredAuthError) await auth.expire()
      throw e
    }
  },
}

/** Keeps the page the user wanted, so that signing in brings them back to it. */
export function rememberPage() {
  if (location.pathname !== '/login') sessionStorage.setItem(RETURN_KEY, location.pathname + location.search)
}

export function returnTo() {
  const page = sessionStorage.getItem(RETURN_KEY)
  return page?.startsWith('/') && !page.startsWith('//') ? page : '/'
}

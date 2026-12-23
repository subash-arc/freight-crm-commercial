import type { CurrentUser } from '../api/endpoints'
import type { QuoteTemplate, ServiceType } from '../api/types'

/** Supervisor rank or above in the entity (in any entity for a shared template). Mirrors the check in the API. */
export const canManage = (me: CurrentUser | undefined, legalEntityId?: number | null) =>
  !!me && (me.isAdmin || me.roles.some(r => r.rankNo >= 2 && (!legalEntityId || r.legalEntityId === legalEntityId)))

export const canEdit = (me: CurrentUser | undefined, t: QuoteTemplate) =>
  !!me && (t.ownerUserId === me.userId || canManage(me, t.legalEntityId))

/** Templates that fit a quote's entity and customer. Before a customer is chosen, all customers' templates are offered. */
export const templatesFor = (all: QuoteTemplate[], legalEntityId: number, customerId: number) =>
  all.filter(t => (!t.legalEntityId || !legalEntityId || t.legalEntityId === legalEntityId)
    && (!t.customerId || !customerId || t.customerId === customerId))

export const serviceNames = (scope?: string | null, services?: ServiceType[]) =>
  (scope ?? '').split('+').filter(Boolean).map(c => services?.find(s => s.serviceCode === c)?.serviceName ?? c).join(' + ')

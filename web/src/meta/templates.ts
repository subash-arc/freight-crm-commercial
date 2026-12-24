import type { CurrentUser } from '../api/endpoints'
import type { QuoteTemplate } from '../api/types'
import { can } from './permissions'

/** May maintain standard templates in the entity (in any entity for a shared template). Mirrors the check in the API. */
export const canManage = (me: CurrentUser | undefined, legalEntityId?: number | null) =>
  can(me, 'TEMPLATE_STANDARD', 'edit', legalEntityId)

export const canEdit = (me: CurrentUser | undefined, t: QuoteTemplate) =>
  !!me && ((t.ownerUserId === me.userId && can(me, 'TEMPLATE', 'edit')) || canManage(me, t.legalEntityId))

/** Templates that fit a quote's type, entity and customer. Before a customer is chosen, all customers' templates are offered. */
export const templatesFor = (all: QuoteTemplate[], quotationTypeId: number, legalEntityId: number, customerId: number) =>
  all.filter(t => t.quotationTypeId === quotationTypeId
    && (!t.legalEntityId || !legalEntityId || t.legalEntityId === legalEntityId)
    && (!t.customerId || !customerId || t.customerId === customerId))

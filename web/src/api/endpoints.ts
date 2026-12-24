import { api } from './client'
import type { QuoteHeader, QuoteVersion, QuoteStatusHistory, QuoteOption, QuoteCargoLine, QuoteLeg, LegAir, LegOcean,
  LegRoad, LegRail, LegCustoms, LegCustomsLine, LegCourier, LegWarehouse, LegEquipment, QuoteCharge, QuoteTerm, QuoteApproval,
  RateImportBatch, Role, ApprovalDelegation, QuoteTemplate, TemplateLeg, TemplateEquipment, TemplateCharge, TemplateTerm } from './types'

/** A legal entity the user has a role in. `timeZone` is a region name such as Asia/Riyadh. */
export interface EntityChoice { legalEntityId: number; entityCode: string; entityName: string; timeZone: string }

/** The signed-in user in the legal entity chosen at sign-in. */
export interface CurrentUser extends EntityChoice {
  userId: number; loginName: string; fullName: string; lineManagerId?: number
  roles: { roleCode: string; rankNo: number; canApprove: boolean; legalEntityId: number }[]
  permissions: { functionCode: string; legalEntityId: number; canView: boolean; canCreate: boolean; canEdit: boolean; canApprove: boolean }[]
  isAdmin: boolean; canSeeBuyRates: boolean
}

export interface QuoteSearchRow {
  quoteHeaderId: number; quoteNo: string; customerName: string; quoteType: string; direction: string
  quotationTypeId: number; quotationTypeName: string
  serviceScope?: string; customerRef?: string; headerStatus: string; ownerName?: string; createdAt: string
  currentVersionId?: number; versionNo?: number; versionStatus?: string; approvalStatus?: string; validTo?: string
  quoteCurrencyCode?: string; totalSellQuoteCcy?: number; marginPct?: number
}

/** What the signed-in user may do with one quote; worked out by the API. */
export interface QuoteRights { edit: boolean; send: boolean; answer: boolean; close: boolean; reopen: boolean; handover: boolean; seeCost: boolean; editCost: boolean }
export interface QuoteDetail { rights: QuoteRights; header: QuoteHeader; versions: QuoteVersion[]; history: QuoteStatusHistory[]; reopenUntil?: string | null; warnings?: string[] }

export interface VersionBundle {
  version: QuoteVersion; options: QuoteOption[]; cargo: QuoteCargoLine[]; legs: QuoteLeg[]
  air: LegAir[]; ocean: LegOcean[]; road: LegRoad[]; rail: LegRail[]; customs: LegCustoms[]
  customsLines: LegCustomsLine[]; courier: LegCourier[]; warehouse: LegWarehouse[]; equipment: LegEquipment[]
  charges: QuoteCharge[]; terms: QuoteTerm[]; approvals: QuoteApproval[]
}

export interface PendingApproval {
  quoteApprovalId: number; quoteVersionId: number; stepNo: number; requiredRoleName?: string; triggerReason?: string
  departmentName?: string; scopeText?: string; scopeSellBase?: number; scopeMarginBase?: number; onBehalfOfId?: number; canDelegate: boolean; forwardTo?: string
  rowVersion: number; createdAt: string; quoteHeaderId: number; quoteNo: string; customerName: string
  versionNo: number; marginPct?: number; totalSellBase?: number; marginBase?: number; requestedByName?: string
}

export interface CreateQuoteRequest {
  legalEntityId: number; customerId: number; contactId?: number | null; quotationTypeId?: number | null; quoteType: string; direction: string
  customerRef?: string; enquiryChannel?: string; quoteCurrencyId: number; incotermId?: number | null
  incotermPlace?: string; cargoReadyDate?: string | null; termMonths?: number | null; services: string[]
  quoteTemplateId?: number | null
}

export type VersionPart = 'options' | 'cargo' | 'legs' | 'air' | 'ocean' | 'road' | 'rail' | 'customs'
  | 'customs-lines' | 'courier' | 'warehouse' | 'equipment' | 'charges' | 'terms'

export const quotesApi = {
  me: () => api.get<CurrentUser>('/me'),
  myEntities: () => api.get<EntityChoice[]>('/me/entities'),
  search: (q: Record<string, string>) => api.get<QuoteSearchRow[]>('/quotes?' + new URLSearchParams(q)),
  create: (req: CreateQuoteRequest) => api.post<QuoteDetail>('/quotes', req),
  detail: (id: number) => api.get<QuoteDetail>(`/quotes/${id}`),
  saveHeader: (h: QuoteHeader) => api.put<QuoteHeader>(`/quotes/${h.quoteHeaderId}`, h),
  lost: (id: number, body: Record<string, string>) => api.post<void>(`/quotes/${id}/lost`, body),
  cancel: (id: number, body: Record<string, string>) => api.post<void>(`/quotes/${id}/cancel`, body),
  /** Returns the id of the new draft. */
  reopenQuote: (id: number, reason: string) => api.post<number>(`/quotes/${id}/reopen`, { reason }),
  handover: (id: number, body: Record<string, string>) => api.post<void>(`/quotes/${id}/handover`, body),
  version: (vid: number) => api.get<VersionBundle>(`/quote-versions/${vid}`),
  saveVersion: (vid: number, v: QuoteVersion) => api.put<QuoteVersion>(`/quote-versions/${vid}`, v),
  savePart: <T>(vid: number, part: VersionPart, row: T) => api.post<T>(`/quote-versions/${vid}/${part}`, row),
  deletePart: (vid: number, part: VersionPart, id: number, rowVersion: number) =>
    api.del(`/quote-versions/${vid}/${part}/${id}?rowVersion=${rowVersion}`),
  recalculate: (vid: number) => api.post<VersionBundle>(`/quote-versions/${vid}/recalculate`),
  refreshFx: (vid: number) => api.post<VersionBundle>(`/quote-versions/${vid}/refresh-fx`),
  submit: (vid: number) => api.post<{ versionStatus: string; approvalStatus: string; reasons: string[] }>(`/quote-versions/${vid}/submit`),
  reopen: (vid: number) => api.post<void>(`/quote-versions/${vid}/reopen`),
  send: (vid: number, sentTo: string, remarks?: string) => api.post<void>(`/quote-versions/${vid}/send`, { sentTo, remarks }),
  respond: (vid: number, body: Record<string, unknown>) => api.post<void>(`/quote-versions/${vid}/respond`, body),
  revise: (vid: number, reason: string) => api.post<number>(`/quote-versions/${vid}/revise`, { reason }),
  /** Both return the id of the version to continue with. */
  withdraw: (vid: number, reason: string) => api.post<number>(`/quote-versions/${vid}/withdraw`, { reason }),
  discard: (vid: number) => api.post<number>(`/quote-versions/${vid}/discard`),
  inbox: () => api.get<PendingApproval[]>('/approvals/inbox'),
  decide: (id: number, decision: string, rowVersion: number, comment?: string) =>
    api.post<void>(`/approvals/${id}/decision`, { decision, comment, rowVersion }),
  direct: () => api.get<DirectApproval[]>('/approvals/direct'),
  decideDirectly: (approvalIds: number[], decision: string, reviewed: boolean, comment?: string) =>
    api.post<void>('/approvals/direct', { approvalIds, decision, reviewed, comment }),
  delegates: (id: number) => api.get<DelegateCandidate[]>(`/approvals/${id}/delegates`),
  delegateStep: (id: number, toUserId: number, rowVersion: number) => api.post<void>(`/approvals/${id}/delegate`, { toUserId, rowVersion }),
  uploadRates: (form: FormData) => api.upload<RateImportBatch>('/rates/batches/upload', form),
  publishBatch: (batchId: number, contractId: number) =>
    api.post<{ published: number; errors: number }>(`/rates/batches/${batchId}/publish`, { contractId }),
}

/** Steps still with people below me, which I may decide directly. */
export interface DirectApproval {
  approvalIds: number[]; quoteHeaderId: number; quoteVersionId: number; quoteNo: string; versionNo: number; customerName: string
  departmentName?: string; scopeText?: string; waitingFor: string; triggerReason?: string; sellBase?: number; marginBase?: number
  requestedByName?: string; forwardTo?: string
}
export interface DelegateCandidate { userId: number; fullName: string }
export interface DelegationOption { legalEntityId: number; roleId: number; departmentId?: number | null; candidates: DelegateCandidate[] }

/** Handing approvals to somebody else for a period. */
export const delegationsApi = {
  list: () => api.get<ApprovalDelegation[]>('/delegations'),
  options: (fromUserId?: number | null) => api.get<DelegationOption[]>(`/delegations/options${fromUserId ? `?fromUserId=${fromUserId}` : ''}`),
  create: (d: Pick<ApprovalDelegation, 'legalEntityId' | 'roleId' | 'departmentId' | 'toUserId' | 'validFrom' | 'validTo' | 'reason'> & { fromUserId?: number | null }) =>
    api.post<ApprovalDelegation>('/delegations', d),
  end: (d: ApprovalDelegation) => api.post<void>(`/delegations/${d.approvalDelegationId}/end`, { rowVersion: d.rowVersion }),
}

export interface TemplateLegBundle { leg: TemplateLeg; equipment: TemplateEquipment[]; charges: TemplateCharge[] }
export interface TemplateBundle { template: QuoteTemplate; legs: TemplateLegBundle[]; terms: TemplateTerm[] }
export type TemplatePrices = 'ALL' | 'EXCEPT_FREIGHT' | 'NONE'
export interface TemplateFromVersion {
  templateName: string; description?: string; templateScope: 'STANDARD' | 'CUSTOM'; forThisCustomer: boolean; prices: TemplatePrices
}

export const templatesApi = {
  list: (includeInactive = false) => api.get<QuoteTemplate[]>(`/quote-templates${includeInactive ? '?includeInactive=true' : ''}`),
  get: (id: number) => api.get<TemplateBundle>(`/quote-templates/${id}`),
  save: (b: TemplateBundle) => b.template.quoteTemplateId
    ? api.put<TemplateBundle>(`/quote-templates/${b.template.quoteTemplateId}`, b)
    : api.post<TemplateBundle>('/quote-templates', b),
  fromVersion: (vid: number, req: TemplateFromVersion) => api.post<TemplateBundle>(`/quote-templates/from-version/${vid}`, req),
  copy: (id: number, templateName: string) => api.post<TemplateBundle>(`/quote-templates/${id}/copy`, { templateName }),
  setActive: (t: QuoteTemplate, isActive: boolean) =>
    api.post<void>(`/quote-templates/${t.quoteTemplateId}/active`, { isActive, rowVersion: t.rowVersion }),
}

export interface AppFunction {
  appFunctionId: number; functionCode: string; functionName: string; functionGroup: string; description?: string
  hasView: boolean; hasCreate: boolean; hasEdit: boolean; hasApprove: boolean
}
export interface RolePermission {
  rolePermissionId?: number | null; rowVersion?: number | null; roleId: number; appFunctionId: number
  canView: boolean; canCreate: boolean; canEdit: boolean; canApprove: boolean
}
export interface PermissionTable { roles: Role[]; functions: AppFunction[]; permissions: RolePermission[] }

export const permissionsApi = {
  get: () => api.get<PermissionTable>('/permissions'),
  save: (changed: RolePermission[]) => api.put<PermissionTable>('/permissions', changed),
}

/** A table of the generic API; `function` is the permission that covers changes, null = administrators only. */
export interface EntityRoute { route: string; readOnly: boolean; function: string | null }

export const entitiesApi = {
  routes: () => api.get<EntityRoute[]>('/entities'),
  list: <T>(route: string, opts: { parentId?: number; activeOnly?: boolean } = {}) => {
    const q = new URLSearchParams()
    if (opts.parentId != null) q.set('parentId', String(opts.parentId))
    if (opts.activeOnly === false) q.set('activeOnly', 'false')
    return api.get<T[]>(`/entities/${route}${q.size ? '?' + q : ''}`)
  },
  save: <T>(route: string, row: T) => api.post<T>(`/entities/${route}`, row),
  del: (route: string, id: number, rowVersion: number) => api.del(`/entities/${route}/${id}?rowVersion=${rowVersion}`),
}

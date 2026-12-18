import { api } from './client'
import type { QuoteHeader, QuoteVersion, QuoteStatusHistory, QuoteOption, QuoteCargoLine, QuoteLeg, LegAir, LegOcean,
  LegRoad, LegRail, LegCustoms, LegCustomsLine, LegCourier, LegEquipment, QuoteCharge, QuoteTerm, QuoteApproval,
  RateImportBatch } from './types'

export interface CurrentUser {
  userId: number; loginName: string; fullName: string; legalEntityId: number; lineManagerId?: number
  roles: { roleCode: string; rankNo: number; canApprove: boolean; legalEntityId: number }[]
  isAdmin: boolean; canSeeBuyRates: boolean
}

export interface QuoteSearchRow {
  quoteHeaderId: number; quoteNo: string; customerName: string; quoteType: string; direction: string
  serviceScope?: string; customerRef?: string; headerStatus: string; ownerName?: string; createdAt: string
  currentVersionId?: number; versionNo?: number; versionStatus?: string; approvalStatus?: string; validTo?: string
  quoteCurrencyCode?: string; totalSellQuoteCcy?: number; marginPct?: number
}

export interface QuoteDetail { header: QuoteHeader; versions: QuoteVersion[]; history: QuoteStatusHistory[] }

export interface VersionBundle {
  version: QuoteVersion; options: QuoteOption[]; cargo: QuoteCargoLine[]; legs: QuoteLeg[]
  air: LegAir[]; ocean: LegOcean[]; road: LegRoad[]; rail: LegRail[]; customs: LegCustoms[]
  customsLines: LegCustomsLine[]; courier: LegCourier[]; equipment: LegEquipment[]
  charges: QuoteCharge[]; terms: QuoteTerm[]; approvals: QuoteApproval[]
}

export interface PendingApproval {
  quoteApprovalId: number; quoteVersionId: number; stepNo: number; requiredRoleCode?: string; triggerReason?: string
  rowVersion: number; createdAt: string; quoteHeaderId: number; quoteNo: string; customerName: string
  versionNo: number; marginPct?: number; totalSellBase?: number; marginBase?: number; requestedByName?: string
}

export interface CreateQuoteRequest {
  legalEntityId: number; customerId: number; contactId?: number | null; quoteType: string; direction: string
  customerRef?: string; enquiryChannel?: string; quoteCurrencyId: number; incotermId?: number | null
  incotermPlace?: string; cargoReadyDate?: string | null; services: string[]
}

export type VersionPart = 'options' | 'cargo' | 'legs' | 'air' | 'ocean' | 'road' | 'rail' | 'customs'
  | 'customs-lines' | 'courier' | 'equipment' | 'charges' | 'terms'

export const quotesApi = {
  me: () => api.get<CurrentUser>('/me'),
  search: (q: Record<string, string>) => api.get<QuoteSearchRow[]>('/quotes?' + new URLSearchParams(q)),
  create: (req: CreateQuoteRequest) => api.post<QuoteDetail>('/quotes', req),
  detail: (id: number) => api.get<QuoteDetail>(`/quotes/${id}`),
  lost: (id: number, lostReason: string, remarks?: string, competitorName?: string) =>
    api.post<void>(`/quotes/${id}/lost`, { lostReason, remarks, competitorName }),
  handover: (id: number, jobRef?: string) => api.post<void>(`/quotes/${id}/handover`, { jobRef }),
  version: (vid: number) => api.get<VersionBundle>(`/quote-versions/${vid}`),
  saveVersion: (vid: number, v: QuoteVersion) => api.put<QuoteVersion>(`/quote-versions/${vid}`, v),
  savePart: <T>(vid: number, part: VersionPart, row: T) => api.post<T>(`/quote-versions/${vid}/${part}`, row),
  deletePart: (vid: number, part: VersionPart, id: number, rowVersion: number) =>
    api.del(`/quote-versions/${vid}/${part}/${id}?rowVersion=${rowVersion}`),
  recalculate: (vid: number) => api.post<VersionBundle>(`/quote-versions/${vid}/recalculate`),
  refreshFx: (vid: number) => api.post<VersionBundle>(`/quote-versions/${vid}/refresh-fx`),
  submit: (vid: number) => api.post<{ versionStatus: string; approvalStatus: string; reasons: string[] }>(`/quote-versions/${vid}/submit`),
  reopen: (vid: number) => api.post<void>(`/quote-versions/${vid}/reopen`),
  send: (vid: number, sentTo: string) => api.post<void>(`/quote-versions/${vid}/send`, { sentTo }),
  respond: (vid: number, body: Record<string, unknown>) => api.post<void>(`/quote-versions/${vid}/respond`, body),
  revise: (vid: number, reason: string) => api.post<number>(`/quote-versions/${vid}/revise`, { reason }),
  inbox: () => api.get<PendingApproval[]>('/approvals/inbox'),
  decide: (id: number, decision: string, rowVersion: number, comment?: string) =>
    api.post<void>(`/approvals/${id}/decision`, { decision, comment, rowVersion }),
  uploadRates: (form: FormData) => api.upload<RateImportBatch>('/rates/batches/upload', form),
  publishBatch: (batchId: number, contractId: number) =>
    api.post<{ published: number; errors: number }>(`/rates/batches/${batchId}/publish`, { contractId }),
}

export const entitiesApi = {
  list: <T>(route: string, opts: { parentId?: number; activeOnly?: boolean } = {}) => {
    const q = new URLSearchParams()
    if (opts.parentId != null) q.set('parentId', String(opts.parentId))
    if (opts.activeOnly === false) q.set('activeOnly', 'false')
    return api.get<T[]>(`/entities/${route}${q.size ? '?' + q : ''}`)
  },
  save: <T>(route: string, row: T) => api.post<T>(`/entities/${route}`, row),
  del: (route: string, id: number, rowVersion: number) => api.del(`/entities/${route}/${id}?rowVersion=${rowVersion}`),
}

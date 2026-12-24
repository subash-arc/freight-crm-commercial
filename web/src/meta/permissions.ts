import { useQuery } from '@tanstack/react-query'
import { entitiesApi, quotesApi, type CurrentUser } from '../api/endpoints'

export type Action = 'view' | 'create' | 'edit' | 'approve'
const FLAG = { view: 'canView', create: 'canCreate', edit: 'canEdit', approve: 'canApprove' } as const

/** Mirrors CurrentUser.Can in the API, which has the final say. The screens only use it to leave out what would be refused. */
export const can = (me: CurrentUser | undefined, fn: string, action: Action, legalEntityId?: number | null) =>
  !!me && ((me.isAdmin && fn !== 'QUOTE_APPROVAL')
    || me.permissions.some(p => p.functionCode === fn && (!legalEntityId || p.legalEntityId === legalEntityId) && p[FLAG[action]]))

export function useCan() {
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  return (fn: string, action: Action, legalEntityId?: number | null) => can(me.data, fn, action, legalEntityId)
}

/** Whether the user may open and change a table of the generic API. */
export function useTableRights() {
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  const routes = useQuery({ queryKey: ['entity-routes'], queryFn: entitiesApi.routes, staleTime: Infinity })
  const of = (route: string) => {
    const r = routes.data?.find(x => x.route === route)
    const may = (a: Action) => !!r && (r.function ? can(me.data, r.function, a) : !!me.data?.isAdmin)
    const create = may('create') && !r!.readOnly, edit = may('edit') && !r!.readOnly
    return { create, edit, open: create || edit || may('view') }
  }
  return { of, any: !!routes.data?.some(r => of(r.route).open) }
}

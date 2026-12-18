import { useQuery } from '@tanstack/react-query'
import { entitiesApi } from '../api/endpoints'
import { metaOf } from '../meta/meta'

/** Rows of a master table, cached for the session. `entity` is the camelCase name (e.g. "chargeCode"). */
export function useLookup<T = Record<string, unknown>>(entity: string, parentId?: number) {
  const meta = metaOf(entity)
  return useQuery({
    queryKey: ['lookup', entity, parentId ?? null],
    queryFn: () => entitiesApi.list<T>(meta.route, { parentId, activeOnly: false }),
    enabled: !!meta && (!meta.parent || parentId != null),
    staleTime: 5 * 60_000,
  })
}

/** id → display text for a master table. */
export function useLookupMap(entity: string): Map<number, string> {
  const meta = metaOf(entity)
  const { data } = useLookup<Record<string, unknown>>(entity)
  const map = new Map<number, string>()
  for (const r of data ?? []) map.set(Number(r[meta.key]), String(r[meta.display ?? meta.key] ?? ''))
  return map
}

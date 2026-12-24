import { useQuery } from '@tanstack/react-query'
import { quotesApi } from '../api/endpoints'

// The API records and returns times as the legal entity's own local time, so screens show them as they come.

/** "Riyadh time" */
export const zoneLabel = (timeZone: string) => `${timeZone.split('/').pop()!.replace(/_/g, ' ')} time`

/** Time of day in the zone now, e.g. 14:15 */
export const timeIn = (timeZone: string) => new Date().toLocaleTimeString('en-GB', { timeZone, hour: '2-digit', minute: '2-digit' })

/** Today in the zone as yyyy-mm-dd */
export const todayIn = (timeZone?: string) => new Date().toLocaleDateString('en-CA', { timeZone })

/** Heading for a column with times: "When (Riyadh time)" */
export function useZoneLabel() {
  const me = useQuery({ queryKey: ['me'], queryFn: quotesApi.me })
  return me.data ? zoneLabel(me.data.timeZone) : ''
}

import raw from './entityMeta.json'

/** Field and table metadata generated from the CRM_ schema; drives the generic master-data screens. */
export interface FieldMeta {
  name: string; label: string
  type: 'number' | 'int' | 'decimal' | 'bool' | 'date' | 'datetime' | 'text' | 'string'
  maxLength?: number; required?: boolean; readOnly?: boolean; options?: string[]
  /** `only` limits the choices to rows whose field has one of these values. */
  ref?: { entity: string; key: string; display: string; only?: { field: string; values: string[] } }
}
export interface EntityMeta {
  table: string; route: string; label: string; key: string; area: string; master: boolean
  parent: string | null; display: string | null; deletable: boolean; fields: FieldMeta[]
}

export const entityMeta = raw as unknown as Record<string, EntityMeta>
export const metaByRoute = Object.fromEntries(Object.values(entityMeta).map(m => [m.route, m])) as Record<string, EntityMeta>
export const metaOf = (entity: string) => entityMeta[entity]

export const label = (s?: string | null) => (s ?? '').replace(/_/g, ' ').toLowerCase().replace(/^\w/, c => c.toUpperCase())

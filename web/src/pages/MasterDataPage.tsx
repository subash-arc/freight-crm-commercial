import { Link } from 'react-router-dom'
import { entityMeta } from '../meta/meta'
import { useTableRights } from '../meta/permissions'

const GROUPS: { title: string; areas: string[]; exclude?: string[] }[] = [
  { title: 'Parties and CRM', areas: ['party'] },
  { title: 'Pricing and contracts', areas: ['rate'], exclude: ['rate-import-batch', 'rate-import-row', 'vendor-rfq', 'vendor-rfq-reply'] },
  { title: 'Reference data', areas: ['master'] },
  { title: 'Users and roles', areas: ['security'] },
  { title: 'Integration', areas: ['integration'] },
]

export default function MasterDataPage() {
  const rights = useTableRights()
  const all = Object.values(entityMeta)
  // roles are set up next to the users who hold them
  const inGroup = (areas: string[], area: string, route: string) => areas.includes(route === 'role' ? 'security' : area)
  const groups = GROUPS.map(g => ({ ...g, tables: all.filter(m => inGroup(g.areas, m.area, m.route) && !m.parent && !(g.exclude ?? []).includes(m.route) && rights.of(m.route).open) }))
    .filter(g => g.tables.length > 0)
  return (
    <>
      <div className="page-head"><h2>Master data</h2></div>
      <div className="tiles">
        {groups.map(g => (
          <div className="card" key={g.title}>
            <h3>{g.title}</h3>
            <ul className="links">
              {g.areas.includes('security') && rights.of('role').open && <li><Link to="/data/permissions">What each role can do</Link></li>}
              {g.tables.map(m => <li key={m.route}><Link to={`/data/${m.route}`}>{m.label}</Link></li>)}
            </ul>
          </div>
        ))}
      </div>
    </>
  )
}

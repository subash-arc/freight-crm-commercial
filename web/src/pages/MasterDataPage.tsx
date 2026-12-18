import { Link } from 'react-router-dom'
import { entityMeta } from '../meta/meta'

const GROUPS: { title: string; areas: string[]; exclude?: string[] }[] = [
  { title: 'Parties and CRM', areas: ['party'] },
  { title: 'Pricing and contracts', areas: ['rate'], exclude: ['rate-import-batch', 'rate-import-row', 'vendor-rfq', 'vendor-rfq-reply'] },
  { title: 'Reference data', areas: ['master'] },
  { title: 'Users and roles', areas: ['security'] },
  { title: 'Integration', areas: ['integration'] },
]

export default function MasterDataPage() {
  const all = Object.values(entityMeta)
  return (
    <>
      <div className="page-head"><h2>Master data</h2></div>
      <div className="tiles">
        {GROUPS.map(g => (
          <div className="card" key={g.title}>
            <h3>{g.title}</h3>
            <ul className="links">
              {all.filter(m => g.areas.includes(m.area) && !m.parent && !(g.exclude ?? []).includes(m.route))
                .map(m => <li key={m.route}><Link to={`/data/${m.route}`}>{m.label}</Link></li>)}
            </ul>
          </div>
        ))}
      </div>
    </>
  )
}

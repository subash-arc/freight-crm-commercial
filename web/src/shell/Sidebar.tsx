import { useState } from 'react'
import { NavLink } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { quotesApi, type CurrentUser } from '../api/endpoints'
import { auth } from '../auth/auth'
import { Brand, Icon, type IconName } from './Icon'

interface Item { to: string; label: string; icon: IconName; tag?: string }
const COLLAPSED_KEY = 'crm.menuCollapsed'

/** Left menu. Supplier screens show buy rates, so they are left out for roles that may not see those. */
export function Sidebar({ me }: { me?: CurrentUser }) {
  const inbox = useQuery({ queryKey: ['inbox'], queryFn: quotesApi.inbox, refetchInterval: 60_000 })
  const [collapsed, setCollapsed] = useState(localStorage.getItem(COLLAPSED_KEY) === '1')
  const [open, setOpen] = useState(false) // phone only

  const groups: { title: string; items: Item[] }[] = [
    ...(me?.canSeeBuyRates === false ? [] : [{ title: 'Suppliers', items: [
      { to: '/rates', label: 'Supplier data upload', icon: 'upload' },
      { to: '/contracts', label: 'Supplier contracts', icon: 'contract' },
    ] satisfies Item[] }]),
    { title: 'Customer quotation', items: [
      { to: '/quotes', label: 'Quotations', icon: 'quote' },
      { to: '/templates', label: 'Quotation templates', icon: 'template' },
      { to: '/approvals', label: 'Approvals', icon: 'approval', tag: inbox.data?.length ? String(inbox.data.length) : undefined },
    ] },
    { title: 'Sales', items: [{ to: '/leads', label: 'Sales leads', icon: 'lead', tag: 'Later' }] },
    { title: 'Setup', items: [{ to: '/data', label: 'Master data', icon: 'data' }] },
  ]
  const toggle = () => {
    localStorage.setItem(COLLAPSED_KEY, collapsed ? '0' : '1')
    setCollapsed(!collapsed)
  }

  return (
    <aside className={`side ${collapsed ? 'collapsed' : ''} ${open ? 'open' : ''}`}>
      <div className="side-head">
        <Brand />
        <button className="side-item menu-btn" aria-label="Menu" aria-expanded={open} onClick={() => setOpen(!open)}><Icon name="menu" /></button>
      </div>
      <nav className="side-body" aria-label="Main">
        {groups.map(g => (
          <div className="side-group" key={g.title}>
            <div className="side-title label">{g.title}</div>
            {g.items.map(i => (
              <NavLink key={i.to} className="side-item" to={i.to} title={collapsed ? i.label : undefined} onClick={() => setOpen(false)}>
                <Icon name={i.icon} /><span className="label">{i.label}</span>{i.tag && <span className="tag label">{i.tag}</span>}
              </NavLink>
            ))}
          </div>
        ))}
      </nav>
      <div className="side-body side-foot">
        {me && <div className="side-user label"><b>{me.fullName}</b><span>{[...new Set(me.roles.map(r => r.roleCode))].join(', ')}</span></div>}
        <button className="side-item" title={collapsed ? 'Sign out' : undefined} onClick={() => auth.signOut()}><Icon name="signOut" /><span className="label">Sign out</span></button>
        <button className="side-item collapse-btn" title={collapsed ? 'Expand menu' : undefined} aria-expanded={!collapsed} onClick={toggle}>
          <Icon name={collapsed ? 'expand' : 'collapse'} /><span className="label">Collapse menu</span></button>
      </div>
    </aside>
  )
}

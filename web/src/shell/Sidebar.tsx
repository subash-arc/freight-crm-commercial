import { useState } from 'react'
import { NavLink } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { quotesApi, type CurrentUser } from '../api/endpoints'
import { auth } from '../auth/auth'
import { zoneLabel } from '../auth/time'
import { useCan, useTableRights } from '../meta/permissions'
import { Icon, type IconName } from './Icon'
import { Logo } from './Logo'

interface Item { to: string; label: string; icon: IconName; tag?: string }
const COLLAPSED_KEY = 'crm.menuCollapsed'

/** Left menu, without the screens the user's roles do not open. */
export function Sidebar({ me }: { me?: CurrentUser }) {
  const inbox = useQuery({ queryKey: ['inbox'], queryFn: quotesApi.inbox, refetchInterval: 60_000 })
  const [collapsed, setCollapsed] = useState(localStorage.getItem(COLLAPSED_KEY) === '1')
  const [open, setOpen] = useState(false) // phone only

  const can = useCan()
  const tables = useTableRights()

  const all: { title: string; items: (Item & { show: boolean })[] }[] = [
    { title: 'Suppliers', items: [
      { to: '/rates', label: 'Supplier data upload', icon: 'upload', show: can('SUPPLIER_RATE', 'view') },
      { to: '/contracts', label: 'Supplier contracts', icon: 'contract', show: can('CONTRACT', 'view') },
    ] },
    { title: 'Customer quotation', items: [
      { to: '/quotes', label: 'Quotations', icon: 'quote', show: can('QUOTE', 'view') },
      { to: '/templates', label: 'Quotation templates', icon: 'template', show: can('TEMPLATE', 'view') },
      { to: '/approvals', label: 'Approvals', icon: 'approval', tag: inbox.data?.length ? String(inbox.data.length) : undefined, show: can('QUOTE_APPROVAL', 'approve') },
    ] },
    { title: 'Sales', items: [{ to: '/leads', label: 'Sales leads', icon: 'lead', tag: 'Later', show: can('LEAD', 'view') }] },
    { title: 'Setup', items: [{ to: '/data', label: 'Master data', icon: 'data', show: tables.any }] },
  ]
  const groups = all.map(g => ({ ...g, items: g.items.filter(i => i.show) })).filter(g => g.items.length > 0)
  const toggle = () => {
    localStorage.setItem(COLLAPSED_KEY, collapsed ? '0' : '1')
    setCollapsed(!collapsed)
  }

  return (
    <aside className={`side ${collapsed ? 'collapsed' : ''} ${open ? 'open' : ''}`}>
      <div className="side-head">
        <div className="side-logo"><Logo width={132} /></div>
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
        {me && <div className="side-user label"><b>{me.entityName}</b><span>{zoneLabel(me.timeZone)}</span></div>}
        <button className="side-item" title={collapsed ? `Switch legal entity (now ${me?.entityCode ?? ''})` : undefined} onClick={() => auth.leaveEntity()}>
          <Icon name="switch" /><span className="label">Switch legal entity</span></button>
        {me && <div className="side-user label"><b>{me.fullName}</b><span>{[...new Set(me.roles.map(r => r.roleCode))].join(', ')}</span></div>}
        <button className="side-item" title={collapsed ? 'Sign out' : undefined} onClick={() => auth.signOut()}><Icon name="signOut" /><span className="label">Sign out</span></button>
        <button className="side-item collapse-btn" title={collapsed ? 'Expand menu' : undefined} aria-expanded={!collapsed} onClick={toggle}>
          <Icon name={collapsed ? 'expand' : 'collapse'} /><span className="label">Collapse menu</span></button>
      </div>
    </aside>
  )
}

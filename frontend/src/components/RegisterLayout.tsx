import { useState } from 'react'
import { NavLink, Outlet } from 'react-router'
import { useLogout, useSaveTabOrder, type Session } from '@/features/auth/api'
import { TABS, type Tab } from '@/features/auth/tabs'
import { cn } from '@/lib/cn'
import { ActionError } from './ActionError'
import { Button } from './ui/Button'

export function tabPath(tab: Tab): string {
  return tab === 'coffres' ? '/' : `/${tab}`
}

export function RegisterLayout({ clanName, member }: { clanName: string; member: Session }) {
  const logout = useLogout()
  const saveOrder = useSaveTabOrder()
  const [arranging, setArranging] = useState(false)
  const shown = member.tabs.filter((tab) => tab !== 'feuillets' || member.permissions.includes('reports.export'))

  function move(index: number, step: -1 | 1) {
    const next = [...member.tabs]
    const moved = shown[index]
    const other = shown[index + step]
    if (!moved || !other) return
    const from = next.indexOf(moved)
    next[next.indexOf(other)] = moved
    next[from] = other
    saveOrder.mutate(next)
  }

  return (
    <div className="book mx-auto my-3 flex w-[calc(100%-1.5rem)] max-w-[110rem] flex-col gap-3 md:min-h-[calc(100vh-1.5rem)] md:flex-row md:gap-0 print:m-0 print:w-auto print:max-w-none">
      <aside className="parchment leaf-left flex shrink-0 flex-col gap-4 p-4 md:w-64 md:px-6 md:py-8 print:hidden">
        <div className="text-center">
          <p className="font-title text-xl">{clanName}</p>
          <p className="text-sm text-ink-faded italic">
            {member.name}, {member.rank}
          </p>
        </div>
        <nav className="flex flex-wrap gap-x-4 gap-y-1 border-y-4 border-double border-rule py-3 md:flex-col">
          {shown.map((tab, index) => (
            <span key={tab} className="flex items-center justify-between gap-2">
              <NavLink
                to={tabPath(tab)}
                end={tab === 'coffres'}
                className={({ isActive }) => cn('font-title hover:text-wax', isActive && 'text-wax underline')}
              >
                {TABS[tab]}
              </NavLink>
              {arranging && (
                <span className="flex gap-1">
                  <Button
                    variant="link"
                    size="sm"
                    aria-label={`Monter ${TABS[tab]}`}
                    disabled={index === 0 || saveOrder.isPending}
                    onClick={() => move(index, -1)}
                  >
                    ▲
                  </Button>
                  <Button
                    variant="link"
                    size="sm"
                    aria-label={`Descendre ${TABS[tab]}`}
                    disabled={index === shown.length - 1 || saveOrder.isPending}
                    onClick={() => move(index, 1)}
                  >
                    ▼
                  </Button>
                </span>
              )}
            </span>
          ))}
        </nav>
        <ActionError errors={[saveOrder.error]} />
        <div className="flex flex-wrap justify-center gap-3">
          {member.isAdmin && (
            <Button variant="link" size="sm" onClick={() => setArranging(!arranging)}>
              {arranging ? 'Ordre arrêté' : 'Ranger les onglets'}
            </Button>
          )}
          <NavLink to="/acces" className="text-sm underline">
            Mot de passe
          </NavLink>
          <Button variant="link" size="sm" onClick={() => logout.mutate()}>
            Fermer le registre
          </Button>
        </div>
      </aside>
      <main className="parchment leaf-right @container min-w-0 flex-1 p-4 sm:p-8 md:px-12 md:py-10 print:p-0">
        <Outlet />
      </main>
    </div>
  )
}

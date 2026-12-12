import { NavLink, Outlet } from 'react-router'
import { useLogout, type Permission, type Session } from '@/features/auth/api'
import { cn } from '@/lib/cn'
import { Button } from './ui/Button'

const CHAPTERS: { to: string; label: string; needs?: Permission }[] = [
  { to: '/', label: 'Les Coffres', needs: 'register.view' },
  { to: '/participations', label: 'Participations' },
  { to: '/compagnie', label: 'La Compagnie', needs: 'register.view' },
  { to: '/roles', label: 'Rôles', needs: 'register.view' },
  { to: '/tickets', label: 'Tickets', needs: 'register.view' },
  { to: '/commandes', label: 'Commandes récurrentes', needs: 'register.view' },
  { to: '/clients', label: 'Clients', needs: 'register.view' },
  { to: '/fournisseurs', label: 'Fournisseurs', needs: 'register.view' },
  { to: '/frais', label: 'Notes de frais', needs: 'register.view' },
  { to: '/semaine', label: 'La Semaine', needs: 'register.view' },
  { to: '/chroniques', label: 'Chroniques', needs: 'register.view' },
  { to: '/feuillets', label: 'Feuillets', needs: 'reports.export' },
]

export function RegisterLayout({ clanName, member }: { clanName: string; member: Session }) {
  const logout = useLogout()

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
          {CHAPTERS.filter((c) => !c.needs || member.permissions.includes(c.needs)).map((chapter) => (
            <NavLink
              key={chapter.to}
              to={chapter.to}
              end={chapter.to === '/'}
              className={({ isActive }) => cn('font-title hover:text-wax', isActive && 'text-wax underline')}
            >
              {chapter.label}
            </NavLink>
          ))}
        </nav>
        <div className="flex flex-wrap justify-center gap-3">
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

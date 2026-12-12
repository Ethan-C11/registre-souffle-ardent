import { NavLink, Outlet } from 'react-router'
import { useLogout, type Permission, type Session } from '@/features/auth/api'
import { useSecretMode } from '@/features/auth/secret-mode'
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
  const secret = useSecretMode()
  const logout = useLogout()

  return (
    <div className="mx-auto flex max-w-6xl flex-col gap-4 p-3 sm:p-6 md:flex-row print:max-w-none print:p-0">
      <aside className="parchment flex shrink-0 flex-col gap-4 p-4 md:w-56 md:self-start print:hidden">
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
        {secret.allowed && (
          <Button variant="quill" size="sm" aria-pressed={secret.active} onClick={secret.toggle}>
            {secret.active ? 'Souffler la chandelle' : 'Approcher la chandelle'}
          </Button>
        )}
        <div className="flex flex-wrap justify-center gap-3">
          <NavLink to="/acces" className="text-sm underline">
            Mot de passe
          </NavLink>
          <Button variant="link" size="sm" onClick={() => logout.mutate()}>
            Fermer le registre
          </Button>
        </div>
      </aside>
      {/* Turning the candle closes any open leaf, so a secret draft can never be sealed in the open. */}
      <main key={String(secret.active)} className="parchment min-w-0 flex-1 p-4 sm:p-8 print:p-0">
        <Outlet />
      </main>
    </div>
  )
}

import type { ReactNode } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { RegisterLayout, tabPath } from '@/components/RegisterLayout'
import { Button } from '@/components/ui/Button'
import { useStatus } from '@/features/auth/api'
import { FoundingGate, LoginGate } from '@/features/auth/GatePage'
import type { Tab } from '@/features/auth/tabs'
import { useForgetOnSignOut } from '@/features/auth/use-forget-on-sign-out'
import { AccessPage } from '@/pages/AccessPage'
import { ChroniclePage } from '@/pages/ChroniclePage'
import { ClientsPage } from '@/pages/ClientsPage'
import { CoffersPage } from '@/pages/CoffersPage'
import { ExpensesPage } from '@/pages/ExpensesPage'
import { MembersPage } from '@/pages/MembersPage'
import { OrdersPage } from '@/pages/OrdersPage'
import { ParticipationsPage } from '@/pages/ParticipationsPage'
import { RanksPage } from '@/pages/RanksPage'
import { RecurringOrdersPage } from '@/pages/RecurringOrdersPage'
import { ReportPage } from '@/pages/ReportPage'
import { ScalePage } from '@/pages/ScalePage'
import { SuppliersPage } from '@/pages/SuppliersPage'
import { TransformationPage } from '@/pages/TransformationPage'
import { WaitingPage } from '@/pages/WaitingPage'
import { WeekPage } from '@/pages/WeekPage'

export function App() {
  const status = useStatus()
  useForgetOnSignOut()

  if (status.isPending) return null
  // A failed refresh keeps the pages already open, with whatever is being written on them.
  if (!status.data) {
    return (
      <main className="parchment mx-auto mt-16 max-w-md p-8 text-center">
        <p role="alert" className="mb-4">
          Impossible de joindre le serveur.
        </p>
        <Button onClick={() => void status.refetch()}>Réessayer</Button>
      </main>
    )
  }

  const { needsFounding, clanName, member } = status.data

  if (needsFounding) return <FoundingGate />
  if (!member) return <LoginGate clanName={clanName} />

  const pages: Record<Tab, ReactNode> = {
    coffres: <CoffersPage />,
    participations: <ParticipationsPage />,
    compagnie: <MembersPage />,
    roles: <RanksPage />,
    tickets: <OrdersPage />,
    commandes: <RecurringOrdersPage />,
    clients: <ClientsPage />,
    fournisseurs: <SuppliersPage />,
    frais: <ExpensesPage />,
    semaine: <WeekPage />,
    chroniques: <ChroniclePage />,
    feuillets: <ReportPage />,
    transformation: <TransformationPage />,
  }
  const [first] = member.tabs
  const home = first ? tabPath(first) : '/'

  return (
    <Routes>
      <Route element={<RegisterLayout clanName={clanName} member={member} />}>
        {member.tabs.map((tab) => (
          <Route key={tab} path={tabPath(tab)} element={pages[tab]} />
        ))}
        {member.tabs.includes('semaine') && <Route path="bareme" element={<ScalePage />} />}
        {!first && <Route index element={<WaitingPage />} />}
        <Route path="acces" element={<AccessPage />} />
        <Route path="*" element={<Navigate to={home} replace />} />
      </Route>
    </Routes>
  )
}

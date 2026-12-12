import { Navigate, Route, Routes } from 'react-router'
import { RegisterLayout } from '@/components/RegisterLayout'
import { Button } from '@/components/ui/Button'
import { useStatus } from '@/features/auth/api'
import { FoundingGate, LoginGate } from '@/features/auth/GatePage'
import { SecretModeProvider } from '@/features/auth/secret-mode'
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
import { WeekPage } from '@/pages/WeekPage'

export function App() {
  const status = useStatus()

  if (status.isPending) return null
  // A failed refresh keeps the pages already open, with whatever is being written on them.
  if (!status.data) {
    return (
      <main className="parchment mx-auto mt-16 max-w-md p-8 text-center">
        <p role="alert" className="mb-4">
          Le registre reste clos : le scribe ne répond pas.
        </p>
        <Button onClick={() => void status.refetch()}>Frapper à nouveau</Button>
      </main>
    )
  }

  const { needsFounding, clanName, member } = status.data

  return (
    <SecretModeProvider>
      {needsFounding ? (
        <FoundingGate />
      ) : !member ? (
        <LoginGate clanName={clanName} />
      ) : (
        <Routes>
          <Route element={<RegisterLayout clanName={clanName} member={member} />}>
            {member.permissions.includes('register.view') ? (
              <>
                <Route index element={<CoffersPage />} />
                <Route path="participations" element={<ParticipationsPage />} />
                <Route path="compagnie" element={<MembersPage />} />
                <Route path="roles" element={<RanksPage />} />
                <Route path="tickets" element={<OrdersPage />} />
                <Route path="commandes" element={<RecurringOrdersPage />} />
                <Route path="clients" element={<ClientsPage />} />
                <Route path="fournisseurs" element={<SuppliersPage />} />
                <Route path="frais" element={<ExpensesPage />} />
                <Route path="semaine" element={<WeekPage />} />
                <Route path="bareme" element={<ScalePage />} />
                <Route path="chroniques" element={<ChroniclePage />} />
                <Route path="feuillets" element={<ReportPage />} />
              </>
            ) : (
              <Route index element={<ParticipationsPage />} />
            )}
            <Route path="acces" element={<AccessPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      )}
    </SecretModeProvider>
  )
}

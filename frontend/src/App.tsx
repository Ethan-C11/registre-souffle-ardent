import { Navigate, Route, Routes } from 'react-router'
import { RegisterLayout } from '@/components/RegisterLayout'
import { Button } from '@/components/ui/Button'
import { useStatus } from '@/features/auth/api'
import { FoundingGate, LoginGate } from '@/features/auth/GatePage'
import { SecretModeProvider } from '@/features/auth/secret-mode'
import { AccessPage } from '@/pages/AccessPage'
import { ChroniclePage } from '@/pages/ChroniclePage'
import { CoffersPage } from '@/pages/CoffersPage'
import { MembersPage } from '@/pages/MembersPage'
import { OrdersPage } from '@/pages/OrdersPage'
import { RanksPage } from '@/pages/RanksPage'
import { RecurringOrdersPage } from '@/pages/RecurringOrdersPage'
import { ReportPage } from '@/pages/ReportPage'
import { SuppliersPage } from '@/pages/SuppliersPage'
import { TaxPage } from '@/pages/TaxPage'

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
            <Route index element={<CoffersPage />} />
            <Route path="compagnie" element={<MembersPage />} />
            <Route path="rangs" element={<RanksPage />} />
            <Route path="contrats" element={<OrdersPage />} />
            <Route path="engagements" element={<RecurringOrdersPage />} />
            <Route path="fournisseurs" element={<SuppliersPage />} />
            <Route path="chroniques" element={<ChroniclePage />} />
            <Route path="dime" element={<TaxPage />} />
            <Route path="feuillets" element={<ReportPage />} />
            <Route path="acces" element={<AccessPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      )}
    </SecretModeProvider>
  )
}

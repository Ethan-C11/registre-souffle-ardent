import { PageHeader } from '@/components/PageHeader'

export function WaitingPage() {
  return (
    <>
      <PageHeader title="En attente de validation" motto="Vous n'avez pas encore accès au registre." />
      <p>Un Admin doit vous donner votre rôle. Revenez ensuite sur cette page.</p>
    </>
  )
}

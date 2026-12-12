import { Link, Navigate } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { useCan } from '@/features/auth/api'
import { useSaveScale, useScale } from '@/features/week/api'
import { ScaleForm } from '@/features/week/ScaleForm'

export function ScalePage() {
  const scale = useScale()
  const save = useSaveScale()
  const canManage = useCan('taxes.manage')

  if (!canManage) return <Navigate to="/semaine" replace />

  return (
    <>
      <PageHeader title="Le Barème" motto="Ce que la semaine doit à la châtellerie.">
        <Link to="/semaine" className="text-wax underline">
          Retour à la semaine
        </Link>
      </PageHeader>

      {/* New sectors get their number from the register: the form restarts from what it was given. */}
      <QueryView query={scale}>
        {(data) => <ScaleForm key={data.sectors.map((s) => s.id).join()} scale={data} save={save} />}
      </QueryView>
    </>
  )
}

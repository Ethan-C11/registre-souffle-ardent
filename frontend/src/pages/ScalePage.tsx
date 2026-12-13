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
      <PageHeader title="Le Barème" motto="La taxe, le loyer et la citoyenneté de chaque semaine.">
        <Link to="/semaine" className="text-wax underline">
          Retour à la semaine
        </Link>
      </PageHeader>

      <QueryView query={scale}>{(data) => <ScaleForm scale={data} save={save} />}</QueryView>
    </>
  )
}

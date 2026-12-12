import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Field, Select } from '@/components/ui/fields'
import { useMovements } from '@/features/chronicle/api'
import { MovementTable } from '@/features/chronicle/MovementTable'
import { useItems } from '@/features/inventory/api'
import { useMembers } from '@/features/members/api'

export function ChroniclePage() {
  const [params, setParams] = useSearchParams()
  const items = useItems()
  const members = useMembers()
  const memberId = params.get('membre')
  const itemId = params.get('marchandise')
  const origin = params.get('origine')

  const movements = useMovements({
    memberId: memberId ? Number(memberId) : undefined,
    itemId: itemId ? Number(itemId) : undefined,
    byOrder: origin ? origin === 'contrat' : undefined,
  })

  function filter(name: string, value: string) {
    setParams(
      (current) => {
        if (value) current.set(name, value)
        else current.delete(name)
        return current
      },
      { replace: true },
    )
  }

  return (
    <>
      <PageHeader title="Les Chroniques" motto="Chaque septim et chaque lingot, d'où ils viennent et où ils vont." />

      <div className="mb-4 flex flex-wrap gap-6">
        <Field label="Origine" className="w-48">
          <Select value={origin ?? ''} onChange={(e) => filter('origine', e.target.value)}>
            <option value="">Toutes</option>
            <option value="contrat">Par contrat</option>
            <option value="hors-contrat">Hors contrat</option>
          </Select>
        </Field>
        <Field label="Membre" className="w-48">
          <Select value={memberId ?? ''} onChange={(e) => filter('membre', e.target.value)}>
            <option value="">Tous</option>
            {members.data?.map((member) => (
              <option key={member.id} value={member.id}>
                {member.name}
              </option>
            ))}
          </Select>
        </Field>
        <Field label="Marchandise" className="w-48">
          <Select value={itemId ?? ''} onChange={(e) => filter('marchandise', e.target.value)}>
            <option value="">Toutes</option>
            {items.data?.map((item) => (
              <option key={item.id} value={item.id}>
                {item.name}
              </option>
            ))}
          </Select>
        </Field>
      </div>

      <QueryView query={movements} empty="Rien n'a encore été consigné sous cette rubrique.">
        {(all) => <MovementTable movements={all} />}
      </QueryView>
    </>
  )
}

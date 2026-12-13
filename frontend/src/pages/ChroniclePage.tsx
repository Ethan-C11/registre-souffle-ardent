import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Checkbox, Field, Select } from '@/components/ui/fields'
import { useStatus } from '@/features/auth/api'
import { useMovements } from '@/features/chronicle/api'
import { MovementTable } from '@/features/chronicle/MovementTable'
import { PurgePanel } from '@/features/chronicle/PurgePanel'
import { useItems } from '@/features/inventory/api'
import { useMembers } from '@/features/members/api'

export function ChroniclePage() {
  const [params, setParams] = useSearchParams()
  const items = useItems()
  const members = useMembers()
  const memberId = params.get('membre')
  const itemId = params.get('marchandise')
  const origin = params.get('origine')
  const isAdmin = useStatus().data?.member?.isAdmin
  const secret = params.get('secrets') === 'oui'
  const [purging, setPurging] = useState(false)

  const movements = useMovements({
    memberId: memberId ? Number(memberId) : undefined,
    itemId: itemId ? Number(itemId) : undefined,
    byOrder: origin ? origin === 'ticket' : undefined,
    secret: secret || undefined,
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
      <PageHeader title="Les Chroniques" motto="Chaque septim et chaque lingot, d'où ils viennent et où ils vont.">
        {isAdmin && (
          <Button variant="quill" onClick={() => setPurging(true)}>
            Purger la chronique
          </Button>
        )}
      </PageHeader>

      {purging && <PurgePanel onClose={() => setPurging(false)} />}

      <div className="mb-4 flex flex-wrap gap-6">
        <Field label="Origine" className="w-48">
          <Select value={origin ?? ''} onChange={(e) => filter('origine', e.target.value)}>
            <option value="">Toutes</option>
            <option value="ticket">Par ticket</option>
            <option value="hors-ticket">Hors ticket</option>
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
        {isAdmin && (
          <div className="self-end">
            <Checkbox
              label="Mouvements secrets"
              checked={secret}
              onChange={(e) => filter('secrets', e.target.checked ? 'oui' : '')}
            />
          </div>
        )}
      </div>

      <QueryView query={movements} empty="Rien n'a encore été enregistré ici.">
        {(all) => <MovementTable movements={all} />}
      </QueryView>
    </>
  )
}

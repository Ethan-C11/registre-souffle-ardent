import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input } from '@/components/ui/fields'
import { useStatus, type Permission } from '@/features/auth/api'
import { useSaveRank, type Rank } from './api'
import { PERMISSION_LABELS } from './permission-labels'

export function RankFolio({ rank, onClose }: { rank: Rank | null; onClose: () => void }) {
  const save = useSaveRank()
  const own = useStatus().data?.member?.permissions ?? []
  const [name, setName] = useState(rank?.name ?? '')
  const [permissions, setPermissions] = useState<Permission[]>(rank?.permissions ?? [])

  return (
    <Folio
      title={rank ? `Modifier le rôle « ${rank.name} »` : 'Nouveau rôle'}
      submitLabel="Sceller"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() => save.mutate({ id: rank?.id, name, permissions }, { onSuccess: onClose })}
    >
      <Field label="Titre du rôle" className="sm:col-span-2">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      {(Object.keys(PERMISSION_LABELS) as Permission[]).map((permission) => (
        <Checkbox
          key={permission}
          label={PERMISSION_LABELS[permission]}
          disabled={rank?.isFounder || !own.includes(permission)}
          checked={permissions.includes(permission)}
          onChange={(e) =>
            setPermissions(
              e.target.checked ? [...permissions, permission] : permissions.filter((p) => p !== permission),
            )
          }
        />
      ))}
    </Folio>
  )
}

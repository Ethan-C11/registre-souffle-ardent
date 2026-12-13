import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input } from '@/components/ui/fields'
import { useStatus, type Permission } from '@/features/auth/api'
import { TABS, type Tab } from '@/features/auth/tabs'
import { useSaveRank, type Rank } from './api'
import { PERMISSION_LABELS } from './permission-labels'

export function RankFolio({ rank, onClose }: { rank: Rank | null; onClose: () => void }) {
  const save = useSaveRank()
  const me = useStatus().data?.member
  const own = me?.permissions ?? []
  const locked = rank?.isDefault ?? false
  const [name, setName] = useState(rank?.name ?? '')
  const [permissions, setPermissions] = useState<Permission[]>(rank?.permissions ?? [])
  const [tabs, setTabs] = useState<Tab[]>(rank?.tabs ?? ['coffres'])

  return (
    <Folio
      title={rank ? `Modifier le rôle « ${rank.name} »` : 'Nouveau rôle'}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() => save.mutate({ id: rank?.id, name, permissions, tabs }, { onSuccess: onClose })}
    >
      <Field label="Nom du rôle" className="sm:col-span-2">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <fieldset className="grid gap-1 sm:col-span-2 sm:grid-cols-3">
        <legend className="mb-1 text-lg">Onglets visibles</legend>
        {(Object.keys(TABS) as Tab[]).map((tab) => (
          <Checkbox
            key={tab}
            label={TABS[tab]}
            disabled={rank?.isFounder || locked || !me?.tabs.includes(tab)}
            checked={rank?.isFounder || tabs.includes(tab)}
            onChange={(e) => setTabs(e.target.checked ? [...tabs, tab] : tabs.filter((t) => t !== tab))}
          />
        ))}
        {!permissions.includes('register.view') && (
          <p className="text-sm text-ink-faded italic sm:col-span-3">
            Sans « Consulter le registre », seuls Les Coffres (réserves et prix de vente) et les Participations peuvent
            être affichés.
          </p>
        )}
      </fieldset>
      {locked && (
        <p className="text-sm italic sm:col-span-2">
          Toute personne qui crée un compte reçoit ce rôle : il ne peut rien voir ni faire.
        </p>
      )}
      <p className="text-lg sm:col-span-2">Droits</p>
      {(Object.keys(PERMISSION_LABELS) as Permission[]).map((permission) => (
        <Checkbox
          key={permission}
          label={PERMISSION_LABELS[permission]}
          disabled={rank?.isFounder || locked || !own.includes(permission)}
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

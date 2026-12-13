import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select } from '@/components/ui/fields'
import { useSetParticipation, type Participation } from './api'

export function ParticipationFolio({ member, onClose }: { member: Participation; onClose: () => void }) {
  const save = useSetParticipation()
  const [sign, setSign] = useState(1)
  const [value, setValue] = useState('')
  const [reason, setReason] = useState('')
  const [secret, setSecret] = useState(false)

  return (
    <Folio
      title={`Participation de ${member.name}`}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate({ memberId: member.id, amount: sign * Number(value), reason, secret }, { onSuccess: onClose })
      }
    >
      <Field label="Sens">
        <Select value={sign} onChange={(e) => setSign(Number(e.target.value))}>
          <option value={1}>Ajouter</option>
          <option value={-1}>Retirer</option>
        </Select>
      </Field>
      <Field label="Montant (septims)">
        <Input type="number" required min={0.01} step="0.01" value={value} onChange={(e) => setValue(e.target.value)} />
      </Field>
      <Field label="Remarque" className="sm:col-span-2">
        <Input value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
      <Checkbox label="Sans trace" checked={secret} onChange={(e) => setSecret(e.target.checked)} />
      <p className="text-sm text-ink-faded italic">Ni les coffres ni les stocks ne changent.</p>
    </Folio>
  )
}

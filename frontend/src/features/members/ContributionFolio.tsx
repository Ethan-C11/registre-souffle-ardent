import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select } from '@/components/ui/fields'
import { useSecretMode } from '@/features/auth/secret-mode'
import { useItems } from '@/features/inventory/api'
import { useContribute, type ContributionInput, type Member } from './api'

export function ContributionFolio({ member, onClose }: { member: Member; onClose: () => void }) {
  const contribute = useContribute()
  const items = useItems()
  const secret = useSecretMode()
  const [kind, setKind] = useState<ContributionInput['kind']>('deposit')
  const [itemId, setItemId] = useState('')
  const [quantity, setQuantity] = useState('')
  const [gold, setGold] = useState('')
  const [reason, setReason] = useState('')
  const [isSecret, setSecret] = useState(secret.active)

  return (
    <Folio
      title={`Apport ou retrait : ${member.name}`}
      submitLabel="Consigner"
      pending={contribute.isPending}
      error={contribute.error}
      onClose={onClose}
      onSubmit={() =>
        contribute.mutate(
          {
            kind,
            memberId: member.id,
            itemId: itemId ? Number(itemId) : null,
            quantity: Number(quantity),
            gold: Number(gold),
            reason,
            isSecret: isSecret && secret.active,
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Nature">
        <Select value={kind} onChange={(e) => setKind(e.target.value === 'deposit' ? 'deposit' : 'withdrawal')}>
          <option value="deposit">Apport au clan</option>
          <option value="withdrawal">Retrait des réserves</option>
        </Select>
      </Field>
      <Field label="Septims">
        <Input type="number" min={0} value={gold} onChange={(e) => setGold(e.target.value)} />
      </Field>
      <Field label="Marchandise">
        <Select value={itemId} onChange={(e) => setItemId(e.target.value)}>
          <option value="">Aucune</option>
          {items.data
            ?.filter((item) => !item.archived)
            .map((item) => (
              <option key={item.id} value={item.id}>
                {item.name} ({item.quantity} en réserve)
              </option>
            ))}
        </Select>
      </Field>
      <Field label="Quantité">
        <Input
          type="number"
          min={1}
          required={!!itemId}
          disabled={!itemId}
          value={quantity}
          onChange={(e) => setQuantity(e.target.value)}
        />
      </Field>
      <Field label="Annotation" className="sm:col-span-2">
        <Input value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
      {secret.active && (
        <Checkbox label="À l'encre invisible" checked={isSecret} onChange={(e) => setSecret(e.target.checked)} />
      )}
    </Folio>
  )
}

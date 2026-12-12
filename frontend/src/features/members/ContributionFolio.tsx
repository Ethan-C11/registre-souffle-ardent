import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, MoneyInput, Select } from '@/components/ui/fields'
import { useItems } from '@/features/inventory/api'
import { useContribute, type ContributionInput, type Member } from './api'

export function ContributionFolio({ member, onClose }: { member: Member; onClose: () => void }) {
  const contribute = useContribute()
  const items = useItems()
  const [kind, setKind] = useState<ContributionInput['kind']>('deposit')
  const [itemId, setItemId] = useState('')
  const [quantity, setQuantity] = useState('')
  const [gold, setGold] = useState('')
  const [reason, setReason] = useState('')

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
        <MoneyInput value={gold} onChange={(e) => setGold(e.target.value)} />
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
    </Folio>
  )
}

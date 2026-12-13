import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, Select } from '@/components/ui/fields'
import { ContributorField } from '@/features/members/ContributorField'
import { useAdjust, useItems } from './api'

export function AdjustmentFolio({ onClose }: { onClose: () => void }) {
  const adjust = useAdjust()
  const items = useItems()
  const [itemId, setItemId] = useState('')
  const [direction, setDirection] = useState(1)
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')
  const [contributorId, setContributorId] = useState('')

  const isCoin = itemId === ''
  const bringsWares = !isCoin && direction === 1

  return (
    <Folio
      title="Correction des réserves"
      submitLabel="Enregistrer la correction"
      pending={adjust.isPending}
      error={adjust.error}
      onClose={onClose}
      onSubmit={() => {
        const delta = direction * Number(amount)
        adjust.mutate(
          {
            itemId: isCoin ? null : Number(itemId),
            quantity: isCoin ? 0 : delta,
            gold: isCoin ? delta : 0,
            reason,
            contributorId: bringsWares && contributorId ? Number(contributorId) : null,
          },
          { onSuccess: onClose },
        )
      }}
    >
      <Field label="Ce qui est corrigé">
        <Select value={itemId} onChange={(e) => setItemId(e.target.value)}>
          <option value="">Septims des coffres</option>
          {items.data
            ?.filter((item) => !item.archived)
            .map((item) => (
              <option key={item.id} value={item.id}>
                {item.name}
              </option>
            ))}
        </Select>
      </Field>
      <Field label="Sens">
        <Select value={direction} onChange={(e) => setDirection(Number(e.target.value))}>
          <option value={1}>Ajouter</option>
          <option value={-1}>Retirer</option>
        </Select>
      </Field>
      <Field label={isCoin ? 'Septims' : 'Quantité'}>
        <Input
          type="number"
          min={isCoin ? 0.01 : 1}
          step={isCoin ? 0.01 : 1}
          required
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
        />
      </Field>
      {bringsWares && <ContributorField value={contributorId} onChange={setContributorId} />}
      <Field label="Motif (recensement, perte, vol…)">
        <Input required value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
    </Folio>
  )
}

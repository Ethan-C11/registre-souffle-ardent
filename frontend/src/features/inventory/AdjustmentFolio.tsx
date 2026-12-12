import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select } from '@/components/ui/fields'
import { useSecretMode } from '@/features/auth/secret-mode'
import { useAdjust, useItems } from './api'

export function AdjustmentFolio({ onClose }: { onClose: () => void }) {
  const adjust = useAdjust()
  const items = useItems()
  const secret = useSecretMode()
  const [itemId, setItemId] = useState('')
  const [direction, setDirection] = useState(1)
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')
  const [isSecret, setSecret] = useState(secret.active)

  const isCoin = itemId === ''

  return (
    <Folio
      title="Correction des réserves"
      submitLabel="Consigner la correction"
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
            isSecret: isSecret && secret.active,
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
      <Field label="Motif (recensement, perte, vol…)">
        <Input required value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
      {secret.active && (
        <Checkbox label="À l'encre invisible" checked={isSecret} onChange={(e) => setSecret(e.target.checked)} />
      )}
    </Folio>
  )
}

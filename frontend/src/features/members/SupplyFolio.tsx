import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select } from '@/components/ui/fields'
import { useItems } from '@/features/inventory/api'
import { useChangeSupply, type Participation } from './api'

export function SupplyFolio({ member, onClose }: { member: Participation; onClose: () => void }) {
  const save = useChangeSupply()
  const items = useItems().data ?? []
  const [sign, setSign] = useState(1)
  const [itemId, setItemId] = useState('')
  const [quantity, setQuantity] = useState('')
  const [reason, setReason] = useState('')
  const [addToStock, setAddToStock] = useState(true)
  const [countInParticipation, setCountInParticipation] = useState(true)
  const [secret, setSecret] = useState(false)

  return (
    <Folio
      title={`Matières fournies par ${member.name}`}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          {
            memberId: member.id,
            itemId: Number(itemId),
            quantity: sign * Number(quantity),
            addToStock,
            countInParticipation,
            reason,
            secret,
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Sens">
        <Select value={sign} onChange={(e) => setSign(Number(e.target.value))}>
          <option value={1}>Ajouter</option>
          <option value={-1}>Retirer</option>
        </Select>
      </Field>
      <Field label="Marchandise">
        <Select required value={itemId} onChange={(e) => setItemId(e.target.value)}>
          <option value="">Choisir…</option>
          {items
            .filter((item) => !item.archived)
            .map((item) => (
              <option key={item.id} value={item.id}>
                {item.name}
              </option>
            ))}
        </Select>
      </Field>
      <Field label="Quantité">
        <Input type="number" required min={1} step={1} value={quantity} onChange={(e) => setQuantity(e.target.value)} />
      </Field>
      <Field label="Remarque">
        <Input value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
      <Checkbox
        label={sign > 0 ? 'Ajouter au stock' : 'Retirer du stock'}
        checked={addToStock}
        onChange={(e) => setAddToStock(e.target.checked)}
      />
      <Checkbox
        label="Compter dans la participation"
        checked={countInParticipation}
        onChange={(e) => setCountInParticipation(e.target.checked)}
      />
      <Checkbox label="Sans trace" checked={secret} onChange={(e) => setSecret(e.target.checked)} />
    </Folio>
  )
}

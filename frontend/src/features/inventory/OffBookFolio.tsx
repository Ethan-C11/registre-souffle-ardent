import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, MoneyInput, Select } from '@/components/ui/fields'
import { useItems, useOffBook } from './api'

export function OffBookFolio({ onClose }: { onClose: () => void }) {
  const deal = useOffBook()
  const items = useItems()
  const [direction, setDirection] = useState(1)
  const [gold, setGold] = useState('')
  const [itemId, setItemId] = useState('')
  const [quantity, setQuantity] = useState('')

  return (
    <Folio
      title="Transaction hors registre"
      submitLabel="Effectuer"
      pending={deal.isPending}
      error={deal.error}
      onClose={onClose}
      onSubmit={() =>
        deal.mutate(
          {
            itemId: itemId ? Number(itemId) : null,
            quantity: itemId ? direction * Number(quantity) : 0,
            gold: direction * Number(gold),
          },
          { onSuccess: onClose },
        )
      }
    >
      <p className="text-sm italic sm:col-span-2">
        Seuls les stocks et les coffres changent : la ligne n'est visible que des Admins, dans les Chroniques.
      </p>
      <Field label="Sens">
        <Select value={direction} onChange={(e) => setDirection(Number(e.target.value))}>
          <option value={1}>Entrée dans le clan</option>
          <option value={-1}>Sortie du clan</option>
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
    </Folio>
  )
}

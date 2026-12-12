import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input } from '@/components/ui/fields'
import { useSaveItem, type Item } from './api'

export function ItemFolio({ item, onClose }: { item: Item | null; onClose: () => void }) {
  const save = useSaveItem()
  const [name, setName] = useState(item?.name ?? '')
  const [category, setCategory] = useState(item?.category ?? '')
  const [unit, setUnit] = useState(item?.unit ?? '')
  const [buyPrice, setBuyPrice] = useState(String(item?.buyPrice ?? ''))
  const [sellPrice, setSellPrice] = useState(String(item?.sellPrice ?? ''))
  const [contributionValue, setContributionValue] = useState(String(item?.contributionValue ?? ''))

  return (
    <Folio
      title={item ? `Amender « ${item.name} »` : 'Nouvelle marchandise'}
      submitLabel="Inscrire"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          {
            id: item?.id,
            name,
            category,
            unit,
            buyPrice: Number(buyPrice),
            sellPrice: Number(sellPrice),
            contributionValue: Number(contributionValue),
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Marchandise">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Famille (minerais, herbes, armes…)">
        <Input value={category} onChange={(e) => setCategory(e.target.value)} />
      </Field>
      <Field label="Mesure (lingot, fiole, botte…)">
        <Input value={unit} onChange={(e) => setUnit(e.target.value)} />
      </Field>
      <Field label="Prix d'achat (septims)">
        <Input type="number" min={0} required value={buyPrice} onChange={(e) => setBuyPrice(e.target.value)} />
      </Field>
      <Field label="Prix de vente (septims)">
        <Input type="number" min={0} required value={sellPrice} onChange={(e) => setSellPrice(e.target.value)} />
      </Field>
      <Field label="Valeur de participation au clan">
        <Input
          type="number"
          min={0}
          required
          value={contributionValue}
          onChange={(e) => setContributionValue(e.target.value)}
        />
      </Field>
    </Folio>
  )
}

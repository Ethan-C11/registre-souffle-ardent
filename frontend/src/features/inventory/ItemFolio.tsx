import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, MoneyInput, Select, Textarea } from '@/components/ui/fields'
import { useCan } from '@/features/auth/api'
import { ContributorField } from '@/features/members/ContributorField'
import { roman } from '@/lib/format'
import { useCategories, useSaveItem, type Item } from './api'

type ItemFolioProps = { item: Item | null; categoryId: number | null; onClose: () => void }

export function ItemFolio({ item, categoryId, onClose }: ItemFolioProps) {
  const save = useSaveItem()
  const categories = useCategories()
  const canAdjust = useCan('inventory.adjust')
  const [name, setName] = useState(item?.name ?? '')
  const [category, setCategory] = useState(String((item ? item.categoryId : categoryId) ?? ''))
  const [seenQuantity] = useState(item?.quantity ?? 0)
  const [quantity, setQuantity] = useState(String(seenQuantity))
  const [contributorId, setContributorId] = useState('')
  const [notes, setNotes] = useState(item?.notes ?? '')
  const bringsWares = Number(quantity) > seenQuantity
  const [buyPrice, setBuyPrice] = useState(String(item?.buyPrice ?? ''))
  const [sellPrice, setSellPrice] = useState(String(item?.sellPrice ?? ''))
  const [contributionValue, setContributionValue] = useState(String(item?.contributionValue ?? ''))

  return (
    <Folio
      title={item ? `Modifier « ${item.name} »` : 'Nouvelle marchandise'}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          {
            id: item?.id,
            name,
            categoryId: category ? Number(category) : null,
            quantity: Number(quantity),
            seenQuantity,
            contributorId: bringsWares && contributorId ? Number(contributorId) : null,
            buyPrice: Number(buyPrice),
            sellPrice: Number(sellPrice),
            contributionValue: Number(contributionValue),
            notes,
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Marchandise">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Catégorie">
        <Select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="">Sans catégorie</option>
          {categories.data?.map((c) => (
            <option key={c.id} value={c.id}>
              {roman(c.number)}. {c.name}
            </option>
          ))}
        </Select>
      </Field>
      <Field label="Stock actuel">
        <Input
          type="number"
          required
          min={0}
          max={1000000}
          step={1}
          disabled={!canAdjust}
          value={quantity}
          onChange={(e) => setQuantity(e.target.value)}
        />
      </Field>
      {bringsWares && <ContributorField value={contributorId} onChange={setContributorId} />}
      <Field label="Prix d'achat (septims)">
        <MoneyInput required value={buyPrice} onChange={(e) => setBuyPrice(e.target.value)} />
      </Field>
      <Field label="Prix de vente (septims)">
        <MoneyInput required value={sellPrice} onChange={(e) => setSellPrice(e.target.value)} />
      </Field>
      <Field label="Valeur de participation au clan">
        <MoneyInput required value={contributionValue} onChange={(e) => setContributionValue(e.target.value)} />
      </Field>
      <Field label="Remarques" className="sm:col-span-2">
        <Textarea maxLength={2000} value={notes} onChange={(e) => setNotes(e.target.value)} />
      </Field>
    </Folio>
  )
}

import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Button } from '@/components/ui/Button'
import { Field, Input, Select } from '@/components/ui/fields'
import { useItems } from '@/features/inventory/api'
import { useSaveRecipe, type Recipe } from './api'

type Draft = { key: number; itemId: string; quantity: string }

let nextKey = 0

export function RecipeFolio({ recipe, onClose }: { recipe: Recipe | null; onClose: () => void }) {
  const save = useSaveRecipe()
  const items = useItems().data ?? []
  const [name, setName] = useState(recipe?.name ?? '')
  const [productId, setProductId] = useState(String(recipe?.productId ?? ''))
  const [productQuantity, setProductQuantity] = useState(String(recipe?.productQuantity ?? 1))
  const [ingredients, setIngredients] = useState<Draft[]>(
    () =>
      recipe?.ingredients.map((i) => ({ key: nextKey++, itemId: String(i.itemId), quantity: String(i.quantity) })) ?? [
        { key: nextKey++, itemId: '', quantity: '1' },
      ],
  )

  function update(key: number, patch: Partial<Draft>) {
    setIngredients(ingredients.map((line) => (line.key === key ? { ...line, ...patch } : line)))
  }

  function options(chosen: string) {
    return (
      <>
        <option value="">Choisir</option>
        {items
          .filter((item) => !item.archived || item.id === Number(chosen))
          .map((item) => (
            <option key={item.id} value={item.id}>
              {item.name}
            </option>
          ))}
      </>
    )
  }

  return (
    <Folio
      title={recipe ? `Modifier « ${recipe.name} »` : 'Nouvelle recette'}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          {
            id: recipe?.id,
            name,
            productId: Number(productId),
            productQuantity: Number(productQuantity),
            ingredients: ingredients.map((i) => ({ itemId: Number(i.itemId), quantity: Number(i.quantity) })),
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Nom de la recette" className="sm:col-span-2">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Produit fini">
        <Select required value={productId} onChange={(e) => setProductId(e.target.value)}>
          {options(productId)}
        </Select>
      </Field>
      <Field label="Quantité obtenue">
        <Input type="number" required min={1} value={productQuantity} onChange={(e) => setProductQuantity(e.target.value)} />
      </Field>
      <div className="flex flex-col gap-2 sm:col-span-2">
        {ingredients.map((line) => (
          <div key={line.key} className="flex flex-wrap items-end gap-3">
            <Field label="Ingrédient" className="min-w-40 flex-1">
              <Select required value={line.itemId} onChange={(e) => update(line.key, { itemId: e.target.value })}>
                {options(line.itemId)}
              </Select>
            </Field>
            <Field label="Quantité" className="w-24">
              <Input
                type="number"
                required
                min={1}
                value={line.quantity}
                onChange={(e) => update(line.key, { quantity: e.target.value })}
              />
            </Field>
            {ingredients.length > 1 && (
              <Button
                variant="link"
                size="sm"
                onClick={() => setIngredients(ingredients.filter((i) => i.key !== line.key))}
              >
                Supprimer
              </Button>
            )}
          </div>
        ))}
        <Button
          variant="quill"
          size="sm"
          className="self-start"
          onClick={() => setIngredients([...ingredients, { key: nextKey++, itemId: '', quantity: '1' }])}
        >
          Ajouter un ingrédient
        </Button>
      </div>
    </Folio>
  )
}

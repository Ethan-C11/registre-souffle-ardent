import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { Button } from '@/components/ui/Button'
import { Checkbox, Field, Input } from '@/components/ui/fields'
import { useStatus } from '@/features/auth/api'
import { cn } from '@/lib/cn'
import { septims } from '@/lib/format'
import { useCraft, useDeleteRecipe, type Recipe } from './api'

export function RecipeCard({ recipe, onEdit }: { recipe: Recipe; onEdit: () => void }) {
  const craft = useCraft()
  const remove = useDeleteRecipe()
  const isAdmin = useStatus().data?.member?.isAdmin
  const [times, setTimes] = useState('1')
  const [secret, setSecret] = useState(false)

  const count = Math.max(0, Math.floor(Number(times)))
  const short = recipe.ingredients.some((i) => i.quantity * count > i.stock)

  return (
    <li className="border border-rule p-4">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2 className="text-xl">{recipe.name}</h2>
        {isAdmin && (
          <span className="flex gap-3">
            <Button variant="link" size="sm" onClick={onEdit}>
              Modifier
            </Button>
            <ConfirmButton label="Supprimer" confirm="Supprimer ?" onConfirm={() => remove.mutate(recipe.id)} />
          </span>
        )}
      </div>
      <p className="mb-2">
        Donne <strong>{recipe.productQuantity * count} × {recipe.product}</strong> avec :
      </p>
      <ul className="mb-3">
        {recipe.ingredients.map((ingredient) => {
          const missing = ingredient.quantity * count - ingredient.stock
          return (
            <li key={ingredient.itemId} className={cn(missing > 0 && 'text-wax')}>
              {ingredient.quantity * count} × {ingredient.item}{' '}
              <span className="text-sm italic">
                (en réserve : {ingredient.stock}
                {missing > 0 && `, il manque ${missing}`})
              </span>
            </li>
          )
        })}
      </ul>
      <p className="mb-3 text-sm italic">
        Coût : {septims(recipe.cost * count)} · Vente : {septims(recipe.worth * count)} · Écart :{' '}
        {septims((recipe.worth - recipe.cost) * count)}
      </p>
      {short && (
        <p role="alert" className="mb-2 font-bold text-wax">
          Stock insuffisant.
        </p>
      )}
      <form
        className="flex flex-wrap items-end gap-4"
        onSubmit={(event) => {
          event.preventDefault()
          if (!craft.isPending && !short) craft.mutate({ id: recipe.id, times: count, secret })
        }}
      >
        <Field label="Nombre de fabrications" className="w-40">
          <Input
            type="number"
            required
            min={1}
            max={10000}
            step={1}
            value={times}
            onChange={(e) => {
              craft.reset()
              setTimes(e.target.value)
            }}
          />
        </Field>
        {isAdmin && <Checkbox label="En secret" checked={secret} onChange={(e) => setSecret(e.target.checked)} />}
        <Button type="submit" disabled={short || count < 1 || craft.isPending}>
          Fabriquer
        </Button>
        {craft.isSuccess && (
          <span role="status" className="text-moss">
            Fabriqué.
          </span>
        )}
      </form>
      <ActionError errors={[craft.error, remove.error]} />
    </li>
  )
}

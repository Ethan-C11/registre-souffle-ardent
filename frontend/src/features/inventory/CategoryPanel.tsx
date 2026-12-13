import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { useCategories, useDeleteCategory, useSaveCategory, type Category } from './api'

export function CategoryPanel({ onClose }: { onClose: () => void }) {
  const categories = useCategories()
  const next = Math.max(0, ...(categories.data ?? []).map((c) => c.number)) + 1

  return (
    <section className="mb-6 border border-rule bg-page-deep/40 p-4">
      <h2 className="mb-3 text-xl">Les catégories</h2>
      <div className="flex flex-col gap-2">
        {categories.data?.map((category) => (
          <CategoryRow key={category.id} category={category} next={next} />
        ))}
        <CategoryRow key={`new-${next}`} category={null} next={next} />
      </div>
      <div className="mt-4">
        <Button variant="quill" onClick={onClose}>
          Fermer
        </Button>
      </div>
    </section>
  )
}

/** One category amended in place, or the blank line that adds one. */
function CategoryRow({ category, next }: { category: Category | null; next: number }) {
  const save = useSaveCategory()
  const remove = useDeleteCategory()
  const [number, setNumber] = useState(String(category?.number ?? next))
  const [name, setName] = useState(category?.name ?? '')

  return (
    <form
      className="flex flex-wrap items-end gap-3"
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate({ id: category?.id, number: Number(number), name })
      }}
    >
      <Field label="Numéro" className="w-20">
        <Input type="number" min={1} max={3999} required value={number} onChange={(e) => setNumber(e.target.value)} />
      </Field>
      <Field label={category ? 'Nom' : 'Nouvelle catégorie'} className="min-w-40 flex-1">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Button type="submit" variant="link" size="sm" disabled={save.isPending}>
        {category ? 'Enregistrer' : 'Ajouter'}
      </Button>
      {category && <ConfirmButton label="Supprimer" confirm="Supprimer ?" onConfirm={() => remove.mutate(category.id)} />}
      <ActionError errors={[save.error, remove.error]} />
    </form>
  )
}

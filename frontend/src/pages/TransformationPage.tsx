import { useState } from 'react'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { useStatus } from '@/features/auth/api'
import { useRecipes, type Recipe } from '@/features/transformation/api'
import { RecipeCard } from '@/features/transformation/RecipeCard'
import { RecipeFolio } from '@/features/transformation/RecipeFolio'

export function TransformationPage() {
  const recipes = useRecipes()
  const isAdmin = useStatus().data?.member?.isAdmin
  const [open, setOpen] = useState<{ recipe: Recipe | null } | null>(null)

  return (
    <>
      <PageHeader title="Transformation" motto="Fabriquer des marchandises à partir de celles des coffres.">
        {isAdmin && <Button onClick={() => setOpen({ recipe: null })}>Nouvelle recette</Button>}
      </PageHeader>

      {open && <RecipeFolio key={open.recipe?.id ?? 'new'} recipe={open.recipe} onClose={() => setOpen(null)} />}

      <QueryView query={recipes} empty="Aucune recette n'a encore été ajoutée.">
        {(all) => (
          <ul className="flex flex-col gap-4">
            {all.map((recipe) => (
              <RecipeCard key={recipe.id} recipe={recipe} onEdit={() => setOpen({ recipe })} />
            ))}
          </ul>
        )}
      </QueryView>
    </>
  )
}

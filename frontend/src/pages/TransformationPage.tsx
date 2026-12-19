import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { useStatus } from '@/features/auth/api'
import { useCategories } from '@/features/inventory/api'
import { CategoryMenu, matchesCategory } from '@/features/inventory/CategoryMenu'
import { useRecipes, type Recipe } from '@/features/transformation/api'
import { RecipeCard } from '@/features/transformation/RecipeCard'
import { RecipeFolio } from '@/features/transformation/RecipeFolio'

export function TransformationPage() {
  const recipes = useRecipes()
  const isAdmin = useStatus().data?.member?.isAdmin
  const categories = useCategories()
  const [open, setOpen] = useState<{ recipe: Recipe | null } | null>(null)
  const [params, setParams] = useSearchParams()
  const chosen = params.get('categorie') ?? ''

  return (
    <>
      <PageHeader title="Transformation" motto="Fabriquer des marchandises à partir de celles des coffres.">
        {isAdmin && <Button onClick={() => setOpen({ recipe: null })}>Nouvelle recette</Button>}
      </PageHeader>

      {open && <RecipeFolio key={open.recipe?.id ?? 'new'} recipe={open.recipe} onClose={() => setOpen(null)} />}

      <QueryView query={recipes} empty="Aucune recette n'a encore été ajoutée.">
        {(all) => {
          // Recipes are filed under the category of what they make.
          const shown = all.filter((recipe) => matchesCategory(recipe, chosen))
          return (
            <div className="grid gap-5 @min-[50rem]:grid-cols-[13rem_1fr]">
              <CategoryMenu
                categories={categories.data ?? []}
                items={all}
                chosen={chosen}
                onChoose={(next) => setParams(next ? { categorie: next } : {}, { replace: true })}
                all="✦ Toutes les recettes"
              />
              <ul className="flex min-w-0 flex-col gap-4">
                {shown.length === 0 && <li className="italic">Aucune recette dans cette catégorie.</li>}
                {shown.map((recipe) => (
                  <RecipeCard key={recipe.id} recipe={recipe} onEdit={() => setOpen({ recipe })} />
                ))}
              </ul>
            </div>
          )
        }}
      </QueryView>
    </>
  )
}

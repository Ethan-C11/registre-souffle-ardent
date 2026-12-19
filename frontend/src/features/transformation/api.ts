import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type Ingredient = { itemId: number; item: string; quantity: number; stock: number }

export type Recipe = {
  id: number
  name: string
  productId: number
  product: string
  categoryId: number | null
  productQuantity: number
  /** What one craft costs at the buying prices. */
  cost: number
  /** What the product of one craft sells for. */
  worth: number
  ingredients: Ingredient[]
}

export type RecipeInput = {
  name: string
  productId: number
  productQuantity: number
  ingredients: { itemId: number; quantity: number }[]
}

export function useRecipes() {
  return useQuery({ queryKey: ['recipes'], queryFn: ({ signal }) => http.get<Recipe[]>('/recipes', signal) })
}

export function useSaveRecipe() {
  return useRegisterMutation(({ id, ...input }: RecipeInput & { id?: number }) =>
    id ? http.put(`/recipes/${id}`, input) : http.post('/recipes', input),
  )
}

export function useDeleteRecipe() {
  return useRegisterMutation((id: number) => http.delete(`/recipes/${id}`))
}

export function useCraft() {
  return useRegisterMutation(({ id, ...input }: { id: number; times: number; secret: boolean }) =>
    http.post(`/recipes/${id}/craft`, input),
  )
}

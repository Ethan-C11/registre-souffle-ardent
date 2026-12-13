import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type Item = {
  id: number
  name: string
  categoryId: number | null
  quantity: number
  /** Buy price and contribution value are withheld from those who do not read the register. */
  buyPrice: number
  sellPrice: number
  contributionValue: number
  archived: boolean
  notes: string
}

export type ItemInput = Pick<Item, 'name' | 'categoryId' | 'buyPrice' | 'sellPrice' | 'contributionValue' | 'notes'> & {
  quantity: number
  /** The stock the leaf was opened with, to refuse an outdated figure. */
  seenQuantity: number
  contributorId: number | null
}

export type Category = { id: number; number: number; name: string }
export type CategoryInput = { number: number; name: string }

export type Treasury = { gold: number; goods: number }

export type AdjustmentInput = {
  itemId: number | null
  quantity: number
  gold: number
  reason: string
  contributorId: number | null
}

export type OffBookInput = { itemId: number | null; quantity: number; gold: number }

export function useItems() {
  return useQuery({ queryKey: ['items'], queryFn: ({ signal }) => http.get<Item[]>('/items', signal) })
}

export function useCategories() {
  return useQuery({ queryKey: ['categories'], queryFn: ({ signal }) => http.get<Category[]>('/categories', signal) })
}

export function useTreasury(enabled: boolean) {
  return useQuery({
    queryKey: ['treasury'],
    queryFn: ({ signal }) => http.get<Treasury>('/treasury', signal),
    enabled,
  })
}

export function useSaveItem() {
  return useRegisterMutation(({ id, ...input }: ItemInput & { id?: number }) =>
    id ? http.put(`/items/${id}`, input) : http.post('/items', input),
  )
}

export function useClassifyItems() {
  return useRegisterMutation((input: { itemIds: number[]; categoryId: number | null }) =>
    http.post('/items/classify', input),
  )
}

export function useArchiveItem() {
  return useRegisterMutation((id: number) => http.post(`/items/${id}/archive`))
}

export function useSaveCategory() {
  return useRegisterMutation(({ id, ...input }: CategoryInput & { id?: number }) =>
    id ? http.put(`/categories/${id}`, input) : http.post('/categories', input),
  )
}

export function useDeleteCategory() {
  return useRegisterMutation((id: number) => http.delete(`/categories/${id}`))
}

export function useAdjust() {
  return useRegisterMutation((input: AdjustmentInput) => http.post('/movements/adjustments', input))
}

export function useOffBook() {
  return useRegisterMutation((input: OffBookInput) => http.post('/off-book', input))
}

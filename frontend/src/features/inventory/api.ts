import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type Item = {
  id: number
  name: string
  category: string
  unit: string
  quantity: number
  buyPrice: number
  sellPrice: number
  contributionValue: number
  archived: boolean
}

export type ItemInput = Pick<Item, 'name' | 'category' | 'unit' | 'buyPrice' | 'sellPrice' | 'contributionValue'>

export type Treasury = { gold: number; goods: number }

export type AdjustmentInput = {
  itemId: number | null
  quantity: number
  gold: number
  reason: string
  isSecret: boolean
}

export function useItems() {
  return useQuery({ queryKey: ['items'], queryFn: ({ signal }) => http.get<Item[]>('/items', signal) })
}

export function useTreasury() {
  return useQuery({ queryKey: ['treasury'], queryFn: ({ signal }) => http.get<Treasury>('/treasury', signal) })
}

export function useSaveItem() {
  return useRegisterMutation(({ id, ...input }: ItemInput & { id?: number }) =>
    id ? http.put(`/items/${id}`, input) : http.post('/items', input),
  )
}

export function useArchiveItem() {
  return useRegisterMutation((id: number) => http.post(`/items/${id}/archive`))
}

export function useAdjust() {
  return useRegisterMutation((input: AdjustmentInput) => http.post('/movements/adjustments', input))
}

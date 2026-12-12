import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type TradeType = 'sale' | 'purchase'
export type OrderStatus = 'open' | 'fulfilled' | 'cancelled'

export type LineInput = { itemId: number; quantity: number; unitPrice: number }
export type Line = LineInput & { item: string }

export type Order = {
  id: number
  type: TradeType
  status: OrderStatus
  counterparty: string
  supplierId: number | null
  notes: string
  dueDate: string | null
  isSecret: boolean
  createdBy: string
  createdAt: string
  closedBy: string | null
  closedAt: string | null
  recurringLabel: string | null
  total: number
  lines: Line[]
}

export type OrderInput = {
  type: TradeType
  counterparty: string
  supplierId: number | null
  notes: string
  dueDate: string | null
  isSecret: boolean
  lines: LineInput[]
}

export type RecurringOrder = {
  id: number
  label: string
  type: TradeType
  counterparty: string
  supplierId: number | null
  notes: string
  intervalDays: number
  nextDate: string
  active: boolean
  isSecret: boolean
  total: number
  lines: Line[]
}

export type RecurringOrderInput = Omit<OrderInput, 'dueDate'> & {
  label: string
  intervalDays: number
  nextDate: string
  active: boolean
  /** The due date the leaf was opened with, to refuse an outdated amendment. */
  seenNextDate?: string
}

export const TRADE_LABELS: Record<TradeType, string> = { sale: 'Vente', purchase: 'Achat' }
export const STATUS_LABELS: Record<OrderStatus, string> = {
  open: 'En cours',
  fulfilled: 'Honoré',
  cancelled: 'Annulé',
}

export function useOrders() {
  return useQuery({ queryKey: ['orders'], queryFn: ({ signal }) => http.get<Order[]>('/orders', signal) })
}

export function useRecurringOrders() {
  return useQuery({
    queryKey: ['recurring-orders'],
    queryFn: ({ signal }) => http.get<RecurringOrder[]>('/recurring-orders', signal),
  })
}

export function useCreateOrder() {
  return useRegisterMutation((input: OrderInput) => http.post('/orders', input))
}

export function useFulfillOrder() {
  return useRegisterMutation((id: number) => http.post(`/orders/${id}/fulfill`))
}

export function useCancelOrder() {
  return useRegisterMutation((id: number) => http.post(`/orders/${id}/cancel`))
}

export function useSaveRecurringOrder() {
  return useRegisterMutation(({ id, ...input }: RecurringOrderInput & { id?: number }) =>
    id ? http.put(`/recurring-orders/${id}`, input) : http.post('/recurring-orders', input),
  )
}

export function useDeleteRecurringOrder() {
  return useRegisterMutation((id: number) => http.delete(`/recurring-orders/${id}`))
}

export function useGenerateOrder() {
  return useRegisterMutation((id: number) => http.post(`/recurring-orders/${id}/generate`))
}

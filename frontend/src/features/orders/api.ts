import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type TradeType = 'sale' | 'purchase' | 'serviceRendered' | 'servicePaid'
export type OrderStatus = 'open' | 'fulfilled' | 'cancelled'

export type LineInput = { itemId: number | null; label: string; quantity: number; unitPrice: number }
export type Line = LineInput & { item: string | null }

export type Order = {
  id: number
  type: TradeType
  status: OrderStatus
  counterparty: string
  date: string
  handlerId: number
  handler: string
  notes: string
  dueDate: string | null
  createdBy: string
  closedBy: string | null
  closedAt: string | null
  recurringLabel: string | null
  total: number
  lines: Line[]
  contributor: string | null
}

export type OrderInput = {
  type: TradeType
  counterparty: string
  date: string
  handlerId: number | null
  notes: string
  dueDate: string | null
  lines: LineInput[]
  contributorId: number | null
}

export type RecurringOrder = {
  id: number
  label: string
  type: TradeType
  counterparty: string
  notes: string
  intervalDays: number
  nextDate: string
  active: boolean
  isOffBook: boolean
  total: number
  lines: Line[]
  contributorId: number | null
}

export type RecurringOrderInput = Pick<OrderInput, 'type' | 'counterparty' | 'notes' | 'lines' | 'contributorId'> & {
  label: string
  intervalDays: number
  nextDate: string
  active: boolean
  isOffBook: boolean
  /** The due date the leaf was opened with, to refuse an outdated amendment. */
  seenNextDate?: string
}

export type OrderFilters = { clientId?: string; supplierId?: string; handlerId?: string }

export const TRADE_LABELS: Record<TradeType, string> = {
  sale: 'Vente',
  purchase: 'Achat',
  serviceRendered: 'Prestation rendue',
  servicePaid: 'Prestation payée',
}
export const TRADE_HINTS: Record<TradeType, string> = {
  sale: 'le clan livre et encaisse',
  purchase: 'le clan paie et reçoit',
  serviceRendered: 'le clan sert et encaisse',
  servicePaid: "le clan paie un service",
}
export const STATUS_LABELS: Record<OrderStatus, string> = {
  open: 'En cours',
  fulfilled: 'Validé',
  cancelled: 'Annulé',
}

export function bringsCoin(type: TradeType): boolean {
  return type === 'sale' || type === 'serviceRendered'
}

export function movesGoods(type: TradeType): boolean {
  return type === 'sale' || type === 'purchase'
}

export function parseTradeType(value: string): TradeType {
  return value in TRADE_LABELS ? (value as TradeType) : 'sale'
}

export function useOrders(filters: OrderFilters = {}) {
  return useQuery({
    queryKey: ['orders', filters],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams()
      for (const [key, value] of Object.entries(filters)) {
        if (value) params.set(key, value)
      }
      return http.get<Order[]>(`/orders?${params}`, signal)
    },
  })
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

export function useOffBookOrder() {
  return useRegisterMutation((input: Pick<OrderInput, 'type' | 'lines'>) => http.post('/orders/off-book', input))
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

export function useEraseOrder() {
  return useRegisterMutation(({ id, restore }: { id: number; restore: boolean }) =>
    http.post(`/orders/${id}/erase`, { restore }),
  )
}

import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'

export type MovementKind =
  | 'deposit'
  | 'withdrawal'
  | 'adjustment'
  | 'sale'
  | 'purchase'
  | 'tax'
  | 'serviceRendered'
  | 'servicePaid'
  | 'expense'
  | 'salary'

export type Movement = {
  id: number
  occurredAt: string
  kind: MovementKind
  item: string | null
  quantity: number
  gold: number
  value: number
  member: string | null
  recordedBy: string
  orderId: number | null
  reason: string
  isSecret: boolean
}

export type MovementFilters = { week?: string; memberId?: number; itemId?: number; byOrder?: boolean }

export const KIND_LABELS: Record<MovementKind, string> = {
  deposit: 'Apport',
  withdrawal: 'Retrait',
  adjustment: 'Correction',
  sale: 'Vente',
  purchase: 'Achat',
  tax: 'Taxe',
  serviceRendered: 'Prestation rendue',
  servicePaid: 'Prestation payée',
  expense: 'Note de frais',
  salary: 'Salaire',
}

export function useMovements(filters: MovementFilters) {
  return useQuery({
    queryKey: ['movements', filters],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams()
      for (const [key, value] of Object.entries(filters)) {
        if (value !== undefined) params.set(key, String(value))
      }
      return http.get<Movement[]>(`/movements?${params}`, signal)
    },
  })
}

import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type Book = 'official' | 'hidden'

export type Totals = {
  purchases: number
  sales: number
  expenses: number
  salaries: number
  servicesPaid: number
  servicesRendered: number
  result: number
}

export type Slice = { from: number; to: number | null; rate: number; taxable: number; tax: number }

export type Forecast = {
  profit: number
  slices: Slice[]
  taille: number
  sectorId: number | null
  fee: number
  total: number
}

export type TaxRecord = {
  id: number
  weekStart: string
  profit: number
  taille: number
  fee: number
  sectorName: string
  amount: number
  paidAt: string
}

export type Week = {
  weekStart: string
  weekEnd: string
  totals: Totals
  forecast: Forecast | null
  payment: TaxRecord | null
}

export type Bracket = { from: number; rate: number }
export type Sector = { id: number | null; name: string; fee: number }
export type Scale = { brackets: Bracket[]; sectors: Sector[]; sectorId: number | null }

export function useWeek(start: string, book: Book, sectorId: string) {
  return useQuery({
    queryKey: ['week', start, book, sectorId],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ start, book })
      if (sectorId) params.set('sectorId', sectorId)
      return http.get<Week>(`/week?${params}`, signal)
    },
    // Keeps the page in place while another trade is being weighed.
    placeholderData: (previous, query) => (query?.queryKey[1] === start && query.queryKey[2] === book ? previous : undefined),
  })
}

export function useScale() {
  return useQuery({ queryKey: ['tax-scale'], queryFn: ({ signal }) => http.get<Scale>('/tax-scale', signal) })
}

export function useTaxes() {
  return useQuery({ queryKey: ['taxes'], queryFn: ({ signal }) => http.get<TaxRecord[]>('/taxes', signal) })
}

export function useSaveScale() {
  return useRegisterMutation((scale: Scale) => http.put('/tax-scale', scale))
}

export function usePayTax() {
  return useRegisterMutation((input: { weekStart: string; sectorId: number | null; amount: number }) =>
    http.post('/taxes', input),
  )
}

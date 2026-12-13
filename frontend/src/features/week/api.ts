import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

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
  /** Set when a rent was written for this week, instead of the sector's usual licence. */
  rent: number | null
  citizens: number
  citizenshipPrice: number
  citizenship: number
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
  citizenship: number
}

export type Week = {
  weekStart: string
  weekEnd: string
  totals: Totals
  forecast: Forecast
  payment: TaxRecord | null
}

export type Bracket = { from: number; rate: number }
export type Sector = { id: number | null; name: string; fee: number }
export type Scale = { brackets: Bracket[]; sectors: Sector[]; sectorId: number | null; citizenshipPrice: number }

export function useWeek(start: string, sectorId: string) {
  return useQuery({
    queryKey: ['week', start, sectorId],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ start })
      if (sectorId) params.set('sectorId', sectorId)
      return http.get<Week>(`/week?${params}`, signal)
    },
    // Keeps the page in place while another trade is being weighed.
    placeholderData: (previous, query) => (query?.queryKey[1] === start ? previous : undefined),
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

export function useSaveCharges() {
  return useRegisterMutation((input: { weekStart: string; rent: number | null; citizens: number }) =>
    http.put('/week/charges', input),
  )
}

export function usePayTax() {
  return useRegisterMutation((input: { weekStart: string; sectorId: number | null; amount: number }) =>
    http.post('/taxes', input),
  )
}

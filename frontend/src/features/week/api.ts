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
  onProfit: boolean
  /** The sum the rates apply to. */
  base: number
  slices: Slice[]
  tax: number
  rent: number
  /** Set when a rent was written for this week, instead of the scale's. */
  notedRent: number | null
  citizens: number
  citizenshipPrice: number
  citizenship: number
  total: number
}

export type TaxRecord = {
  id: number
  weekStart: string
  base: number
  tax: number
  rent: number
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

export type TaxFlow = 'sales' | 'servicesRendered' | 'purchases' | 'expenses' | 'salaries' | 'servicesPaid'

export const REVENUE_FLOWS: [TaxFlow, string][] = [
  ['sales', 'Ventes'],
  ['servicesRendered', 'Prestations rendues'],
]
export const SPENDING_FLOWS: [TaxFlow, string][] = [
  ['purchases', 'Achats'],
  ['expenses', 'Notes de frais'],
  ['salaries', 'Salaires'],
  ['servicesPaid', 'Prestations payées'],
]

export type Scale = {
  brackets: Bracket[]
  rent: number
  citizenshipPrice: number
  citizens: number
  /** On profit, what was paid out is taken off; otherwise the tax is on turnover. */
  taxOnProfit: boolean
  taxBase: TaxFlow[]
}

export function useWeek(start: string) {
  return useQuery({
    queryKey: ['week', start],
    queryFn: ({ signal }) => http.get<Week>(`/week?${new URLSearchParams({ start })}`, signal),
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
  return useRegisterMutation((input: { weekStart: string; amount: number }) =>
    http.post('/taxes', input),
  )
}

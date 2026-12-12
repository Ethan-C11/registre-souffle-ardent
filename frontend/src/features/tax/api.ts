import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type TaxRecord = {
  id: number
  weekStart: string
  revenue: number
  rate: number
  amount: number
  note: string
  paidAt: string | null
}

export type TaxPreview = { weekStart: string; revenue: number; rate: number; amount: number }

export function useTaxes() {
  return useQuery({
    queryKey: ['taxes'],
    queryFn: ({ signal }) => http.get<{ rate: number; records: TaxRecord[] }>('/taxes', signal),
  })
}

export function useTaxPreview(week: string) {
  return useQuery({
    queryKey: ['taxes', 'preview', week],
    queryFn: ({ signal }) => http.get<TaxPreview>(`/taxes/preview?week=${week}`, signal),
  })
}

export function useSetTaxRate() {
  return useRegisterMutation((rate: number) => http.put('/taxes/rate', { rate }))
}

export function useRecordTax() {
  return useRegisterMutation((input: { weekStart: string; amount: number | null; note: string }) =>
    http.post('/taxes', input),
  )
}

export function usePayTax() {
  return useRegisterMutation((id: number) => http.post(`/taxes/${id}/pay`))
}

export function useDeleteTax() {
  return useRegisterMutation((id: number) => http.delete(`/taxes/${id}`))
}

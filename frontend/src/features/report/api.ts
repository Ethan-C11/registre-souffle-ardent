import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import type { Movement } from '@/features/chronicle/api'
import type { Order } from '@/features/orders/api'
import type { Forecast, TaxRecord, Totals } from '@/features/week/api'

export type Report = {
  clanName: string
  weekStart: string
  weekEnd: string
  includesSecrets: boolean
  drawnUpBy: string
  openingGold: number
  closingGold: number
  revenue: number
  expenses: number
  movements: Movement[]
  orders: Order[]
  contributions: { member: string; value: number }[]
  official: Totals
  forecast: Forecast
  tax: TaxRecord | null
}

export function useWeekReport(week: string) {
  return useQuery({
    queryKey: ['report', week],
    queryFn: ({ signal }) => http.get<Report>(`/reports/week?week=${week}`, signal),
  })
}

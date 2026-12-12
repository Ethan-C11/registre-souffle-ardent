import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type ExpenseStatus = 'pending' | 'paid' | 'refused'

export type Expense = {
  id: number
  memberId: number
  member: string
  date: string
  amount: number
  reason: string
  status: ExpenseStatus
  isSecret: boolean
  decidedBy: string | null
  decidedAt: string | null
}

export type ExpenseInput = { memberId: number; date: string; amount: number; reason: string; isSecret: boolean }
export type SalaryInput = { memberId: number; amount: number; reason: string; isSecret: boolean }

export const EXPENSE_LABELS: Record<ExpenseStatus, string> = {
  pending: 'En attente',
  paid: 'Remboursée',
  refused: 'Refusée',
}

export function useExpenses() {
  return useQuery({ queryKey: ['expenses'], queryFn: ({ signal }) => http.get<Expense[]>('/expenses', signal) })
}

export function useSubmitExpense() {
  return useRegisterMutation((input: ExpenseInput) => http.post('/expenses', input))
}

export function usePayExpense() {
  return useRegisterMutation((id: number) => http.post(`/expenses/${id}/pay`))
}

export function useRefuseExpense() {
  return useRegisterMutation((id: number) => http.post(`/expenses/${id}/refuse`))
}

export function usePaySalary() {
  return useRegisterMutation((input: SalaryInput) => http.post('/salaries', input))
}

import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'
import type { Tab } from './tabs'

export type Permission =
  | 'register.view'
  | 'expenses.submit'
  | 'expenses.manage'
  | 'salaries.pay'
  | 'inventory.manage'
  | 'inventory.adjust'
  | 'movements.record'
  | 'members.manage'
  | 'ranks.manage'
  | 'orders.manage'
  | 'orders.fulfill'
  | 'suppliers.manage'
  | 'taxes.manage'
  | 'reports.export'

export type Session = {
  id: number
  name: string
  rank: string
  permissions: Permission[]
  /** The chapters shown to this member, in the clan's order. */
  tabs: Tab[]
  isAdmin: boolean
}
export type Status = { needsFounding: boolean; clanName: string; member: Session | null }

export type FoundInput = { clanName: string; name: string; login: string; password: string }
export type LoginInput = { login: string; password: string }
export type RegisterInput = { name: string; login: string; password: string }
export type PasswordInput = { current: string; next: string }

export function useStatus() {
  return useQuery({
    queryKey: ['auth', 'status'],
    queryFn: ({ signal }) => http.get<Status>('/auth/status', signal),
  })
}

export function useCan(permission: Permission): boolean {
  return useStatus().data?.member?.permissions.includes(permission) ?? false
}

export function useFoundClan() {
  return useRegisterMutation((input: FoundInput) => http.post('/auth/found', input))
}

export function useLogin() {
  return useRegisterMutation((input: LoginInput) => http.post('/auth/login', input))
}

export function useRegister() {
  return useRegisterMutation((input: RegisterInput) => http.post('/auth/register', input))
}

export function useLogout() {
  return useRegisterMutation(() => http.post('/auth/logout'))
}

export function useSaveTabOrder() {
  return useRegisterMutation((tabs: Tab[]) => http.put('/tab-order', { tabs }))
}

export function useChangePassword() {
  return useRegisterMutation((input: PasswordInput) => http.post('/auth/password', input))
}

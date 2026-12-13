import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'
import type { Permission } from '@/features/auth/api'
import type { Tab } from '@/features/auth/tabs'

export type Member = {
  id: number
  name: string
  race: string
  notes: string
  rankId: number
  rank: string
  login: string | null
  joinedAt: string
  leftAt: string | null
  contribution: number
  tickets: number
  weekSales: number
  sales: number
  purchases: number
  lastTicket: string | null
  /** Signed up, and not yet given a rank. */
  waiting: boolean
}

export type Participation = { id: number; name: string; rank: string; contribution: number }

export type MemberInput = {
  name: string
  race: string
  notes: string
  rankId: number
  login: string
  password: string
}

export type Rank = {
  id: number
  name: string
  permissions: Permission[]
  tabs: Tab[]
  isFounder: boolean
  /** Proposed when a name is added to the register. */
  isDefault: boolean
  memberCount: number
}
export type RankInput = { name: string; permissions: Permission[]; tabs: Tab[] }

export type ContributionInput = {
  kind: 'deposit' | 'withdrawal'
  memberId: number
  itemId: number | null
  quantity: number
  gold: number
  reason: string
}

export function useMembers() {
  return useQuery({ queryKey: ['members'], queryFn: ({ signal }) => http.get<Member[]>('/members', signal) })
}

export function useParticipations() {
  return useQuery({
    queryKey: ['participations'],
    queryFn: ({ signal }) => http.get<Participation[]>('/participations', signal),
  })
}

export function useRanks() {
  return useQuery({ queryKey: ['ranks'], queryFn: ({ signal }) => http.get<Rank[]>('/ranks', signal) })
}

export function useSaveMember() {
  return useRegisterMutation(({ id, ...input }: MemberInput & { id?: number }) =>
    id ? http.put(`/members/${id}`, input) : http.post('/members', input),
  )
}

export function useDismissMember() {
  return useRegisterMutation((id: number) => http.delete(`/members/${id}`))
}

export function useReinstateMember() {
  return useRegisterMutation((id: number) => http.post(`/members/${id}/reinstate`))
}

export function useSaveRank() {
  return useRegisterMutation(({ id, ...input }: RankInput & { id?: number }) =>
    id ? http.put(`/ranks/${id}`, input) : http.post('/ranks', input),
  )
}

export function useDeleteRank() {
  return useRegisterMutation((id: number) => http.delete(`/ranks/${id}`))
}

export function useContribute() {
  return useRegisterMutation((input: ContributionInput) => http.post('/movements', input))
}

export type Supply = { item: string; quantity: number }

export function useSupplies(memberId: number) {
  return useQuery({
    queryKey: ['supplies', memberId],
    queryFn: ({ signal }) => http.get<Supply[]>(`/participations/${memberId}/supplies`, signal),
  })
}

export type SupplyInput = {
  memberId: number
  itemId: number
  quantity: number
  addToStock: boolean
  countInParticipation: boolean
  reason: string
  secret: boolean
}

export function useChangeSupply() {
  return useRegisterMutation(({ memberId, ...input }: SupplyInput) =>
    http.post(`/participations/${memberId}/supplies`, input),
  )
}

export function useSetParticipation() {
  return useRegisterMutation(({ memberId, ...input }: { memberId: number; amount: number; reason: string; secret: boolean }) =>
    http.post(`/participations/${memberId}`, input),
  )
}

export function useEraseMember() {
  return useRegisterMutation((id: number) => http.post(`/members/${id}/erase`))
}

import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type PartyKind = 'clients' | 'suppliers'

export type SupplierProductInput = { itemId: number; price: number }

/** A client or a supplier; only suppliers list products. */
export type Party = {
  id: number
  name: string
  location: string
  notes: string
  products: (SupplierProductInput & { item: string })[]
  tickets: number
  total: number
  lastDate: string | null
}

export type PartyInput = { name: string; location: string; notes: string; products: SupplierProductInput[] }

export function useParties(kind: PartyKind) {
  return useQuery({ queryKey: [kind], queryFn: ({ signal }) => http.get<Party[]>(`/${kind}`, signal) })
}

export function useSaveParty(kind: PartyKind) {
  return useRegisterMutation(({ id, ...input }: PartyInput & { id?: number }) =>
    id ? http.put(`/${kind}/${id}`, input) : http.post(`/${kind}`, input),
  )
}

export function useDeleteParty(kind: PartyKind) {
  return useRegisterMutation((id: number) => http.delete(`/${kind}/${id}`))
}

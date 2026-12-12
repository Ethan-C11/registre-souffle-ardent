import { useQuery } from '@tanstack/react-query'
import { http } from '@/api/http'
import { useRegisterMutation } from '@/api/use-register-mutation'

export type SupplierProductInput = { itemId: number; price: number }

export type Supplier = {
  id: number
  name: string
  location: string
  notes: string
  products: (SupplierProductInput & { item: string })[]
}

export type SupplierInput = { name: string; location: string; notes: string; products: SupplierProductInput[] }

export function useSuppliers() {
  return useQuery({ queryKey: ['suppliers'], queryFn: ({ signal }) => http.get<Supplier[]>('/suppliers', signal) })
}

export function useSaveSupplier() {
  return useRegisterMutation(({ id, ...input }: SupplierInput & { id?: number }) =>
    id ? http.put(`/suppliers/${id}`, input) : http.post('/suppliers', input),
  )
}

export function useDeleteSupplier() {
  return useRegisterMutation((id: number) => http.delete(`/suppliers/${id}`))
}

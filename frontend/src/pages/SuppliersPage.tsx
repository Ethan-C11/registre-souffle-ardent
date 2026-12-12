import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/api'
import { useDeleteSupplier, useSuppliers, type Supplier } from '@/features/suppliers/api'
import { SupplierFolio } from '@/features/suppliers/SupplierFolio'
import { septims } from '@/lib/format'

export function SuppliersPage() {
  const suppliers = useSuppliers()
  const remove = useDeleteSupplier()
  const canManage = useCan('suppliers.manage')
  const [open, setOpen] = useState<{ supplier: Supplier | null } | null>(null)

  return (
    <>
      <PageHeader title="Les Fournisseurs" motto="Chez qui le clan s'approvisionne.">
        {canManage && <Button onClick={() => setOpen({ supplier: null })}>Nouveau fournisseur</Button>}
      </PageHeader>

      {open && (
        <SupplierFolio key={open.supplier?.id ?? 'new'} supplier={open.supplier} onClose={() => setOpen(null)} />
      )}
      <ActionError errors={[remove.error]} />

      <QueryView query={suppliers} empty="Aucun fournisseur n'est encore connu.">
        {(all) => (
          <ul className="grid gap-5 sm:grid-cols-2">
            {all.map((supplier) => (
              <li key={supplier.id} className="border border-rule p-4">
                <h2 className="text-xl">{supplier.name}</h2>
                {supplier.location && <p className="text-sm text-ink-faded italic">{supplier.location}</p>}
                <ul className="my-2">
                  {supplier.products.map((product) => (
                    <li key={product.itemId} className="flex justify-between border-b border-dotted border-rule">
                      <span>{product.item}</span>
                      <span>{septims(product.price)}</span>
                    </li>
                  ))}
                </ul>
                {supplier.notes && <p className="mb-2 whitespace-pre-line italic">{supplier.notes}</p>}
                {canManage && (
                  <div className="flex gap-3">
                    <Button variant="link" size="sm" onClick={() => setOpen({ supplier })}>
                      Amender
                    </Button>
                    <ConfirmButton label="Rayer" confirm="Rayer ?" onConfirm={() => remove.mutate(supplier.id)} />
                  </div>
                )}
              </li>
            ))}
          </ul>
        )}
      </QueryView>
    </>
  )
}

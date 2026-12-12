import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Checkbox } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan } from '@/features/auth/api'
import { AdjustmentFolio } from '@/features/inventory/AdjustmentFolio'
import { useArchiveItem, useItems, useTreasury, type Item } from '@/features/inventory/api'
import { ItemFolio } from '@/features/inventory/ItemFolio'
import { septims } from '@/lib/format'

type Open = { kind: 'item'; item: Item | null } | { kind: 'adjustment' } | null

export function CoffersPage() {
  const items = useItems()
  const treasury = useTreasury()
  const archive = useArchiveItem()
  const canManage = useCan('inventory.manage')
  const canAdjust = useCan('inventory.adjust')
  const [open, setOpen] = useState<Open>(null)
  const [showArchived, setShowArchived] = useState(false)

  return (
    <>
      <PageHeader title="Les Coffres" motto="Ce que le clan possède, et ce que cela vaut.">
        <div className="flex gap-2">
          {canManage && <Button onClick={() => setOpen({ kind: 'item', item: null })}>Nouvelle marchandise</Button>}
          {canAdjust && (
            <Button variant="quill" onClick={() => setOpen({ kind: 'adjustment' })}>
              Corriger les réserves
            </Button>
          )}
        </div>
      </PageHeader>

      {treasury.data && (
        <p className="mb-4 text-xl">
          Dans les coffres : <strong>{septims(treasury.data.gold)}</strong>. Marchandises en réserve, au prix de vente :{' '}
          <strong>{septims(treasury.data.goods)}</strong>.
        </p>
      )}

      {open?.kind === 'item' && <ItemFolio key={open.item?.id ?? 'new'} item={open.item} onClose={() => setOpen(null)} />}
      {open?.kind === 'adjustment' && <AdjustmentFolio onClose={() => setOpen(null)} />}
      <ActionError errors={[archive.error]} />

      <QueryView query={items} empty="Les réserves sont vierges : aucune marchandise n'est encore inscrite.">
        {(all) => (
          <>
            <Table>
              <thead>
                <tr>
                  <th>Marchandise</th>
                  <th>Famille</th>
                  <th>En réserve</th>
                  <th>Achat</th>
                  <th>Vente</th>
                  <th>Participation</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {all
                  .filter((item) => showArchived || !item.archived)
                  .map((item) => (
                    <tr key={item.id} className={item.archived ? 'line-through opacity-60' : undefined}>
                      <td>{item.name}</td>
                      <td className="italic">{item.category}</td>
                      <td>
                        {item.quantity} {item.unit}
                      </td>
                      <td>{item.buyPrice}</td>
                      <td>{item.sellPrice}</td>
                      <td>{item.contributionValue}</td>
                      <td className="text-right whitespace-nowrap">
                        {canManage && (
                          <span className="flex justify-end gap-3">
                            <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'item', item })}>
                              Amender
                            </Button>
                            <ConfirmButton
                              label={item.archived ? 'Rétablir' : 'Rayer'}
                              confirm={item.archived ? 'Rétablir ?' : 'Rayer pour de bon ?'}
                              onConfirm={() => archive.mutate(item.id)}
                            />
                          </span>
                        )}
                      </td>
                    </tr>
                  ))}
              </tbody>
            </Table>
            {all.some((item) => item.archived) && (
              <div className="mt-3">
                <Checkbox
                  label="Montrer les lignes rayées"
                  checked={showArchived}
                  onChange={(e) => setShowArchived(e.target.checked)}
                />
              </div>
            )}
          </>
        )}
      </QueryView>
    </>
  )
}

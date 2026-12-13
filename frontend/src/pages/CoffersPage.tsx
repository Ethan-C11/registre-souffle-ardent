import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Checkbox, Field, Select } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan, useStatus } from '@/features/auth/api'
import { AdjustmentFolio } from '@/features/inventory/AdjustmentFolio'
import {
  useArchiveItem,
  useCategories,
  useClassifyItems,
  useItems,
  useTreasury,
  type Item,
} from '@/features/inventory/api'
import { CategoryMenu, matchesCategory } from '@/features/inventory/CategoryMenu'
import { CategoryPanel } from '@/features/inventory/CategoryPanel'
import { ItemFolio } from '@/features/inventory/ItemFolio'
import { OffBookFolio } from '@/features/inventory/OffBookFolio'
import { amount, roman, septims } from '@/lib/format'

type Open = { kind: 'item'; item: Item | null } | { kind: 'adjustment' | 'categories' | 'off-book' } | null

export function CoffersPage() {
  const items = useItems()
  const categories = useCategories()
  const canRead = useCan('register.view')
  const treasury = useTreasury(canRead)
  const archive = useArchiveItem()
  const classify = useClassifyItems()
  const canManage = useCan('inventory.manage')
  const canAdjust = useCan('inventory.adjust')
  const isAdmin = useStatus().data?.member?.isAdmin
  const [open, setOpen] = useState<Open>(null)
  const [showArchived, setShowArchived] = useState(false)
  const [picked, setPicked] = useState<number[]>([])
  const [params, setParams] = useSearchParams()
  const chosen = params.get('categorie') ?? ''

  function choose(next: string) {
    setPicked([])
    setParams(next ? { categorie: next } : {}, { replace: true })
  }

  function file(target: string) {
    if (!target) return
    classify.mutate(
      { itemIds: picked, categoryId: target === 'none' ? null : Number(target) },
      { onSuccess: () => setPicked([]) },
    )
  }

  const categoryName = (id: number | null) => categories.data?.find((c) => c.id === id)?.name

  return (
    <>
      <PageHeader title="Les Coffres" motto="Ce que le clan possède, et ce que cela vaut.">
        <div className="flex flex-wrap gap-2">
          {canManage && (
            <>
              <Button onClick={() => setOpen({ kind: 'item', item: null })}>Nouvelle marchandise</Button>
              <Button variant="quill" onClick={() => setOpen({ kind: 'categories' })}>
                Gérer les catégories
              </Button>
            </>
          )}
          {canAdjust && (
            <Button variant="quill" onClick={() => setOpen({ kind: 'adjustment' })}>
              Corriger les réserves
            </Button>
          )}
          {isAdmin && (
            <Button variant="quill" onClick={() => setOpen({ kind: 'off-book' })}>
              Transaction hors registre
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

      {open?.kind === 'item' && (
        <ItemFolio
          key={open.item?.id ?? 'new'}
          item={open.item}
          categoryId={chosen && chosen !== 'none' ? Number(chosen) : null}
          onClose={() => setOpen(null)}
        />
      )}
      {open?.kind === 'adjustment' && <AdjustmentFolio onClose={() => setOpen(null)} />}
      {open?.kind === 'categories' && <CategoryPanel onClose={() => setOpen(null)} />}
      {open?.kind === 'off-book' && <OffBookFolio onClose={() => setOpen(null)} />}
      <ActionError errors={[archive.error, classify.error]} />

      <QueryView query={items}>
        {(all) => {
          const listed = all.filter((item) => showArchived || !item.archived)
          const shown = listed.filter((item) => matchesCategory(item, chosen))
          return (
            <div className="grid gap-5 @min-[50rem]:grid-cols-[13rem_1fr]">
              <CategoryMenu categories={categories.data ?? []} items={listed} chosen={chosen} onChoose={choose} />
              <div className="min-w-0">
                {canManage && picked.length > 0 && (
                  <Field label={`Classer les ${picked.length} marchandises cochées dans…`} className="mb-3 max-w-xs">
                    <Select value="" onChange={(e) => file(e.target.value)}>
                      <option value="">Choisir une catégorie</option>
                      {categories.data?.map((c) => (
                        <option key={c.id} value={c.id}>
                          {roman(c.number)}. {c.name}
                        </option>
                      ))}
                      <option value="none">Sans catégorie</option>
                    </Select>
                  </Field>
                )}
                {shown.length === 0 ? (
                  <p className="text-ink-faded italic">Aucune marchandise dans cette liste.</p>
                ) : (
                  <Table>
                    <thead>
                      <tr>
                        {canManage && <th />}
                        <th>Marchandise</th>
                        <th>En réserve</th>
                        {canRead && <th>Achat</th>}
                        <th>Vente</th>
                        {canRead && <th>Participation</th>}
                        <th />
                      </tr>
                    </thead>
                    <tbody>
                      {shown.map((item) => (
                        <tr key={item.id} className={item.archived ? 'line-through opacity-60' : undefined}>
                          {canManage && (
                            <td>
                              <input
                                type="checkbox"
                                className="size-4 accent-wax"
                                aria-label={`Cocher ${item.name}`}
                                checked={picked.includes(item.id)}
                                onChange={(e) =>
                                  setPicked(
                                    e.target.checked ? [...picked, item.id] : picked.filter((id) => id !== item.id),
                                  )
                                }
                              />
                            </td>
                          )}
                          <td>
                            {item.name}
                            {chosen === '' && categoryName(item.categoryId) && (
                              <p className="text-sm text-ink-faded italic">{categoryName(item.categoryId)}</p>
                            )}
                            {item.notes && <p className="text-sm whitespace-pre-line text-ink-faded">{item.notes}</p>}
                          </td>
                          <td>{item.quantity}</td>
                          {canRead && <td>{amount(item.buyPrice)}</td>}
                          <td>{amount(item.sellPrice)}</td>
                          {canRead && <td>{amount(item.contributionValue)}</td>}
                          <td className="text-right whitespace-nowrap">
                            {canManage && (
                              <span className="flex flex-col items-end">
                                <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'item', item })}>
                                  Modifier
                                </Button>
                                <ConfirmButton
                                  label={item.archived ? 'Restaurer' : 'Supprimer'}
                                  confirm={item.archived ? 'Restaurer ?' : 'Supprimer ?'}
                                  onConfirm={() => archive.mutate(item.id)}
                                />
                              </span>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </Table>
                )}
                {all.some((item) => item.archived) && (
                  <div className="mt-3">
                    <Checkbox
                      label="Afficher les marchandises supprimées"
                      checked={showArchived}
                      onChange={(e) => setShowArchived(e.target.checked)}
                    />
                  </div>
                )}
              </div>
            </div>
          )
        }}
      </QueryView>
    </>
  )
}

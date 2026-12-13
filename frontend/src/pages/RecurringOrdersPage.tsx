import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Table } from '@/components/ui/Table'
import { useCan } from '@/features/auth/api'
import {
  TRADE_LABELS,
  useDeleteRecurringOrder,
  useGenerateOrder,
  useRecurringOrders,
  type RecurringOrder,
} from '@/features/orders/api'
import { OrderFolio } from '@/features/orders/OrderFolio'
import { septims } from '@/lib/format'
import { formatShort, toIsoDate } from '@/lib/tamriel-date'

export function RecurringOrdersPage() {
  const orders = useRecurringOrders()
  const generate = useGenerateOrder()
  const remove = useDeleteRecurringOrder()
  const canManage = useCan('orders.manage')
  const [open, setOpen] = useState<{ recurring?: RecurringOrder } | null>(null)
  const today = toIsoDate(new Date())

  return (
    <>
      <PageHeader title="Commandes récurrentes" motto="Les tickets qui reviennent régulièrement.">
        {canManage && <Button onClick={() => setOpen({})}>Nouvelle commande</Button>}
      </PageHeader>

      {open && (
        <OrderFolio
          key={open.recurring?.id ?? 'new'}
          mode="recurring"
          recurring={open.recurring}
          onClose={() => setOpen(null)}
        />
      )}
      <ActionError errors={[generate.error, remove.error]} />

      <QueryView query={orders} empty="Aucune commande récurrente.">
        {(all) => (
          <Table>
            <thead>
              <tr>
                <th>Commande</th>
                <th>Cadence</th>
                <th>Prochaine échéance</th>
                <th>Valeur</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {all.map((order) => (
                <tr key={order.id} className={order.active ? undefined : 'opacity-60'}>
                  <td>
                    {order.label}
                    {order.isOffBook && <span className="ml-2 text-sm text-wax italic">hors registre</span>}
                    <p className="text-sm text-ink-faded">
                      {TRADE_LABELS[order.type]} · {order.counterparty} ·{' '}
                      {order.lines.map((l) => `${l.quantity} × ${l.item ?? l.label}`).join(', ')}
                    </p>
                  </td>
                  <td className="whitespace-nowrap">Tous les {order.intervalDays} jours</td>
                  <td>
                    {order.active ? formatShort(order.nextDate) : 'Suspendu'}
                    {order.active && order.nextDate <= today && (
                      <p className="text-sm font-bold text-wax">Échéance venue</p>
                    )}
                  </td>
                  <td className="whitespace-nowrap">{septims(order.total)}</td>
                  <td>
                    {canManage && (
                      <span className="flex flex-wrap justify-end gap-3">
                        {order.active && (
                          <ConfirmButton
                            label={order.isOffBook ? 'Exécuter hors registre' : 'Créer le ticket'}
                            confirm={order.isOffBook ? 'Exécuter maintenant ?' : 'Créer maintenant ?'}
                            disabled={generate.isPending}
                            onConfirm={() => generate.mutate(order.id)}
                          />
                        )}
                        <Button variant="link" size="sm" onClick={() => setOpen({ recurring: order })}>
                          Modifier
                        </Button>
                        <ConfirmButton
                          label="Supprimer"
                          confirm="Supprimer la commande ?"
                          onConfirm={() => remove.mutate(order.id)}
                        />
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </QueryView>
    </>
  )
}

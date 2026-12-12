import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { SecretMark } from '@/components/SecretMark'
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
  const engagements = useRecurringOrders()
  const generate = useGenerateOrder()
  const remove = useDeleteRecurringOrder()
  const canManage = useCan('orders.manage')
  const [open, setOpen] = useState<{ engagement?: RecurringOrder } | null>(null)
  const today = toIsoDate(new Date())

  return (
    <>
      <PageHeader title="Les Engagements" motto="Les contrats qui reviennent avec les lunes.">
        {canManage && <Button onClick={() => setOpen({})}>Nouvel engagement</Button>}
      </PageHeader>

      {open && (
        <OrderFolio
          key={open.engagement?.id ?? 'new'}
          mode="recurring"
          engagement={open.engagement}
          onClose={() => setOpen(null)}
        />
      )}
      <ActionError errors={[generate.error, remove.error]} />

      <QueryView query={engagements} empty="Aucun engagement régulier.">
        {(all) => (
          <Table>
            <thead>
              <tr>
                <th>Engagement</th>
                <th>Cadence</th>
                <th>Prochaine échéance</th>
                <th>Valeur</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {all.map((engagement) => (
                <tr key={engagement.id} className={engagement.active ? undefined : 'opacity-60'}>
                  <td>
                    {engagement.label}
                    {engagement.isSecret && <SecretMark />}
                    <p className="text-sm text-ink-faded">
                      {TRADE_LABELS[engagement.type]} · {engagement.counterparty} ·{' '}
                      {engagement.lines.map((l) => `${l.quantity} × ${l.item}`).join(', ')}
                    </p>
                  </td>
                  <td className="whitespace-nowrap">Tous les {engagement.intervalDays} jours</td>
                  <td>
                    {engagement.active ? formatShort(engagement.nextDate) : 'Suspendu'}
                    {engagement.active && engagement.nextDate <= today && (
                      <p className="text-sm font-bold text-wax">Échéance venue</p>
                    )}
                  </td>
                  <td className="whitespace-nowrap">{septims(engagement.total)}</td>
                  <td>
                    {canManage && (
                      <span className="flex flex-wrap justify-end gap-3">
                        {engagement.active && (
                          <ConfirmButton
                            label="Dresser le contrat"
                            confirm="Dresser maintenant ?"
                            disabled={generate.isPending}
                            onConfirm={() => generate.mutate(engagement.id)}
                          />
                        )}
                        <Button variant="link" size="sm" onClick={() => setOpen({ engagement })}>
                          Amender
                        </Button>
                        <ConfirmButton
                          label="Rompre"
                          confirm="Rompre l'engagement ?"
                          onConfirm={() => remove.mutate(engagement.id)}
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

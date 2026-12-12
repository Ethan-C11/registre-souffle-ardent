import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { SecretMark } from '@/components/SecretMark'
import { Button } from '@/components/ui/Button'
import { Field, Select } from '@/components/ui/fields'
import { useCan } from '@/features/auth/api'
import {
  STATUS_LABELS,
  TRADE_LABELS,
  useCancelOrder,
  useFulfillOrder,
  useOrders,
  type OrderStatus,
} from '@/features/orders/api'
import { OrderFolio } from '@/features/orders/OrderFolio'
import { entryNumber, septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'

export function OrdersPage() {
  const orders = useOrders()
  const fulfill = useFulfillOrder()
  const cancel = useCancelOrder()
  const canManage = useCan('orders.manage')
  const canFulfill = useCan('orders.fulfill')
  const [writing, setWriting] = useState(false)
  const [status, setStatus] = useState<OrderStatus | ''>('open')

  return (
    <>
      <PageHeader title="Les Contrats" motto="Commandes passées et reçues, avec la parole donnée.">
        {canManage && <Button onClick={() => setWriting(true)}>Rédiger un contrat</Button>}
      </PageHeader>

      {writing && <OrderFolio mode="order" onClose={() => setWriting(false)} />}
      <ActionError errors={[fulfill.error, cancel.error]} />

      <Field label="Feuilleter les contrats" className="mb-4 w-52">
        <Select value={status} onChange={(e) => setStatus(e.target.value as OrderStatus | '')}>
          <option value="">Tous</option>
          {Object.entries(STATUS_LABELS).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </Select>
      </Field>

      <QueryView query={orders} empty="Aucun contrat n'a encore été scellé.">
        {(all) => {
          const shown = all.filter((order) => !status || order.status === status)
          if (shown.length === 0) return <p className="text-ink-faded italic">Aucun contrat sous cette rubrique.</p>
          return (
            <ul className="flex flex-col gap-4">
              {shown.map((order) => (
                <li key={order.id} className="border border-rule p-4">
                  <div className="flex flex-wrap justify-between gap-2">
                    <h2 className="text-xl">
                      N° {entryNumber(order.id)} · {TRADE_LABELS[order.type]} · {order.counterparty}
                      {order.isSecret && <SecretMark />}
                    </h2>
                    <p className="italic">{STATUS_LABELS[order.status]}</p>
                  </div>
                  <p className="text-sm text-ink-faded">
                    Rédigé par {order.createdBy} le {formatShort(order.createdAt)}
                    {order.dueDate && ` · à livrer pour le ${formatShort(order.dueDate)}`}
                    {order.recurringLabel && ` · engagement « ${order.recurringLabel} »`}
                    {order.closedAt && ` · clos par ${order.closedBy} le ${formatShort(order.closedAt)}`}
                  </p>
                  <ul className="my-2">
                    {order.lines.map((line, index) => (
                      <li key={index}>
                        {line.quantity} × {line.item} à {septims(line.unitPrice)}
                      </li>
                    ))}
                  </ul>
                  {order.notes && <p className="mb-2 whitespace-pre-line italic">« {order.notes} »</p>}
                  <div className="flex flex-wrap items-center justify-between gap-3">
                    <p>
                      Valeur : <strong>{septims(order.total)}</strong>
                    </p>
                    {order.status === 'open' && (
                      <span className="flex gap-4">
                        {canFulfill && (
                          <ConfirmButton
                            label="Honorer"
                            confirm={order.type === 'sale' ? 'Livrer et encaisser ?' : 'Payer et recevoir ?'}
                            disabled={fulfill.isPending}
                            onConfirm={() => fulfill.mutate(order.id)}
                          />
                        )}
                        {canManage && (
                          <ConfirmButton
                            label="Annuler"
                            confirm="Déchirer le contrat ?"
                            onConfirm={() => cancel.mutate(order.id)}
                          />
                        )}
                      </span>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )
        }}
      </QueryView>
    </>
  )
}

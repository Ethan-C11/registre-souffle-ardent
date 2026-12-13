import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Field, Select } from '@/components/ui/fields'
import { useCan, useStatus } from '@/features/auth/api'
import { useMembers } from '@/features/members/api'
import {
  bringsCoin,
  movesGoods,
  STATUS_LABELS,
  TRADE_LABELS,
  useCancelOrder,
  useFulfillOrder,
  useOrders,
  type OrderStatus,
  type TradeType,
} from '@/features/orders/api'
import { EraseTicket } from '@/features/orders/EraseTicket'
import { OrderFolio } from '@/features/orders/OrderFolio'
import { useParties } from '@/features/parties/api'
import { septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'

function confirmation(type: TradeType): string {
  if (movesGoods(type)) return bringsCoin(type) ? 'Livrer et encaisser ?' : 'Payer et recevoir ?'
  return bringsCoin(type) ? 'Encaisser la prestation ?' : 'Payer la prestation ?'
}

export function OrdersPage() {
  const [params] = useSearchParams()
  const filters = {
    clientId: params.get('client') ?? undefined,
    supplierId: params.get('fournisseur') ?? undefined,
    handlerId: params.get('employe') ?? undefined,
  }
  const filtered = Object.values(filters).some(Boolean)

  const orders = useOrders(filters)
  const members = useMembers()
  const clients = useParties('clients')
  const suppliers = useParties('suppliers')
  const fulfill = useFulfillOrder()
  const cancel = useCancelOrder()
  const canManage = useCan('orders.manage')
  const canFulfill = useCan('orders.fulfill')
  const isAdmin = useStatus().data?.member?.isAdmin
  const [writing, setWriting] = useState(false)
  const [status, setStatus] = useState<OrderStatus | ''>(filtered ? '' : 'open')

  const subject =
    members.data?.find((m) => String(m.id) === filters.handlerId)?.name ??
    clients.data?.find((c) => String(c.id) === filters.clientId)?.name ??
    suppliers.data?.find((s) => String(s.id) === filters.supplierId)?.name

  return (
    <>
      <PageHeader title="Les Tickets" motto="Les commandes passées et reçues.">
        {canManage && <Button onClick={() => setWriting(true)}>Créer un ticket</Button>}
      </PageHeader>

      {writing && <OrderFolio mode="order" onClose={() => setWriting(false)} />}
      <ActionError errors={[fulfill.error, cancel.error]} />

      {filtered && (
        <p className="mb-3">
          Historique de <strong>{subject}</strong>.{' '}
          <Link to="/tickets" className="text-wax underline">
            Voir tous les tickets
          </Link>
        </p>
      )}

      <Field label="Afficher les tickets" className="mb-4 w-52">
        <Select value={status} onChange={(e) => setStatus(e.target.value as OrderStatus | '')}>
          <option value="">Tous</option>
          {Object.entries(STATUS_LABELS).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </Select>
      </Field>

      <QueryView query={orders} empty="Aucun ticket n'a encore été créé.">
        {(all) => {
          const shown = all.filter((order) => !status || order.status === status)
          if (shown.length === 0) return <p className="text-ink-faded italic">Aucun ticket dans cette liste.</p>
          return (
            <ul className="flex flex-col gap-4">
              {shown.map((order) => (
                <li key={order.id} className="border border-rule p-4">
                  <div className="flex flex-wrap justify-between gap-2">
                    <h2 className="text-xl">
                      N° {order.id} · {TRADE_LABELS[order.type]} · {order.counterparty}
                    </h2>
                    <p className="italic">{STATUS_LABELS[order.status]}</p>
                  </div>
                  <p className="text-sm text-ink-faded">
                    Daté du {formatShort(order.date)} · employé : {order.handler}
                    {order.createdBy !== order.handler && ` · créé par ${order.createdBy}`}
                    {order.contributor && ` · apporté par ${order.contributor}`}
                    {order.dueDate && ` · à livrer pour le ${formatShort(order.dueDate)}`}
                    {order.recurringLabel && ` · commande récurrente « ${order.recurringLabel} »`}
                    {order.closedAt && ` · terminé par ${order.closedBy} le ${formatShort(order.closedAt)}`}
                  </p>
                  <ul className="my-2">
                    {order.lines.map((line, index) => (
                      <li key={index}>
                        {line.quantity} × {line.item ?? line.label} à {septims(line.unitPrice)}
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
                            label="Valider"
                            confirm={confirmation(order.type)}
                            disabled={fulfill.isPending}
                            onConfirm={() => fulfill.mutate(order.id)}
                          />
                        )}
                        {canManage && (
                          <ConfirmButton
                            label="Annuler"
                            confirm="Annuler le ticket ?"
                            onConfirm={() => cancel.mutate(order.id)}
                          />
                        )}
                      </span>
                    )}
                  </div>
                  {isAdmin && <EraseTicket order={order} />}
                </li>
              ))}
            </ul>
          )
        }}
      </QueryView>
    </>
  )
}

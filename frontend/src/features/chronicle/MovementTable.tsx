import { Table } from '@/components/ui/Table'
import { signed } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'
import { KIND_LABELS, type Movement } from './api'

export function MovementTable({ movements }: { movements: Movement[] }) {
  return (
    <Table>
      <thead>
        <tr>
          <th>Jour</th>
          <th>Acte</th>
          <th>Marchandise</th>
          <th>Septims</th>
          <th>Par</th>
          <th>Remarque</th>
        </tr>
      </thead>
      <tbody>
        {movements.map((movement) => (
          <tr key={movement.id}>
            <td className="whitespace-nowrap">{formatShort(movement.occurredAt)}</td>
            <td>
              {KIND_LABELS[movement.kind]}
              {movement.kind === 'participation' && ` ${signed(movement.value)}`}
              {movement.orderId !== null && <span className="text-ink-faded"> (ticket n° {movement.orderId})</span>}
              {movement.isSecret && <span className="block text-sm text-wax italic">secret</span>}
            </td>
            <td>{movement.quantity === 0 ? movement.item : `${signed(movement.quantity)} ${movement.item}`}</td>
            <td>{movement.gold !== 0 && signed(movement.gold)}</td>
            <td>
              {movement.member ?? movement.recordedBy}
              {movement.member && movement.member !== movement.recordedBy && (
                <span className="block text-sm text-ink-faded italic">noté par {movement.recordedBy}</span>
              )}
            </td>
            <td className="italic">{movement.reason}</td>
          </tr>
        ))}
      </tbody>
    </Table>
  )
}

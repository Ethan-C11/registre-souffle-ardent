import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Checkbox } from '@/components/ui/fields'
import { useEraseOrder, type Order } from './api'

/** For the admins: the ticket leaves the register and its chronicle without a word. */
export function EraseTicket({ order }: { order: Order }) {
  const erase = useEraseOrder()
  const [asking, setAsking] = useState(false)
  const [restore, setRestore] = useState(false)

  if (!asking) {
    return (
      <Button variant="link" size="sm" className="mt-2" onClick={() => setAsking(true)}>
        Supprimer sans trace
      </Button>
    )
  }
  return (
    <div className="mt-3 border-t border-rule pt-3">
      {order.status === 'fulfilled' && (
        <Checkbox
          label="Remettre les stocks et les septims comme avant"
          checked={restore}
          onChange={(e) => setRestore(e.target.checked)}
        />
      )}
      <ActionError errors={[erase.error]} />
      <div className="mt-2 flex gap-3">
        <Button size="sm" disabled={erase.isPending} onClick={() => erase.mutate({ id: order.id, restore })}>
          Supprimer pour toujours
        </Button>
        <Button variant="quill" size="sm" onClick={() => setAsking(false)}>
          Garder le ticket
        </Button>
      </div>
    </div>
  )
}

import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { usePurgeMovements } from './api'

const WORD = 'PURGER'

/** Asks twice: the panel has to be opened, then the word typed. */
export function PurgePanel({ onClose }: { onClose: () => void }) {
  const purge = usePurgeMovements()
  const [typed, setTyped] = useState('')

  return (
    <form
      className="mb-4 border border-wax p-4"
      onSubmit={(event) => {
        event.preventDefault()
        if (typed === WORD && !purge.isPending) purge.mutate(typed, { onSuccess: onClose })
      }}
    >
      <p className="mb-3">
        Toutes les lignes seront effacées pour toujours, secrètes comprises. Les coffres, les stocks et les
        participations restent, mais les semaines et les rapports retombent à zéro, semaine en cours comprise.
      </p>
      <Field label={`Tapez ${WORD} pour confirmer`} className="mb-3 max-w-xs">
        <Input autoFocus value={typed} onChange={(e) => setTyped(e.target.value)} />
      </Field>
      <ActionError errors={[purge.error]} />
      <div className="flex gap-3">
        <Button type="submit" disabled={typed !== WORD || purge.isPending}>
          Purger définitivement
        </Button>
        <Button variant="quill" onClick={onClose}>
          Annuler
        </Button>
      </div>
    </form>
  )
}

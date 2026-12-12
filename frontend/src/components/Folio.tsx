import type { FormEvent, ReactNode } from 'react'
import { Button } from './ui/Button'

type FolioProps = {
  title: string
  submitLabel: string
  pending: boolean
  error: Error | null
  onSubmit: () => void
  onClose: () => void
  children: ReactNode
}

/** The loose leaf on which a new entry is written before joining the register. */
export function Folio({ title, submitLabel, pending, error, onSubmit, onClose, children }: FolioProps) {
  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!pending) onSubmit()
  }

  return (
    <form onSubmit={handleSubmit} className="mb-6 border border-rule bg-page-deep/40 p-4">
      <h2 className="mb-3 text-xl">{title}</h2>
      <div className="grid gap-x-6 gap-y-3 sm:grid-cols-2">{children}</div>
      {error && (
        <p role="alert" className="mt-3 text-wax">
          {error.message}
        </p>
      )}
      <div className="mt-4 flex gap-3">
        <Button type="submit" disabled={pending}>
          {submitLabel}
        </Button>
        <Button variant="quill" onClick={onClose}>
          Refermer
        </Button>
      </div>
    </form>
  )
}

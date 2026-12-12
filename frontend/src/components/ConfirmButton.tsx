import { useState } from 'react'
import { Button } from './ui/Button'

type ConfirmButtonProps = { label: string; confirm: string; onConfirm: () => void; disabled?: boolean }

/** Acts that cannot be taken back ask twice, without leaving the page. */
export function ConfirmButton({ label, confirm, onConfirm, disabled }: ConfirmButtonProps) {
  const [asking, setAsking] = useState(false)

  return (
    <Button
      variant={asking ? 'seal' : 'link'}
      size="sm"
      disabled={disabled}
      onBlur={() => setAsking(false)}
      onClick={() => {
        if (asking) onConfirm()
        setAsking(!asking)
      }}
    >
      {asking ? confirm : label}
    </Button>
  )
}

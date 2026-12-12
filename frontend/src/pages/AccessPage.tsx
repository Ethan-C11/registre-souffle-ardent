import { useState } from 'react'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { useChangePassword } from '@/features/auth/api'

export function AccessPage() {
  const change = useChangePassword()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')

  return (
    <>
      <PageHeader title="Mon mot de passe" motto="Changez-le si des oreilles indiscrètes l'ont entendu." />
      <form
        className="flex max-w-sm flex-col gap-4"
        onSubmit={(event) => {
          event.preventDefault()
          change.mutate(
            { current, next },
            {
              onSuccess: () => {
                setCurrent('')
                setNext('')
              },
            },
          )
        }}
      >
        <Field label="Ancien mot de passe">
          <Input
            type="password"
            required
            autoComplete="current-password"
            value={current}
            onChange={(e) => setCurrent(e.target.value)}
          />
        </Field>
        <Field label="Nouveau mot de passe">
          <Input
            type="password"
            required
            minLength={8}
            autoComplete="new-password"
            value={next}
            onChange={(e) => setNext(e.target.value)}
          />
        </Field>
        {change.error && (
          <p role="alert" className="text-wax">
            {change.error.message}
          </p>
        )}
        {change.isSuccess && <p role="status">Le nouveau mot de passe est scellé.</p>}
        <Button type="submit" disabled={change.isPending}>
          Sceller
        </Button>
      </form>
    </>
  )
}

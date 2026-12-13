import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Field, Input, MoneyInput } from '@/components/ui/fields'
import { amount } from '@/lib/format'
import { useSaveCharges, type Forecast } from './api'

/** What changes from one week to the next. */
export function ChargesForm({ weekStart, forecast }: { weekStart: string; forecast: Forecast }) {
  const save = useSaveCharges()
  const [rent, setRent] = useState(forecast.notedRent === null ? '' : String(forecast.notedRent))
  const [citizens, setCitizens] = useState(String(forecast.citizens))

  return (
    <form
      className="mb-3 flex flex-wrap items-end gap-3 border-y border-rule py-3"
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate({ weekStart, rent: rent === '' ? null : Number(rent), citizens: Number(citizens) })
      }}
    >
      <Field label="Loyer de la semaine (vide : celui du barème)" className="min-w-48 flex-1">
        <MoneyInput value={rent} onChange={(e) => setRent(e.target.value)} />
      </Field>
      <Field label={`Citoyennetés à ${amount(forecast.citizenshipPrice)}`} className="w-36">
        <Input type="number" min={0} step={1} required value={citizens} onChange={(e) => setCitizens(e.target.value)} />
      </Field>
      <Button type="submit" variant="quill" size="sm" disabled={save.isPending}>
        Enregistrer la semaine
      </Button>
      <ActionError errors={[save.error]} />
    </form>
  )
}

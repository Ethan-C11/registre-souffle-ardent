import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input } from '@/components/ui/fields'
import { WeekPicker } from '@/components/WeekPicker'
import { septims } from '@/lib/format'
import { toIsoDate, weekStart } from '@/lib/tamriel-date'
import { useRecordTax, useTaxPreview } from './api'

export function TaxFolio({ onClose }: { onClose: () => void }) {
  const record = useRecordTax()
  const [week, setWeek] = useState(() => toIsoDate(weekStart(new Date())))
  const [amount, setAmount] = useState('')
  const [note, setNote] = useState('')
  const preview = useTaxPreview(week)

  return (
    <Folio
      title="Inscrire la dîme d'une semaine"
      submitLabel="Inscrire"
      pending={record.isPending}
      error={record.error}
      onClose={onClose}
      onSubmit={() =>
        record.mutate({ weekStart: week, amount: amount === '' ? null : Number(amount), note }, { onSuccess: onClose })
      }
    >
      <div className="sm:col-span-2">
        <WeekPicker value={week} onChange={setWeek} />
        {preview.data && (
          <p className="mt-2">
            Recette des ventes : <strong>{septims(preview.data.revenue)}</strong>. À {preview.data.rate} pour cent, la
            dîme est de <strong>{septims(preview.data.amount)}</strong>.
          </p>
        )}
      </div>
      <Field label="Montant convenu (vide : le calcul ci-dessus)">
        <Input type="number" min={0} value={amount} onChange={(e) => setAmount(e.target.value)} />
      </Field>
      <Field label="Annotation">
        <Input value={note} onChange={(e) => setNote(e.target.value)} />
      </Field>
    </Folio>
  )
}

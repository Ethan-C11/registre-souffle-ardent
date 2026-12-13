import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, MoneyInput, Select } from '@/components/ui/fields'
import { RpDateField } from '@/components/ui/RpDateField'
import { useStatus } from '@/features/auth/api'
import { useMembers } from '@/features/members/api'
import { toIsoDate } from '@/lib/tamriel-date'
import { useSubmitExpense } from './api'

export function ExpenseFolio({ onClose }: { onClose: () => void }) {
  const submit = useSubmitExpense()
  const members = useMembers()
  const myId = useStatus().data?.member?.id
  const [memberId, setMemberId] = useState(String(myId ?? ''))
  const [date, setDate] = useState(() => toIsoDate(new Date()))
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')

  return (
    <Folio
      title="Nouvelle note de frais"
      submitLabel="Ajouter"
      pending={submit.isPending}
      error={submit.error}
      onClose={onClose}
      onSubmit={() =>
        submit.mutate(
          { memberId: Number(memberId), date, amount: Number(amount), reason },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Qui a avancé les septims">
        <Select required value={memberId} onChange={(e) => setMemberId(e.target.value)}>
          {members.data
            ?.filter((member) => !member.leftAt && !member.waiting)
            .map((member) => (
              <option key={member.id} value={member.id}>
                {member.name}
              </option>
            ))}
        </Select>
      </Field>
      <RpDateField label="Date de la dépense" value={date} onChange={setDate} />
      <Field label="Montant (septims)">
        <MoneyInput required value={amount} onChange={(e) => setAmount(e.target.value)} />
      </Field>
      <Field label="Motif">
        <Input required maxLength={120} value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
    </Folio>
  )
}

import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, MoneyInput } from '@/components/ui/fields'
import type { Member } from '@/features/members/api'
import { usePaySalary } from './api'

export function SalaryFolio({ member, onClose }: { member: Member; onClose: () => void }) {
  const pay = usePaySalary()
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')

  return (
    <Folio
      title={`Salaire : ${member.name}`}
      submitLabel="Verser"
      pending={pay.isPending}
      error={pay.error}
      onClose={onClose}
      onSubmit={() =>
        pay.mutate(
          { memberId: member.id, amount: Number(amount), reason },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Montant (septims)">
        <MoneyInput required value={amount} onChange={(e) => setAmount(e.target.value)} />
      </Field>
      <Field label="Annotation">
        <Input value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
    </Folio>
  )
}

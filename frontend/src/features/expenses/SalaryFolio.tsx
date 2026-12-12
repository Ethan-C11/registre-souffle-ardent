import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, MoneyInput } from '@/components/ui/fields'
import { useSecretMode } from '@/features/auth/secret-mode'
import type { Member } from '@/features/members/api'
import { usePaySalary } from './api'

export function SalaryFolio({ member, onClose }: { member: Member; onClose: () => void }) {
  const pay = usePaySalary()
  const secret = useSecretMode()
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')
  const [isSecret, setSecret] = useState(secret.active)

  return (
    <Folio
      title={`Salaire : ${member.name}`}
      submitLabel="Verser"
      pending={pay.isPending}
      error={pay.error}
      onClose={onClose}
      onSubmit={() =>
        pay.mutate(
          { memberId: member.id, amount: Number(amount), reason, isSecret: isSecret && secret.active },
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
      {secret.active && (
        <Checkbox label="À l'encre invisible" checked={isSecret} onChange={(e) => setSecret(e.target.checked)} />
      )}
    </Folio>
  )
}

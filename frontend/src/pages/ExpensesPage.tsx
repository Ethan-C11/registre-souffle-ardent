import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { SecretMark } from '@/components/SecretMark'
import { Button } from '@/components/ui/Button'
import { Table } from '@/components/ui/Table'
import { useCan } from '@/features/auth/api'
import { EXPENSE_LABELS, useExpenses, usePayExpense, useRefuseExpense } from '@/features/expenses/api'
import { ExpenseFolio } from '@/features/expenses/ExpenseFolio'
import { septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'

export function ExpensesPage() {
  const expenses = useExpenses()
  const pay = usePayExpense()
  const refuse = useRefuseExpense()
  const canSubmit = useCan('expenses.submit')
  const canManage = useCan('expenses.manage')
  const [writing, setWriting] = useState(false)

  return (
    <>
      <PageHeader title="Les Notes de frais" motto="Ce que l'un a avancé pour le bien de tous.">
        {canSubmit && <Button onClick={() => setWriting(true)}>Déposer une note</Button>}
      </PageHeader>

      {writing && <ExpenseFolio onClose={() => setWriting(false)} />}
      <ActionError errors={[pay.error, refuse.error]} />

      <QueryView query={expenses} empty="Aucune note de frais n'a été déposée.">
        {(all) => (
          <Table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Membre</th>
                <th>Motif</th>
                <th>Montant</th>
                <th>État</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {all.map((expense) => (
                <tr key={expense.id}>
                  <td className="whitespace-nowrap">{formatShort(expense.date)}</td>
                  <td>{expense.member}</td>
                  <td>
                    {expense.reason}
                    {expense.isSecret && <SecretMark />}
                  </td>
                  <td className="whitespace-nowrap">{septims(expense.amount)}</td>
                  <td>
                    {EXPENSE_LABELS[expense.status]}
                    {expense.decidedBy && <p className="text-sm text-ink-faded italic">par {expense.decidedBy}</p>}
                  </td>
                  <td>
                    {canManage && expense.status === 'pending' && (
                      <span className="flex justify-end gap-3">
                        <ConfirmButton
                          label="Rembourser"
                          confirm="Sortir les septims ?"
                          disabled={pay.isPending}
                          onConfirm={() => pay.mutate(expense.id)}
                        />
                        <ConfirmButton label="Refuser" confirm="Refuser ?" onConfirm={() => refuse.mutate(expense.id)} />
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </QueryView>
    </>
  )
}

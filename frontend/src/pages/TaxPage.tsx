import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan } from '@/features/auth/api'
import { useDeleteTax, usePayTax, useSetTaxRate, useTaxes } from '@/features/tax/api'
import { TaxFolio } from '@/features/tax/TaxFolio'
import { septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'

export function TaxPage() {
  const taxes = useTaxes()
  const setRate = useSetTaxRate()
  const pay = usePayTax()
  const remove = useDeleteTax()
  const canManage = useCan('taxes.manage')
  const [writing, setWriting] = useState(false)
  const [rate, setTypedRate] = useState<string | null>(null)

  return (
    <>
      <PageHeader title="La Dîme du Jarl" motto="Ce que l'on doit à la châtellerie, semaine après semaine.">
        {canManage && <Button onClick={() => setWriting(true)}>Inscrire une dîme</Button>}
      </PageHeader>

      {writing && <TaxFolio onClose={() => setWriting(false)} />}
      <ActionError errors={[setRate.error, pay.error, remove.error]} />

      <QueryView query={taxes}>
        {({ rate: current, records }) => (
          <>
            <form
              className="mb-5 flex items-end gap-3"
              onSubmit={(event) => {
                event.preventDefault()
                if (rate !== null) setRate.mutate(Number(rate), { onSuccess: () => setTypedRate(null) })
              }}
            >
              <Field label="Taux de la dîme sur les ventes (pour cent)">
                <Input
                  type="number"
                  min={0}
                  max={100}
                  step="0.5"
                  disabled={!canManage}
                  value={rate ?? current}
                  onChange={(e) => setTypedRate(e.target.value)}
                />
              </Field>
              {rate !== null && (
                <Button type="submit" variant="quill" size="sm">
                  Arrêter ce taux
                </Button>
              )}
            </form>

            {records.length === 0 ? (
              <p className="text-ink-faded italic">Aucune dîme n'a été inscrite.</p>
            ) : (
              <Table>
                <thead>
                  <tr>
                    <th>Semaine du</th>
                    <th>Recette</th>
                    <th>Taux</th>
                    <th>Dîme</th>
                    <th>État</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {records.map((record) => (
                    <tr key={record.id}>
                      <td>
                        {formatShort(record.weekStart)}
                        {record.note && <p className="text-sm text-ink-faded italic">{record.note}</p>}
                      </td>
                      <td>{septims(record.revenue)}</td>
                      <td>{record.rate} %</td>
                      <td>{septims(record.amount)}</td>
                      <td>{record.paidAt ? `Acquittée le ${formatShort(record.paidAt)}` : 'Due'}</td>
                      <td>
                        {canManage && !record.paidAt && (
                          <span className="flex justify-end gap-3">
                            <ConfirmButton
                              label="Acquitter"
                              confirm="Payer depuis les coffres ?"
                              disabled={pay.isPending}
                              onConfirm={() => pay.mutate(record.id)}
                            />
                            <ConfirmButton label="Raturer" confirm="Raturer ?" onConfirm={() => remove.mutate(record.id)} />
                          </span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </Table>
            )}
          </>
        )}
      </QueryView>
    </>
  )
}

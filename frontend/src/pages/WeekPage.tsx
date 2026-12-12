import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Table } from '@/components/ui/Table'
import { WeekPicker } from '@/components/WeekPicker'
import { useSecretMode } from '@/features/auth/secret-mode'
import { useTaxes, useWeek, type Book } from '@/features/week/api'
import { TaxForecast } from '@/features/week/TaxForecast'
import { TotalsList } from '@/features/week/TotalsList'
import { amount } from '@/lib/format'
import { formatLong, formatShort, parseDate, toIsoDate, weekStart } from '@/lib/tamriel-date'

export function WeekPage() {
  const secret = useSecretMode()
  const [params, setParams] = useSearchParams()
  const [book, setBook] = useState<Book>('official')
  const [sectorId, setSectorId] = useState('')
  const chosen = params.get('semaine')
  const current = toIsoDate(weekStart(new Date()))
  const start = chosen ? toIsoDate(weekStart(parseDate(chosen))) : current
  const week = useWeek(start, secret.active ? book : 'official', sectorId)
  const taxes = useTaxes()

  return (
    <>
      <PageHeader
        title="La Semaine"
        motto="Du Morndas au Sundas : la semaine se clôt dans la nuit du Sundas au Morndas. Le Sundas compte, et c'est ce jour-là que l'on paie ses taxes."
      />

      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <WeekPicker value={start} onChange={(next) => setParams({ semaine: next }, { replace: true })} />
        {secret.active && (
          <div className="flex gap-1">
            {(['official', 'hidden'] as const).map((value) => (
              <Button
                key={value}
                size="sm"
                variant={book === value ? 'seal' : 'quill'}
                aria-pressed={book === value}
                onClick={() => setBook(value)}
              >
                {value === 'official' ? 'Officiel' : 'Frauduleux'}
              </Button>
            ))}
          </div>
        )}
      </div>

      <QueryView query={week}>
        {(data) => (
          <>
            <h2 className="mb-4 text-xl">
              {start === current ? 'Semaine en cours' : 'Semaine'} : du {formatLong(data.weekStart)} au{' '}
              {formatLong(data.weekEnd)}
            </h2>
            <div className="grid gap-6 lg:grid-cols-2">
              <TotalsList totals={data.totals} />
              {data.forecast ? (
                <TaxForecast week={data} forecast={data.forecast} onChooseSector={setSectorId} />
              ) : (
                <p className="self-start italic">Ce qui passe sous le manteau ne se déclare pas.</p>
              )}
            </div>
          </>
        )}
      </QueryView>

      {taxes.data && taxes.data.length > 0 && (
        <section className="mt-8">
          <h2 className="mb-2 border-b border-rule text-xl">Taxes acquittées</h2>
          <Table>
            <thead>
              <tr>
                <th>Semaine du</th>
                <th>Secteur</th>
                <th>Bénéfice</th>
                <th>Taille</th>
                <th>Agrément</th>
                <th>Payé</th>
              </tr>
            </thead>
            <tbody>
              {taxes.data.map((tax) => (
                <tr key={tax.id}>
                  <td className="whitespace-nowrap">{formatShort(tax.weekStart)}</td>
                  <td>{tax.sectorName || '—'}</td>
                  <td>{amount(tax.profit)}</td>
                  <td>{amount(tax.taille)}</td>
                  <td>{amount(tax.fee)}</td>
                  <td>
                    <strong>{amount(tax.amount)}</strong>
                  </td>
                </tr>
              ))}
            </tbody>
          </Table>
        </section>
      )}
    </>
  )
}

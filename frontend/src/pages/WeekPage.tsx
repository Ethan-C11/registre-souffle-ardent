import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Table } from '@/components/ui/Table'
import { WeekPicker } from '@/components/WeekPicker'
import { useTaxes, useWeek } from '@/features/week/api'
import { TaxForecast } from '@/features/week/TaxForecast'
import { TotalsList } from '@/features/week/TotalsList'
import { amount } from '@/lib/format'
import { formatLong, formatShort, parseDate, toIsoDate, weekStart } from '@/lib/tamriel-date'

export function WeekPage() {
  const [params, setParams] = useSearchParams()
  const [sectorId, setSectorId] = useState('')
  const chosen = params.get('semaine')
  const current = toIsoDate(weekStart(new Date()))
  const start = chosen ? toIsoDate(weekStart(parseDate(chosen))) : current
  const week = useWeek(start, sectorId)
  const taxes = useTaxes()

  return (
    <>
      <PageHeader
        title="La Semaine"
        motto="Du Morndas au Sundas : la semaine se clôt dans la nuit du Sundas au Morndas. Le Sundas compte, et c'est ce jour-là que l'on paie ses taxes."
      />

      <div className="mb-4">
        <WeekPicker value={start} onChange={(next) => setParams({ semaine: next }, { replace: true })} />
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
              <TaxForecast week={data} forecast={data.forecast} onChooseSector={setSectorId} />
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
                <th>Loyer</th>
                <th>Citoyenneté</th>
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
                  <td>{amount(tax.citizenship)}</td>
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

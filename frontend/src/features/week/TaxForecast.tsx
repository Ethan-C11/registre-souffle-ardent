import { useState } from 'react'
import { Link } from 'react-router'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Field, MoneyInput } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan } from '@/features/auth/api'
import { amount, septims } from '@/lib/format'
import { formatLong } from '@/lib/tamriel-date'
import { usePayTax, type Forecast, type Week } from './api'
import { ChargesForm } from './ChargesForm'

type TaxForecastProps = { week: Week; forecast: Forecast }

export function TaxForecast({ week, forecast }: TaxForecastProps) {
  const canPay = useCan('taxes.manage')

  return (
    <section className="border border-rule p-4">
      <h2 className="mb-3 text-xl">Prévision de taxe</h2>

      <p className="mb-2">
        {forecast.onProfit ? 'Bénéfice imposable' : "Chiffre d'affaires imposable"} de la semaine :{' '}
        <strong>{amount(forecast.base)}</strong>
        {forecast.onProfit && week.totals.result < 0 && ` (perte de ${amount(-week.totals.result)})`}
      </p>

      {forecast.slices.length === 0 ? (
        <p className="mb-3 italic">Aucune tranche n'est encore définie : la taxe est nulle.</p>
      ) : (
        <Table className="mb-3">
          <thead>
            <tr>
              <th>Tranche</th>
              <th>Taux</th>
              <th>Part imposable</th>
              <th>Taxe</th>
            </tr>
          </thead>
          <tbody>
            {forecast.slices.map((slice, index) => (
              <tr key={slice.from}>
                <td>
                  {index + 1}. {amount(slice.from)} {slice.to === null ? 'et +' : `à ${amount(slice.to)}`}
                </td>
                <td>{amount(slice.rate)} %</td>
                <td>{amount(slice.taxable)}</td>
                <td>{amount(slice.tax)}</td>
              </tr>
            ))}
          </tbody>
        </Table>
      )}

      {canPay && (
        <p className="mb-3">
          <Link to="/bareme" className="text-sm text-wax underline">
            Régler le barème
          </Link>
        </p>
      )}

      {canPay && !week.payment && (
        <ChargesForm
          key={`${week.weekStart}-${forecast.notedRent}-${forecast.citizens}`}
          weekStart={week.weekStart}
          forecast={forecast}
        />
      )}

      <dl className="grid grid-cols-[1fr_auto] gap-x-6">
        <dt>Taxe</dt>
        <dd className="text-right">{amount(forecast.tax)}</dd>
        <dt>Loyer</dt>
        <dd className="text-right">{amount(forecast.rent)}</dd>
        <dt>
          Citoyenneté ({forecast.citizens} × {amount(forecast.citizenshipPrice)})
        </dt>
        <dd className="text-right">{amount(forecast.citizenship)}</dd>
        <dt className="border-t border-rule font-bold">Prévision de taxe</dt>
        <dd className="border-t border-rule text-right font-bold">{amount(forecast.total)}</dd>
      </dl>

      <p className="my-3 text-sm italic">
        À régler le {formatLong(week.weekEnd)}. Les réductions fiscales ne sont pas déduites.
      </p>

      {week.payment ? (
        <p className="border-t border-rule pt-2">
          Taxe payée le {formatLong(week.payment.paidAt)} : <strong>{septims(week.payment.amount)}</strong>.
        </p>
      ) : (
        canPay && <PaymentForm key={`${week.weekStart}-${forecast.total}`} week={week} forecast={forecast} />
      )}
    </section>
  )
}

function PaymentForm({ week, forecast }: { week: Week; forecast: Forecast }) {
  const pay = usePayTax()
  const [paid, setPaid] = useState(String(forecast.total))

  return (
    <form
      className="border-t border-rule pt-3"
      onSubmit={(event) => {
        event.preventDefault()
        pay.mutate({ weekStart: week.weekStart, amount: Number(paid) })
      }}
    >
      <Field label="Montant payé">
        <MoneyInput required value={paid} onChange={(e) => setPaid(e.target.value)} />
      </Field>
      <p className="mt-1 mb-3 text-sm text-ink-faded italic">
        Prévision : taxe + loyer + citoyenneté. Corrigez si la somme réclamée diffère.
      </p>
      <ActionError errors={[pay.error]} />
      <Button type="submit" disabled={pay.isPending}>
        Enregistrer le paiement de la taxe
      </Button>
    </form>
  )
}

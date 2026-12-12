import { amount } from '@/lib/format'
import type { Totals } from './api'

const LINES: { key: keyof Omit<Totals, 'result'>; label: string; sign: 1 | -1 }[] = [
  { key: 'purchases', label: 'Achats de la semaine', sign: -1 },
  { key: 'sales', label: 'Ventes de la semaine', sign: 1 },
  { key: 'expenses', label: 'Notes de frais', sign: -1 },
  { key: 'salaries', label: 'Salaires', sign: -1 },
  { key: 'servicesPaid', label: 'Prestations payées', sign: -1 },
  { key: 'servicesRendered', label: 'Prestations rendues', sign: 1 },
]

function written(value: number, sign: 1 | -1): string {
  if (value === 0) return '—'
  return `${sign > 0 ? '+' : '−'}${amount(value)}`
}

export function TotalsList({ totals }: { totals: Totals }) {
  return (
    <dl className="grid grid-cols-[1fr_auto] gap-x-6 self-start">
      {LINES.map((line) => (
        <div key={line.key} className="col-span-2 flex justify-between gap-4 border-b border-dotted border-rule py-1">
          <dt>
            {line.label} ({line.sign > 0 ? '+' : '−'})
          </dt>
          <dd className="whitespace-nowrap">{written(totals[line.key], line.sign)}</dd>
        </div>
      ))}
      <div className="col-span-2 flex justify-between gap-4 border-t-2 border-rule py-1 text-xl font-bold">
        <dt>Résultat de la semaine</dt>
        <dd className="whitespace-nowrap">
          {totals.result < 0 ? '−' : ''}
          {amount(Math.abs(totals.result))}
        </dd>
      </div>
    </dl>
  )
}

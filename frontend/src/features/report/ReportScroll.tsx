import type { ReactNode } from 'react'
import { MovementTable } from '@/features/chronicle/MovementTable'
import { STATUS_LABELS, TRADE_LABELS } from '@/features/orders/api'
import { septims, signed } from '@/lib/format'
import { formatLong, toIsoDate } from '@/lib/tamriel-date'
import type { Report } from './api'

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="mt-7">
      <h2 className="mb-2 border-b border-rule text-xl">{title}</h2>
      {children}
    </section>
  )
}

export function ReportScroll({ report }: { report: Report }) {
  const tax = report.tax
  const initials = report.clanName
    .split(/\s+/)
    .filter((word) => word.length > 2)
    .map((word) => word[0])
    .join('')
    .slice(0, 3)

  return (
    <article className="border-4 border-double border-rule p-6 sm:p-10">
      <header className="text-center">
        <p className="text-sm tracking-[0.3em] uppercase">
          Feuillets du registre
        </p>
        <h1 className="text-3xl">{report.clanName}</h1>
        <p className="italic">
          Comptes tenus du {formatLong(report.weekStart)} au {formatLong(report.weekEnd)}
        </p>
      </header>

      <Section title="État des coffres">
        <dl className="grid grid-cols-[1fr_auto] gap-x-6">
          <dt>Au matin de la semaine</dt>
          <dd className="text-right">{septims(report.openingGold)}</dd>
          <dt>Septims entrés</dt>
          <dd className="text-right">{signed(report.revenue)}</dd>
          <dt>Septims sortis</dt>
          <dd className="text-right">{signed(-report.expenses)}</dd>
          <dt className="border-t border-rule font-bold">Au terme de la semaine</dt>
          <dd className="border-t border-rule text-right font-bold">{septims(report.closingGold)}</dd>
        </dl>
      </Section>

      <Section title="Mouvements consignés">
        {report.movements.length === 0 ? (
          <p className="italic">Nul mouvement cette semaine.</p>
        ) : (
          <MovementTable movements={report.movements} />
        )}
      </Section>

      <Section title="Tickets">
        {report.orders.length === 0 && <p className="italic">Nul ticket cette semaine.</p>}
        <ul>
          {report.orders.map((order) => (
            <li key={order.id} className="border-b border-dotted border-rule py-1">
              N° {order.id}, {TRADE_LABELS[order.type].toLowerCase()} avec <strong>{order.counterparty}</strong> :{' '}
              {order.lines.map((l) => `${l.quantity} × ${l.item ?? l.label}`).join(', ')}, pour {septims(order.total)}.{' '}
              <em>
                {STATUS_LABELS[order.status]}. Employé : {order.handler}.
              </em>
            </li>
          ))}
        </ul>
      </Section>

      {report.contributions.length > 0 && (
        <Section title="Apports des membres">
          <ul>
            {report.contributions.map((contribution) => (
              <li key={contribution.member} className="flex justify-between border-b border-dotted border-rule">
                <span>{contribution.member}</span>
                <span>{signed(contribution.value)}</span>
              </li>
            ))}
          </ul>
        </Section>
      )}

      <Section title="Fiscalité">
        <p>
          Résultat déclaré de la semaine : {signed(report.official.result)}. Bénéfice imposable :{' '}
          {septims(report.forecast.profit)}.
        </p>
        {tax ? (
          <p>
            Taille de {septims(tax.taille)}, loyer de {septims(tax.fee)}
            {tax.sectorName && ` (${tax.sectorName})`} et citoyenneté de {septims(tax.citizenship)}. Acquitté le {formatLong(tax.paidAt)} :{' '}
            <strong>{septims(tax.amount)}</strong>.
          </p>
        ) : (
          <p>
            Prévision : Taille de {septims(report.forecast.taille)}, loyer de {septims(report.forecast.fee)} et citoyenneté
            de {septims(report.forecast.citizenship)}, soit{' '}
            <strong>{septims(report.forecast.total)}</strong>. <em>Elle reste due à la châtellerie.</em>
          </p>
        )}
      </Section>

      <footer className="mt-10 flex items-end justify-between gap-4">
        <p className="italic">
          Recopié le {formatLong(toIsoDate(new Date()))}
          <br />
          de la main de {report.drawnUpBy}
        </p>
        <div
          aria-hidden
          className="flex size-24 -rotate-6 items-center justify-center rounded-full bg-wax font-title text-3xl text-wax-ink shadow-lg ring-4 ring-wax/40 ring-offset-2 ring-offset-page"
        >
          {initials}
        </div>
      </footer>
    </article>
  )
}

import { useState } from 'react'
import { Link } from 'react-router'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Checkbox } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan, useStatus } from '@/features/auth/api'
import { SalaryFolio } from '@/features/expenses/SalaryFolio'
import { useDismissMember, useMembers, useReinstateMember, type Member } from '@/features/members/api'
import { ContributionFolio } from '@/features/members/ContributionFolio'
import { MemberFolio } from '@/features/members/MemberFolio'
import { cn } from '@/lib/cn'
import { amount } from '@/lib/format'
import { formatLong, formatShort } from '@/lib/tamriel-date'

type Open = { kind: 'member'; member: Member | null } | { kind: 'contribution' | 'salary'; member: Member } | null

export function MembersPage() {
  const members = useMembers()
  const dismiss = useDismissMember()
  const reinstate = useReinstateMember()
  const myId = useStatus().data?.member?.id
  const canManage = useCan('members.manage')
  const canRecord = useCan('movements.record')
  const canPay = useCan('salaries.pay')
  const [open, setOpen] = useState<Open>(null)
  const [showDeparted, setShowDeparted] = useState(false)

  return (
    <>
      <PageHeader title="La Compagnie" motto="Ceux qui portent nos couleurs, et ce qu'ils ont traité.">
        {canManage && <Button onClick={() => setOpen({ kind: 'member', member: null })}>Accueillir un membre</Button>}
      </PageHeader>

      {open?.kind === 'member' && (
        <MemberFolio key={open.member?.id ?? 'new'} member={open.member} onClose={() => setOpen(null)} />
      )}
      {open?.kind === 'contribution' && (
        <ContributionFolio key={open.member.id} member={open.member} onClose={() => setOpen(null)} />
      )}
      {open?.kind === 'salary' && (
        <SalaryFolio key={open.member.id} member={open.member} onClose={() => setOpen(null)} />
      )}
      <ActionError errors={[dismiss.error, reinstate.error]} />

      <QueryView query={members}>
        {(all) => (
          <>
            <Table>
              <thead>
                <tr>
                  <th>Employé</th>
                  <th>Tickets</th>
                  <th>Ventes de la semaine</th>
                  <th>Ventes</th>
                  <th>Achats</th>
                  <th>Dernier ticket</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {all
                  .filter((member) => showDeparted || !member.leftAt)
                  .map((member) => (
                    <tr key={member.id}>
                      <td>
                        <Link
                          to={`/tickets?employe=${member.id}`}
                          className={cn('underline decoration-dashed underline-offset-4', member.leftAt && 'line-through')}
                        >
                          {member.name}
                        </Link>
                        <p className="text-sm text-ink-faded italic">
                          {member.rank}
                          {member.race && ` · ${member.race}`}
                        </p>
                        {member.notes && <p className="text-sm text-ink-faded">{member.notes}</p>}
                        {member.leftAt && <p className="text-sm italic">Parti le {formatShort(member.leftAt)}</p>}
                      </td>
                      <td>{member.tickets}</td>
                      <td className="whitespace-nowrap">{member.weekSales ? amount(member.weekSales) : '—'}</td>
                      <td className="whitespace-nowrap">{amount(member.sales)}</td>
                      <td className="whitespace-nowrap">{amount(member.purchases)}</td>
                      <td>{member.lastTicket ? formatLong(member.lastTicket) : '—'}</td>
                      <td>
                        <span className="flex flex-wrap justify-end gap-3">
                          {!member.leftAt && canRecord && (
                            <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'contribution', member })}>
                              Apport / retrait
                            </Button>
                          )}
                          {!member.leftAt && canPay && (
                            <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'salary', member })}>
                              Salaire
                            </Button>
                          )}
                          {!member.leftAt && canManage && (
                            <>
                              <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'member', member })}>
                                Modifier
                              </Button>
                              {member.id !== myId && (
                                <ConfirmButton
                                  label="Retirer"
                                  confirm="Rayer du clan ?"
                                  onConfirm={() => dismiss.mutate(member.id)}
                                />
                              )}
                            </>
                          )}
                          {member.leftAt && canManage && (
                            <ConfirmButton
                              label="Réintégrer"
                              confirm="Rappeler au clan ?"
                              onConfirm={() => reinstate.mutate(member.id)}
                            />
                          )}
                        </span>
                      </td>
                    </tr>
                  ))}
              </tbody>
            </Table>
            {all.some((member) => member.leftAt) && (
              <div className="mt-3">
                <Checkbox
                  label="Montrer les anciens"
                  checked={showDeparted}
                  onChange={(e) => setShowDeparted(e.target.checked)}
                />
              </div>
            )}
          </>
        )}
      </QueryView>
    </>
  )
}

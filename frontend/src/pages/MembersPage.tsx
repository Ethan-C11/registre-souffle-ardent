import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Checkbox } from '@/components/ui/fields'
import { Table } from '@/components/ui/Table'
import { useCan, useStatus } from '@/features/auth/api'
import { useDismissMember, useMembers, useReinstateMember, type Member } from '@/features/members/api'
import { ContributionFolio } from '@/features/members/ContributionFolio'
import { MemberFolio } from '@/features/members/MemberFolio'
import { septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'

type Open = { kind: 'member'; member: Member | null } | { kind: 'contribution'; member: Member } | null

export function MembersPage() {
  const members = useMembers()
  const dismiss = useDismissMember()
  const reinstate = useReinstateMember()
  const myId = useStatus().data?.member?.id
  const canManage = useCan('members.manage')
  const canRecord = useCan('movements.record')
  const [open, setOpen] = useState<Open>(null)
  const [showDeparted, setShowDeparted] = useState(false)

  return (
    <>
      <PageHeader title="La Compagnie" motto="Ceux qui portent nos couleurs, et ce qu'ils ont apporté.">
        {canManage && <Button onClick={() => setOpen({ kind: 'member', member: null })}>Accueillir un membre</Button>}
      </PageHeader>

      {open?.kind === 'member' && (
        <MemberFolio key={open.member?.id ?? 'new'} member={open.member} onClose={() => setOpen(null)} />
      )}
      {open?.kind === 'contribution' && (
        <ContributionFolio key={open.member.id} member={open.member} onClose={() => setOpen(null)} />
      )}
      <ActionError errors={[dismiss.error, reinstate.error]} />

      <QueryView query={members}>
        {(all) => (
          <>
            <Table>
              <thead>
                <tr>
                  <th>Nom</th>
                  <th>Rang</th>
                  <th>Entré le</th>
                  <th>Apport au clan</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {all
                  .filter((member) => showDeparted || !member.leftAt)
                  .map((member) => (
                    <tr key={member.id}>
                      <td>
                        <span className={member.leftAt ? 'line-through' : undefined}>{member.name}</span>
                        {member.race && <span className="text-ink-faded italic"> · {member.race}</span>}
                        {member.notes && <p className="text-sm text-ink-faded">{member.notes}</p>}
                        {member.leftAt && <p className="text-sm italic">Parti le {formatShort(member.leftAt)}</p>}
                      </td>
                      <td>{member.rank}</td>
                      <td className="whitespace-nowrap">{formatShort(member.joinedAt)}</td>
                      <td className="whitespace-nowrap">{septims(member.contribution)}</td>
                      <td>
                        <span className="flex flex-wrap justify-end gap-3">
                          {!member.leftAt && canRecord && (
                            <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'contribution', member })}>
                              Apport / retrait
                            </Button>
                          )}
                          {!member.leftAt && canManage && (
                            <>
                              <Button variant="link" size="sm" onClick={() => setOpen({ kind: 'member', member })}>
                                Amender
                              </Button>
                              {member.id !== myId && (
                                <ConfirmButton
                                  label="Bannir"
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

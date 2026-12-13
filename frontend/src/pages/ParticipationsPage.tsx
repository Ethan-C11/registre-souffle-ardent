import { Fragment, useState } from 'react'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { Table } from '@/components/ui/Table'
import { useStatus } from '@/features/auth/api'
import { useParticipations, type Participation } from '@/features/members/api'
import { ParticipationFolio } from '@/features/members/ParticipationFolio'
import { Supplies } from '@/features/members/Supplies'
import { SupplyFolio } from '@/features/members/SupplyFolio'
import { septims } from '@/lib/format'

export function ParticipationsPage() {
  const participations = useParticipations()
  const isAdmin = useStatus().data?.member?.isAdmin
  const [editing, setEditing] = useState<Participation | null>(null)
  const [opened, setOpened] = useState<number | null>(null)
  const [supplying, setSupplying] = useState<Participation | null>(null)

  return (
    <>
      <PageHeader title="Les Participations" motto="Ce que chacun a apporté au clan." />

      {editing && <ParticipationFolio key={editing.id} member={editing} onClose={() => setEditing(null)} />}
      {supplying && <SupplyFolio key={supplying.id} member={supplying} onClose={() => setSupplying(null)} />}

      <QueryView query={participations}>
        {(all) => (
          <Table>
            <thead>
              <tr>
                <th>Membre</th>
                <th>Rôle</th>
                <th>Apport au clan</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {all.map((participation) => (
                <Fragment key={participation.id}>
                  <tr>
                    <td>{participation.name}</td>
                    <td>{participation.rank}</td>
                    <td className="whitespace-nowrap">{septims(participation.contribution)}</td>
                    <td>
                      <span className="flex flex-wrap justify-end gap-3">
                        <Button
                          variant="link"
                          size="sm"
                          aria-expanded={opened === participation.id}
                          onClick={() => setOpened(opened === participation.id ? null : participation.id)}
                        >
                          Matières fournies
                        </Button>
                        {isAdmin && (
                          <Button variant="link" size="sm" onClick={() => setEditing(participation)}>
                            Régler
                          </Button>
                        )}
                      </span>
                    </td>
                  </tr>
                  {opened === participation.id && (
                    <tr>
                      <td colSpan={4}>
                        <Supplies memberId={participation.id} />
                        {isAdmin && (
                          <Button variant="link" size="sm" onClick={() => setSupplying(participation)}>
                            Ajouter ou retirer
                          </Button>
                        )}
                      </td>
                    </tr>
                  )}
                </Fragment>
              ))}
            </tbody>
          </Table>
        )}
      </QueryView>
    </>
  )
}

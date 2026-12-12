import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Table } from '@/components/ui/Table'
import { useParticipations } from '@/features/members/api'
import { septims } from '@/lib/format'

export function ParticipationsPage() {
  const participations = useParticipations()

  return (
    <>
      <PageHeader title="Les Participations" motto="Ce que chacun a apporté au clan." />

      <QueryView query={participations}>
        {(all) => (
          <Table>
            <thead>
              <tr>
                <th>Membre</th>
                <th>Rôle</th>
                <th>Apport au clan</th>
              </tr>
            </thead>
            <tbody>
              {all.map((participation) => (
                <tr key={participation.id}>
                  <td>{participation.name}</td>
                  <td>{participation.rank}</td>
                  <td className="whitespace-nowrap">{septims(participation.contribution)}</td>
                </tr>
              ))}
            </tbody>
          </Table>
        )}
      </QueryView>
    </>
  )
}

import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/api'
import { useDeleteRank, useRanks, type Rank } from '@/features/members/api'
import { PERMISSION_LABELS } from '@/features/members/permission-labels'
import { RankFolio } from '@/features/members/RankFolio'

export function RanksPage() {
  const ranks = useRanks()
  const remove = useDeleteRank()
  const canManage = useCan('ranks.manage')
  const [open, setOpen] = useState<{ rank: Rank | null } | null>(null)

  return (
    <>
      <PageHeader title="Rangs et Privilèges" motto="À chacun selon la confiance du clan.">
        {canManage && <Button onClick={() => setOpen({ rank: null })}>Nouveau rang</Button>}
      </PageHeader>

      {open && <RankFolio key={open.rank?.id ?? 'new'} rank={open.rank} onClose={() => setOpen(null)} />}
      <ActionError errors={[remove.error]} />

      <QueryView query={ranks}>
        {(all) => (
          <ul className="grid gap-5 sm:grid-cols-2">
            {all.map((rank) => (
              <li key={rank.id} className="border border-rule p-4">
                <h2 className="text-xl">{rank.name}</h2>
                <p className="text-sm text-ink-faded italic">
                  {rank.memberCount} membre{rank.memberCount > 1 ? 's' : ''}
                </p>
                <ul className="my-2 list-inside list-['◆_']">
                  {rank.permissions.map((permission) => (
                    <li key={permission}>{PERMISSION_LABELS[permission]}</li>
                  ))}
                  {rank.permissions.length === 0 && <li>Consulter le registre, rien de plus</li>}
                </ul>
                {canManage && (
                  <div className="flex gap-3">
                    <Button variant="link" size="sm" onClick={() => setOpen({ rank })}>
                      Amender
                    </Button>
                    {!rank.isFounder && (
                      <ConfirmButton label="Abolir" confirm="Abolir ce rang ?" onConfirm={() => remove.mutate(rank.id)} />
                    )}
                  </div>
                )}
              </li>
            ))}
          </ul>
        )}
      </QueryView>
    </>
  )
}

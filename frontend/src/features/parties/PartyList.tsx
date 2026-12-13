import { useState } from 'react'
import { Link } from 'react-router'
import { ActionError } from '@/components/ActionError'
import { ConfirmButton } from '@/components/ConfirmButton'
import { PageHeader } from '@/components/PageHeader'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/api'
import { septims } from '@/lib/format'
import { formatShort } from '@/lib/tamriel-date'
import { useDeleteParty, useParties, type Party, type PartyKind } from './api'
import { PartyFolio } from './PartyFolio'

const WORDS = {
  clients: {
    title: 'Les Clients',
    motto: 'Ceux qui achètent au clan.',
    add: 'Nouveau client',
    empty: "Aucun client n'est encore connu.",
    param: 'client',
    total: 'Encaissé',
  },
  suppliers: {
    title: 'Les Fournisseurs',
    motto: "Chez qui le clan s'approvisionne.",
    add: 'Nouveau fournisseur',
    empty: "Aucun fournisseur n'est encore connu.",
    param: 'fournisseur',
    total: 'Payé',
  },
} as const

export function PartyList({ kind }: { kind: PartyKind }) {
  const parties = useParties(kind)
  const remove = useDeleteParty(kind)
  const canManage = useCan('suppliers.manage')
  const [open, setOpen] = useState<{ party: Party | null } | null>(null)
  const words = WORDS[kind]

  return (
    <>
      <PageHeader title={words.title} motto={words.motto}>
        {canManage && <Button onClick={() => setOpen({ party: null })}>{words.add}</Button>}
      </PageHeader>

      {open && <PartyFolio key={open.party?.id ?? 'new'} kind={kind} party={open.party} onClose={() => setOpen(null)} />}
      <ActionError errors={[remove.error]} />

      <QueryView query={parties} empty={words.empty}>
        {(all) => (
          <ul className="grid gap-5 sm:grid-cols-2">
            {all.map((party) => (
              <li key={party.id} className="border border-rule p-4">
                <h2 className="text-xl">{party.name}</h2>
                {party.location && <p className="text-sm text-ink-faded italic">{party.location}</p>}
                <ul className="my-2">
                  {party.products.map((product) => (
                    <li key={product.itemId} className="flex justify-between border-b border-dotted border-rule">
                      <span>{product.item}</span>
                      <span>{septims(product.price)}</span>
                    </li>
                  ))}
                </ul>
                {party.notes && <p className="mb-2 whitespace-pre-line italic">{party.notes}</p>}
                <p className="mb-2 text-sm">
                  {party.tickets === 0 ? (
                    'Aucun ticket à ce nom.'
                  ) : (
                    <>
                      {party.tickets} ticket{party.tickets > 1 ? 's' : ''} · {words.total} : {septims(party.total)}
                      {party.lastDate && ` · dernier le ${formatShort(party.lastDate)}`}
                    </>
                  )}
                </p>
                <div className="flex flex-wrap gap-3">
                  {party.tickets > 0 && (
                    <Link to={`/tickets?${words.param}=${party.id}`} className="text-sm text-wax underline">
                      Voir l'historique
                    </Link>
                  )}
                  {canManage && (
                    <>
                      <Button variant="link" size="sm" onClick={() => setOpen({ party })}>
                        Modifier
                      </Button>
                      <ConfirmButton label="Supprimer" confirm="Supprimer ?" onConfirm={() => remove.mutate(party.id)} />
                    </>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </QueryView>
    </>
  )
}

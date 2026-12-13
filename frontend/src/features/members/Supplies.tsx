import { QueryView } from '@/components/QueryView'
import { useSupplies } from './api'

/** What a member brought to the clan, ware by ware. */
export function Supplies({ memberId }: { memberId: number }) {
  const supplies = useSupplies(memberId)

  return (
    <QueryView query={supplies} empty="Aucune matière fournie.">
      {(all) => (
        <ul className="flex flex-wrap gap-x-6">
          {all.map((supply) => (
            <li key={supply.item}>
              {supply.quantity} × {supply.item}
            </li>
          ))}
        </ul>
      )}
    </QueryView>
  )
}

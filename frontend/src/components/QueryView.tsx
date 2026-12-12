import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { Button } from './ui/Button'

type QueryViewProps<T> = {
  query: UseQueryResult<T>
  empty?: string
  children: (data: T) => ReactNode
}

/** Loading, failure, empty and filled states of a page of the register. */
export function QueryView<T>({ query, empty, children }: QueryViewProps<T>) {
  if (query.isPending) return <p className="text-ink-faded italic">Le scribe tourne les pages…</p>
  if (query.data === undefined) {
    return (
      <p role="alert" className="text-wax">
        {query.error?.message}{' '}
        <Button variant="link" onClick={() => void query.refetch()}>
          Relire
        </Button>
      </p>
    )
  }
  if (empty && Array.isArray(query.data) && query.data.length === 0) {
    return <p className="text-ink-faded italic">{empty}</p>
  }
  return <>{children(query.data)}</>
}

import { useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { useStatus } from './api'

/** What one reader has seen is not left behind for the next. */
export function useForgetOnSignOut() {
  const queryClient = useQueryClient()
  const signedIn = !!useStatus().data?.member

  useEffect(() => {
    if (!signedIn) queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== 'auth' })
  }, [signedIn, queryClient])
}

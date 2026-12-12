import { useQueryClient } from '@tanstack/react-query'
import { createContext, use, useEffect, useState, type ReactNode } from 'react'
import { setSecretHeader } from '@/api/http'
import { useCan, useStatus } from './api'

type SecretMode = { active: boolean; allowed: boolean; toggle: () => void }

const SecretModeContext = createContext<SecretMode | null>(null)

export function SecretModeProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const allowed = useCan('secret.access')
  const [wanted, setWanted] = useState(false)
  const active = wanted && allowed
  const signedIn = !!useStatus().data?.member

  useEffect(() => {
    document.documentElement.classList.toggle('secret', active)
  }, [active])

  // The header lives outside React: it must not outlast the candle that lit it.
  useEffect(() => () => setSecretHeader(false), [])

  // What one reader has seen is not left behind for the next.
  useEffect(() => {
    if (!signedIn) queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== 'auth' })
  }, [signedIn, queryClient])

  // Losing the right (or signing out) closes the hidden pages for good.
  useEffect(() => {
    if (!allowed) {
      setSecretHeader(false)
      setWanted(false)
    }
  }, [allowed])

  function toggle() {
    const next = !active
    setSecretHeader(next)
    setWanted(next)
    // Nothing read in one mode may linger on screen in the other.
    void queryClient.resetQueries({ predicate: (query) => query.queryKey[0] !== 'auth' })
  }

  return <SecretModeContext value={{ active, allowed, toggle }}>{children}</SecretModeContext>
}

export function useSecretMode(): SecretMode {
  const context = use(SecretModeContext)
  if (!context) throw new Error('useSecretMode requires SecretModeProvider')
  return context
}

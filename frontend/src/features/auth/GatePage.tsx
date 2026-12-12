import { useState, type FormEvent, type ReactNode } from 'react'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { useFoundClan, useLogin } from './api'

type GateProps = {
  title: string
  motto: string
  action: string
  pending: boolean
  error: Error | null
  onSubmit: () => void
  children: ReactNode
}

function Gate({ title, motto, action, pending, error, onSubmit, children }: GateProps) {
  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!pending) onSubmit()
  }

  return (
    <main className="mx-auto max-w-md p-4 pt-16">
      <form onSubmit={handleSubmit} className="parchment flex flex-col gap-4 p-8">
        <header className="text-center">
          <h1 className="text-2xl">{title}</h1>
          <p className="text-ink-faded italic">{motto}</p>
        </header>
        {children}
        {error && (
          <p role="alert" className="text-wax">
            {error.message}
          </p>
        )}
        <Button type="submit" disabled={pending}>
          {action}
        </Button>
      </form>
    </main>
  )
}

export function LoginGate({ clanName }: { clanName: string }) {
  const login = useLogin()
  const [name, setName] = useState('')
  const [password, setPassword] = useState('')

  return (
    <Gate
      title={clanName}
      motto="Halte. Qui demande à ouvrir le registre ?"
      action="Ouvrir le registre"
      pending={login.isPending}
      error={login.error}
      onSubmit={() => login.mutate({ login: name, password })}
    >
      <Field label="Nom d'accès">
        <Input required autoFocus autoComplete="username" value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Mot de passe">
        <Input
          type="password"
          required
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
      </Field>
    </Gate>
  )
}

export function FoundingGate() {
  const found = useFoundClan()
  const [clanName, setClanName] = useState('Le Souffle Ardent')
  const [name, setName] = useState('')
  const [login, setLogin] = useState('')
  const [password, setPassword] = useState('')

  return (
    <Gate
      title="Un registre vierge"
      motto="La première page revient à qui fonde le clan."
      action="Fonder le clan"
      pending={found.isPending}
      error={found.error}
      onSubmit={() => found.mutate({ clanName, name, login, password })}
    >
      <Field label="Nom du clan">
        <Input required value={clanName} onChange={(e) => setClanName(e.target.value)} />
      </Field>
      <Field label="Votre nom">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Nom d'accès">
        <Input required autoComplete="username" value={login} onChange={(e) => setLogin(e.target.value)} />
      </Field>
      <Field label="Mot de passe (8 signes au moins)">
        <Input
          type="password"
          required
          minLength={8}
          autoComplete="new-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
      </Field>
    </Gate>
  )
}

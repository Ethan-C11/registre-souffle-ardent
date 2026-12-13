import { useState, type FormEvent, type ReactNode } from 'react'
import { Button } from '@/components/ui/Button'
import { Field, Input } from '@/components/ui/fields'
import { useFoundClan, useLogin, useRegister } from './api'

type GateProps = {
  title: string
  motto: string
  action: string
  pending: boolean
  error: Error | null
  onSubmit: () => void
  children: ReactNode
  /** Another way through, under the main action. */
  aside?: ReactNode
}

function Gate({ title, motto, action, pending, error, onSubmit, children, aside }: GateProps) {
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
        {aside}
      </form>
    </main>
  )
}

export function LoginGate({ clanName }: { clanName: string }) {
  const [signingUp, setSigningUp] = useState(false)

  return signingUp ? (
    <RegisterGate clanName={clanName} onBack={() => setSigningUp(false)} />
  ) : (
    <SignInGate clanName={clanName} onSignUp={() => setSigningUp(true)} />
  )
}

function SignInGate({ clanName, onSignUp }: { clanName: string; onSignUp: () => void }) {
  const login = useLogin()
  const [name, setName] = useState('')
  const [password, setPassword] = useState('')

  return (
    <Gate
      title={clanName}
      motto="Connectez-vous pour accéder au registre."
      action="Se connecter"
      pending={login.isPending}
      error={login.error}
      onSubmit={() => login.mutate({ login: name, password })}
      aside={
        <Button variant="link" size="sm" onClick={onSignUp}>
          Créer un compte
        </Button>
      }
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

function RegisterGate({ clanName, onBack }: { clanName: string; onBack: () => void }) {
  const register = useRegister()
  const [name, setName] = useState('')
  const [login, setLogin] = useState('')
  const [password, setPassword] = useState('')

  return (
    <Gate
      title={clanName}
      motto="Créez votre compte : un Admin vous donnera ensuite votre rôle."
      action="Créer mon compte"
      pending={register.isPending}
      error={register.error}
      onSubmit={() => register.mutate({ name, login, password })}
      aside={
        <Button variant="link" size="sm" onClick={onBack}>
          J'ai déjà un compte
        </Button>
      }
    >
      <Field label="Votre nom">
        <Input required autoFocus value={name} onChange={(e) => setName(e.target.value)} />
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

export function FoundingGate() {
  const found = useFoundClan()
  const [clanName, setClanName] = useState('Le Souffle Ardent')
  const [name, setName] = useState('')
  const [login, setLogin] = useState('')
  const [password, setPassword] = useState('')

  return (
    <Gate
      title="Nouveau registre"
      motto="Le premier compte est celui du fondateur du clan."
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

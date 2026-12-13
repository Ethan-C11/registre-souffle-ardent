import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Field, Input, Select, Textarea } from '@/components/ui/fields'
import { useStatus } from '@/features/auth/api'
import { useSaveMember, useRanks, type Member } from './api'

export function MemberFolio({ member, onClose }: { member: Member | null; onClose: () => void }) {
  const save = useSaveMember()
  const ranks = useRanks()
  const isSelf = useStatus().data?.member?.id === member?.id && member !== null
  const [name, setName] = useState(member?.name ?? '')
  const [race, setRace] = useState(member?.race ?? '')
  const [notes, setNotes] = useState(member?.notes ?? '')
  const [pickedRank, setRankId] = useState(String(member?.rankId ?? ''))
  const rankId = pickedRank || String(ranks.data?.find((rank) => rank.isDefault)?.id ?? '')
  const [login, setLogin] = useState(member?.login ?? '')
  const [password, setPassword] = useState('')

  return (
    <Folio
      title={member ? `Modifier la fiche de ${member.name}` : 'Accueillir un nouveau membre'}
      submitLabel="Inscrire"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          { id: member?.id, name, race, notes, rankId: Number(rankId), login, password },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Nom">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Peuple (Nordique, Khajiit…)">
        <Input value={race} onChange={(e) => setRace(e.target.value)} />
      </Field>
      <Field label="Rôle">
        <Select required value={rankId} onChange={(e) => setRankId(e.target.value)}>
          <option value="">Choisir un rôle</option>
          {ranks.data?.map((rank) => (
            <option key={rank.id} value={rank.id}>
              {rank.name}
            </option>
          ))}
        </Select>
      </Field>
      <Field label="Nom d'accès au registre (vide : aucun accès)">
        <Input autoComplete="off" value={login} onChange={(e) => setLogin(e.target.value)} />
      </Field>
      {!isSelf && (
        <Field label={member?.login ? 'Nouveau mot de passe (vide : inchangé)' : 'Mot de passe'}>
          <Input
            type="password"
            autoComplete="new-password"
            minLength={8}
            disabled={!login}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </Field>
      )}
      <Field label="Annotations" className="sm:col-span-2">
        <Textarea value={notes} onChange={(e) => setNotes(e.target.value)} />
      </Field>
    </Folio>
  )
}

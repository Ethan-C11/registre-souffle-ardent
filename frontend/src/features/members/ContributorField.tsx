import { Field, Select } from '@/components/ui/fields'
import { useMembers } from './api'

type ContributorFieldProps = { value: string; onChange: (value: string) => void }

/** Who brought the wares, and earns their participation value. */
export function ContributorField({ value, onChange }: ContributorFieldProps) {
  const members = useMembers()

  return (
    <Field label="Apporté par (compte dans sa participation)">
      <Select value={value} onChange={(e) => onChange(e.target.value)}>
        <option value="">Personne</option>
        {members.data
          ?.filter((member) => !member.leftAt && !member.waiting)
          .map((member) => (
            <option key={member.id} value={member.id}>
              {member.name}
            </option>
          ))}
      </Select>
    </Field>
  )
}

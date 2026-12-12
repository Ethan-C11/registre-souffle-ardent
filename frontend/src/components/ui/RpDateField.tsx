import { useState } from 'react'
import { ERA_OFFSET, MONTHS, parseDate, toIsoDate } from '@/lib/tamriel-date'
import { Input, Select } from './fields'

type RpDateFieldProps = { label: string; value: string; onChange: (value: string) => void }

/** A date written the way the register does: day, month of Tamriel, year of the fourth era. */
export function RpDateField({ label, value, onChange }: RpDateFieldProps) {
  const date = parseDate(value || toIsoDate(new Date()))
  const [day, setDay] = useState<string | null>(null)
  const [era, setEra] = useState<string | null>(null)

  function set(year: number, month: number, dayOfMonth: number) {
    const last = new Date(year, month + 1, 0).getDate()
    onChange(toIsoDate(new Date(year, month, Math.min(Math.max(dayOfMonth, 1), last))))
  }

  return (
    <fieldset className="flex flex-col gap-0.5">
      <legend className="text-sm text-ink-faded italic">{label}</legend>
      <div className="flex gap-2">
        <Input
          aria-label={`${label} : jour`}
          className="w-12"
          inputMode="numeric"
          value={day ?? (value ? date.getDate() : '')}
          onChange={(event) => {
            setDay(event.target.value)
            const typed = Number(event.target.value)
            if (typed >= 1) set(date.getFullYear(), date.getMonth(), typed)
          }}
          onBlur={() => setDay(null)}
        />
        <Select
          aria-label={`${label} : mois`}
          value={value ? date.getMonth() : ''}
          onChange={(event) => set(date.getFullYear(), Number(event.target.value), date.getDate())}
        >
          {!value && <option value="">Mois</option>}
          {MONTHS.map((month, index) => (
            <option key={month} value={index}>
              {month}
            </option>
          ))}
        </Select>
        <span className="self-end pb-0.5 whitespace-nowrap">4E</span>
        <Input
          aria-label={`${label} : an`}
          className="w-14"
          type="number"
          value={era ?? (value ? date.getFullYear() - ERA_OFFSET : '')}
          onChange={(event) => {
            setEra(event.target.value)
            const year = Number(event.target.value) + ERA_OFFSET
            if (year >= 2000 && year <= 2999) set(year, date.getMonth(), date.getDate())
          }}
          onBlur={() => setEra(null)}
        />
      </div>
    </fieldset>
  )
}

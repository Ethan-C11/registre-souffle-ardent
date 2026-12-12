import { addDays, formatShort, parseDate, toIsoDate, weekStart } from '@/lib/tamriel-date'
import { Button } from './ui/Button'

/** Turns the pages one week at a time. The value is the Morndas of the week. */
export function WeekPicker({ value, onChange }: { value: string; onChange: (week: string) => void }) {
  const start = parseDate(value)
  const current = toIsoDate(weekStart(new Date()))

  return (
    <div className="flex flex-wrap items-center gap-3 print:hidden">
      <Button variant="quill" size="sm" onClick={() => onChange(toIsoDate(addDays(start, -7)))}>
        Semaine passée
      </Button>
      <span>
        Du {formatShort(value)} au {formatShort(toIsoDate(addDays(start, 6)))}
      </span>
      <Button variant="quill" size="sm" disabled={value >= current} onClick={() => onChange(toIsoDate(addDays(start, 7)))}>
        Semaine suivante
      </Button>
    </div>
  )
}

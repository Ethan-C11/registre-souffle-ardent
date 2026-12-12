export const MONTHS = [
  'Primétoile',
  'Clairciel',
  'Semailles',
  'Ondepluie',
  'Plantaisons',
  "Mi-l'an",
  'Hautzénith',
  'Vifazur',
  'Âtrefeu',
  'Soufflegivre',
  'Sombreciel',
  'Soirétoile',
] as const

const DAYS = ['Sundas', 'Morndas', 'Tirdas', 'Middas', 'Turdas', 'Fredas', 'Loredas'] as const

/** 2026 is written 4E 226. */
export const ERA_OFFSET = 1800

/** Reads "2026-12-12" or a full instant as a local date. */
export function parseDate(value: string): Date {
  if (value.length > 10) return new Date(value)
  const [year = 0, month = 1, day = 1] = value.split('-').map(Number)
  return new Date(year, month - 1, day)
}

export function toIsoDate(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

export function addDays(date: Date, days: number): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days)
}

export function weekStart(date: Date): Date {
  return addDays(date, -((date.getDay() + 6) % 7))
}

export function formatShort(value: string): string {
  const date = parseDate(value)
  return `${date.getDate()} ${MONTHS[date.getMonth()]}, 4E ${date.getFullYear() - ERA_OFFSET}`
}

export function formatLong(value: string): string {
  return `${DAYS[parseDate(value).getDay()]} ${formatShort(value)}`
}

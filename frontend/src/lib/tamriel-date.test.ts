import { describe, expect, it } from 'vitest'
import { formatLong, toIsoDate, weekStart, parseDate } from './tamriel-date'

describe('tamriel dates', () => {
  it('writes a date in the fourth era', () => {
    expect(formatLong('2026-12-12')).toBe('Loredas 12 Soirétoile, 4E 226')
  })

  it('starts weeks on Morndas, Sundas included in the week before', () => {
    expect(toIsoDate(weekStart(parseDate('2026-12-13')))).toBe('2026-12-07')
    expect(toIsoDate(weekStart(parseDate('2026-12-14')))).toBe('2026-12-14')
  })
})

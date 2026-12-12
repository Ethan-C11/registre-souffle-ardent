const numbers = new Intl.NumberFormat('fr-FR', { maximumFractionDigits: 2 })

export function septims(amount: number): string {
  return `${numbers.format(amount)} septim${Math.abs(amount) > 1 ? 's' : ''}`
}

/** Hidden entries are numbered apart, and written with their own mark. */
export function entryNumber(id: number): string {
  return id > 1_000_000_000 ? `S-${id - 1_000_000_000}` : String(id)
}

export function signed(amount: number): string {
  return `${amount > 0 ? '+' : ''}${numbers.format(amount)}`
}

const ROMAN = [
  [1000, 'M'], [900, 'CM'], [500, 'D'], [400, 'CD'], [100, 'C'], [90, 'XC'],
  [50, 'L'], [40, 'XL'], [10, 'X'], [9, 'IX'], [5, 'V'], [4, 'IV'], [1, 'I'],
] as const

export function roman(value: number): string {
  let rest = value
  let written = ''
  for (const [amount, letters] of ROMAN) {
    while (rest >= amount) {
      written += letters
      rest -= amount
    }
  }
  return written
}

export function amount(value: number): string {
  return numbers.format(value)
}

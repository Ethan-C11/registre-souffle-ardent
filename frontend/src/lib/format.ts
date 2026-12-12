const numbers = new Intl.NumberFormat('fr-FR')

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

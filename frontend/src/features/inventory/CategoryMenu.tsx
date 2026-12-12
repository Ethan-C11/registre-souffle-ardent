import { cn } from '@/lib/cn'
import { roman } from '@/lib/format'
import type { Category, Item } from './api'

/** `''` shows everything, `'none'` the wares not yet filed. */
export function matchesCategory(item: Item, chosen: string): boolean {
  if (chosen === '') return true
  return chosen === 'none' ? item.categoryId === null : item.categoryId === Number(chosen)
}

type CategoryMenuProps = {
  categories: Category[]
  items: Item[]
  chosen: string
  onChoose: (chosen: string) => void
}

export function CategoryMenu({ categories, items, chosen, onChoose }: CategoryMenuProps) {
  const entries = [
    { value: '', label: '✦ Toutes mes marchandises' },
    ...categories.map((c) => ({ value: String(c.id), label: `${roman(c.number)}. ${c.name}` })),
    ...(items.some((item) => item.categoryId === null) ? [{ value: 'none', label: 'Sans catégorie' }] : []),
  ]

  return (
    <nav aria-label="Catégories" className="flex flex-wrap self-start border border-rule @min-[50rem]:flex-col">
      {entries.map((entry) => (
        <button
          key={entry.value}
          type="button"
          aria-pressed={chosen === entry.value}
          onClick={() => onChoose(entry.value)}
          className={cn(
            'flex grow justify-between gap-3 border-b border-rule/50 px-3 py-1.5 text-left last:border-b-0 hover:bg-page-deep',
            chosen === entry.value && 'bg-page-deep font-bold text-wax',
          )}
        >
          <span>{entry.label}</span>
          <span className="text-ink-faded">{items.filter((item) => matchesCategory(item, entry.value)).length}</span>
        </button>
      ))}
    </nav>
  )
}

import { Button } from '@/components/ui/Button'
import { Field, Input, MoneyInput, Select } from '@/components/ui/fields'
import type { Item } from '@/features/inventory/api'
import { septims } from '@/lib/format'
import { movesGoods, type Line, type LineInput, type TradeType } from './api'

export type DraftLine = { key: number; itemId: string; label: string; quantity: string; unitPrice: string }

let nextKey = 0

export function draftLine(line?: Line): DraftLine {
  return {
    key: nextKey++,
    itemId: line?.itemId ? String(line.itemId) : '',
    label: line?.label ?? '',
    quantity: line ? String(line.quantity) : '1',
    unitPrice: line ? String(line.unitPrice) : '',
  }
}

export function toLines(drafts: DraftLine[]): LineInput[] {
  return drafts.map((d) => ({
    itemId: d.itemId ? Number(d.itemId) : null,
    label: d.label,
    quantity: Number(d.quantity),
    unitPrice: Number(d.unitPrice),
  }))
}

function listPrice(items: Item[], itemId: string, type: TradeType): string {
  const item = items.find((i) => i.id === Number(itemId))
  return item ? String(type === 'sale' ? item.sellPrice : item.buyPrice) : ''
}

/** Prices taken from the register follow the nature of the ticket; haggled ones are kept. */
export function repriceLines(lines: DraftLine[], items: Item[], from: TradeType, to: TradeType): DraftLine[] {
  if (!movesGoods(from) || !movesGoods(to)) return lines
  return lines.map((line) =>
    line.unitPrice === listPrice(items, line.itemId, from)
      ? { ...line, unitPrice: listPrice(items, line.itemId, to) }
      : line,
  )
}

type LinesEditorProps = {
  type: TradeType
  items: Item[]
  lines: DraftLine[]
  onChange: (lines: DraftLine[]) => void
}

export function LinesEditor({ type, items, lines, onChange }: LinesEditorProps) {
  const total = toLines(lines).reduce((sum, line) => sum + line.quantity * line.unitPrice, 0)

  function update(key: number, patch: Partial<DraftLine>) {
    onChange(lines.map((line) => (line.key === key ? { ...line, ...patch } : line)))
  }

  function chooseItem(key: number, itemId: string) {
    update(key, { itemId, unitPrice: listPrice(items, itemId, type) })
  }

  return (
    <div className="flex flex-col gap-2 sm:col-span-2">
      {lines.map((line) => (
        <div key={line.key} className="flex flex-wrap items-end gap-3">
          {movesGoods(type) ? (
            <Field label="Marchandise" className="min-w-40 flex-1">
              <Select required value={line.itemId} onChange={(e) => chooseItem(line.key, e.target.value)}>
                <option value="">Choisir</option>
                {items
                  .filter((item) => !item.archived || item.id === Number(line.itemId))
                  .map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
              </Select>
            </Field>
          ) : (
            <Field label="Prestation" className="min-w-40 flex-1">
              <Input required value={line.label} onChange={(e) => update(line.key, { label: e.target.value })} />
            </Field>
          )}
          <Field label="Quantité" className="w-24">
            <Input
              type="number"
              min={1}
              required
              value={line.quantity}
              onChange={(e) => update(line.key, { quantity: e.target.value })}
            />
          </Field>
          <Field label="Prix l'unité" className="w-28">
            <MoneyInput required value={line.unitPrice} onChange={(e) => update(line.key, { unitPrice: e.target.value })} />
          </Field>
          {lines.length > 1 && (
            <Button variant="link" size="sm" onClick={() => onChange(lines.filter((l) => l.key !== line.key))}>
              Supprimer
            </Button>
          )}
        </div>
      ))}
      <div className="flex items-center justify-between">
        <Button variant="quill" size="sm" onClick={() => onChange([...lines, draftLine()])}>
          Ajouter une ligne
        </Button>
        <p>
          Total convenu : <strong>{septims(total)}</strong>
        </p>
      </div>
    </div>
  )
}

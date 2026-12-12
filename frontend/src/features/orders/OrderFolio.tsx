import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select, Textarea } from '@/components/ui/fields'
import { RpDateField } from '@/components/ui/RpDateField'
import { useStatus } from '@/features/auth/api'
import { useSecretMode } from '@/features/auth/secret-mode'
import { useItems } from '@/features/inventory/api'
import { useMembers } from '@/features/members/api'
import { useParties } from '@/features/parties/api'
import { toIsoDate } from '@/lib/tamriel-date'
import {
  bringsCoin,
  parseTradeType,
  TRADE_HINTS,
  TRADE_LABELS,
  useCreateOrder,
  useSaveRecurringOrder,
  type RecurringOrder,
  type TradeType,
} from './api'
import { draftLine, LinesEditor, repriceLines, toLines } from './LinesEditor'

type OrderFolioProps = {
  /** A one-off ticket, or a recurring order (new or amended). */
  mode: 'order' | 'recurring'
  recurring?: RecurringOrder
  onClose: () => void
}

export function OrderFolio({ mode, recurring, onClose }: OrderFolioProps) {
  const items = useItems()
  const members = useMembers()
  const clients = useParties('clients')
  const suppliers = useParties('suppliers')
  const createOrder = useCreateOrder()
  const saveRecurring = useSaveRecurringOrder()
  const secret = useSecretMode()
  const myId = useStatus().data?.member?.id

  const [type, setType] = useState<TradeType>(recurring?.type ?? 'sale')
  const [label, setLabel] = useState(recurring?.label ?? '')
  const [counterparty, setCounterparty] = useState(recurring?.counterparty ?? '')
  const [handlerId, setHandlerId] = useState(String(myId ?? ''))
  const [date, setDate] = useState(() => toIsoDate(new Date()))
  const [dueDate, setDueDate] = useState('')
  const [nextDate, setNextDate] = useState(() => recurring?.nextDate ?? toIsoDate(new Date()))
  const [notes, setNotes] = useState(recurring?.notes ?? '')
  const [intervalDays, setIntervalDays] = useState(String(recurring?.intervalDays ?? 7))
  const [active, setActive] = useState(recurring?.active ?? true)
  const [isSecret, setSecret] = useState(recurring?.isSecret ?? secret.active)
  const [lines, setLines] = useState(() => recurring?.lines.map(draftLine) ?? [draftLine()])

  const mutation = mode === 'order' ? createOrder : saveRecurring
  const known = (bringsCoin(type) ? clients.data : suppliers.data) ?? []

  function submit() {
    const common = { type, counterparty, notes, isSecret: isSecret && secret.active, lines: toLines(lines) }
    if (mode === 'order') {
      createOrder.mutate(
        { ...common, date, handlerId: handlerId ? Number(handlerId) : null, dueDate: dueDate || null },
        { onSuccess: onClose },
      )
    } else {
      saveRecurring.mutate(
        {
          ...common,
          id: recurring?.id,
          label,
          intervalDays: Number(intervalDays),
          nextDate,
          seenNextDate: recurring?.nextDate,
          active,
        },
        { onSuccess: onClose },
      )
    }
  }

  function chooseType(next: TradeType) {
    setLines(repriceLines(lines, items.data ?? [], type, next))
    setType(next)
  }

  const title =
    mode === 'order'
      ? 'Nouveau ticket'
      : recurring
        ? `Amender « ${recurring.label} »`
        : 'Nouvelle commande récurrente'

  return (
    <Folio
      title={title}
      submitLabel="Sceller"
      pending={mutation.isPending}
      error={mutation.error}
      onSubmit={submit}
      onClose={onClose}
    >
      {mode === 'recurring' && (
        <Field label="Intitulé de la commande" className="sm:col-span-2">
          <Input required value={label} onChange={(e) => setLabel(e.target.value)} />
        </Field>
      )}
      <Field label="Nature">
        <Select value={type} onChange={(e) => chooseType(parseTradeType(e.target.value))}>
          {Object.entries(TRADE_LABELS).map(([value, name]) => (
            <option key={value} value={value}>
              {name} : {TRADE_HINTS[parseTradeType(value)]}
            </option>
          ))}
        </Select>
      </Field>
      <Field label={bringsCoin(type) ? 'Client' : 'Fournisseur'}>
        <Input
          required
          list="known-parties"
          autoComplete="off"
          value={counterparty}
          onChange={(e) => setCounterparty(e.target.value)}
        />
        <datalist id="known-parties">
          {known.map((party) => (
            <option key={party.id} value={party.name} />
          ))}
        </datalist>
      </Field>
      {mode === 'order' ? (
        <>
          <RpDateField label="Date du ticket" value={date} onChange={setDate} />
          <Field label="Employé">
            <Select required value={handlerId} onChange={(e) => setHandlerId(e.target.value)}>
              {members.data
                ?.filter((member) => !member.leftAt)
                .map((member) => (
                  <option key={member.id} value={member.id}>
                    {member.name}
                  </option>
                ))}
            </Select>
          </Field>
          <RpDateField label="À livrer pour le (facultatif)" value={dueDate} onChange={setDueDate} />
        </>
      ) : (
        <>
          <RpDateField label="Prochaine échéance" value={nextDate} onChange={setNextDate} />
          <Field label="Revient tous les… (jours)">
            <Input
              type="number"
              min={1}
              max={365}
              required
              value={intervalDays}
              onChange={(e) => setIntervalDays(e.target.value)}
            />
          </Field>
        </>
      )}
      <LinesEditor type={type} items={items.data ?? []} lines={lines} onChange={setLines} />
      <Field label="Détails" className="sm:col-span-2">
        <Textarea value={notes} onChange={(e) => setNotes(e.target.value)} />
      </Field>
      {mode === 'recurring' && (
        <Checkbox label="Commande en vigueur" checked={active} onChange={(e) => setActive(e.target.checked)} />
      )}
      {secret.active && (
        <Checkbox label="À l'encre invisible" checked={isSecret} onChange={(e) => setSecret(e.target.checked)} />
      )}
    </Folio>
  )
}

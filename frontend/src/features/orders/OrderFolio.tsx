import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select, Textarea } from '@/components/ui/fields'
import { RpDateField } from '@/components/ui/RpDateField'
import { useStatus } from '@/features/auth/api'
import { useItems } from '@/features/inventory/api'
import { useMembers } from '@/features/members/api'
import { ContributorField } from '@/features/members/ContributorField'
import { useParties } from '@/features/parties/api'
import { toIsoDate } from '@/lib/tamriel-date'
import {
  bringsCoin,
  parseTradeType,
  TRADE_HINTS,
  TRADE_LABELS,
  useCreateOrder,
  useOffBookOrder,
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
  const offBookOrder = useOffBookOrder()
  const saveRecurring = useSaveRecurringOrder()
  const me = useStatus().data?.member

  const [type, setType] = useState<TradeType>(recurring?.type ?? 'sale')
  const [label, setLabel] = useState(recurring?.label ?? '')
  const [counterparty, setCounterparty] = useState(recurring?.counterparty ?? '')
  const [handlerId, setHandlerId] = useState(String(me?.id ?? ''))
  const [date, setDate] = useState(() => toIsoDate(new Date()))
  const [dueDate, setDueDate] = useState('')
  const [nextDate, setNextDate] = useState(() => recurring?.nextDate ?? toIsoDate(new Date()))
  const [notes, setNotes] = useState(recurring?.notes ?? '')
  const [intervalDays, setIntervalDays] = useState(String(recurring?.intervalDays ?? 7))
  const [active, setActive] = useState(recurring?.active ?? true)
  const [isOffBook, setOffBook] = useState(recurring?.isOffBook ?? false)
  const [contributorId, setContributorId] = useState(String(recurring?.contributorId ?? ''))
  const [lines, setLines] = useState(() => recurring?.lines.map(draftLine) ?? [draftLine()])

  // A one-off dealing kept off the books has no other side, date or employee: none of it would be stored.
  const unrecorded = mode === 'order' && isOffBook
  const mutation = mode === 'recurring' ? saveRecurring : unrecorded ? offBookOrder : createOrder
  const known = (bringsCoin(type) ? clients.data : suppliers.data) ?? []

  function submit() {
    const contributor = type === 'purchase' && contributorId ? Number(contributorId) : null
    const common = { type, counterparty, notes, lines: toLines(lines), contributorId: contributor }
    if (unrecorded) {
      offBookOrder.mutate({ type, lines: common.lines }, { onSuccess: onClose })
    } else if (mode === 'order') {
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
          isOffBook,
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
        ? `Modifier « ${recurring.label} »`
        : 'Nouvelle commande récurrente'

  return (
    <Folio
      title={title}
      submitLabel={unrecorded ? 'Effectuer' : 'Enregistrer'}
      pending={mutation.isPending}
      error={mutation.error}
      onSubmit={submit}
      onClose={onClose}
    >
      {me?.isAdmin && (
        <div className="sm:col-span-2">
          <Checkbox label="Hors registre" checked={isOffBook} onChange={(e) => setOffBook(e.target.checked)} />
          {isOffBook && (
            <p className="text-sm italic">
              {mode === 'order'
                ? "Appliqué aussitôt aux stocks et aux coffres : aucun ticket n'est gardé."
                : "Seuls les Admins voient cette commande, et l'exécuter ne laisse aucun ticket."}
            </p>
          )}
        </div>
      )}
      {mode === 'recurring' && (
        <Field label="Intitulé de la commande" className="sm:col-span-2">
          <Input required value={label} onChange={(e) => setLabel(e.target.value)} />
        </Field>
      )}
      <Field label="Type">
        <Select value={type} onChange={(e) => chooseType(parseTradeType(e.target.value))}>
          {Object.entries(TRADE_LABELS).map(([value, name]) => (
            <option key={value} value={value}>
              {name} : {TRADE_HINTS[parseTradeType(value)]}
            </option>
          ))}
        </Select>
      </Field>
      {!unrecorded && (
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
      )}
      {unrecorded ? null : mode === 'order' ? (
        <>
          <RpDateField label="Date du ticket" value={date} onChange={setDate} />
          <Field label="Employé">
            <Select required value={handlerId} onChange={(e) => setHandlerId(e.target.value)}>
              {members.data
                ?.filter((member) => !member.leftAt && !member.waiting)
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
      {!unrecorded && type === 'purchase' && <ContributorField value={contributorId} onChange={setContributorId} />}
      {!unrecorded && (
        <Field label="Détails" className="sm:col-span-2">
          <Textarea value={notes} onChange={(e) => setNotes(e.target.value)} />
        </Field>
      )}
      {mode === 'recurring' && (
        <Checkbox label="Commande en vigueur" checked={active} onChange={(e) => setActive(e.target.checked)} />
      )}
    </Folio>
  )
}

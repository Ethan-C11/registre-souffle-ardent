import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Checkbox, Field, Input, Select, Textarea } from '@/components/ui/fields'
import { RpDateField } from '@/components/ui/RpDateField'
import { useSecretMode } from '@/features/auth/secret-mode'
import { useItems } from '@/features/inventory/api'
import { useSuppliers } from '@/features/suppliers/api'
import { toIsoDate } from '@/lib/tamriel-date'
import { TRADE_LABELS, useCreateOrder, useSaveRecurringOrder, type RecurringOrder, type TradeType } from './api'
import { draftLine, LinesEditor, repriceLines, toLines } from './LinesEditor'

type OrderFolioProps = {
  /** A one-off contract, or a recurring engagement (new or amended). */
  mode: 'order' | 'recurring'
  engagement?: RecurringOrder
  onClose: () => void
}

export function OrderFolio({ mode, engagement, onClose }: OrderFolioProps) {
  const items = useItems()
  const suppliers = useSuppliers()
  const createOrder = useCreateOrder()
  const saveRecurring = useSaveRecurringOrder()
  const secret = useSecretMode()

  const [type, setType] = useState<TradeType>(engagement?.type ?? 'sale')
  const [label, setLabel] = useState(engagement?.label ?? '')
  const [counterparty, setCounterparty] = useState(engagement?.counterparty ?? '')
  const [supplierId, setSupplierId] = useState(String(engagement?.supplierId ?? ''))
  const [notes, setNotes] = useState(engagement?.notes ?? '')
  const [date, setDate] = useState(engagement?.nextDate ?? (mode === 'recurring' ? toIsoDate(new Date()) : ''))
  const [intervalDays, setIntervalDays] = useState(String(engagement?.intervalDays ?? 7))
  const [active, setActive] = useState(engagement?.active ?? true)
  const [isSecret, setSecret] = useState(engagement?.isSecret ?? secret.active)
  const [lines, setLines] = useState(() => engagement?.lines.map(draftLine) ?? [draftLine()])

  const mutation = mode === 'order' ? createOrder : saveRecurring

  function submit() {
    const common = {
      type,
      counterparty,
      supplierId: type === 'purchase' && supplierId ? Number(supplierId) : null,
      notes,
      isSecret: isSecret && secret.active,
      lines: toLines(lines),
    }
    if (mode === 'order') {
      createOrder.mutate({ ...common, dueDate: date || null }, { onSuccess: onClose })
    } else {
      saveRecurring.mutate(
        {
          ...common,
          id: engagement?.id,
          label,
          intervalDays: Number(intervalDays),
          nextDate: date,
          seenNextDate: engagement?.nextDate,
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

  function chooseSupplier(id: string) {
    setSupplierId(id)
    const supplier = suppliers.data?.find((s) => s.id === Number(id))
    if (supplier) setCounterparty(supplier.name)
  }

  const title =
    mode === 'order' ? 'Nouveau contrat' : engagement ? `Amender « ${engagement.label} »` : 'Nouvel engagement'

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
        <Field label="Intitulé de l'engagement" className="sm:col-span-2">
          <Input required value={label} onChange={(e) => setLabel(e.target.value)} />
        </Field>
      )}
      <Field label="Nature">
        <Select value={type} onChange={(e) => chooseType(e.target.value === 'sale' ? 'sale' : 'purchase')}>
          <option value="sale">{TRADE_LABELS.sale} : le clan livre et encaisse</option>
          <option value="purchase">{TRADE_LABELS.purchase} : le clan paie et reçoit</option>
        </Select>
      </Field>
      {type === 'purchase' && (
        <Field label="Fournisseur connu">
          <Select value={supplierId} onChange={(e) => chooseSupplier(e.target.value)}>
            <option value="">Aucun</option>
            {suppliers.data?.map((supplier) => (
              <option key={supplier.id} value={supplier.id}>
                {supplier.name}
              </option>
            ))}
          </Select>
        </Field>
      )}
      <Field label="Autre partie du contrat">
        <Input required value={counterparty} onChange={(e) => setCounterparty(e.target.value)} />
      </Field>
      <RpDateField
        label={mode === 'order' ? 'À livrer pour le (facultatif)' : 'Prochaine échéance'}
        value={date}
        onChange={setDate}
      />
      {mode === 'recurring' && (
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
      )}
      <LinesEditor type={type} items={items.data ?? []} lines={lines} onChange={setLines} />
      <Field label="Détails du contrat" className="sm:col-span-2">
        <Textarea value={notes} onChange={(e) => setNotes(e.target.value)} />
      </Field>
      {mode === 'recurring' && (
        <Checkbox label="Engagement en vigueur" checked={active} onChange={(e) => setActive(e.target.checked)} />
      )}
      {secret.active && (
        <Checkbox label="À l'encre invisible" checked={isSecret} onChange={(e) => setSecret(e.target.checked)} />
      )}
    </Folio>
  )
}

import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Checkbox, Field, Input, MoneyInput } from '@/components/ui/fields'
import { REVENUE_FLOWS, SPENDING_FLOWS, type Scale, type TaxFlow, type useSaveScale } from './api'

let nextKey = 0

/** The saving is owned by the page, so its outcome survives the form starting over. */
type ScaleFormProps = { scale: Scale; save: ReturnType<typeof useSaveScale> }

export function ScaleForm({ scale, save }: ScaleFormProps) {
  const [brackets, setBrackets] = useState(() =>
    scale.brackets.map((b) => ({ key: nextKey++, from: String(b.from), rate: String(b.rate) })),
  )
  const [taxOnProfit, setTaxOnProfit] = useState(scale.taxOnProfit)
  const [taxBase, setTaxBase] = useState(scale.taxBase)
  const [rent, setRent] = useState(String(scale.rent))
  const [citizenshipPrice, setCitizenshipPrice] = useState(String(scale.citizenshipPrice))
  const [citizens, setCitizens] = useState(String(scale.citizens))
  const [dirty, setDirty] = useState(false)

  function editBrackets(next: typeof brackets) {
    setDirty(true)
    setBrackets(next)
  }

  function flows(options: [TaxFlow, string][], disabled: boolean) {
    return options.map(([flow, label]) => (
      <Checkbox
        key={flow}
        label={label}
        disabled={disabled}
        checked={!disabled && taxBase.includes(flow)}
        onChange={(e) => {
          setDirty(true)
          setTaxBase(e.target.checked ? [...taxBase, flow] : taxBase.filter((f) => f !== flow))
        }}
      />
    ))
  }

  return (
    <form
      className="flex flex-col gap-8"
      onChange={() => setDirty(true)}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate(
          {
            brackets: brackets.map((b) => ({ from: Number(b.from), rate: Number(b.rate) })),
            rent: Number(rent),
            citizenshipPrice: Number(citizenshipPrice),
            citizens: Number(citizens),
            taxOnProfit,
            taxBase,
          },
          { onSuccess: () => setDirty(false) },
        )
      }}
    >
      <section>
        <h2 className="mb-1 text-xl">La taxe</h2>
        <p className="mb-3 text-sm text-ink-faded italic">
          Un pourcentage par tranche : chacune part d'une somme et court jusqu'à la suivante. La première commence à 0.
        </p>
        <div className="flex flex-col gap-2">
          {brackets.map((bracket) => (
            <div key={bracket.key} className="flex flex-wrap items-end gap-3">
              <Field label="À partir de (septims)" className="w-44">
                <MoneyInput
                  required
                  value={bracket.from}
                  onChange={(e) =>
                    editBrackets(brackets.map((b) => (b.key === bracket.key ? { ...b, from: e.target.value } : b)))
                  }
                />
              </Field>
              <Field label="Taux (%)" className="w-28">
                <Input
                  type="number"
                  min={0}
                  max={100}
                  step="0.01"
                  required
                  value={bracket.rate}
                  onChange={(e) =>
                    editBrackets(brackets.map((b) => (b.key === bracket.key ? { ...b, rate: e.target.value } : b)))
                  }
                />
              </Field>
              <Button variant="link" size="sm" onClick={() => editBrackets(brackets.filter((b) => b.key !== bracket.key))}>
                Supprimer
              </Button>
            </div>
          ))}
        </div>
        <Button
          variant="quill"
          size="sm"
          className="mt-3"
          onClick={() => editBrackets([...brackets, { key: nextKey++, from: brackets.length ? '' : '0', rate: '' }])}
        >
          Ajouter une tranche
        </Button>
      </section>

      <section>
        <h2 className="mb-3 text-xl">Sur quoi la taxe est prise</h2>
        <Checkbox
          label="Sur le bénéfice (les dépenses cochées sont déduites). Décoché : sur le chiffre d'affaires."
          checked={taxOnProfit}
          onChange={(e) => setTaxOnProfit(e.target.checked)}
        />
        <div className="mt-3 grid gap-6 sm:grid-cols-2">
          <fieldset className="flex flex-col gap-1">
            <legend className="mb-1 text-lg">Recettes comptées</legend>
            {flows(REVENUE_FLOWS, false)}
          </fieldset>
          <fieldset className="flex flex-col gap-1">
            <legend className="mb-1 text-lg">Dépenses déduites</legend>
            {flows(SPENDING_FLOWS, !taxOnProfit)}
          </fieldset>
        </div>
      </section>

      <section>
        <h2 className="mb-1 text-xl">Loyer et citoyenneté</h2>
        <p className="mb-3 text-sm text-ink-faded italic">
          Les montants habituels. Une semaine peut en noter d'autres, sur la page La Semaine.
        </p>
        <div className="flex flex-wrap gap-4">
          <Field label="Loyer (septims)" className="w-44">
            <MoneyInput required value={rent} onChange={(e) => setRent(e.target.value)} />
          </Field>
          <Field label="Prix d'une citoyenneté (septims)" className="w-60">
            <MoneyInput required value={citizenshipPrice} onChange={(e) => setCitizenshipPrice(e.target.value)} />
          </Field>
          <Field label="Citoyennetés à payer" className="w-44">
            <Input type="number" min={0} step={1} required value={citizens} onChange={(e) => setCitizens(e.target.value)} />
          </Field>
        </div>
      </section>

      <div>
        <ActionError errors={[save.error]} />
        <Button type="submit" disabled={save.isPending}>
          Enregistrer le barème
        </Button>
        {save.isSuccess && !dirty && <span className="ml-3 text-moss">Barème enregistré.</span>}
      </div>
    </form>
  )
}

import { useState } from 'react'
import { ActionError } from '@/components/ActionError'
import { Button } from '@/components/ui/Button'
import { Field, Input, MoneyInput } from '@/components/ui/fields'
import type { useSaveScale, Scale } from './api'

let nextKey = 0

/** The saving is owned by the page, so its outcome survives the form starting over. */
type ScaleFormProps = { scale: Scale; save: ReturnType<typeof useSaveScale> }

export function ScaleForm({ scale, save }: ScaleFormProps) {
  const [brackets, setBrackets] = useState(() =>
    scale.brackets.map((b) => ({ key: nextKey++, from: String(b.from), rate: String(b.rate) })),
  )
  const [sectors, setSectors] = useState(() =>
    scale.sectors.map((s) => ({ key: nextKey++, id: s.id, name: s.name, fee: String(s.fee) })),
  )
  const [citizenshipPrice, setCitizenshipPrice] = useState(String(scale.citizenshipPrice))
  const [dirty, setDirty] = useState(false)

  function editBrackets(next: typeof brackets) {
    setDirty(true)
    setBrackets(next)
  }

  function editSectors(next: typeof sectors) {
    setDirty(true)
    setSectors(next)
  }

  return (
    <form
      className="flex flex-col gap-8"
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate(
          {
            brackets: brackets.map((b) => ({ from: Number(b.from), rate: Number(b.rate) })),
            sectors: sectors.map((s) => ({ id: s.id, name: s.name, fee: Number(s.fee) })),
            sectorId: scale.sectorId,
            citizenshipPrice: Number(citizenshipPrice),
          },
          { onSuccess: () => setDirty(false) },
        )
      }}
    >
      <section>
        <h2 className="mb-1 text-xl">Les tranches de la Taille</h2>
        <p className="mb-3 text-sm text-ink-faded italic">
          Chaque tranche part d'un bénéfice et court jusqu'à la suivante. La première commence à 0.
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
                Biffer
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
        <h2 className="mb-1 text-xl">Les secteurs d'activité</h2>
        <p className="mb-3 text-sm text-ink-faded italic">L'Agrément est le loyer habituel : il vaut pour les semaines où aucun loyer n'est noté.</p>
        <div className="flex flex-col gap-2">
          {sectors.map((sector) => (
            <div key={sector.key} className="flex flex-wrap items-end gap-3">
              <Field label="Secteur" className="min-w-60 flex-1">
                <Input
                  required
                  maxLength={120}
                  value={sector.name}
                  onChange={(e) =>
                    editSectors(sectors.map((s) => (s.key === sector.key ? { ...s, name: e.target.value } : s)))
                  }
                />
              </Field>
              <Field label="Agrément (septims)" className="w-40">
                <MoneyInput
                  required
                  value={sector.fee}
                  onChange={(e) =>
                    editSectors(sectors.map((s) => (s.key === sector.key ? { ...s, fee: e.target.value } : s)))
                  }
                />
              </Field>
              <Button variant="link" size="sm" onClick={() => editSectors(sectors.filter((s) => s.key !== sector.key))}>
                Biffer
              </Button>
            </div>
          ))}
        </div>
        <Button
          variant="quill"
          size="sm"
          className="mt-3"
          onClick={() => editSectors([...sectors, { key: nextKey++, id: null, name: '', fee: '' }])}
        >
          Ajouter un secteur
        </Button>
      </section>

      <section>
        <h2 className="mb-1 text-xl">La citoyenneté</h2>
        <p className="mb-3 text-sm text-ink-faded italic">
          Le nombre à payer se note chaque semaine, sur la page La Semaine.
        </p>
        <Field label="Prix d'une citoyenneté (septims)" className="w-56">
          <MoneyInput
            required
            value={citizenshipPrice}
            onChange={(e) => {
              setDirty(true)
              setCitizenshipPrice(e.target.value)
            }}
          />
        </Field>
      </section>

      <div>
        <ActionError errors={[save.error]} />
        <Button type="submit" disabled={save.isPending}>
          Sceller le barème
        </Button>
        {save.isSuccess && !dirty && <span className="ml-3 text-moss">Barème inscrit.</span>}
      </div>
    </form>
  )
}

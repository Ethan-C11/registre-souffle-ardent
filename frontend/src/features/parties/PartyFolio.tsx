import { useState } from 'react'
import { Folio } from '@/components/Folio'
import { Button } from '@/components/ui/Button'
import { Field, Input, MoneyInput, Select, Textarea } from '@/components/ui/fields'
import { useItems } from '@/features/inventory/api'
import { useSaveParty, type Party, type PartyKind } from './api'

type PartyFolioProps = { kind: PartyKind; party: Party | null; onClose: () => void }

export function PartyFolio({ kind, party, onClose }: PartyFolioProps) {
  const save = useSaveParty(kind)
  const items = useItems()
  const [name, setName] = useState(party?.name ?? '')
  const [location, setLocation] = useState(party?.location ?? '')
  const [notes, setNotes] = useState(party?.notes ?? '')
  const [products, setProducts] = useState(
    () => party?.products.map((p) => ({ itemId: String(p.itemId), price: String(p.price) })) ?? [],
  )

  function update(index: number, patch: { itemId?: string; price?: string }) {
    setProducts(products.map((product, i) => (i === index ? { ...product, ...patch } : product)))
  }

  return (
    <Folio
      title={party ? `Modifier « ${party.name} »` : kind === 'clients' ? 'Nouveau client' : 'Nouveau fournisseur'}
      submitLabel="Enregistrer"
      pending={save.isPending}
      error={save.error}
      onClose={onClose}
      onSubmit={() =>
        save.mutate(
          {
            id: party?.id,
            name,
            location,
            notes,
            products: products.map((p) => ({ itemId: Number(p.itemId), price: Number(p.price) })),
          },
          { onSuccess: onClose },
        )
      }
    >
      <Field label="Nom">
        <Input required value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <Field label="Où le trouver">
        <Input value={location} onChange={(e) => setLocation(e.target.value)} />
      </Field>
      {kind === 'suppliers' && (
        <div className="flex flex-col gap-2 sm:col-span-2">
          {products.map((product, index) => (
            <div key={index} className="flex flex-wrap items-end gap-3">
              <Field label="Marchandise fournie" className="min-w-40 flex-1">
                <Select required value={product.itemId} onChange={(e) => update(index, { itemId: e.target.value })}>
                  <option value="">Choisir</option>
                  {items.data?.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field label="Son prix" className="w-28">
                <MoneyInput required value={product.price} onChange={(e) => update(index, { price: e.target.value })} />
              </Field>
              <Button variant="link" size="sm" onClick={() => setProducts(products.filter((_, i) => i !== index))}>
                Supprimer
              </Button>
            </div>
          ))}
          <div>
            <Button variant="quill" size="sm" onClick={() => setProducts([...products, { itemId: '', price: '' }])}>
              Ajouter une marchandise
            </Button>
          </div>
        </div>
      )}
      <Field label="Remarques" className="sm:col-span-2">
        <Textarea value={notes} onChange={(e) => setNotes(e.target.value)} />
      </Field>
    </Folio>
  )
}

import type { Permission } from '@/features/auth/api'

export const PERMISSION_LABELS: Record<Permission, string> = {
  'inventory.manage': 'Inscrire les marchandises et fixer les prix',
  'inventory.adjust': 'Corriger les réserves sans contrat',
  'movements.record': 'Consigner apports et retraits',
  'members.manage': 'Accueillir et bannir les membres',
  'ranks.manage': 'Établir les rangs et leurs privilèges',
  'orders.manage': 'Rédiger et annuler les contrats',
  'orders.fulfill': 'Honorer les contrats',
  'suppliers.manage': 'Tenir la liste des fournisseurs',
  'taxes.manage': 'Tenir la dîme',
  'reports.export': 'Tirer les feuillets de la semaine',
  'secret.access': "Lire et écrire à l'encre invisible",
}
